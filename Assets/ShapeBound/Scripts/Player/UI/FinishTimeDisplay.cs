using TMPro;
using UnityEngine;

public class FinishTimeDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text timeText;

    private PlayerData_Manager dataManager;
    private int displayedSeconds = -2;
    private bool warnedAboutMissingManager;

    private void Awake()
    {
        if (timeText == null)
            timeText = GetComponent<TMP_Text>();

        if (timeText == null)
        {
            Debug.LogError("[FinishTimeDisplay] Assign a TMP_Text component.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (dataManager == null)
            dataManager = PlayerData_Manager.Instance;

        if (dataManager == null)
        {
            if (!warnedAboutMissingManager)
            {
                Debug.LogWarning("[FinishTimeDisplay] No PlayerData_Manager is available.", this);
                warnedAboutMissingManager = true;
            }
            return;
        }

        if (timeText == null)
            return;

        PlayerData playerData = dataManager.PlayerData;
        int finishSeconds = playerData.hasCompletedGame
            ? Mathf.FloorToInt(Mathf.Max(0f, playerData.finishTime))
            : -1;

        if (finishSeconds == displayedSeconds)
            return;

        displayedSeconds = finishSeconds;
        timeText.text = playerData.hasCompletedGame
            ? $"Finish Time: {PlayTimeDisplay.FormatTime(finishSeconds)}"
            : "Finish Time: --:--:--";
    }
}
