using System;
using System.Collections.Generic;
using JinGroup.Common.Effect;
using LitMotion;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

namespace JinGroup.Controller.Feature
{
    public enum TextSlideDurationMode
    {
        FixedDuration,
        CharactersPerSecond
    }

    /// <summary>
    /// Hiệu ứng TextMeshPro hiện dần từng chữ cái từ trái sang phải kèm trượt nhẹ vị trí.
    /// </summary>
    public class TextSlideEffectUI : EffectBase
    {
        private struct CachedMeshData
        {
            public Vector3[] Vertices;
            public Color32[] Colors;
            public int Count;
        }

        [LabelText("Target Text")]
        [Tooltip("Tự tìm TMP_Text trên object hiện tại hoặc object con nếu để trống.")]
        public TMP_Text targetText;

        [LabelText("Duration Mode"), EnumToggleButtons]
        public TextSlideDurationMode durationMode = TextSlideDurationMode.FixedDuration;

        [ShowIf("durationMode", TextSlideDurationMode.FixedDuration)]
        [LabelText("Duration"), MinValue(0f)]
        public float duration = 0.8f;

        [ShowIf("durationMode", TextSlideDurationMode.CharactersPerSecond)]
        [LabelText("Chars / Sec"), MinValue(1f)]
        public float charactersPerSecond = 20f;

        [LabelText("Reveal Curve")]
        [Tooltip("Đường cong tiến trình chạy từ trái sang phải (mặc định Linear để nhịp chữ đều).")]
        public AnimationCurve revealCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [LabelText("Char Ease")]
        [Tooltip("Gia tốc mượt khi từng chữ hiện lên và trượt vào vị trí.")]
        public Ease charEase = Ease.OutQuad;

        [LabelText("Soft Characters"), Range(0f, 15f)]
        [Tooltip("Số ký tự chuyển tiếp mượt gối đầu từ trái sang phải. Đặt 0 để hiện từng chữ kiểu typewriter.")]
        public float softCharacterCount = 3f;

        [LabelText("Slide Offset")]
        [Tooltip("Độ lệch vị trí ban đầu của mỗi chữ trước khi trượt về vị trí gốc.")]
        public Vector2 slideOffset = new Vector2(-15f, 0f);

        private readonly List<CachedMeshData> _cachedMeshes = new List<CachedMeshData>(2);
        private readonly List<int> _visibleCharIndices = new List<int>(64);

        private MotionHandle _handle;
        private TMP_Text _subscribedText;
        private float _currentProgress = 1f;
        private int _cachedMaterialCount;
        private bool _hasCachedMesh;

        protected override void Awake()
        {
            ResolveTargetText();
            base.Awake();
        }

        protected override void OnDisable()
        {
            bool componentDisabledWhileObjectActive = gameObject.activeInHierarchy && !enabled;
            base.OnDisable();

            if (componentDisabledWhileObjectActive)
            {
                Unsubscribe();
                ApplyProgress(1f);
            }
        }

        private void OnDestroy()
        {
            _handle.TryCancel();
            Unsubscribe();
        }

        public override void PrepareInitialState()
        {
            _handle.TryCancel();
            ApplyProgress(0f);
        }

        public override void Play()
        {
            _handle.TryCancel();

            TMP_Text text = ResolveTargetText();
            if (text == null)
                return;

            EnsureSubscribed(text);
            _currentProgress = 0f;

            // Đồng bộ mesh gốc mới nhất trước khi tween để tránh dữ liệu cũ khi text thay đổi runtime
            if (text.IsActive())
                text.ForceMeshUpdate(ignoreActiveState: true);

            float effectiveDuration = GetEffectiveDuration(text);
            if (effectiveDuration <= 0f)
            {
                ApplyProgress(1f);
                return;
            }

            _handle = LMotion.Create(0f, 1f, effectiveDuration)
                             .WithOnComplete(() => ApplyProgress(1f))
                             .Bind(ApplyNormalizedTime);
        }

        public override void CancelMotion()
        {
            _handle.TryCancel();
        }

        public override void Stop()
        {
            _handle.TryCancel();
            ApplyProgress(1f);
        }

