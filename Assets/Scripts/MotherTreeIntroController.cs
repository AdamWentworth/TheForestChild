using System.Collections;
using UnityEngine;

/// <summary>
/// Fires once when the player first moves a bit in TreeHub1:
/// - Waits a short time after scene load
/// - Waits for the player to move past a distance threshold
/// - Disables player input
/// - Shows the shared dialogue UI
/// - Plays Mother Tree dialogue using GameplayDialogue
///   * Line 0: camera stays on normal follow
///   * On cameraPanLineIndex: camera pans to primary target (e.g. TreeEntrance / Mother Tree)
///   * On cameraPanLineIndex2: camera uses CameraFollow pan-shot to second target
/// - When dialogue ends: restores camera + input and saves a flag (unless in debug mode)
/// </summary>
public class MotherTreeIntroController : MonoBehaviour
{
    private const string PrefKey = "MotherTreeIntroPlayed";
    private const string LogPrefix = "[MotherTreeIntro] ";

    [Header("Debug")]
    [Tooltip("If true, ignore saved flag so you can test the intro repeatedly.")]
    public bool debugIgnoreSavedFlag = true;

    [Header("Trigger Conditions")]
    [Tooltip("Player controller used everywhere else (same one InteractableObject uses).")]
    public NemuPlayerController playerController;

    [Tooltip("If left null, we use playerController.transform.")]
    public Transform playerTransform;

    [Tooltip("Horizontal distance the player must move from spawn before the intro fires.")]
    public float movementThreshold = 0.4f;

    [Tooltip("Minimum time after scene load before we even check for movement, to avoid instant triggers.")]
    public float minTimeBeforeTrigger = 0.5f;

    [Header("Camera")]
    [Tooltip("CameraFollow on the CameraRig (same one NPC dialogue uses).")]
    public CameraFollow cameraFollow;

    [Tooltip("First focus during intro (e.g. TreeEntrance / Mother Tree).")]
    public Transform cameraFocusTarget;

    [Tooltip("Dialogue line index at which the camera should pan to the first focus target. 0 = first line.")]
    public int cameraPanLineIndex = 1; // first line is 0, second line is 1

    [Tooltip("SECOND focus target (what the tree is looking at).")]
    public Transform cameraFocusTarget2;

    [Tooltip("Dialogue line index at which the camera should pan/shot to the second target. -1 = disabled.")]
    public int cameraPanLineIndex2 = -1;

    [Header("Dialogue System (shared)")]
    [Tooltip("Root Canvas that NPCs use (the one InteractableObject.objectToShow points at).")]
    public GameObject dialogueCanvas;

    [Tooltip("Shared GameplayDialogue component (on Dialog gameobject).")]
    public GameplayDialogue gameplayDialogue;

    [Header("Dialogue Content")]
    [TextArea]
    [Tooltip("Lines spoken by the Mother Tree during the intro. Works like InteractableObject.dialogueLines.")]
    public string[] dialogueLines;

    [Tooltip("Name shown for the Mother Tree in the dialogue UI.")]
    public string motherTreeName = "Great Mother Tree";

    [Header("Safety")]
    [Tooltip("Max seconds to wait for the intro dialogue before forcing cleanup (covers skip/cancel edge cases).")]
    public float maxIntroDuration = 12f;

    // default line if the array is empty
    private const string DefaultFirstLine =
        "Oh my dearest Nemu! I have but few words left to share but I cannot be sure you are able to hear them for I cannot see you from up here. Would you mind climbing up here where I may see you?";

    // ---- internal state ----
    private bool introAlreadyPlayed;
    private bool sequenceRunning;
    private bool dialogueFinished;

    private Vector3 initialPlayerPosXZ;
    private bool cachedCanvasActive;

