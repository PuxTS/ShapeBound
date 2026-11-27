using System;
using TMPro;
using UnityEngine;

public class PlayTimeDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Text timeText;

    private PlayerData_Manager dataManager;
    private int displayedSeconds = -1;
    private bool warnedAboutMissingManager;

    private void Awake()
    {
        if (timeText == null)
            timeText = GetComponent<TMP_Text>();

        if (timeText == null)
        {
            Debug.LogError("[PlayTimeDisplay] Assign a TMP_Text component.", this);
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
                Debug.LogWarning("[PlayTimeDisplay] No PlayerData_Manager is available.", this);
                warnedAboutMissingManager = true;
            }
            return;
        }

        if (timeText == null)
            return;

        int totalSeconds = Mathf.FloorToInt(Mathf.Max(0f, dataManager.PlayerData.playTime));
        if (totalSeconds == displayedSeconds)
            return;

        displayedSeconds = totalSeconds;
        timeText.text = FormatTime(totalSeconds);
    }

    public static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.FloorToInt(Mathf.Max(0f, seconds));
        TimeSpan elapsed = TimeSpan.FromSeconds(totalSeconds);
        return $"{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
    }
}
