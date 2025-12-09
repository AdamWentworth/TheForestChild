using System.Collections;
using UnityEngine;

/// <summary>
/// Generic zone that starts a dialogue + camera sequence when the player enters.
///
/// - Attach to a GameObject with a Collider marked "Is Trigger".
/// - Assign references in the Inspector (player controller, camera follow, dialogue, etc.).
/// - cameraFocusTarget is used as the focus target from the player's current camera POV (no zoom / no position change).
/// </summary>
public class EventTriggerZone : MonoBehaviour
{
    private const string LogPrefix = "[EventTriggerZone] ";

    [Header("Trigger")]
    [Tooltip("If true, the event only runs the first time the player enters.")]
    public bool oneShot = true;

    [Tooltip("Seconds the player must stay inside the trigger before the event starts.")]
    public float requiredStayTime = 1f;

    [Header("Player")]
    [Tooltip("Player controller used everywhere else (same one InteractableObject uses).")]
    public NemuPlayerController playerController;

    [Tooltip("If left null, we infer it from the collider that entered.")]
    public Transform playerTransform;

    [Header("Camera")]
    [Tooltip("CameraFollow on the CameraRig (same one NPC dialogue uses).")]
    public CameraFollow cameraFollow;

    [Tooltip("Dialogue focus target for this event (e.g. the Mother Tree).")]
    public Transform cameraFocusTarget;

    [Tooltip("Dialogue line index at which to focus the camera. -1 = never.")]
    public int cameraFocusLineIndex = -1;

    // Still kept, but unused by default. Set to -1 to disable.
    [Tooltip("SECOND focus target if you ever want a second shot. Not used if index is -1.")]
    public Transform cameraFocusTarget2;

    [Tooltip("Dialogue line index at which to switch focus to the second target. -1 = never.")]
    public int cameraFocusLineIndex2 = -1;

    [Header("Mother Tree Visual Transition")]
    [Tooltip("Handles fading TheGreatMotherTree -> TheGreatMotherTreeMouthOpen.")]
    public MotherTreeFormCrossfade treeCrossfade;

    [Tooltip("Dialogue line index where the tree should transition to the sick version (0-based). -1 = disabled.")]
    public int treeTransitionLineIndex = -1;

    [Header("Dialogue System (shared)")]
    [Tooltip("Root Canvas that NPCs use (same as MotherTreeIntroController.dialogueCanvas).")]
    public GameObject dialogueCanvas;

    [Tooltip("Shared GameplayDialogue component (on Dialog gameobject).")]
    public GameplayDialogue gameplayDialogue;

    [Header("Dialogue Content")]
    [TextArea]
    [Tooltip("Lines for THIS event's conversation.")]
    public string[] dialogueLines;

    [Tooltip("Name shown in the dialogue UI for this speaker.")]
    public string speakerName = "???";

    [Header("Safety")]
    [Tooltip("Max seconds to wait for dialogue before forcing cleanup.")]
    public float maxDialogueDuration = 20f;

    // --- internal state ---
    private bool hasFired;
    private bool sequenceRunning;
    private bool dialogueFinished;
    private bool cachedCanvasActive;

    // Stay-in-zone gating
    private Coroutine entryCoroutine;
    private bool playerInside;

