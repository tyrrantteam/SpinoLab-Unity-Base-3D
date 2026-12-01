using Base.Core.Debug;
using DataAccount;
using DG.Tweening;
using JinGroup.Base.LoadData;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProcessMechanicController : MonoBehaviour
{
    private const string MechanicUnlockFormat = "New Mechanic Unlock at level {0}";
    private const string LevelUnlockText = "New Level unlock";

    [SerializeField] private Image               fillLoadingProcess;
    [SerializeField] private Image               gift;
    [SerializeField] private Image               mechanicUnlock;
    [SerializeField] private TextMeshProUGUI     numberProcessPercentTxt;
    [SerializeField] private Image               winImage;
    [SerializeField] private TextMeshProUGUI     mechanicUnlockTxt;
    [SerializeField] private float               percentAnimDuration = 0.6f;
    [SerializeField] private GameObject          iconGift;
    [SerializeField] private GameObject          mechanicSprite;
    [SerializeField] private float               giftScaleInDuration      = 0.3f;
    [SerializeField] private float               giftScaleOutDuration     = 0.25f;
    [SerializeField] private float               mechanicScaleInDuration  = 0.3f;
    private                  int                 currentLevel;
    private                  DataProcessMechanic processMechanicData;
    private                  Tween               _percentTween;
    private                  Tween               _giftInTween;
    private                  Sequence            _revealSequence;

    private void Awake()
    {
        processMechanicData = LoadResourceController.Instance.DataProcessMechanic();

        if (fillLoadingProcess != null)
            fillLoadingProcess.type = Image.Type.Filled;
    }

    private void OnEnable()
    {
        RefreshUI();
    }

    private void OnDisable()
    {
        KillTweens();
    }

    private void KillTweens()
    {
        _percentTween?.Kill();
        _percentTween = null;
        _giftInTween?.Kill();
        _giftInTween = null;
        _revealSequence?.Kill();
        _revealSequence = null;
    }

    public void RefreshUI()
    {
        KillTweens();
        ResetRevealState();

        currentLevel = DataAccountPlayer.PlayerPointProcessData.currentlevelShowScreen;

        if (processMechanicData == null)
        {
            GameDebug.LogWarning("ProcessMechanicController: DataProcessMechanic is null.");
            return;
        }

        if (processMechanicData.HasRemainingMechanicUnlock(currentLevel))
            ShowMechanicProgress();
        else
            ShowAllMechanicsCompleted();
    }

    private void ShowMechanicProgress()
    {
        var nextMechanic = processMechanicData.GetDataProcesByCurrentLevel(currentLevel);
        int unlockLevel = nextMechanic.level;

        SetMechanicProgressActive(true);
        SetWinStateActive(false);

        if (nextMechanic.imgMechanic != null && mechanicUnlock != null)
            mechanicUnlock.sprite = nextMechanic.imgMechanic;

        if (mechanicUnlockTxt != null)
            mechanicUnlockTxt.text = string.Format(MechanicUnlockFormat, unlockLevel);

        int toPercent = processMechanicData.CalculatePercentByList(currentLevel);
        int fromPercent = GetFromPercent(toPercent);

        ApplyPercent(fromPercent);
        PlayGiftIn(() => AnimatePercent(fromPercent, toPercent));
    }

    // Gift pops in 0 -> 1, then the fill starts animating.
    private void PlayGiftIn(TweenCallback onComplete)
    {
        if (iconGift == null)
        {
            onComplete?.Invoke();
            return;
        }

        _giftInTween = iconGift.transform
            .DOScale(1f, giftScaleInDuration)
            .SetEase(Ease.OutBack)
            .OnComplete(onComplete);
    }

    private void ShowAllMechanicsCompleted()
    {
        SetMechanicProgressActive(false);
        SetWinStateActive(true);

        if (mechanicUnlockTxt != null)
            mechanicUnlockTxt.text = LevelUnlockText;
    }

    private int GetFromPercent(int toPercent)
    {
        var playerData = DataAccountPlayer.PlayerPointProcessData;
        int savedPercent = playerData.lastMechanicProgressPercent;

        if (savedPercent > 0)
            return Mathf.Min(savedPercent, toPercent);

        int levelBeforeWin = Mathf.Max(1, currentLevel - 1);
        return processMechanicData.CalculatePercentByList(levelBeforeWin);
    }

    private void AnimatePercent(int fromPercent, int toPercent)
    {
        if (Mathf.Approximately(fromPercent, toPercent))
        {
            OnFillComplete(toPercent);
            return;
        }

        float current = fromPercent;
        _percentTween = DOTween.To(
                () => current,
                value =>
                {
                    current = value;
                    ApplyPercent(Mathf.RoundToInt(current));
                },
                toPercent,
                percentAnimDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() => OnFillComplete(toPercent));
    }

    private void OnFillComplete(int percent)
    {
        ApplyPercent(percent);
        SaveProgressPercent(percent);

        if (percent >= 100)
            PlayRevealMechanic();
    }

    // Gift shrinks to 0, then the mechanic sprite grows to 1.
    private void PlayRevealMechanic()
    {
        _revealSequence?.Kill();
        _revealSequence = DOTween.Sequence();

        if (iconGift != null)
            _revealSequence.Append(iconGift.transform.DOScale(0f, giftScaleOutDuration).SetEase(Ease.InBack));

        // mechanicUnlock + mechanicSprite grow together, only after the gift is gone.
        _revealSequence.AppendInterval(0f);
        foreach (var target in GetMechanicRevealTargets())
            _revealSequence.Join(target.DOScale(1f, mechanicScaleInDuration).SetEase(Ease.OutBack));
    }

    private void ResetRevealState()
    {
        if (iconGift != null)
            iconGift.transform.localScale = Vector3.zero;

        // Mechanic stays hidden until the progress reaches 100%.
        foreach (var target in GetMechanicRevealTargets())
            target.localScale = Vector3.zero;
    }

    private System.Collections.Generic.IEnumerable<Transform> GetMechanicRevealTargets()
    {
        Transform unlockTf = mechanicUnlock != null ? mechanicUnlock.transform : null;
        Transform spriteTf = mechanicSprite != null ? mechanicSprite.transform : null;

        if (unlockTf != null)
            yield return unlockTf;

        if (spriteTf != null && spriteTf != unlockTf)
            yield return spriteTf;
    }

    private void ApplyPercent(int percent)
    {
        int clamped = Mathf.Clamp(percent, 0, 100);

        if (fillLoadingProcess != null)
            fillLoadingProcess.fillAmount = clamped / 100f;

        if (numberProcessPercentTxt != null)
            numberProcessPercentTxt.text = $"{clamped}%";
    }

    private static void SaveProgressPercent(int percent)
    {
        DataAccountPlayer.PlayerPointProcessData.SetLastMechanicProgressPercent(percent);
    }

    private void SetMechanicProgressActive(bool active)
    {
        fillLoadingProcess.gameObject.SetActive(active);
        mechanicUnlock.gameObject.SetActive(active);
        numberProcessPercentTxt.gameObject.SetActive(active);
    }

    private void SetWinStateActive(bool active)
    {
        if (winImage != null)
            winImage.gameObject.SetActive(active);
    }
}
