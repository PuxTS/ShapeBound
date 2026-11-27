using UnityEngine;

public class PauseMenu : MonoBehaviour
{
    [Tooltip("Assign the pause menu panel GameObject to show and hide.")]
    [SerializeField] private GameObject menuCanvas;
    [SerializeField] private int mainMenuSceneIndex = 0;
    [SerializeField, Min(0f)] private float maxMenuOpenSpeed = 0.1f;

    private InputReader inputReader;
    private PlayerGroundCheck groundCheck;
    private Rigidbody2D playerRigidbody;
    private bool isPaused;
    private float previousTimeScale = 1f;

    private void Start()
    {
        if (menuCanvas == null)
            Debug.LogWarning("[PauseMenu] No pause menu Canvas has been assigned.", this);

        PlayerController player = FindAnyObjectByType<PlayerController>();
        inputReader = player != null
            ? player.InputReader
            : FindAnyObjectByType<InputReader>();
        if (inputReader != null)
            inputReader.OnMenuEvent += ToggleMenu;

        if (player != null)
        {
            groundCheck = player.GetComponent<PlayerGroundCheck>();
            playerRigidbody = player.GetComponent<Rigidbody2D>();
        }
        else
        {
            Debug.LogError("[PauseMenu] No PlayerController was found in the scene.", this);
        }

        SetPaused(false);
    }

    private void OnDestroy()
    {
        if (inputReader != null)
            inputReader.OnMenuEvent -= ToggleMenu;

        Time.timeScale = previousTimeScale;
    }

    public void ToggleMenu()
    {
        if (isPaused)
        {
            SetPaused(false);
            return;
        }

        if (groundCheck == null || playerRigidbody == null ||
            !groundCheck.IsGrounded ||
            playerRigidbody.linearVelocity.magnitude > maxMenuOpenSpeed)
        {
            return;
        }

        SetPaused(true);
    }

    public void ResumeGame()
    {
        SetPaused(false);
    }

    public void SaveGame()
    {
        if (PlayerData_Manager.Instance != null)
            PlayerData_Manager.Instance.SaveGame();
    }

    public void SaveAndLoadMainMenu()
    {
        SaveGame();

        Time.timeScale = 1f;
        SceneLoader loader = FindAnyObjectByType<SceneLoader>();
        if (loader != null)
        {
            loader.SaveAndLoadMainMenu();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuSceneIndex);
        }
    }

    public void QuitGame()
    {
        SaveGame();
        Application.Quit();
    }

    private void SetPaused(bool paused)
    {
        isPaused = paused;

        if (menuCanvas != null)
            menuCanvas.SetActive(paused);

        if (paused)
            previousTimeScale = Time.timeScale;

        Time.timeScale = paused ? 0f : (previousTimeScale == 0f ? 1f : previousTimeScale);

        if (inputReader != null)
            inputReader.SetGameplayInputEnabled(!paused);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}