    private void Awake()
    {
        if (dialogueCanvas != null)
            cachedCanvasActive = dialogueCanvas.activeSelf;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (oneShot && hasFired) return;
        if (!other.CompareTag("Player")) return;

        Debug.Log(LogPrefix + "Player entered trigger: " + other.name);

        // Lazily bind player if not set
        if (playerController == null)
            playerController = other.GetComponent<NemuPlayerController>();

        if (playerTransform == null && playerController != null)
            playerTransform = playerController.transform;

        if (playerController == null)
        {
            Debug.LogWarning(LogPrefix + "No NemuPlayerController found on player. Aborting event.");
            return;
        }

        if (sequenceRunning) return;

        playerInside = true;

        // Start gating coroutine if not already waiting
        if (entryCoroutine == null)
        {
            entryCoroutine = StartCoroutine(WaitInZoneThenRunEvent());
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        Debug.Log(LogPrefix + "Player exited trigger: " + other.name);
        playerInside = false;

        // If event hasn't started yet, cancel the pending coroutine
        if (!sequenceRunning && entryCoroutine != null)
        {
            StopCoroutine(entryCoroutine);
            entryCoroutine = null;
            Debug.Log(LogPrefix + "Cancelled pending event; player left before required stay time.");
        }
    }

    private IEnumerator WaitInZoneThenRunEvent()
    {
        float timer = 0f;

        while (timer < requiredStayTime)
        {
            if (!playerInside)
            {
                // Player left early; do not fire event
                entryCoroutine = null;
                yield break;
            }

            timer += Time.deltaTime;
            yield return null;
        }

        Debug.Log(LogPrefix + $"Player stayed in zone for {requiredStayTime} seconds. Starting event.");

        entryCoroutine = null;
        hasFired = true; // mark one-shot only after requirement is met

        yield return StartCoroutine(RunEvent());
    }

    private IEnumerator RunEvent()
    {
        sequenceRunning = true;
        dialogueFinished = false;

        // Disable player input
        if (playerController != null)
        {
            Debug.Log(LogPrefix + "Disabling player input on '" + playerController.name + "'.");
            playerController.EnableInput(false);
        }

        // Show dialogue canvas
        if (dialogueCanvas != null)
        {
            dialogueCanvas.SetActive(true);
            Debug.Log(LogPrefix + "Dialogue canvas set ACTIVE.");
        }

        // Start dialogue
        if (gameplayDialogue != null)
        {
            var lines = (dialogueLines != null && dialogueLines.Length > 0)
                ? dialogueLines
                : new[] { "..." };

            gameplayDialogue.Configure(lines, speakerName, 0);

            gameplayDialogue.onDialogueComplete.RemoveAllListeners();
            gameplayDialogue.onLineStart.RemoveAllListeners();

            gameplayDialogue.onDialogueComplete.AddListener(OnDialogueComplete);
            gameplayDialogue.onLineStart.AddListener(OnLineStart);

            Debug.Log(LogPrefix + "Starting GameplayDialogue for event. lines=" + lines.Length);
            gameplayDialogue.PlayDialogue();

            float elapsed = 0f;
            while (!dialogueFinished && elapsed < maxDialogueDuration)
            {
                elapsed += Time.deltaTime;

                if (gameplayDialogue == null || !gameplayDialogue.gameObject.activeInHierarchy)
                {
                    Debug.LogWarning(LogPrefix + "GameplayDialogue disabled/closed early. Forcing cleanup.");
                    break;
                }

                yield return null;
            }

            if (!dialogueFinished)
            {
                Debug.LogWarning(LogPrefix + "Dialogue did not complete normally (timeout/abort). Forcing cleanup.");
                OnDialogueComplete();
            }
        }
        else
        {
            Debug.LogError(LogPrefix + "No GameplayDialogue assigned; running 3s fallback.");
            yield return new WaitForSeconds(3f);
            OnDialogueComplete();
        }

        Debug.Log(LogPrefix + "Event sequence finished.");
        if (oneShot) enabled = false;
    }

    private void OnLineStart(int lineIndex)
    {
        Debug.Log(LogPrefix + "OnLineStart: lineIndex=" + lineIndex);

        // --- Camera focus for this event: turn the CURRENT player camera to look at the target, no zoom / no position move ---
        // First focus – HARD FREEZE, no camera updates during the shot
        if (cameraFollow != null &&
            cameraFocusTarget != null &&
            cameraFocusLineIndex >= 0 &&
            lineIndex == cameraFocusLineIndex)
        {
            Debug.Log(
                LogPrefix +
                "Setting player-perspective FREEZE (NO ZOOM / NO POSITION CHANGE) on '" +
                cameraFocusTarget.name + "'."
            );
            cameraFollow.SetPlayerPerspectiveFreeze(cameraFocusTarget);
        }

        // Optional second focus from the same fixed camera position
        if (cameraFollow != null &&
            cameraFocusTarget2 != null &&
            cameraFocusLineIndex2 >= 0 &&
            lineIndex == cameraFocusLineIndex2)
        {
            Debug.Log(
                LogPrefix +
                "Switching player-perspective FREEZE (NO ZOOM / NO POSITION CHANGE) to second target '" +
                cameraFocusTarget2.name + "'."
            );
            cameraFollow.SetPlayerPerspectiveFreeze(cameraFocusTarget2);
        }

        // --- Mother Tree visual transition (healthy -> sick) ---
        if (treeCrossfade != null &&
            treeTransitionLineIndex >= 0 &&
            lineIndex == treeTransitionLineIndex)
        {
            Debug.Log(LogPrefix + "OnLineStart: triggering Mother Tree healthy->sick crossfade.");
            treeCrossfade.StartHealthyToSick();
        }
    }

    private void OnDialogueComplete()
    {
        if (dialogueFinished) return;
        dialogueFinished = true;

        Debug.Log(LogPrefix + "Dialogue complete. Restoring state.");

        // Restore canvas state
        if (dialogueCanvas != null)
        {
            dialogueCanvas.SetActive(cachedCanvasActive);
            Debug.Log(LogPrefix + "Dialogue canvas active=" + cachedCanvasActive);
        }

        // Re-enable input
        if (playerController != null)
        {
            playerController.EnableInput(true);
            Debug.Log(LogPrefix + "Re-enabled player input.");
        }

        // Restore camera
        if (cameraFollow != null)
        {
            cameraFollow.enabled = true;
            cameraFollow.ClearDialogueFocus();
            Debug.Log(LogPrefix + "CameraFollow dialogue focus cleared.");
        }

        // Unsubscribe to avoid leaks
        if (gameplayDialogue != null)
        {
            gameplayDialogue.onDialogueComplete.RemoveListener(OnDialogueComplete);
            gameplayDialogue.onLineStart.RemoveListener(OnLineStart);
        }
    }
}
