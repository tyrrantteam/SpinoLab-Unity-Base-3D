using Base.Core;
using DataAccount;
using DG.Tweening;
using JinGroup.Common.UIBaseController;
using TMPro;
using UI.LoadingScene;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class PopUpWinController : PopupBaseController
{
    private int _level;

    [FormerlySerializedAs("nextLevelBtn")]
    [SerializeField] private Button btnContinue;
    [SerializeField] private Button btnGoldDouble;
    // [SerializeField] private Button nextProcess;

    //[SerializeField] private Button tryAgain;
    private                  bool                  checkClick;
    // [SerializeField] private RewardGaugeController rewardGauge;
    [SerializeField] private CoinRewardFlyEffect    coinFlyEffect;
    [SerializeField] private GameObject            process;
    // [SerializeField] private GameObject            textNextMechanic;
    [SerializeField] private TextMeshProUGUI                  levelPreview;
    [Header("Gold Text ")] [SerializeField]
    private DataWinReward winReward;

    [SerializeField] private TMP_Text rewardText;

    // Đảm bảo mỗi lần thắng chỉ cộng vàng 1 lần và chỉ chạy Transition 1 lần
    private bool _rewardClaimed;
    private bool _isTransitioning;
    private int  _rewardMultiplier = 1;

    protected override void Awake()
    {
        base.Awake();
        checkClick        = false;
        _level            = DataAccountPlayer.PlayerPointProcessData.currentlevelShowScreen;
        levelPreview.text = $"Level {_level} passed";
    }


    protected override void OnEnable()
    {
        base.OnEnable();
        _rewardMultiplier = 1;
        _rewardClaimed    = false;
        _isTransitioning  = false;
        UpdateRewardText();

        // if (nextProcess != null)
        //     nextProcess.interactable = true;

        if (btnGoldDouble != null)
            btnGoldDouble.interactable = true;

        if (btnContinue != null)
            btnContinue.interactable = true;
    }
    protected override void OnDisable()
    {
        base.OnDisable();
        CancelInvoke(nameof(ActiveBtnNextDecor));
        process.transform.DOKill();
        // textNextMechanic.transform.DOKill();
    }

    protected override void ListenerButton()
    {
        btnContinue.onClick.AddListener(OnClickNext);

        if (btnGoldDouble != null)
            btnGoldDouble.onClick.AddListener(OnClickGoldDouble);
        // nextProcess.onClick.AddListener(OnNextProcess);
    }

    private void OnClickGoldDouble()
    {
        if (_rewardClaimed || _rewardMultiplier >= 2) return;

        _rewardMultiplier          = 2;
        btnGoldDouble.interactable = false;
        UpdateRewardText();
    }

    private void UpdateRewardText()
    {
        rewardText.text = (GetRewardValue() * _rewardMultiplier).ToString();
    }

    private void OnRewardChange(int reward)
    {
        var value = GetRewardValue() * reward;
        rewardText.text = value.ToString();
    }

    private void OnGetResult(int reward)
    {
        ClaimReward(reward);
    }

    /// <summary>
    /// Cộng vàng ngay lập tức (đúng 1 lần), hiệu ứng xu bay chỉ để hiển thị.
    /// </summary>
    private void ClaimReward(int multiplier, System.Action onCoinsArrived = null)
    {
        if (_rewardClaimed) return;
        _rewardClaimed = true;

        // if (nextProcess != null)
        //     nextProcess.interactable = false;

        var value = GetRewardValue() * multiplier;
        DataAccountPlayer.PlayerResourceData.ChangeGoldValue(value);

        if (coinFlyEffect != null)
            coinFlyEffect.Play(onCoinsArrived);
        else
            onCoinsArrived?.Invoke();

        Transition();
    }

    private int GetRewardValue()
    {
        var rewardLevel = DataAccountPlayer.PlayerPointProcessData.currentlevelShowScreen % 20;
        if (rewardLevel >= 20)
        {
            rewardLevel = 0;
        }

        return winReward.ContentContent.winReward[rewardLevel].value;
    }

    private void OnNextProcess()
    {
        ClaimReward(1);
    }

    private void Transition()
    {
        // if (_isTransitioning) return;
        // _isTransitioning = true;
        //
        // rewardGauge.transform.DOScale(0, 0.5f).OnComplete(() =>
        // {
        //     nextProcess.interactable = false;
        //     rewardText.gameObject.SetActive(false);
        //     process.gameObject.SetActive(true);
        //     // textNextMechanic.gameObject.SetActive(true);
        //     process.transform.DOScale(0.8f, 0.5f);
        //     // textNextMechanic.transform.DOScale(1, 0.5f);
        //     rewardGauge.gameObject.SetActive(false);
        //     Invoke(nameof(ActiveBtnNextDecor), 0.65f);
        // });
    }
    private void ActiveBtnNextDecor()
    {
        btnContinue.gameObject.SetActive(true);
    }

    private void OnTryAgain()
    {
        GameManager.Instance.LoadScene(SceneName.GamePlayScreen);
        OnClosePopup();
    }

    private void OnClickNext()
    {
        if (checkClick) return;
        checkClick = true;

        btnContinue.interactable = false;
        if (btnGoldDouble != null)
            btnGoldDouble.interactable = false;

        // Add gold (x1 or x2), let the coins fly to the gold bar, then load the next level.
        ClaimReward(_rewardMultiplier, LoadNextLevel);
    }

    private void LoadNextLevel()
    {
        GameController.Instance.CheckLevel();
        SpecialOfferAdsService.OnLevelWon();
        GameManager.Instance.LoadScene(SceneName.GamePlayScreen);
    }

    protected override void OnClosePopup()
    {
        base.OnClosePopup();
    }
}