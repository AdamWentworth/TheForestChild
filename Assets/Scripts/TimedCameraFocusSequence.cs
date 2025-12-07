using System.Collections;
using UnityEngine;

[System.Serializable]
public class TimedLine
{
    [TextArea]
    [Tooltip("Text shown for this timed message.")]
    public string text;

    [Tooltip("Camera focus target for this line. If null, falls back to the GameObject with the sequence script.")]
    public Transform focusTarget;

    [Header("Skip Conditions")]
    [Tooltip("If assigned AND this ability is already unlocked, this line will be skipped.")]
    public AbilitySkill skipIfAbilityAlreadyUnlocked;

    [Tooltip("If assigned AND this consumable is already unlocked, this line will be skipped.")]
    public ConsumableSkill skipIfConsumableAlreadyUnlocked;

    [Tooltip("Optional PlayerPrefs key. If not empty AND PlayerPrefs.GetInt(key, 0) == 1, this line will be skipped.")]
    public string skipIfPlayerPrefIntEqualsOneKey;

    [Header("Timed Line Camera Zoom")]
    [SerializeField] private bool overrideZoomForTimedLines = true;

    [Tooltip("<1 = closer; 1 = default; >1 = further.")]
    [SerializeField] private float timedLineZoomMultiplier = 0.6f;

    public bool ShouldSkip()
    {
        if (skipIfAbilityAlreadyUnlocked != null && skipIfAbilityAlreadyUnlocked.isUnlocked)
            return true;

        if (skipIfConsumableAlreadyUnlocked != null && skipIfConsumableAlreadyUnlocked.isUnlocked)
            return true;

        if (!string.IsNullOrEmpty(skipIfPlayerPrefIntEqualsOneKey))
        {
            if (PlayerPrefs.GetInt(skipIfPlayerPrefIntEqualsOneKey, 0) == 1)
                return true;
        }

        return false;
    }
}

/// <summary>
/// Time-driven narrative beat controller with per-line skip conditions.
///
/// - After initialDelaySeconds, evaluates line 0:
///     * If its skip condition is true -> skip silently.
///     * Otherwise, plays it as one-line dialogue (camera focus + frozen player).
/// - Every intervalSeconds after that, repeats for the next line.
/// - When all lines are consumed (played or skipped), disables itself.
/// </summary>
public class TimedCameraFocusSequence : MonoBehaviour
{
    private const string LogPrefix = "[TimedCameraFocusSequence] ";

    [Header("Timing")]
    [Tooltip("Delay before the FIRST line is evaluated (seconds).")]
    [SerializeField] private float initialDelaySeconds = 3f;

    [Tooltip("Delay between subsequent line evaluations (seconds). For 3 minutes, use 180.")]
    [SerializeField] private float intervalSeconds = 180f;

    [Tooltip("Max seconds to wait for a one-line dialogue before forcing cleanup.")]
    [SerializeField] private float maxDialogueDuration = 10f;

    [Header("Lines")]
    [Tooltip("Timed lines in order. Each can have its own focus target and skip conditions.")]
    [SerializeField] private TimedLine[] timedLines;

    [Header("Dialogue System")]
    [Tooltip("Root dialogue canvas used everywhere else.")]
    [SerializeField] private GameObject dialogueCanvas;

    [Tooltip("Shared GameplayDialogue component.")]
    [SerializeField] private GameplayDialogue gameplayDialogue;

    [Header("Camera & Player")]
    [Tooltip("CameraFollow rig used for dialogue focus.")]
    [SerializeField] private CameraFollow cameraFollow;

    [Tooltip("Player controller whose input will be disabled while a line is showing.")]
    [SerializeField] private NemuPlayerController playerController;

    [Header("Speaker")]
    [Tooltip("Name shown in the dialogue UI for these timed lines.")]
    [SerializeField] private string speakerName = "Narrator";

    // --- internal state ---
    private int currentLineIndex = 0;
    private bool sequenceRunning;
    private bool lineDialogueFinished;
    private bool cachedCanvasActive;
    private bool hasCachedCanvasState;

    private Coroutine sequenceCoroutine;

    private void Awake()
    {
        if (dialogueCanvas != null)
        {
            cachedCanvasActive = dialogueCanvas.activeSelf;
            hasCachedCanvasState = true;
        }
    }

    private void OnEnable()
    {
        if (!sequenceRunning && timedLines != null && timedLines.Length > 0)
        {
            sequenceCoroutine = StartCoroutine(RunSequence());
        }
    }

    private void OnDisable()
    {
        if (sequenceCoroutine != null)
        {
            StopCoroutine(sequenceCoroutine);
            sequenceCoroutine = null;
        }

        // Safety: clean up if disabled mid-dialogue
        CleanupAfterLine();
    }

