using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerData_Manager : MonoBehaviour
{
    public static PlayerData_Manager Instance { get; private set; }

    [SerializeField] private PlayerData playerData;

    [Tooltip("Testing only: unlock every form when the game starts.")]
    [SerializeField] private bool unlockAllForTesting = false;
    [SerializeField] private int mainMenuSceneIndex = 0;
    [SerializeField] private int newGameSceneIndex = 1;

    public PlayerData PlayerData => playerData;

    public event Action<ShapeForm> OnFormUnlocked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (!SaveSystem.TryLoad(out PlayerData loaded))
            DefaultPlayerData();
        else
            LoadData(loaded);

        if (unlockAllForTesting)
        {
            foreach (ShapeForm form in Enum.GetValues(typeof(ShapeForm)))
            {
                playerData.Unlock(form);
            }
        }
    }

    private void Update()
    {
        playerData.playTime += Time.deltaTime;
    }

    public void SetPosition(Vector2 pos)
    {
        playerData.position = pos;
        playerData.hasSavedPosition = true;
    }

    public bool IsWallBroken(string wallId)
    {
        return playerData != null &&
               playerData.brokenWallIds != null &&
               playerData.brokenWallIds.Contains(wallId);
    }

    public bool MarkWallBroken(string wallId)
    {
        if (string.IsNullOrWhiteSpace(wallId))
        {
            Debug.LogError("[PlayerData_Manager] Cannot save a broken wall without an ID.", this);
            return false;
        }

        if (playerData == null)
        {
            Debug.LogError("[PlayerData_Manager] Cannot save a broken wall without player data.", this);
            return false;
        }

        if (playerData.brokenWallIds == null)
            playerData.brokenWallIds = new System.Collections.Generic.List<string>();

        if (playerData.brokenWallIds.Contains(wallId))
            return true;

        playerData.brokenWallIds.Add(wallId);
        if (SaveGame())
            return true;

        Debug.LogError($"[PlayerData_Manager] Failed to save broken wall '{wallId}'.", this);
        return false;
    }

    // Replaces the data wholesale, e.g. after loading a save
    public void LoadData(PlayerData loaded)
    {
        playerData = loaded;
    }

    public bool SaveGame()
    {
        if (playerData == null)
            return false;

        int activeSceneIndex = SceneManager.GetActiveScene().buildIndex;
        int saveSceneIndex = activeSceneIndex;
        if (playerData.hasCompletedGame)
        {
            if (playerData.completedSceneIndex < 0)
                playerData.completedSceneIndex = activeSceneIndex;

            saveSceneIndex = playerData.completedSceneIndex;
        }
        else if (activeSceneIndex == mainMenuSceneIndex)
        {
            saveSceneIndex = playerData.sceneIndex >= 0
                ? playerData.sceneIndex
                : newGameSceneIndex;
        }

        return SaveSystem.Save(playerData, saveSceneIndex);
    }

    public bool SaveGame(int sceneIndex)
    {
        return SaveSystem.Save(playerData, sceneIndex);
    }

    public bool LoadGame()
    {
        if (!SaveSystem.TryLoad(out PlayerData loaded))
            return false;

        LoadData(loaded);
        return true;
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    public void DefaultPlayerData()
    {
        playerData = PlayerData.CreateDefault();
    }

    public void BeginNewGame()
    {
        float bestTime = playerData != null ? playerData.bestTime : 0f;
        bool hasBestTime = playerData != null && playerData.hasBestTime;

        playerData = PlayerData.CreateDefault();
        playerData.bestTime = bestTime;
        playerData.hasBestTime = hasBestTime;
    }

    public void RecordCompletionTime()
    {
        if (playerData == null)
        {
            Debug.LogError("[PlayerData_Manager] Cannot record completion without player data.", this);
            return;
        }

        playerData.finishTime = playerData.playTime;

        if (!playerData.hasBestTime || playerData.finishTime < playerData.bestTime)
        {
            playerData.bestTime = playerData.finishTime;
            playerData.hasBestTime = true;
        }

        playerData.hasCompletedGame = true;
        playerData.completedSceneIndex = -1;
    }

    public bool UnlockForm(ShapeForm form)
    {
        if (!playerData.Unlock(form)) return false;

        OnFormUnlocked?.Invoke(form);
        return true;
    }
}