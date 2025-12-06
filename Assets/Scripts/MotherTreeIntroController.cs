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
///   * On cameraPanLineIndex: simple look-at + zoom to the Mother Tree (no orbit)
///   * On cameraPanLineIndex2: cinematic second shot using CameraFollow Mother Tree second-shot logic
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

    private const string DefaultFirstLine =
        "Oh my dearest Nemu! I have but few words left to share but I cannot be sure you are able to hear them for I cannot see you from up here. Would you mind climbing up here where I may see you?";

    private bool introAlreadyPlayed;
    private bool sequenceRunning;
    private bool dialogueFinished;

    private Vector3 initialPlayerPosXZ;
    private bool cachedCanvasActive;

    private void Awake()
    {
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

        if (playerController != null)
        {
            Debug.Log(LogPrefix + "RunIntro: disabling player input on '" + playerController.name + "'.");
            playerController.EnableInput(false);
        }
        else
        {
            Debug.LogWarning(LogPrefix + "RunIntro: playerController is NULL – input will not be disabled.");
        }

        if (dialogueCanvas != null)
        {
            dialogueCanvas.SetActive(true);
            Debug.Log(LogPrefix + "RunIntro: dialogueCanvas set ACTIVE.");
        }
        else
        {
            Debug.LogWarning(LogPrefix + "RunIntro: dialogueCanvas is NULL – UI may not be visible.");
        }

        if (gameplayDialogue != null)
        {
            string[] lines = BuildLinesArray();
            gameplayDialogue.Configure(lines, motherTreeName, 0);

            gameplayDialogue.onDialogueComplete.RemoveAllListeners();
            gameplayDialogue.onLineStart.RemoveAllListeners();

            gameplayDialogue.onDialogueComplete.AddListener(OnIntroDialogueComplete);
            gameplayDialogue.onLineStart.AddListener(OnIntroLineStart);

            Debug.Log(LogPrefix + "RunIntro: starting GameplayDialogue for Mother Tree. lines=" + lines.Length);
            gameplayDialogue.PlayDialogue();

            float elapsed = 0f;
            while (!dialogueFinished && elapsed < maxIntroDuration)
            {
                elapsed += Time.deltaTime;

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

    private string[] BuildLinesArray()
    {
        if (dialogueLines != null && dialogueLines.Length > 0)
            return dialogueLines;

        return new[] { DefaultFirstLine };
    }

    private void OnIntroLineStart(int lineIndex)
    {
        Debug.Log(LogPrefix + "OnIntroLineStart: lineIndex=" + lineIndex);

        if (cameraFollow == null)
            return;

        // FIRST shot: simple look-at + zoom from current player camera to the Mother Tree.
        if (cameraFocusTarget != null && lineIndex == cameraPanLineIndex)
        {
            Debug.Log(
                LogPrefix +
                "OnIntroLineStart: triggering FIRST Mother Tree camera shot (simple look-at + zoom) via CameraFollow.SetMotherTreeSimpleIntro to '" +
                cameraFocusTarget.name + "'."
            );
            cameraFollow.SetMotherTreeSimpleIntro(cameraFocusTarget);
        }

        // SECOND shot: cinematic shot using CameraFollow second-shot logic.
        if (cameraFocusTarget2 != null &&
            cameraPanLineIndex2 >= 0 &&
            lineIndex == cameraPanLineIndex2)
        {
            // Log what the camera and targets look like RIGHT BEFORE the second shot is triggered
            if (cameraFollow != null && cameraFollow.mainCamera != null)
            {
                Vector3 camPosBeforeSecond = cameraFollow.mainCamera.position;
                Vector3 firstTargetPos = cameraFocusTarget != null ? cameraFocusTarget.position : Vector3.zero;
                Vector3 secondTargetPos = cameraFocusTarget2.position;

                Debug.Log(
                    LogPrefix +
                    "OnIntroLineStart (SECOND SHOT trigger): " +
                    $"camPosBeforeSecond={camPosBeforeSecond}, " +
                    $"firstFocusTargetPos={firstTargetPos}, " +
                    $"secondFocusTargetPos={secondTargetPos}"
                );
            }
            else
            {
                Debug.LogWarning(
                    LogPrefix +
                    "OnIntroLineStart: SECOND SHOT trigger but cameraFollow or mainCamera is null."
                );
            }

            Debug.Log(
                LogPrefix +
                "OnIntroLineStart: triggering SECOND Mother Tree camera shot via CameraFollow.SetMotherTreeSecondShot to '" +
                cameraFocusTarget2.name + "'."
            );

            cameraFollow.SetMotherTreeSecondShot(cameraFocusTarget2);
        }
    }

    private void OnIntroDialogueComplete()
    {
        if (dialogueFinished)
            return;

        dialogueFinished = true;
        Debug.Log(LogPrefix + "OnIntroDialogueComplete: restoring state.");

        if (dialogueCanvas != null)
        {
            dialogueCanvas.SetActive(cachedCanvasActive);
            Debug.Log(LogPrefix + "OnIntroDialogueComplete: dialogueCanvas active=" + cachedCanvasActive);
        }

        if (playerController != null)
        {
            playerController.EnableInput(true);
            Debug.Log(LogPrefix + "OnIntroDialogueComplete: re-enabled player input.");
        }

        if (cameraFollow != null)
        {
            cameraFollow.enabled = true;
            cameraFollow.ClearDialogueFocus();
            Debug.Log(LogPrefix + "OnIntroDialogueComplete: CameraFollow dialogue focus cleared.");
        }

        if (gameplayDialogue != null)
        {
            gameplayDialogue.onDialogueComplete.RemoveListener(OnIntroDialogueComplete);
            gameplayDialogue.onLineStart.RemoveListener(OnIntroLineStart);
        }
    }
}
