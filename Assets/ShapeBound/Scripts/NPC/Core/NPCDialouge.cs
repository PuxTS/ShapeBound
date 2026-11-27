using UnityEngine;
using TMPro;

public class NPCDialogue : MonoBehaviour
{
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

    [Header("Settings")]
    [SerializeField] private bool grantRewardOnlyOnce = true;

    private int currentDialogueIndex = 0;
    private bool isPlayerInRange = false;
    private bool isDialogueActive = false;
    private bool hasGrantedReward = false;
    private PlayerController playerInTrigger;
    private bool isUsingSign = false;

    private bool hasRevealedNpc = false;
    private bool hasReachedHideZone = false;

    private void Awake()
    {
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
            if (player != null)
            {
                playerInTrigger = player;
                isPlayerInRange = true;
                currentDialogueIndex = 0;
                ShowDialogueUI();
            }
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        PlayerController player = collision.GetComponentInParent<PlayerController>();
        if (player != null && player == playerInTrigger)
        {
            playerInTrigger = null;
            isPlayerInRange = false;
            ResetDialogueState();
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