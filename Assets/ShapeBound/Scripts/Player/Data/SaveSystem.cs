using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public class SaveData
{
    public int version = 1;
    public PlayerData playerData;
}

public static class SaveSystem
{
    private const int SaveVersion = 1;
    private static readonly string SaveDirectory = Application.persistentDataPath;
    private static readonly string SavePath = Path.Combine(SaveDirectory, "shapebound-save.json");
    private static readonly string TempPath = SavePath + ".tmp";

    public static bool Save(PlayerData playerData, int? sceneIndex = null)
    {
        if (playerData == null) return false;

        try
        {
            playerData.sceneIndex = sceneIndex ?? SceneManager.GetActiveScene().buildIndex;

            SaveData saveData = new SaveData
            {
                version = SaveVersion,
                playerData = playerData
            };

            Directory.CreateDirectory(SaveDirectory);
            File.WriteAllText(TempPath, JsonUtility.ToJson(saveData, true));

            if (File.Exists(SavePath))
                File.Replace(TempPath, SavePath, null);
            else
                File.Move(TempPath, SavePath);

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"[SaveSystem] Failed to save game: {exception.Message}");
            return false;
        }
        finally
        {
            if (File.Exists(TempPath))
            {
                try { File.Delete(TempPath); }
                catch { }
            }
        }
    }

    public static bool TryLoad(out PlayerData playerData)
    {
        playerData = null;

        if (!File.Exists(SavePath))
            return false;

        try
        {
            SaveData saveData = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            if (saveData == null || saveData.playerData == null)
            {
                Debug.LogWarning("[SaveSystem] Save file contains no player data.");
                return false;
            }

            if (saveData.version != SaveVersion)
            {
                Debug.LogWarning($"[SaveSystem] Unsupported save version {saveData.version}. Expected {SaveVersion}.");
                return false;
            }

            if (saveData.playerData.unlockedForms == null)
                saveData.playerData.unlockedForms = new System.Collections.Generic.List<ShapeForm>();

            if (saveData.playerData.brokenWallIds == null)
                saveData.playerData.brokenWallIds = new System.Collections.Generic.List<string>();

            if (!saveData.playerData.hasBestTime)
                saveData.playerData.bestTime = 0f;

            if (!saveData.playerData.hasCompletedGame)
            {
                saveData.playerData.finishTime = 0f;
                saveData.playerData.completedSceneIndex = -1;
            }

            playerData = saveData.playerData;
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"[SaveSystem] Failed to load game: {exception.Message}");
            return false;
        }
    }

    public static bool HasSave()
    {
        return File.Exists(SavePath);
    }

    public static void DeleteSave()
    {
        try
        {
            if (File.Exists(SavePath))
                File.Delete(SavePath);
        }
        catch (Exception exception)
        {
            Debug.LogError($"[SaveSystem] Failed to delete save: {exception.Message}");
        }
    }
}
