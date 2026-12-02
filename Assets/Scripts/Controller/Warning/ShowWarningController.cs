using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ShowWarningController : MonoBehaviour
{
    [SerializeField] private GameObject warningHardLevel;
    [SerializeField] private GameObject warningHard;
    [SerializeField] private GameObject warningSuperHard;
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
        warningHardLevel.SetActive(false);
        warningSuperHard.SetActive(false);
    }

}
