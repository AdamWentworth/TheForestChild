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

    [Tooltip("If assigned AND this altar manager reports at least ONE seed on an altar, this line will be skipped.")]
    public AltarCompletionManager skipIfAnySeedOnAltar;

    [Header("Grouping")]
    [Tooltip(
        "If TRUE, this line starts a NEW timed dialogue block.\n" +
        "All following lines with this set to FALSE are treated as part of the same block, " +
        "until another TRUE is encountered."
    )]
    [SerializeField] private bool startNewDialogueBlock = true;
    public bool StartNewDialogueBlock => startNewDialogueBlock;

    [Header("Timed Line Camera Zoom")]
    [Tooltip("If true, this line will override CameraFollow's dialogue zoom.")]
    [SerializeField] private bool overrideZoomForTimedLines = true;

    [Tooltip("<1 = closer; 1 = default; >1 = further for THIS line.")]
    [SerializeField] private float timedLineZoomMultiplier = 0.6f;

    public bool OverrideZoom => overrideZoomForTimedLines;
    public float ZoomMultiplier => timedLineZoomMultiplier;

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

        if (skipIfAnySeedOnAltar != null && skipIfAnySeedOnAltar.hasAnySeedOnAltar)
            return true;

        return false;
    }
}

public class TimedCameraFocusSequence : MonoBehaviour
{
    private const string LogPrefix = "[TimedCameraFocusSequence] ";

    [Header("Timing")]
    [SerializeField] private float initialDelaySeconds = 3f;
    [SerializeField] private float intervalSeconds = 180f;
    [SerializeField] private float maxDialogueDuration = 10f;

    [Header("Lines")]
    [SerializeField] private TimedLine[] timedLines;

    [Header("Dialogue System")]
    [SerializeField] private GameObject dialogueCanvas;
    [SerializeField] private GameplayDialogue gameplayDialogue;

    [Header("Camera & Player")]
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private NemuPlayerController playerController;

    [Header("Speaker")]
    [SerializeField] private string speakerName = "Narrator";

    private int currentLineIndex = 0;
    private bool sequenceRunning;
    private bool dialogueFinished;
    private bool cachedCanvasActive;
    private bool hasCachedCanvasState;

    private TimedLine[] currentDialogueLines;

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

