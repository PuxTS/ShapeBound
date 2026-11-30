using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransition : MonoBehaviour
{
    [SerializeField] private CanvasGroup backgroundGroup;
    [SerializeField, Min(0f), Tooltip("Time to fade the overlay from transparent to black.")]
    private float fadeInDuration = 0.5f;
    [SerializeField, Min(0f), Tooltip("Time to stay black after the new scene finishes loading.")]
    private float stayDuration = 0.5f;
    [SerializeField, Min(0f), Tooltip("Time to fade the overlay from black to transparent.")]
    private float fadeOutDuration = 0.5f;

    private Canvas transitionCanvas;
    private bool isTransitioning;

    private void Awake()
    {
        if (backgroundGroup == null)
        {
            Debug.LogError("[SceneTransition] No transition background CanvasGroup has been assigned.", this);
            return;
        }

        transitionCanvas = backgroundGroup.GetComponentInParent<Canvas>();
        if (transitionCanvas == null)
        {
            Debug.LogError("[SceneTransition] The transition CanvasGroup is not under a Canvas.", this);
            return;
        }

        SetBackgroundAlpha(0f);
        backgroundGroup.interactable = false;
        backgroundGroup.blocksRaycasts = false;
    }

    public static bool LoadScene(int buildIndex, Action onLoaded = null)
    {
        string scenePath = buildIndex >= 0 && buildIndex < SceneManager.sceneCountInBuildSettings
            ? SceneUtility.GetScenePathByBuildIndex(buildIndex)
            : null;
        if (string.IsNullOrEmpty(scenePath))
        {
            Debug.LogError($"[SceneTransition] Build index {buildIndex} is not in Build Settings.");
            return false;
        }

        SceneTransition transition = GetPersistentTransition();
        return transition != null && transition.BeginTransition(buildIndex, onLoaded);
    }

    public static bool LoadScene(string sceneName, Action onLoaded = null)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("[SceneTransition] Cannot load a scene with an empty name.");
            return false;
        }

        int buildIndex = FindBuildIndex(sceneName);
        if (buildIndex < 0)
        {
            Debug.LogError($"[SceneTransition] Scene '{sceneName}' was not found in Build Settings.");
            return false;
        }

        return LoadScene(buildIndex, onLoaded);
    }

    private bool BeginTransition(int buildIndex, Action onLoaded)
    {
        if (isTransitioning)
        {
            Debug.LogWarning("[SceneTransition] A scene transition is already in progress.", this);
            return false;
        }

        if (backgroundGroup == null || transitionCanvas == null)
        {
            Debug.LogError("[SceneTransition] The transition CanvasGroup or its Canvas is missing.", this);
            return false;
        }

        isTransitioning = true;
        StartCoroutine(TransitionRoutine(buildIndex, onLoaded));
        return true;
    }

    private IEnumerator TransitionRoutine(int buildIndex, Action onLoaded)
    {
        SetBackgroundAlpha(0f);
        backgroundGroup.blocksRaycasts = true;
        yield return FadeTo(1f, fadeInDuration);

        AsyncOperation operation = SceneManager.LoadSceneAsync(buildIndex);
        if (operation == null)
        {
            Debug.LogError($"[SceneTransition] Could not load build index {buildIndex}.", this);
            yield return FadeTo(0f, fadeOutDuration);
            backgroundGroup.blocksRaycasts = false;
            isTransitioning = false;
            yield break;
        }

        while (!operation.isDone)
            yield return null;

        onLoaded?.Invoke();

        float stayElapsed = 0f;
        float duration = Mathf.Max(0f, stayDuration);
        while (stayElapsed < duration)
        {
            stayElapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return FadeTo(0f, fadeOutDuration);
        backgroundGroup.blocksRaycasts = false;
        isTransitioning = false;
    }

    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        duration = Mathf.Max(0f, duration);
        float startingAlpha = backgroundGroup.alpha;
        if (duration <= 0f)
        {
            SetBackgroundAlpha(targetAlpha);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            SetBackgroundAlpha(Mathf.Lerp(startingAlpha, targetAlpha, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }

        SetBackgroundAlpha(targetAlpha);
    }

    private void SetBackgroundAlpha(float alpha)
    {
        backgroundGroup.alpha = alpha;
    }

    private static SceneTransition GetPersistentTransition()
    {
        PersistentObject persistentObject = PersistentObject.Instance;
        if (persistentObject == null)
        {
            Debug.LogError("[SceneTransition] No persistent global script manager was found.");
            return null;
        }

        SceneTransition transition = persistentObject.GetComponentInChildren<SceneTransition>(true);
        if (transition == null)
            Debug.LogError("[SceneTransition] The global script manager has no SceneTransition component.", persistentObject);

        return transition;
    }

    private static int FindBuildIndex(string sceneName)
    {
        string normalizedName = sceneName.Replace('\\', '/');
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (string.Equals(path, normalizedName, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        string requestedFileName = Path.GetFileNameWithoutExtension(normalizedName);
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (string.Equals(
                    Path.GetFileNameWithoutExtension(path),
                    requestedFileName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }
}
