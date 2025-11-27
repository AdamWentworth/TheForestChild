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
///   * On cameraPanLineIndex2: camera rotates in place to look at a second target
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

    [Tooltip("Dialogue line index at which the camera should rotate in place to look at the second target. -1 = disabled.")]
    public int cameraPanLineIndex2 = -1;

    [Header("Second Pan Settings")]
    [Tooltip("How long (in seconds) the second pan (rotation) should take.")]
    public float secondPanDuration = 1.0f;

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

    // default line if the array is empty
    private const string DefaultFirstLine =
        "Oh my dearest Nemu! I have but few words left to share but I cannot be sure you are able to hear them for I cannot see you from up here. Would you mind climbing up here where I may see you?";

    // ---- internal state ----
    private bool introAlreadyPlayed;
    private bool sequenceRunning;
    private bool dialogueFinished;

    private Vector3 initialPlayerPosXZ;
    private bool cachedCanvasActive;

    private Transform mainCameraTransform;
    private bool secondPanStarted;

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

        // Cache main camera transform
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCameraTransform = mainCam.transform;
            Debug.Log(LogPrefix + "Awake: main camera found: " + mainCameraTransform.name);
        }
        else
        {
            Debug.LogWarning(LogPrefix + "Awake: Camera.main is NULL. Second pan will not work.");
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
        secondPanStarted = false;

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

        // IMPORTANT: Do NOT pan camera yet. We want line 0 on the normal player view.
        // Panning will be triggered on specific lines via OnIntroLineStart.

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
        }
        else
        {
            Debug.LogError(LogPrefix + "RunIntro: gameplayDialogue is NULL – cannot show proper dialogue. Using 4s fallback.");
            yield return new WaitForSeconds(4f);
            OnIntroDialogueComplete();
        }

        // Wait until our listener says the dialogue is done
        while (!dialogueFinished)
            yield return null;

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
    /// We use this to trigger one or two camera changes:
    /// - First pan uses CameraFollow.SetDialogueFocus(cameraFocusTarget)
    /// - Second pan disables CameraFollow and rotates the main camera in place to look at cameraFocusTarget2
    /// </summary>
    private void OnIntroLineStart(int lineIndex)
    {
        Debug.Log(LogPrefix + "OnIntroLineStart: lineIndex=" + lineIndex);

        if (cameraFollow == null)
            return;

        // First pan (e.g. to TreeEntrance / Mother Tree)
        if (cameraFocusTarget != null && lineIndex == cameraPanLineIndex)
        {
            Debug.Log(LogPrefix + "OnIntroLineStart: triggering FIRST camera pan to '" + cameraFocusTarget.name + "'.");
            cameraFollow.SetDialogueFocus(cameraFocusTarget);
        }

        // Second pan: rotate in place from current view to look at the second target
        if (!secondPanStarted &&
            cameraPanLineIndex2 >= 0 &&
            cameraFocusTarget2 != null &&
            lineIndex == cameraPanLineIndex2)
        {
            secondPanStarted = true;

            if (mainCameraTransform == null)
            {
                Debug.LogWarning(LogPrefix + "OnIntroLineStart: mainCameraTransform is NULL. Cannot do second pan.");
                return;
            }

            Debug.Log(
                LogPrefix +
                "OnIntroLineStart: triggering SECOND camera pan (rotate in place) to look at '" +
                cameraFocusTarget2.name + "'."
            );

            StartCoroutine(SecondPanRoutine());
        }
    }

    /// <summary>
    /// Rotates the main camera in place so that its forward vector points from its current position
    /// toward cameraFocusTarget2.position. CameraFollow is temporarily disabled so it doesn’t fight us.
    /// </summary>
    private IEnumerator SecondPanRoutine()
    {
        // Temporarily disable CameraFollow so it stops overriding the camera transform.
        bool wasEnabled = cameraFollow.enabled;
        cameraFollow.enabled = false;
        Debug.Log(LogPrefix + "SecondPanRoutine: CameraFollow disabled for second pan.");

        if (mainCameraTransform == null || cameraFocusTarget2 == null)
        {
            Debug.LogWarning(LogPrefix + "SecondPanRoutine: missing mainCameraTransform or cameraFocusTarget2.");
            yield break;
        }

        Quaternion startRot = mainCameraTransform.rotation;

        Vector3 toTarget = cameraFocusTarget2.position - mainCameraTransform.position;
        if (toTarget.sqrMagnitude < 0.0001f)
        {
            Debug.LogWarning(LogPrefix + "SecondPanRoutine: target too close to camera. Aborting pan.");
            yield break;
        }

        Quaternion endRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);

        float t = 0f;
        float duration = Mathf.Max(0.01f, secondPanDuration);

        while (t < duration)
        {
            t += Time.deltaTime;
            float lerp = Mathf.Clamp01(t / duration);
            mainCameraTransform.rotation = Quaternion.Slerp(startRot, endRot, lerp);
            yield return null;
        }

        mainCameraTransform.rotation = endRot;
        Debug.Log(LogPrefix + "SecondPanRoutine: second pan complete. Camera now looking at '" + cameraFocusTarget2.name + "'.");

        // Leave CameraFollow disabled for the remainder of the cutscene.
        // It will be re-enabled in OnIntroDialogueComplete.
        if (!wasEnabled)
        {
            // If it was already disabled before, keep it that way.
            cameraFollow.enabled = false;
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
            Debug.Log(LogPrefix + "OnIntroDialogueComplete: CameraFollow re-enabled and dialogue focus cleared.");
        }

        // Clean up listeners
        if (gameplayDialogue != null)
        {
            gameplayDialogue.onDialogueComplete.RemoveListener(OnIntroDialogueComplete);
            gameplayDialogue.onLineStart.RemoveListener(OnIntroLineStart);
        }
    }
}