        CleanupAfterDialogue();
    }

    private IEnumerator RunSequence()
    {
        sequenceRunning = true;

        if (initialDelaySeconds > 0f)
            yield return new WaitForSeconds(initialDelaySeconds);

        while (currentLineIndex < timedLines.Length)
        {
            int blockStart = currentLineIndex;

            if (blockStart == 0 || timedLines[blockStart].StartNewDialogueBlock)
            {
                int blockEnd = blockStart + 1;
                while (blockEnd < timedLines.Length && !timedLines[blockEnd].StartNewDialogueBlock)
                {
                    blockEnd++;
                }

                yield return StartCoroutine(PlayBlock(blockStart, blockEnd));

                currentLineIndex = blockEnd;

                if (currentLineIndex >= timedLines.Length)
                    break;

                if (intervalSeconds > 0f)
                    yield return new WaitForSeconds(intervalSeconds);
            }
            else
            {
                Debug.LogWarning(
                    LogPrefix +
                    $"Line {currentLineIndex} not marked as StartNewDialogueBlock; treating it as new block start."
                );
            }
        }

        Debug.Log(LogPrefix + "All blocks consumed. Disabling component.");
        sequenceRunning = false;
        enabled = false;
    }

    private IEnumerator PlayBlock(int startIndex, int endIndexExclusive)
    {
        if (timedLines == null || timedLines.Length == 0)
            yield break;

        var lineList = new System.Collections.Generic.List<TimedLine>();
        for (int i = startIndex; i < endIndexExclusive; i++)
        {
            TimedLine tl = timedLines[i];
            if (tl == null) continue;

            if (tl.ShouldSkip())
            {
                Debug.Log(
                    LogPrefix +
                    $"Block line {i} skipped due to conditions. Text=\"{tl.text}\""
                );
                continue;
            }

            lineList.Add(tl);
        }

        if (lineList.Count == 0)
        {
            Debug.Log(
                LogPrefix +
                $"Block [{startIndex}-{endIndexExclusive}) has no active lines (all skipped). Skipping block."
            );
            yield break;
        }

        currentDialogueLines = lineList.ToArray();

        string[] texts = new string[currentDialogueLines.Length];
        for (int i = 0; i < currentDialogueLines.Length; i++)
        {
            string t = currentDialogueLines[i].text;
            texts[i] = string.IsNullOrEmpty(t) ? "..." : t;
        }

        Debug.Log(
            LogPrefix +
            $"Starting block [{startIndex}-{endIndexExclusive}) with {currentDialogueLines.Length} active lines."
        );

        if (playerController != null)
        {
            playerController.EnableInput(false);
        }

        if (dialogueCanvas != null)
        {
            if (!hasCachedCanvasState)
            {
                cachedCanvasActive = dialogueCanvas.activeSelf;
                hasCachedCanvasState = true;
            }

            dialogueCanvas.SetActive(true);
        }

        if (gameplayDialogue != null)
        {
            dialogueFinished = false;

            gameplayDialogue.Configure(
                texts,
                speakerName,
                0
            );

            gameplayDialogue.onDialogueComplete.RemoveAllListeners();
            gameplayDialogue.onLineStart.RemoveAllListeners();

            gameplayDialogue.onDialogueComplete.AddListener(OnDialogueCompleteForBlock);
            gameplayDialogue.onLineStart.AddListener(OnLineStartForBlock);

            gameplayDialogue.PlayDialogue();

            float elapsed = 0f;
            while (!dialogueFinished && elapsed < maxDialogueDuration)
            {
                elapsed += Time.deltaTime;

                if (gameplayDialogue == null || !gameplayDialogue.gameObject.activeInHierarchy)
                {
                    Debug.LogWarning(LogPrefix + "GameplayDialogue disabled mid-block. Forcing cleanup.");
                    break;
                }

                yield return null;
            }

            if (!dialogueFinished)
            {
                Debug.LogWarning(LogPrefix + "Block dialogue did not complete normally (timeout/abort).");
            }

            gameplayDialogue.onDialogueComplete.RemoveListener(OnDialogueCompleteForBlock);
            gameplayDialogue.onLineStart.RemoveListener(OnLineStartForBlock);
        }
        else
        {
            Debug.LogError(LogPrefix + "gameplayDialogue is NULL – using 3s fallback wait.");
            yield return new WaitForSeconds(3f);
        }

        CleanupAfterDialogue();
        currentDialogueLines = null;
    }

    private void OnLineStartForBlock(int lineIndexInDialogue)
    {
        if (cameraFollow == null)
            return;

        if (currentDialogueLines == null ||
            lineIndexInDialogue < 0 ||
            lineIndexInDialogue >= currentDialogueLines.Length)
        {
            Debug.LogWarning(
                LogPrefix +
                $"OnLineStartForBlock: invalid lineIndexInDialogue={lineIndexInDialogue} (no currentDialogueLines)."
            );
            return;
        }

        TimedLine tl = currentDialogueLines[lineIndexInDialogue];

        Transform focus = tl.focusTarget != null ? tl.focusTarget : transform;

        if (tl.OverrideZoom)
        {
            cameraFollow.overrideDialogueZoom = true;
            cameraFollow.overrideDialogueZoomValue = tl.ZoomMultiplier;
        }
        else
        {
            cameraFollow.overrideDialogueZoom = false;
        }

        Debug.Log(
            LogPrefix +
            $"OnLineStartForBlock: blockLine={lineIndexInDialogue}, focus='{focus.name}', " +
            $"overrideZoom={(tl.OverrideZoom ? "YES" : "NO")}, zoomMul={tl.ZoomMultiplier}"
        );

        // For hint shots: no pan-orbit logic, but allow hint-style movement/orbit in CameraFollow
        cameraFollow.SetDialogueFocus(focus, false);
    }

    private void OnDialogueCompleteForBlock()
    {
        if (dialogueFinished) return;

        dialogueFinished = true;
        Debug.Log(LogPrefix + "OnDialogueCompleteForBlock: block dialogue finished.");
    }

    private void CleanupAfterDialogue()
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
