using UnityEngine;
using TMPro;

[RequireComponent(typeof(AudioSource))]
public class NPCDialogue : MonoBehaviour
{
    private const float TriggerExitGracePeriod = 0.1f;

    [Header("UI References")]
    [SerializeField] private GameObject textPopupContainer;
    [SerializeField] private TMP_Text sharedTextComponent;

    [Header("Child Objects & Animator")]
    [SerializeField] private GameObject npcObject;
    [SerializeField] private GameObject signObject;
    [SerializeField] private NPCAnimator npcAnimator;

    [Header("Dialogue Data")]
    [SerializeField] private DialogueSO npcDialogueData;

    [Header("Input")]
    [SerializeField] private InputReader inputReader;

    [Header("Dialogue Audio")]
    [SerializeField] private AudioClip[] dialogueSounds = new AudioClip[0];

    [Header("Settings")]
    [SerializeField] private bool grantRewardOnlyOnce = true;

    private AudioSource dialogueAudioSource;
    private int currentDialogueIndex = 0;
    private bool isPlayerInRange = false;
    private bool isDialogueActive = false;
    private bool hasGrantedReward = false;
    private PlayerController playerInTrigger;
    private bool isUsingSign = false;

    private bool hasRevealedNpc = false;
    private bool hasReachedHideZone = false;
    private float pendingExitTime = -1f;

    private void Awake()
    {
        dialogueAudioSource = GetComponent<AudioSource>();
        if (dialogueAudioSource == null)
        {
            dialogueAudioSource = gameObject.AddComponent<AudioSource>();
            dialogueAudioSource.playOnAwake = false;
            dialogueAudioSource.spatialBlend = 0f;
        }

        if (npcObject == null)
        {
            Transform t = transform.Find("NPC");
            if (t != null) npcObject = t.gameObject;
        }
        if (signObject == null)
        {
            Transform t = transform.Find("Sign");
            if (t != null) signObject = t.gameObject;
        }
    }

    private void Start()
    {
        if (textPopupContainer != null)
        {
            textPopupContainer.SetActive(false);
        }
        EvaluateState();
    }

    private void Update()
    {
        if (pendingExitTime < 0f || Time.unscaledTime < pendingExitTime)
            return;

        pendingExitTime = -1f;
        if (isPlayerInRange)
            return;

        playerInTrigger = null;
        ResetDialogueState();
    }

    private void OnEnable()
    {
        if (inputReader != null) inputReader.OnInteractEvent += HandleInteract;
        CameraZone.OnZoneEntered += HandleZoneEntered;
    }

    private void OnDisable()
    {
        if (inputReader != null) inputReader.OnInteractEvent -= HandleInteract;
        CameraZone.OnZoneEntered -= HandleZoneEntered;
    }

    // True only if the player already had this reward BEFORE this NPC gave it
    // (e.g. loaded from a save). Once this NPC grants it, this returns false,
    // so the NPC stays until the hide zone is reached.
    private bool IsRewardAlreadyOwned()
    {
        if (npcDialogueData == null) return false;
        if (!npcDialogueData.GivesFormReward || !grantRewardOnlyOnce || hasGrantedReward) return false;

        PlayerData_Manager manager = PlayerData_Manager.Instance;
        return manager != null && manager.PlayerData.IsUnlocked(npcDialogueData.FormToUnlock);
    }

    private void HandleZoneEntered(string zoneName)
    {
        if (npcDialogueData == null) return;

        if (!string.IsNullOrEmpty(npcDialogueData.RevealZoneName) && zoneName.Contains(npcDialogueData.RevealZoneName))
        {
            if (!hasRevealedNpc && npcObject != null)
            {
                hasRevealedNpc = true;

                // Reward already owned from before: skip the appear animation, show sign
                if (IsRewardAlreadyOwned())
                {
                    EvaluateState();
                    return;
                }

                npcObject.SetActive(true);
                if (signObject != null) signObject.SetActive(false);

                if (npcAnimator != null)
                {
                    npcAnimator.PlayAppearSequence();
                }
                return;
            }
            hasRevealedNpc = true;
        }

        if (!string.IsNullOrEmpty(npcDialogueData.HideZoneName) && zoneName.Contains(npcDialogueData.HideZoneName))
        {
            hasReachedHideZone = true;
        }

        EvaluateState();
    }

    private void EvaluateState()
    {
        if (npcDialogueData == null) return;

        if (hasReachedHideZone || IsRewardAlreadyOwned())
        {
            ActivateSignMode();
        }
        else if (hasRevealedNpc)
        {
            ActivateNormalNpcMode();
        }
        else
        {
            DeactivateAll();
        }
    }

