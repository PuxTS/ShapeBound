using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PlayerData
{
    public List<ShapeForm> unlockedForms = new List<ShapeForm>();
    public List<string> brokenWallIds = new List<string>();

    public Vector2 position;
    public bool hasSavedPosition;
    public int sceneIndex = -1;
    public float playTime; // seconds
    public float finishTime;
    public float bestTime;
    public bool hasBestTime;
    public bool hasCompletedGame;
    public int completedSceneIndex = -1;

    public bool IsUnlocked(ShapeForm form)
    {
        return unlockedForms.Contains(form);
    }

    public bool Unlock(ShapeForm form)
    {
        if (unlockedForms.Contains(form)) return false;

        unlockedForms.Add(form);
        return true;
    }

    public static PlayerData CreateDefault()
    {
        PlayerData data = new PlayerData();
        data.unlockedForms.Add(ShapeForm.Circle);
        return data;
    }
}