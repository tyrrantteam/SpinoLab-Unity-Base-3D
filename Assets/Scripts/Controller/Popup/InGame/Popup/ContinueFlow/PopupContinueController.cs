using JinGroup.Controller.Popup.InGame.Popup.ContinueFlow;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PopupContinueController : PopupContinueBaseController, IPointerDownHandler, IPointerUpHandler
{
    private const int InvalidPointerId = int.MinValue;
    private const int MouseLeftPointerId = PointerInputModule.kMouseLeftId;

    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Hold To See")]
    [SerializeField] private float fadeOutDuration = 0.25f;
    [SerializeField] private float fadeInDuration = 0.15f;
    [SerializeField] private Ease fadeEase = Ease.OutQuad;

    private MotionHandle _holdFadeHandle;
    private int _activePointerId = InvalidPointerId;
    private int _pressStartFrame = -1;
    private bool _isHolding;

    protected override void Awake()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        base.Awake();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        ResetHoldState(restoreAlpha: true);
    }

    protected override void OnDisable()
    {
        ResetHoldState(restoreAlpha: true);
        base.OnDisable();
    }

    public override void ResetToInitialState()
    {
        ResetHoldState(restoreAlpha: true);
        base.ResetToInitialState();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && _isHolding)
            ReleaseHold();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && _isHolding)
            ReleaseHold();
    }

    private void Update()
    {
        if (_isClosing)
        {
            ResetHoldState(restoreAlpha: false);
            return;
        }

        if (_isHolding && Time.frameCount > _pressStartFrame && !IsTrackedPointerStillDown())
            ReleaseHold();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_isClosing || canvasGroup == null || eventData == null)
            return;

        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        // Chỉ làm mờ khi bấm vào vùng ngoài các nút bấm con (continueAdsBtn, continueGoldBtn, closeBtn...)
        if (IsChildSelectableTarget(eventData))
            return;

        if (_isHolding && _activePointerId != eventData.pointerId)
            return;

        _isHolding = true;
        _activePointerId = eventData.pointerId;
        _pressStartFrame = Time.frameCount;
        FadeCanvasGroupTo(0f, fadeOutDuration);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_isHolding)
            return;

        if (eventData != null && _activePointerId != InvalidPointerId && eventData.pointerId != _activePointerId)
            return;

        ReleaseHold();
    }

    protected override void OnClosePopup()
    {
        if (!_canClose || _isClosing)
            return;

        ResetHoldState(restoreAlpha: false);
        base.OnClosePopup();
        if (gameConfig.usingHeart)
        {
            PopupManager.Instance.ShowPopup<PopupAreYourSureGiveUpController>();
        }
        else
        {
            GameController.Instance.SetLoseGame();
        }
    }

    private bool IsChildSelectableTarget(PointerEventData eventData)
    {
        GameObject hitObject = eventData.pointerPressRaycast.gameObject != null
            ? eventData.pointerPressRaycast.gameObject
            : eventData.pointerCurrentRaycast.gameObject;

        if (hitObject == null)
            return false;

        Selectable selectable = hitObject.GetComponentInParent<Selectable>();
        return selectable != null && selectable.gameObject != gameObject;
    }

    private void ReleaseHold()
    {
        _isHolding = false;
        _activePointerId = InvalidPointerId;
        _pressStartFrame = -1;

        if (!_isClosing)
            FadeCanvasGroupTo(1f, fadeInDuration);
    }

    private void ResetHoldState(bool restoreAlpha)
    {
        _holdFadeHandle.TryCancel();
        _isHolding = false;
        _activePointerId = InvalidPointerId;
        _pressStartFrame = -1;

        if (restoreAlpha && canvasGroup != null)
            canvasGroup.alpha = 1f;
    }

    private bool IsTrackedPointerStillDown()
    {
        if (_activePointerId == MouseLeftPointerId)
            return Input.GetMouseButton(0);

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.fingerId == _activePointerId)
                return touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
        }

        return false;
    }

    private void FadeCanvasGroupTo(float targetAlpha, float duration)
    {
        _holdFadeHandle.TryCancel();
        if (canvasGroup == null)
            return;

        float startAlpha = canvasGroup.alpha;
        if (Mathf.Approximately(startAlpha, targetAlpha) || duration <= 0f)
        {
            canvasGroup.alpha = targetAlpha;
            return;
        }

        float scaledDuration = duration * Mathf.Abs(targetAlpha - startAlpha);
        if (scaledDuration <= 0.001f)
        {
            canvasGroup.alpha = targetAlpha;
            return;
        }

        _holdFadeHandle = LMotion.Create(startAlpha, targetAlpha, scaledDuration)
                                 .WithEase(fadeEase)
                                 .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                                 .BindToAlpha(canvasGroup);
    }
}
