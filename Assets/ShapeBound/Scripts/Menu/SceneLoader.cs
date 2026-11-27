using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneLoader : MonoBehaviour
{
    [SerializeField] private int mainMenuSceneIndex = 0;
    [SerializeField] private int newGameSceneIndex = 1;

    private void Awake()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void NewGame()
    {
        PlayerData_Manager manager = PlayerData_Manager.Instance;
        float bestTime = manager != null && manager.PlayerData != null
            ? manager.PlayerData.bestTime
            : 0f;
        bool hasBestTime = manager != null &&
                           manager.PlayerData != null &&
                           manager.PlayerData.hasBestTime;

        if (manager == null && SaveSystem.TryLoad(out PlayerData previousSave))
        {
            bestTime = previousSave.bestTime;
            hasBestTime = previousSave.hasBestTime;
        }

        SaveSystem.DeleteSave();

        if (manager != null)
        {
            manager.BeginNewGame();
            manager.SaveGame(newGameSceneIndex);
        }
        else
        {
            PlayerData newPlayerData = PlayerData.CreateDefault();
            newPlayerData.bestTime = bestTime;
            newPlayerData.hasBestTime = hasBestTime;
            SaveSystem.Save(newPlayerData, newGameSceneIndex);
        }

        SceneManager.LoadSceneAsync(newGameSceneIndex);
    }

    public void ContinueGame()
    {
        PlayerData_Manager manager = PlayerData_Manager.Instance;
        PlayerData save;
        if (manager != null)
        {
            if (!manager.LoadGame())
            {
                NewGame();
                return;
            }

            save = manager.PlayerData;
        }
        else if (!SaveSystem.TryLoad(out save))
        {
            NewGame();
            return;
        }

        int savedSceneIndex = save.hasCompletedGame && save.completedSceneIndex >= 0
            ? save.completedSceneIndex
            : save.sceneIndex;
        if (savedSceneIndex < 0 ||
            (!save.hasCompletedGame && savedSceneIndex == mainMenuSceneIndex))
        {
            if (savedSceneIndex == mainMenuSceneIndex)
            {
                Debug.LogWarning(
                    "[SceneLoader] Save points to the Main Menu. Redirecting Continue to Gameplay and repairing the save.",
                    this);
            }

            savedSceneIndex = newGameSceneIndex;
            save.sceneIndex = savedSceneIndex;
            if (manager != null)
                manager.SaveGame(savedSceneIndex);
            else
                SaveSystem.Save(save, savedSceneIndex);
        }

        string scenePath = SceneUtility.GetScenePathByBuildIndex(savedSceneIndex);
        if (string.IsNullOrEmpty(scenePath))
        {
            Debug.LogError($"[SceneLoader] Saved scene index {savedSceneIndex} is not in Build Settings.", this);
            return;
        }

        if (savedSceneIndex == SceneManager.GetActiveScene().buildIndex)
            Debug.Log($"[SceneLoader] Continue is reloading the current scene: {scenePath}", this);

        AsyncOperation operation = SceneManager.LoadSceneAsync(savedSceneIndex);
        if (operation == null)
            Debug.LogError($"[SceneLoader] Could not load saved scene '{scenePath}'.", this);
    }

    public void ResetDataAndBestTime()
    {
        PlayerData_Manager manager = PlayerData_Manager.Instance;
        if (manager != null)
        {
            manager.DefaultPlayerData();
            manager.SaveGame(newGameSceneIndex);
            return;
        }

        SaveSystem.Save(PlayerData.CreateDefault(), newGameSceneIndex);
    }

    public void SaveAndLoadMainMenu()
    {
        if (PlayerData_Manager.Instance != null)
            PlayerData_Manager.Instance.SaveGame();

        SceneManager.LoadSceneAsync(mainMenuSceneIndex);
    }

    public void LoadSceneByIndex(int buildIndex)
    {
        SceneManager.LoadSceneAsync(buildIndex);
    }

    public void QuitGame()
    {
        if (PlayerData_Manager.Instance != null)
            PlayerData_Manager.Instance.SaveGame();

        Application.Quit();
    }
}