using JinGroup.Controller.Feature;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShowWarningController : MonoBehaviour
{
    [SerializeField] private GameObject warningHardLevel;
    [SerializeField] private GameObject warningHard;
    [SerializeField] private GameObject warningSuperHard;

    [SerializeField] private FadeEffectUI fadeEffectUIHard;
    [SerializeField] private FadeEffectUI fadeEffectUISuperHard;

    [SerializeField] private ScaleEffectUi scaleEffectUISHard;
    [SerializeField] private ScaleEffectUi scaleEffectUISuperHard;

    public int closeHarrdLevel = 1;
    private void Awake()
    {
        this.RegisterListener(EventID.ShowWarningHardLevel, (sender, param) => ShowWarningHardLevel((int)param));
    }
    private void ShowWarning()
    {
        warningHardLevel.SetActive(true);
    }

    private void ShowWarningHardLevel(int difficulty)
    {
        warningHardLevel.SetActive(true);
        SetHard(difficulty);
    }

    private void SetHard(int difficulty)
    {
       if(difficulty >= 4 && difficulty < 6)
       {
            warningHard.SetActive(true);
       }
       else if(difficulty == 6)
       {
            warningSuperHard.SetActive(true);
       }

       Invoke("SetCloseEffect", closeHarrdLevel);
    }

    private void SetCloseEffect()
    {
       
        fadeEffectUIHard.fromAlpha = 1;
        fadeEffectUIHard.toAlpha = 0;
        fadeEffectUIHard.Play();
        scaleEffectUISHard.Play();

        fadeEffectUISuperHard.fromAlpha = 1;
        fadeEffectUISuperHard.toAlpha = 0;
        fadeEffectUISuperHard.Play();
        scaleEffectUISuperHard.Play();

        Invoke("SetDisable", 1);
    }

    private void SetDisable()
    {
        warningHardLevel.SetActive(false);
        warningSuperHard.SetActive(false);
        warningHard.SetActive(false);
    }
}