    private IEnumerator RunSequence()
    {
        sequenceRunning = true;

        if (initialDelaySeconds > 0f)
            yield return new WaitForSeconds(initialDelaySeconds);

        while (currentLineIndex < timedLines.Length)
        {
            TimedLine line = timedLines[currentLineIndex];

            // --- Skip logic ---
            if (line != null && line.ShouldSkip())
            {
                Debug.Log(
                    LogPrefix +
                    $"Skipping line {currentLineIndex} due to skip condition. Text=\"{line.text}\""
                );

                currentLineIndex++;

                if (currentLineIndex >= timedLines.Length)
                    break;

                if (intervalSeconds > 0f)
                    yield return new WaitForSeconds(intervalSeconds);

                continue;
            }

            // --- Play this line as a one-line dialogue ---
            yield return StartCoroutine(PlaySingleLine(currentLineIndex));

            currentLineIndex++;

            if (currentLineIndex >= timedLines.Length)
                break;

            if (intervalSeconds > 0f)
                yield return new WaitForSeconds(intervalSeconds);
        }

        Debug.Log(LogPrefix + "All lines consumed (played or skipped). Disabling component.");
        sequenceRunning = false;
        enabled = false;
    }

    private IEnumerator PlaySingleLine(int lineIndex)
    {
        TimedLine tl = (timedLines != null &&
                        lineIndex >= 0 &&
                        lineIndex < timedLines.Length)
            ? timedLines[lineIndex]
            : null;

        string text = (tl != null && !string.IsNullOrEmpty(tl.text)) ? tl.text : "...";

        Debug.Log(LogPrefix + $"Starting line {lineIndex}: \"{text}\"");

        // Disable player input
        if (playerController != null)
        {
            playerController.EnableInput(false);
        }
        else
        {
            Debug.LogWarning(LogPrefix + "playerController is NULL – player movement will not be disabled.");
        }

        // Show dialogue canvas
        if (dialogueCanvas != null)
        {
            if (!hasCachedCanvasState)
            {
                cachedCanvasActive = dialogueCanvas.activeSelf;
                hasCachedCanvasState = true;
            }

            dialogueCanvas.SetActive(true);
        }
        else
        {
            Debug.LogWarning(LogPrefix + "dialogueCanvas is NULL – dialogue may not be visible.");
        }

        if (gameplayDialogue != null)
        {
            lineDialogueFinished = false;

            gameplayDialogue.Configure(
                new[] { text },  // one line
                speakerName,
                0
            );

            gameplayDialogue.onDialogueComplete.RemoveAllListeners();
            gameplayDialogue.onLineStart.RemoveAllListeners();

            gameplayDialogue.onDialogueComplete.AddListener(OnDialogueCompleteForLine);
            gameplayDialogue.onLineStart.AddListener(OnLineStartForLine);

            gameplayDialogue.PlayDialogue();

            float elapsed = 0f;
            while (!lineDialogueFinished && elapsed < maxDialogueDuration)
            {
                elapsed += Time.deltaTime;

                if (gameplayDialogue == null || !gameplayDialogue.gameObject.activeInHierarchy)
                {
                    Debug.LogWarning(LogPrefix + "GameplayDialogue disabled mid-line. Forcing cleanup.");
                    break;
                }

                yield return null;
            }

            if (!lineDialogueFinished)
            {
                Debug.LogWarning(LogPrefix + "Line dialogue did not complete normally (timeout/abort).");
            }

            gameplayDialogue.onDialogueComplete.RemoveListener(OnDialogueCompleteForLine);
            gameplayDialogue.onLineStart.RemoveListener(OnLineStartForLine);
        }
        else
        {
            Debug.LogError(LogPrefix + "gameplayDialogue is NULL – using 3s fallback wait.");
            yield return new WaitForSeconds(3f);
        }

        CleanupAfterLine();
    }

    // -------- Dialogue callbacks --------

    private void OnLineStartForLine(int lineIndexInDialogue)
    {
        if (cameraFollow == null)
            return;

        Transform focus = GetFocusTargetForCurrentLine();
        if (focus == null)
        {
            focus = transform; // final fallback
        }

        Debug.Log(
            LogPrefix +
            $"OnLineStartForLine: sequence line {currentLineIndex}, focus='{focus.name}', local lineIndex={lineIndexInDialogue}"
        );

        cameraFollow.SetDialogueFocus(focus);
    }

    private void OnDialogueCompleteForLine()
    {
        if (lineDialogueFinished) return;

        lineDialogueFinished = true;
        Debug.Log(LogPrefix + "OnDialogueCompleteForLine: one-line dialogue finished.");
    }

    // -------- Helpers --------

    private Transform GetFocusTargetForCurrentLine()
    {
        if (timedLines == null ||
            currentLineIndex < 0 ||
            currentLineIndex >= timedLines.Length)
            return null;

        TimedLine tl = timedLines[currentLineIndex];
        return tl != null ? tl.focusTarget : null;
    }

    private void CleanupAfterLine()
    {
        if (dialogueCanvas != null && hasCachedCanvasState)
        {
            dialogueCanvas.SetActive(cachedCanvasActive);
        }

        if (playerController != null)
        {
            playerController.EnableInput(true);
        }

        if (cameraFollow != null)
        {
            cameraFollow.ClearDialogueFocus();
        }
    }
}