    private void Awake()
    {
        // Load / ignore PlayerPrefs flag
        if (debugIgnoreSavedFlag)
        {
            introAlreadyPlayed = false;
            Debug.Log(LogPrefix + "Awake: ignoring saved flag (debug). Intro allowed.");
        }
        else
        {
            introAlreadyPlayed = PlayerPrefs.GetInt(PrefKey, 0) == 1;
            Debug.Log(LogPrefix + "Awake: loaded introAlreadyPlayed=" + introAlreadyPlayed);
        }

        if (playerTransform == null && playerController != null)
            playerTransform = playerController.transform;

        if (playerTransform != null)
        {
            Vector3 p = playerTransform.position;
            initialPlayerPosXZ = new Vector3(p.x, 0f, p.z);
            Debug.Log(LogPrefix + "Awake: initial player XZ position = " + initialPlayerPosXZ);
        }
        else
        {
            Debug.LogWarning(LogPrefix + "Awake: playerTransform is NULL. Intro will never trigger.");
        }

        if (dialogueCanvas != null)
        {
            cachedCanvasActive = dialogueCanvas.activeSelf;
            Debug.Log(LogPrefix + "Awake: dialogueCanvas initial active=" + cachedCanvasActive);
        }

        if (introAlreadyPlayed)
        {
            Debug.Log(LogPrefix + "Awake: intro already played. Disabling component.");
            enabled = false;
        }
    }

    private void Update()
    {
        if (introAlreadyPlayed || sequenceRunning)
            return;

        if (playerTransform == null)
            return;

        if (Time.timeSinceLevelLoad < minTimeBeforeTrigger)
            return;

        Vector3 p = playerTransform.position;
        Vector3 currentXZ = new Vector3(p.x, 0f, p.z);
        Vector3 delta = currentXZ - initialPlayerPosXZ;
        float distSqr = delta.sqrMagnitude;

        if (distSqr > movementThreshold * movementThreshold)
        {
            float dist = Mathf.Sqrt(distSqr);
            Debug.Log(
                LogPrefix +
                "Update: movement threshold crossed after " +
                Time.timeSinceLevelLoad.ToString("F2") +
                "s. dist=" + dist + " threshold=" + movementThreshold +
                ". Starting intro sequence."
            );
            StartCoroutine(RunIntro());
        }
    }

    private IEnumerator RunIntro()
    {
        sequenceRunning = true;
        introAlreadyPlayed = true;

        if (!debugIgnoreSavedFlag)
        {
            PlayerPrefs.SetInt(PrefKey, 1);
            Debug.Log(LogPrefix + "RunIntro: saved PlayerPrefs flag.");
        }
        else
        {
            Debug.Log(LogPrefix + "RunIntro: NOT saving flag (debugIgnoreSavedFlag=true).");
        }

        dialogueFinished = false;

        // Disable player input (this will stop movement but won't snap position)
        if (playerController != null)
        {
            Debug.Log(LogPrefix + "RunIntro: disabling player input on '" + playerController.name + "'.");
            playerController.EnableInput(false);
        }
        else
        {
            Debug.LogWarning(LogPrefix + "RunIntro: playerController is NULL – input will not be disabled.");
        }

        // Show the shared dialogue canvas (same as NPCs)
        if (dialogueCanvas != null)
        {
            dialogueCanvas.SetActive(true);
            Debug.Log(LogPrefix + "RunIntro: dialogueCanvas set ACTIVE.");
        }
        else
        {
            Debug.LogWarning(LogPrefix + "RunIntro: dialogueCanvas is NULL – UI may not be visible.");
        }

        // Use the shared GameplayDialogue exactly like InteractableObject
        if (gameplayDialogue != null)
        {
            string[] lines = BuildLinesArray();

            // 0 player lines, all Mother Tree
            gameplayDialogue.Configure(lines, motherTreeName, 0);

            gameplayDialogue.onDialogueComplete.RemoveAllListeners();
            gameplayDialogue.onLineStart.RemoveAllListeners();

            gameplayDialogue.onDialogueComplete.AddListener(OnIntroDialogueComplete);
            gameplayDialogue.onLineStart.AddListener(OnIntroLineStart);

            Debug.Log(LogPrefix + "RunIntro: starting GameplayDialogue for Mother Tree. lines=" + lines.Length);
            gameplayDialogue.PlayDialogue();

            // Wait until our listener says the dialogue is done,
            // but fail safe if the dialogue system is killed or never fires the event.
            float elapsed = 0f;
            while (!dialogueFinished && elapsed < maxIntroDuration)
            {
                elapsed += Time.deltaTime;

                // If the dialogue object is gone or disabled, assume it was cancelled / skipped.
                if (gameplayDialogue == null || !gameplayDialogue.gameObject.activeInHierarchy)
                {
                    Debug.LogWarning(LogPrefix + "RunIntro: GameplayDialogue disappeared or was disabled before completion. Forcing cleanup.");
                    break;
                }

                yield return null;
            }

            if (!dialogueFinished)
            {
                Debug.LogWarning(LogPrefix + "RunIntro: dialogue did not complete normally (timeout or abort). Forcing cleanup.");
                OnIntroDialogueComplete();
            }
        }
        else
        {
            Debug.LogError(LogPrefix + "RunIntro: gameplayDialogue is NULL – cannot show proper dialogue. Using 4s fallback.");
            yield return new WaitForSeconds(4f);
            OnIntroDialogueComplete();
        }

        Debug.Log(LogPrefix + "RunIntro: sequence finished. Disabling component.");
        enabled = false;
    }