    private void ActivateSignMode()
    {
        isUsingSign = true;
        if (npcObject != null) npcObject.SetActive(false);
        if (signObject != null) signObject.SetActive(true);
    }

    private void ActivateNormalNpcMode()
    {
        isUsingSign = false;
        if (npcObject != null) npcObject.SetActive(true);
        if (signObject != null) signObject.SetActive(false);
        if (npcAnimator != null) npcAnimator.SetState(NPCAnimState.Idle);
    }

    private void DeactivateAll()
    {
        isUsingSign = false;
        if (npcObject != null) npcObject.SetActive(false);
        if (signObject != null) signObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if ((npcObject != null && npcObject.activeSelf) || (signObject != null && signObject.activeSelf))
        {
            PlayerController player = collision.GetComponentInParent<PlayerController>();
            if (player == null)
                return;

            if (player == playerInTrigger)
            {
                isPlayerInRange = true;
                pendingExitTime = -1f;
                return;
            }

            if (playerInTrigger != null)
                ResetDialogueState();

            playerInTrigger = player;
            isPlayerInRange = true;
            pendingExitTime = -1f;
            currentDialogueIndex = 0;
            ShowDialogueUI();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        PlayerController player = collision.GetComponentInParent<PlayerController>();
        if (player != null && player == playerInTrigger)
        {
            isPlayerInRange = false;
            pendingExitTime = Time.unscaledTime + TriggerExitGracePeriod;
        }
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        PlayerController player = collision.GetComponentInParent<PlayerController>();
        if (player != null && player == playerInTrigger)
        {
            isPlayerInRange = true;
            pendingExitTime = -1f;
        }
    }

    private void HandleInteract()
    {
        if (!isPlayerInRange || !isDialogueActive || npcDialogueData == null) return;

        string[] activeLines = isUsingSign ? npcDialogueData.SignLines : npcDialogueData.NpcLines;
        if (activeLines == null || activeLines.Length == 0) return;

        currentDialogueIndex++;

        if (currentDialogueIndex < activeLines.Length)
        {
            UpdateDialogueText();
        }
        else
        {
            CompleteDialogue();
        }
    }

    private void CompleteDialogue()
    {
        if (!isUsingSign && npcDialogueData != null && npcDialogueData.GivesFormReward && (!grantRewardOnlyOnce || !hasGrantedReward))
        {
            PlayerData_Manager manager = PlayerData_Manager.Instance;
            if (manager != null)
            {
                manager.UnlockForm(npcDialogueData.FormToUnlock);
                hasGrantedReward = true;

                if (npcDialogueData.SwitchToFormOnUnlock && playerInTrigger != null)
                {
                    playerInTrigger.SwitchForm(npcDialogueData.FormToUnlock);
                }
                // NPC stays visible. It only becomes a sign when the hide zone is reached.
            }
        }

        ResetDialogueState();
    }

    private void ShowDialogueUI()
    {
        if (npcDialogueData == null) return;

        string[] activeLines = isUsingSign ? npcDialogueData.SignLines : npcDialogueData.NpcLines;
        if (activeLines == null || activeLines.Length == 0) return;

        isDialogueActive = true;
        if (textPopupContainer != null) textPopupContainer.SetActive(true);

        if (!isUsingSign && npcAnimator != null)
        {
            npcAnimator.SetState(NPCAnimState.Talking);
        }

        UpdateDialogueText();
    }

    private void UpdateDialogueText()
    {
        if (npcDialogueData == null) return;

        string[] activeLines = isUsingSign ? npcDialogueData.SignLines : npcDialogueData.NpcLines;
        if (sharedTextComponent != null && activeLines != null && currentDialogueIndex < activeLines.Length)
        {
            sharedTextComponent.text = activeLines[currentDialogueIndex];
            if (!isUsingSign)
                PlayDialogueSound();
        }
    }

    private void PlayDialogueSound()
    {
        if (dialogueSounds == null || dialogueSounds.Length == 0)
            return;

        int startIndex = Random.Range(0, dialogueSounds.Length);
        for (int i = 0; i < dialogueSounds.Length; i++)
        {
            AudioClip clip = dialogueSounds[(startIndex + i) % dialogueSounds.Length];
            if (clip == null)
                continue;

            dialogueAudioSource.PlayOneShot(clip);
            return;
        }
    }

    private void ResetDialogueState()
    {
        isDialogueActive = false;
        currentDialogueIndex = 0;

        if (textPopupContainer != null)
        {
            textPopupContainer.SetActive(false);
        }

        if (!isUsingSign && npcAnimator != null)
        {
            npcAnimator.SetState(NPCAnimState.Idle);
        }
    }
}