        private TMP_Text ResolveTargetText()
        {
            if (targetText == null)
                targetText = GetComponent<TMP_Text>() ?? GetComponentInChildren<TMP_Text>(true);

            return targetText;
        }

        private void EnsureSubscribed(TMP_Text text)
        {
            if (text == null || _subscribedText == text)
                return;

            Unsubscribe();
            text.OnPreRenderText += HandlePreRenderText;
            _subscribedText = text;
        }

        private void Unsubscribe()
        {
            if (_subscribedText != null)
            {
                _subscribedText.OnPreRenderText -= HandlePreRenderText;
                _subscribedText = null;
            }
            _hasCachedMesh = false;
        }

        private float GetEffectiveDuration(TMP_Text text)
        {
            if (durationMode == TextSlideDurationMode.FixedDuration)
                return Mathf.Max(0f, duration);

            int visibleCount = _visibleCharIndices.Count;
            if (visibleCount <= 0 && text != null)
                visibleCount = text.textInfo != null && text.textInfo.characterCount > 0
                    ? text.textInfo.characterCount
                    : (!string.IsNullOrEmpty(text.text) ? text.text.Length : 0);

            float cps = Mathf.Max(1f, charactersPerSecond);
            return visibleCount > 0 ? visibleCount / cps : 0f;
        }

        private void ApplyNormalizedTime(float t)
        {
            float evaluated = revealCurve != null ? Mathf.Clamp01(revealCurve.Evaluate(t)) : Mathf.Clamp01(t);
            ApplyProgress(evaluated);
        }

        private void ApplyProgress(float progress)
        {
            _currentProgress = Mathf.Clamp01(progress);

            TMP_Text text = ResolveTargetText();
            if (text == null || !text.IsActive())
                return;

            EnsureSubscribed(text);

            TMP_TextInfo textInfo = text.textInfo;
            if (text.havePropertiesChanged || !_hasCachedMesh || text.mesh == null || !IsCacheCompatible(textInfo))
            {
                text.ForceMeshUpdate(ignoreActiveState: true);
                return;
            }

            RestoreCachedMesh(textInfo);

            if (_currentProgress < 1f)
                ApplyRevealToTextInfo(textInfo, _currentProgress);

            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32 | TMP_VertexDataUpdateFlags.Vertices);
        }

        private void HandlePreRenderText(TMP_TextInfo textInfo)
        {
            CacheBaseMesh(textInfo);
            if (!enabled || _currentProgress >= 1f)
                return;

            ApplyRevealToTextInfo(textInfo, _currentProgress);
        }

        private void CacheBaseMesh(TMP_TextInfo textInfo)
        {
            if (textInfo == null)
            {
                _cachedMaterialCount = 0;
                _hasCachedMesh = false;
                _visibleCharIndices.Clear();
                return;
            }

            int matCount = textInfo.materialCount;
            _cachedMaterialCount = matCount;

            while (_cachedMeshes.Count < matCount)
                _cachedMeshes.Add(default);

            for (int m = 0; m < matCount; m++)
            {
                TMP_MeshInfo meshInfo = textInfo.meshInfo[m];
                Vector3[] srcVerts = meshInfo.vertices;
                Color32[] srcColors = meshInfo.colors32;
                if (srcVerts == null || srcColors == null)
                    continue;

                int count = Mathf.Min(srcVerts.Length, srcColors.Length);
                CachedMeshData cached = _cachedMeshes[m];
                if (cached.Vertices == null || cached.Vertices.Length < count)
                {
                    cached.Vertices = new Vector3[count];
                    cached.Colors = new Color32[count];
                }

                Array.Copy(srcVerts, cached.Vertices, count);
                Array.Copy(srcColors, cached.Colors, count);
                cached.Count = count;
                _cachedMeshes[m] = cached;
            }

            _visibleCharIndices.Clear();
            int charCount = textInfo.characterCount;
            for (int i = 0; i < charCount; i++)
            {
                if (textInfo.characterInfo[i].isVisible)
                    _visibleCharIndices.Add(i);
            }

            _hasCachedMesh = true;
        }