    /// <summary>
    /// Build the line array from the inspector field, falling back to a default line
    /// if nothing is configured.
    /// </summary>
    private string[] BuildLinesArray()
    {
        if (dialogueLines != null && dialogueLines.Length > 0)
            return dialogueLines;

        // Fallback: single default line if designer forgot to populate the array
        return new[] { DefaultFirstLine };
    }

    /// <summary>
    /// Called by GameplayDialogue at the start of each line.
    /// We use this to trigger one or two camera changes, using the SAME API as InteractableObject:
    /// - First pan uses CameraFollow.SetDialogueFocus(cameraFocusTarget)
    /// - Second pan uses CameraFollow.SetDialogueFocus(cameraFocusTarget2), which becomes a pan-shot
    ///   because CameraFollow sees a new dialogue target while already focused.
    /// </summary>
    private void OnIntroLineStart(int lineIndex)
    {
        Debug.Log(LogPrefix + "OnIntroLineStart: lineIndex=" + lineIndex);

        if (cameraFollow == null)
            return;

        // First pan (e.g. to TreeEntrance / Mother Tree)
        if (cameraFocusTarget != null && lineIndex == cameraPanLineIndex)
        {
            Debug.Log(LogPrefix + "OnIntroLineStart: triggering FIRST camera pan via CameraFollow.SetDialogueFocus to '" + cameraFocusTarget.name + "'.");
            cameraFollow.SetDialogueFocus(cameraFocusTarget);
        }

        // Second pan / pan-shot: use the SAME mechanism, just a different focus target.
        // CameraFollow's SetDialogueFocus will treat this as a pan shot (isPanShot=true)
        // because target != primaryDialogueTarget.
        if (cameraFocusTarget2 != null &&
            cameraPanLineIndex2 >= 0 &&
            lineIndex == cameraPanLineIndex2)
        {
            Debug.Log(LogPrefix + "OnIntroLineStart: triggering SECOND camera pan-shot via CameraFollow.SetDialogueFocus to '" + cameraFocusTarget2.name + "'.");
            cameraFollow.SetDialogueFocus(cameraFocusTarget2);
        }
    }

    private void OnIntroDialogueComplete()
    {
        if (dialogueFinished)
            return; // guard against double-call

        dialogueFinished = true;
        Debug.Log(LogPrefix + "OnIntroDialogueComplete: restoring state.");

        // Restore canvas to its original active state from Awake
        if (dialogueCanvas != null)
        {
            dialogueCanvas.SetActive(cachedCanvasActive);
            Debug.Log(LogPrefix + "OnIntroDialogueComplete: dialogueCanvas active=" + cachedCanvasActive);
        }

        // Re-enable player input
        if (playerController != null)
        {
            playerController.EnableInput(true);
            Debug.Log(LogPrefix + "OnIntroDialogueComplete: re-enabled player input.");
        }

        // Re-enable CameraFollow and clear dialogue focus so it goes back to normal follow
        if (cameraFollow != null)
        {
            cameraFollow.enabled = true;
            cameraFollow.ClearDialogueFocus();
            Debug.Log(LogPrefix + "OnIntroDialogueComplete: CameraFollow dialogue focus cleared.");
        }

        // Clean up listeners
        if (gameplayDialogue != null)
        {
            gameplayDialogue.onDialogueComplete.RemoveListener(OnIntroDialogueComplete);
            gameplayDialogue.onLineStart.RemoveListener(OnIntroLineStart);
        }
    }
}
