using Base.Core;
using Controller.Shop;
using DataAccount;
using JinGroup.Common.UIBaseController;
using UI.LoadingScene;
using UnityEngine;
using UnityEngine.UI;

public class PopUpLoseController : PopupBaseController
{
    //[SerializeField] private Button homeBtn;
    [SerializeField] private Button             tryAgainBtn;
    [SerializeField] private Button             homeBtn;

    [SerializeField] private GameConfig         gameConfig;
    [SerializeField] private ShopManagerWinLose shopManagerWinLose;
    [SerializeField] private Image bg;
    [SerializeField] private Sprite normalBG;
    [SerializeField] private Sprite hardBG;
    [SerializeField] private Sprite superHardBG;
    protected override void Awake()
    {
        base.Awake();
        shopManagerWinLose.InitBundles(BundleType.Bundle);
        this.RegisterListener(EventID.OnPurchaseIAP, OnPurchaseIAP);

        var currrentDiff = UIGameController.Instance.currentDifficulty;
        if(currrentDiff <= 3)
        {
            bg.sprite = normalBG;
        }
        if (currrentDiff <= 5 && currrentDiff > 3)
        {
            bg.sprite = hardBG;
        }
        if (currrentDiff <= 6 && currrentDiff > 5)
        {
            bg.sprite = superHardBG;
        }
    }



    protected override void OnEnable()
    {

        Invoke("ActiveBtnNextDecor", 0.75f);
        CheckHomeButtonStatus();
        CheckBtnTryStatus();
       
    }
    private void OnPurchaseIAP(Component arg1, object arg2)
    {
        tryAgainBtn.gameObject.SetActive(true);
    }


    private void ActiveBtnNextDecor()
    {
        tryAgainBtn.gameObject.SetActive(true);
    }

    private void CheckHomeButtonStatus()
    {
        if (gameConfig.usingMetaSys)
        {
            var resourceData = DataAccountPlayer.PlayerResourceData;
            var dataLv = DataAccountPlayer.PlayerPointProcessData.currentlevelShowScreen;
            homeBtn.gameObject.SetActive(gameConfig.levelUnlockMetaSystem < dataLv);
            return;
        }
        homeBtn.gameObject.SetActive(false);
    }

    private void CheckBtnTryStatus()
    {
        var data = DataAccountPlayer.PlayerResourceData;
        if (!gameConfig.usingHeart)
        {
            tryAgainBtn.gameObject.SetActive(true);
            return;
        }

        if (data.heart > 0 || data.isInfiniteHeartActive)
        {
            tryAgainBtn.gameObject.SetActive(true);
        }
        else
        {
            tryAgainBtn.gameObject.SetActive(false);
        }
    }
    
    protected override void ListenerButton()
    {
        homeBtn.onClick.AddListener(OnClickHome);
        tryAgainBtn.onClick.AddListener(OnTryAgain);
    }

    private void OnClickHome()
    {
        GameManager.Instance.LoadScene(SceneName.HomeScene);
        OnClosePopup();
    }

    private void OnTryAgain()
    {
        //GameManager.Instance.LoadScene(SceneName.GamePlayScreen);
        var data = DataAccountPlayer.PlayerResourceData.heart;
        var dataIsInfiniteHeartActive = DataAccountPlayer.PlayerResourceData.isInfiniteHeartActive;
        if (data > 0 || dataIsInfiniteHeartActive)
        {
            AnalyticManager.Instance.LogEventLevelTryAgain();
            GameManager.Instance.LoadScene(SceneName.GamePlayScreen);
            OnClosePopup();
        }
        else
        {
            PopupManager.Instance.ShowPopup<PopupGetMoreHeartController>();
        }

        
    }
}