        private bool IsCacheCompatible(TMP_TextInfo textInfo)
        {
            if (!_hasCachedMesh || textInfo == null || textInfo.materialCount != _cachedMaterialCount)
                return false;

            for (int m = 0; m < _cachedMaterialCount; m++)
            {
                TMP_MeshInfo meshInfo = textInfo.meshInfo[m];
                if (meshInfo.vertices == null || meshInfo.colors32 == null)
                    return false;

                int count = Mathf.Min(meshInfo.vertices.Length, meshInfo.colors32.Length);
                if (count != _cachedMeshes[m].Count)
                    return false;
            }

            return true;
        }

        private void RestoreCachedMesh(TMP_TextInfo textInfo)
        {
            for (int m = 0; m < _cachedMaterialCount; m++)
            {
                CachedMeshData cached = _cachedMeshes[m];
                if (cached.Count <= 0)
                    continue;

                TMP_MeshInfo meshInfo = textInfo.meshInfo[m];
                Array.Copy(cached.Vertices, meshInfo.vertices, cached.Count);
                Array.Copy(cached.Colors, meshInfo.colors32, cached.Count);
            }
        }

        private void ApplyRevealToTextInfo(TMP_TextInfo textInfo, float progress)
        {
            int visibleCount = _visibleCharIndices.Count;
            if (visibleCount == 0 || textInfo == null)
                return;

            float soft = Mathf.Max(0f, softCharacterCount);
            Vector3 startOffset = new Vector3(slideOffset.x, slideOffset.y, 0f);
            bool hasOffset = startOffset.sqrMagnitude > 0.0001f;

            float span = Mathf.Max(0.0001f, (visibleCount - 1) + soft);
            float head = progress * span;
            int shownCount = soft <= 0.001f ? Mathf.FloorToInt(progress * visibleCount) : 0;

            for (int k = 0; k < visibleCount; k++)
            {
                float rawLocalProgress;
                if (progress <= 0f)
                    rawLocalProgress = 0f;
                else if (progress >= 1f)
                    rawLocalProgress = 1f;
                else if (soft <= 0.001f)
                    rawLocalProgress = k < shownCount ? 1f : 0f;
                else
                    rawLocalProgress = Mathf.Clamp01((head - k) / soft);

                int charIndex = _visibleCharIndices[k];
                if (charIndex < 0 || charIndex >= textInfo.characterCount)
                    continue;

                TMP_CharacterInfo charInfo = textInfo.characterInfo[charIndex];
                if (!charInfo.isVisible)
                    continue;

                int matIndex = charInfo.materialReferenceIndex;
                int vertexIndex = charInfo.vertexIndex;
                if (matIndex < 0 || matIndex >= textInfo.materialCount)
                    continue;

                TMP_MeshInfo meshInfo = textInfo.meshInfo[matIndex];
                Vector3[] verts = meshInfo.vertices;
                Color32[] colors = meshInfo.colors32;
                if (verts == null || colors == null || vertexIndex < 0 || vertexIndex + 3 >= verts.Length || vertexIndex + 3 >= colors.Length)
                    continue;

                float eased = rawLocalProgress <= 0f
                    ? 0f
                    : (rawLocalProgress >= 1f ? 1f : EaseUtility.Evaluate(rawLocalProgress, charEase));
                float alphaFactor = Mathf.Clamp01(eased);
                Vector3 offset = hasOffset && rawLocalProgress < 1f
                    ? Vector3.LerpUnclamped(startOffset, Vector3.zero, eased)
                    : Vector3.zero;

                for (int v = 0; v < 4; v++)
                {
                    Color32 c = colors[vertexIndex + v];
                    c.a = (byte)Mathf.RoundToInt(c.a * alphaFactor);
                    colors[vertexIndex + v] = c;

                    if (hasOffset && rawLocalProgress < 1f)
                        verts[vertexIndex + v] += offset;
                }
            }
        }

#if UNITY_EDITOR
        protected override float GetPreviewDuration()
        {
            return Mathf.Max(0.5f, GetEffectiveDuration(ResolveTargetText()) + 0.25f);
        }
#endif
    }
}
