using System.Collections.Generic;
using JinGroup.Controller.Popup.InGame.Popup.ContinueFlow;
using LitMotion;
using LitMotion.Extensions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PopupContinueController : PopupContinueBaseController
{
    private const int InvalidPointerId = int.MinValue;
    private const int MousePointerId = -1;

    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Hold To See")]
    [SerializeField] private float fadeOutDuration = 0.25f;
    [SerializeField] private float fadeInDuration = 0.15f;
    [SerializeField] private float holdDelay = 0f;
    [SerializeField] private float buttonHoldDelay = 0.2f;
    [SerializeField] private Ease fadeEase = Ease.OutQuad;

    private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>(8);
    private PointerEventData _pointerEventData;
    private EventSystem _cachedEventSystem;

    private MotionHandle _holdFadeHandle;
    private int _activePointerId = InvalidPointerId;
    private float _pressStartTime;
    private float _currentHoldDelay;
    private bool _isTrackingPointer;
    private bool _hasTriggeredHoldFade;
    private int _suppressButtonClickFrame = -1;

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
        if (!hasFocus && _isTrackingPointer)
            ReleaseHold();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && _isTrackingPointer)
            ReleaseHold();
    }

    private void Update()
    {
        if (canvasGroup == null)
            return;

        if (_isClosing)
        {
            ResetHoldState(restoreAlpha: false);
            return;
        }

        if (_isTrackingPointer)
        {
            if (!IsTrackedPointerStillDown())
            {
                ReleaseHold();
                return;
            }

            if (!_hasTriggeredHoldFade && Time.unscaledTime - _pressStartTime >= _currentHoldDelay)
            {
                _hasTriggeredHoldFade = true;
                FadeCanvasGroupTo(0f, fadeOutDuration);
            }

            return;
        }

        TryBeginPointerHold();
    }

    protected override bool CanProcessButtonClick()
    {
        return !_hasTriggeredHoldFade && Time.frameCount != _suppressButtonClickFrame;
    }

    protected override void OnClosePopup()
    {
        if (!CanProcessButtonClick() || !_canClose || _isClosing)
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

    private void TryBeginPointerHold()
    {
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase != TouchPhase.Began)
                    continue;

                if (IsPointerHittingThisPopup(touch.position, out bool isChildButton))
                {
                    BeginHold(touch.fingerId, isChildButton ? buttonHoldDelay : holdDelay);
                    return;
                }
            }

            return;
        }

        if (Input.GetMouseButtonDown(0) && IsPointerHittingThisPopup(Input.mousePosition, out bool hitChildButton))
        {
            BeginHold(MousePointerId, hitChildButton ? buttonHoldDelay : holdDelay);
        }
    }

    private void BeginHold(int pointerId, float delay)
    {
        _isTrackingPointer = true;
        _activePointerId = pointerId;
        _pressStartTime = Time.unscaledTime;
        _currentHoldDelay = Mathf.Max(0f, delay);
        _hasTriggeredHoldFade = false;

        if (_currentHoldDelay <= 0f)
        {
            _hasTriggeredHoldFade = true;
            FadeCanvasGroupTo(0f, fadeOutDuration);
        }
    }

    private void ReleaseHold()
    {
        _isTrackingPointer = false;
        _activePointerId = InvalidPointerId;

        if (!_hasTriggeredHoldFade)
            return;

        // Tránh kích hoạt button click trong cùng frame thả tay nếu vừa thực hiện hold
        _suppressButtonClickFrame = Time.frameCount;
        _hasTriggeredHoldFade = false;
        FadeCanvasGroupTo(1f, fadeInDuration);
    }

    private void ResetHoldState(bool restoreAlpha)
    {
        _holdFadeHandle.TryCancel();
        _isTrackingPointer = false;
        _hasTriggeredHoldFade = false;
        _activePointerId = InvalidPointerId;
        _suppressButtonClickFrame = -1;

        if (restoreAlpha && canvasGroup != null)
            canvasGroup.alpha = 1f;
    }

    private bool IsTrackedPointerStillDown()
    {
        if (_activePointerId == MousePointerId)
            return Input.GetMouseButton(0);

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.fingerId == _activePointerId)
                return touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
        }

        return false;
    }

    private bool IsPointerHittingThisPopup(Vector2 screenPosition, out bool isChildButton)
    {
        isChildButton = false;

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return false;

        if (_pointerEventData == null || _cachedEventSystem != eventSystem)
        {
            _cachedEventSystem = eventSystem;
            _pointerEventData = new PointerEventData(eventSystem);
        }

        _pointerEventData.Reset();
        _pointerEventData.position = screenPosition;
        _raycastResults.Clear();
        eventSystem.RaycastAll(_pointerEventData, _raycastResults);

        if (_raycastResults.Count == 0)
            return false;

        GameObject topHit = _raycastResults[0].gameObject;
        if (topHit == null || !topHit.transform.IsChildOf(transform))
            return false;

        Selectable selectable = topHit.GetComponentInParent<Selectable>();
        isChildButton = selectable != null && selectable.gameObject != gameObject && selectable.IsInteractable();
        return true;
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
