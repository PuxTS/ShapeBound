using TMPro;
using UnityEngine;

public class BestTimeDisplay : MonoBehaviour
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
            Debug.LogError("[BestTimeDisplay] Assign a TMP_Text component.", this);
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
                Debug.LogWarning("[BestTimeDisplay] No PlayerData_Manager is available.", this);
                warnedAboutMissingManager = true;
            }
            return;
        }

        if (timeText == null)
            return;

        PlayerData playerData = dataManager.PlayerData;
        int bestSeconds = playerData.hasBestTime
            ? Mathf.FloorToInt(Mathf.Max(0f, playerData.bestTime))
            : -1;

        if (bestSeconds == displayedSeconds)
            return;

        displayedSeconds = bestSeconds;
        timeText.text = playerData.hasBestTime
            ? $"Best Time: {PlayTimeDisplay.FormatTime(bestSeconds)}"
            : "Best Time: --:--:--";
    }
}
