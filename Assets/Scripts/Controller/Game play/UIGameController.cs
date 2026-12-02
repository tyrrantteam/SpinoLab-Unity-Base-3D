using Base.Core;
using JinGroup.Base.LoadData;
using JinGroup.UI.Common.Setting;
using LitMotion;
using LitMotion.Extensions;
using Mono.Cecil.Cil;
using Sirenix.OdinInspector;
using TMPro;
using UI.LoadingScene;
using UnityEngine;
using UnityEngine.UI;

public class UIGameController : SingletonMono<UIGameController>
{
    [SerializeField] private HeaderUIController headerUIController;
    [SerializeField] private TextMeshProUGUI levelText;

    [SerializeField] private PopupManager popupManager;
    [SerializeField] private GameObject hardLevel;
    [SerializeField] private GameObject BottomBar;
    [SerializeField] private GameObject BannerAdsBar;

    public GameObject goldBar;
    [Title("Bottom bar slide")]
    [SerializeField] private float bottomBarSlideDuration = 0.4f;
    [SerializeField] private float bottomBarHideOffsetY = -180f;
    [SerializeField] private Ease bottomBarSlideEase = Ease.InOutCubic;

    [SerializeField] RectTransform _bottomBarRect;
    [SerializeField] Vector2 _bottomBarRestAnchoredPosition;
    [SerializeField] private GameObject panelWinLose;
    private MotionHandle _bottomBarMotion;
    private const float BottomBarRestPositionEpsilon = 1f;

    // Lưu vị trí sibling gốc của headerUIController để CloseResource khôi phục

    [Header("Bottom bar slide")] public Button btnCloseBanner;
    public int currentDifficulty;
    private int _headerOriginalSiblingIndex;
    private DataLoopLevelController dataLoopLevelController;
    protected override void Awake()
    {
        base.Awake();
        ListenerButton();
        _bottomBarRestAnchoredPosition = _bottomBarRect.anchoredPosition;
        var usingBannerAds = GameManager.Instance.DataAds.UsingBannerAds;
        BannerAdsBar.gameObject.SetActive(usingBannerAds);
        dataLoopLevelController = LoadResourceController.Instance.LoadDataLoopLevel();
        // Ghi nhớ vị trí ban đầu của header trong Canvas
        _headerOriginalSiblingIndex = headerUIController.transform.GetSiblingIndex();
        btnCloseBanner.onClick.AddListener(OnCloseBannerButton);
    }

    [Button("TEST WARNING", ButtonSizes.Large), GUIColor(0, 1, 0)]
    private void TestWaringLevel()
    {
        SetWarningHardLevel();
    }

    [Button("TEST SlideUp", ButtonSizes.Large), GUIColor(0, 1, 0)]
    private void TestSlideUp()
    {
        BottomBarSlideUp();
    }

    [Button("TEST SlideDown", ButtonSizes.Large), GUIColor(0, 1, 0)]
    private void TestSlideDown()
    {
        BottomBarSlideDown();
    }

    protected virtual void ListenerButton()
    {
        headerUIController.ListenerButton();
    }

    public void SetLevelText(int numberLevel)
    {
        levelText.text = "LEVEL " + numberLevel.ToString();
        currentDifficulty = dataLoopLevelController.GetDifficulty(numberLevel);
        if (currentDifficulty == 5 || currentDifficulty == 6)
        {
            SetWarningHardLevel();
        }
    }

    public void SetWarningHardLevel()
    {
        hardLevel.SetActive(true);
        SetWarningInGame();
    }

    public void SetWarningInGame()
    {
        this.PostEvent(EventID.ShowWarningHardLevel, currentDifficulty);
        HapticManager.Instance.PlayHapticWarning();
    }

    #region bottomBar

    public void OnCloseBannerButton()
    {
        PopupManager.Instance.ShowPopup<PopupBundleRemoveAds>();
    }
    
    public void BottomBarSlideDown()
    {
        _bottomBarMotion.TryCancel();
        Vector2 from = _bottomBarRect.anchoredPosition;
        Vector2 to = _bottomBarRestAnchoredPosition + new Vector2(0f, bottomBarHideOffsetY);
        _bottomBarMotion = LMotion.Create(from, to, bottomBarSlideDuration)
            .WithEase(bottomBarSlideEase)
            .BindToAnchoredPosition(_bottomBarRect);
    }

    public void BottomBarSlideUp()
    {
        Vector2 pos = _bottomBarRect.anchoredPosition;
        float sqrDist = (pos - _bottomBarRestAnchoredPosition).sqrMagnitude;
        if (sqrDist <= BottomBarRestPositionEpsilon * BottomBarRestPositionEpsilon)
        {
            return;
        }

        _bottomBarMotion.TryCancel();
        Vector2 from = pos;
        Vector2 to = _bottomBarRestAnchoredPosition;
        _bottomBarMotion = LMotion.Create(from, to, bottomBarSlideDuration)
            .WithEase(bottomBarSlideEase)
            .BindToAnchoredPosition(_bottomBarRect);
    }
    #endregion

    #region header
    public void HighLightResource()
    {
        int popupIndex = popupManager.transform.GetSiblingIndex();
        headerUIController.transform.SetSiblingIndex(popupIndex + 1);
        headerUIController.HighLightResource();
    }

    public void CloseResource()
    {
        headerUIController.transform.SetSiblingIndex(_headerOriginalSiblingIndex);
        headerUIController.CloseResource();
    }
    #endregion

    #region WinLose

    public void SetPanelActive()
    {
        HighLightResource();
        BottomBarSlideDown();
        panelWinLose.gameObject.SetActive(true);
    }

    #endregion
}
