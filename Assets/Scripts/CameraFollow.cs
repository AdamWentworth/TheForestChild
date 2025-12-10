using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// CameraFollow manages third-person camera behavior, including free-look, lock-on,
/// dialogue focus, cinematic shots, and special Mother Tree intro sequences.
/// Attach this script to a camera rig, with the main camera as a child.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;          // player
    public Transform mainCamera;      // camera inside rig
    public Vector3 cameraOffset = new Vector3(0, 6, -12);

    [Header("Manual Look")]
    public float cameraSensitivity = 100f;
    public float minPitch = -20f;
    public float maxPitch = 60f;

    [Header("Auto-Align")]
    public float rotationSmoothTime = 0.5f; // higher = slower rotation
    private float yawSmoothVelocity;

    [Header("Position Smoothing")]
    public float positionSmoothTime = 0.15f;
    private Vector3 velocity;

    private float yaw;
    private float pitch;

    private InputActions inputActions;

    // --- Lock-on ---
    [Header("Lock-On Settings")]
    public LockOnManager lockOnManager;  // Reference to the manager
    public float lockOnCameraSpeed = 5f; // How fast the camera rotates toward target

    // --- Dialogue Focus (generic NPCs) ---
    [Header("Dialogue Focus")]
    [Tooltip("Enable special camera behavior when a dialogue is active.")]
    public bool useDialogueFocus = true;

    [Tooltip("Base camera offset relative to the interactable during dialogue.")]
    public Vector3 dialogueOffset = new Vector3(0f, 4f, -10f);

    [Tooltip("Multiplier for dialogueOffset in normal dialogue. >1 = further back, <1 = closer.")]
    public float dialogueZoom = 1.4f;

    [Header("Dialogue Focus Overrides")]
    [HideInInspector] public bool overrideDialogueZoom = false;
    [HideInInspector] public float overrideDialogueZoomValue = 1f;

    [Tooltip("Fraction of player→target distance used for pan shots. Larger = further from target (less zoom).")]
    public float panZoomMultiplier = 1f;

    [Tooltip("Minimum distance camera stays away from the pan target (world units).")]
    public float panMinDistance = 3f;

    [Tooltip("Maximum distance camera stays away from the pan target (world units).")]
    public float panMaxDistance = 8f;

    [Tooltip("Vertical offset applied when looking at the pan target.")]
    public float panHeightOffset = 1.5f;

    [Tooltip("Smoothing time for camera position when doing pan shots (seconds).")]
    public float panPositionSmoothTime = 0.5f;

    [Tooltip("Rotation lerp speed for pan shots and player-perspective focus.")]
    public float panRotationLerpSpeed = 3f;

    [Header("Player Perspective Focus")]
    [Tooltip("When true, dialogue focus keeps current camera position and only rotates to look at the target.")]
    [HideInInspector] public bool usePlayerPerspectiveFocus = false;
    private Vector3 playerPerspectiveCamPos;

    // --- Mother Tree intro (FIRST SHOT) ---
    [Header("Mother Tree Intro (Simple First Shot)")]
    [Tooltip("If true, use simple look-at + zoom for the Mother Tree intro first shot.")]
    public bool enableMotherTreeSimpleIntro = true;

    [Tooltip("Vertical offset above the Mother Tree for the first-shot focus point.")]
    public float motherTreeLookAtHeightOffset = 3f;

    [Tooltip("Fraction of the distance from camera to Mother Tree to move forward (0–1) for the first shot.")]
    public float motherTreeZoomFraction = 0.6f; // tune in Inspector

    [Tooltip("Position smoothing time for the Mother Tree simple first shot.")]
    public float motherTreeIntroPositionSmoothTime = 0.35f;

    [Tooltip("Rotation lerp speed for the Mother Tree simple first shot.")]
    public float motherTreeIntroRotationLerpSpeed = 10f;

    // State for Mother Tree first shot
    private bool isMotherTreeSimpleIntro = false;
    private Transform motherTreeIntroTarget;
    private Vector3 motherTreeIntroVelocity;
    private Vector3 motherTreeIntroStartCamPos;
    private Vector3 motherTreeIntroTargetPos;

    // --- Mother Tree intro (SECOND SHOT) ---
    [Header("Mother Tree Intro (Second Shot)")]
    [Tooltip("Vertical offset above the second focus target for the second-shot focus point.")]
    public float motherTreeSecondShotHeightOffset = 1.5f;

    [Tooltip("Fraction of the distance from the FIRST focus target to the SECOND used for overshoot.")]
    public float motherTreeSecondOvershootFraction = 0.6f;

    [Tooltip("Minimum overshoot distance past the second focus target (world units).")]
    public float motherTreeSecondOvershootMin = 3f;

    [Tooltip("Maximum overshoot distance past the second focus target (world units).")]
    public float motherTreeSecondOvershootMax = 10f;

    [Tooltip("Position smoothing time for the Mother Tree second shot (zoom + overshoot phases).")]
    public float motherTreeSecondPositionSmoothTime = 1f;

    [Tooltip("Rotation lerp speed for the Mother Tree second shot.")]
    public float motherTreeSecondRotationLerpSpeed = 2f;

    [Tooltip("How close we zoom toward the second focus before overshooting (0–1 of first→second distance).")]
    public float motherTreeSecondZoomFraction = 0.35f;

    [Tooltip("How fast we orbit around the second focus (deg/sec).")]
    public float motherTreeSecondOrbitSpeed = 25f;

    [Tooltip("Total orbit angle around the second focus (degrees).")]
    public float motherTreeSecondOrbitTotalAngle = 160f;

    [Tooltip("Vertical offset during the orbit phase relative to the second focus.")]
    public float motherTreeSecondOrbitHeightOffset = 2f;

    public float motherTreeSecondZoomMin = 4f;
    public float motherTreeSecondZoomMax = 12f;
    public float motherTreeSecondZoomExtraHeight = 8f;

    [Tooltip("Multiplier for the vertical component of the mirrored look-down angle (>1 = steeper).")]
    public float motherTreeSecondDownAngleMultiplier = 2.5f;

    // State for Mother Tree second shot
    private bool isMotherTreeSecondShot = false;
    private Transform motherTreeSecondTarget;
    private Vector3 motherTreeSecondVelocity;

    private enum MotherTreeSecondPhase { None, ZoomIn, Overshoot, Orbit }
    private MotherTreeSecondPhase motherTreeSecondPhase = MotherTreeSecondPhase.None;

    // Precomputed key positions
    private Vector3 motherTreeSecondZoomPos;
    private Vector3 motherTreeSecondOvershootPos;
    private Vector3 motherTreeSecondStartPos;

    // Orbit state
    private float motherTreeSecondOrbitRadius;
    private float motherTreeSecondOrbitStartAngle;
    private float motherTreeSecondOrbitAccumAngle;

    private Transform dialogueTarget;
    private Transform primaryDialogueTarget;
    private bool isDialogueFocus = false;
    private bool isPanShot = false;

    // Saved state so we can restore EXACTLY after dialogue
    private bool hasSavedState = false;
    private Vector3 savedCamPos;
    private Quaternion savedCamRot;
    private Quaternion savedRigRot;
    private float savedYaw;
    private float savedPitch;

    // --- Hint-style shot (timed dialogue) ---
    [Header("Hint Shot (Timed Dialogue)")]
    [Tooltip("Time to move from current position to the hint shot position.")]
    public float hintMoveDuration = 1.0f;

    // Internal hint-shot state
    private bool hintShotActive = false;
    private float hintShotElapsed = 0f;

    private Vector3 hintStartPos;
    private Quaternion hintStartRot;
    private Vector3 hintTargetPos;
    private Quaternion hintTargetRot;

    // Are we in "hint dialogue" mode (timed sequence)?
    private bool isHintDialogueShot = false;

    /// <summary>
    /// Awake is called when the script instance is loaded.
    /// Initializes input actions and logs camera/target assignment.
    /// </summary>
    private void Awake()
    {
        inputActions = new InputActions();
        Debug.Log($"[CameraFollow] Awake on '{name}'. target={(target ? target.name : "null")}, mainCamera={(mainCamera ? mainCamera.name : "null")}");
    }

    /// <summary>
    /// Start is called before the first frame update.
    /// Sets initial camera yaw/pitch and positions the main camera relative to target.
    /// </summary>
    private void Start()
    {
        yaw = 270f;
        pitch = Mathf.Clamp(0f, minPitch, maxPitch);

        transform.rotation = Quaternion.Euler(pitch, yaw, 0);

        if (target != null && mainCamera != null)
        {
            Vector3 desiredPosition = target.position + transform.rotation * cameraOffset;
            mainCamera.position = desiredPosition;
        }

        if (mainCamera == null)
            Debug.LogError($"[CameraFollow] mainCamera is NOT assigned on '{name}'. Camera will not move.");
        if (target == null)
            Debug.LogWarning($"[CameraFollow] target is NOT assigned on '{name}'.");
    }

    /// <summary>
    /// Enable input actions for looking around.
    /// </summary>
    private void OnEnable()
    {
        inputActions.Player.Look.Enable();
        Debug.Log($"[CameraFollow] OnEnable on '{name}'.");
    }

    /// <summary>
    /// Disable input actions when the script is disabled.
    /// </summary>
    private void OnDisable()
    {
        inputActions.Player.Look.Disable();
        Debug.Log($"[CameraFollow] OnDisable on '{name}'.");
    }

    /// <summary>
    /// LateUpdate is called once per frame after all Update calls.
    /// Handles camera movement and rotation depending on mode (free-look, lock-on, dialogue).
    /// </summary>
    private void LateUpdate()
    {
        if (mainCamera == null) return;

        // Only move rig with player when we're NOT in player-perspective focus
        if (target != null && !usePlayerPerspectiveFocus)
            transform.position = target.position;

        if (useDialogueFocus && isDialogueFocus && dialogueTarget != null)
        {
            HandleDialogueCamera();
            return;
        }

        if (target == null) return;

        if (lockOnManager != null && lockOnManager.IsLockedOn())
        {
            HandleLockOnCamera();
        }
        else
        {
            HandleFreeCamera();
        }
    }

    // ------------------- DIALOGUE CAMERA -------------------
    /// <summary>
    /// Handles camera movement and rotation during dialogue or cinematic sequences.
    /// Supports pan shots, hint shots, Mother Tree intros, and player-perspective focus.
    /// </summary>
    private void HandleDialogueCamera()
    {
        if (dialogueTarget == null || target == null) return;

        // Mother Tree first shot
        if (isMotherTreeSimpleIntro && enableMotherTreeSimpleIntro && motherTreeIntroTarget != null)
        {
            HandleMotherTreeSimpleIntroCamera();
            return;
        }

        // Mother Tree second shot
        if (isMotherTreeSecondShot && motherTreeSecondTarget != null)
        {
            HandleMotherTreeSecondShotCamera();
            return;
        }

        // Player-perspective focus
        if (usePlayerPerspectiveFocus)
        {
            if (mainCamera == null) return;

            mainCamera.position = playerPerspectiveCamPos;

            Vector3 focusPos = dialogueTarget.position + Vector3.up * 1.5f;
            Vector3 toTarget = focusPos - mainCamera.position;
            if (toTarget.sqrMagnitude < 0.0001f)
            {
                toTarget = mainCamera.forward;
            }

            Quaternion lookRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
            mainCamera.rotation = Quaternion.Slerp(
                mainCamera.rotation,
                lookRot,
                Time.deltaTime * panRotationLerpSpeed
            );

            Vector3 euler = mainCamera.rotation.eulerAngles;
            yaw = euler.y;
            float x = euler.x;
            if (x > 180f) x -= 360f;
            pitch = Mathf.Clamp(x, minPitch, maxPitch);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

            return;
        }

        // ----- Hint-style timed dialogue shot -----
        if (isHintDialogueShot)
        {
            if (hintShotActive)
            {
                hintShotElapsed += Time.deltaTime;

                if (hintMoveDuration <= 0f)
                {
                    mainCamera.position = hintTargetPos;
                    mainCamera.rotation = hintTargetRot;
                    hintShotActive = false;
                }
                else
                {
                    float t = Mathf.Clamp01(hintShotElapsed / hintMoveDuration);
                    float eased = t * t * (3f - 2f * t); // smoothstep

                    mainCamera.position = Vector3.Lerp(hintStartPos, hintTargetPos, eased);
                    mainCamera.rotation = Quaternion.Slerp(hintStartRot, hintTargetRot, eased);

                    if (t >= 1f - 0.0001f)
                    {
                        mainCamera.position = hintTargetPos;
                        mainCamera.rotation = hintTargetRot;
                        hintShotActive = false;
                    }
                }
            }
            else
            {
                // After reaching the target: hard lock, no drift
                mainCamera.position = hintTargetPos;
                mainCamera.rotation = hintTargetRot;
            }

            return;
        }

        if (isPanShot)
        {
            // Pan shot: camera on the far side of focus along player->target line.
            Vector3 playerPos = target.position;
            Vector3 focusPos = dialogueTarget.position + Vector3.up * panHeightOffset;

            Vector3 dir = focusPos - playerPos;
            float fullDist = dir.magnitude;
            if (fullDist < 0.001f) fullDist = 0.001f;
            dir /= fullDist;

            float fraction = Mathf.Clamp(panZoomMultiplier, 0.05f, 0.95f);
            float camDistFromFocus = Mathf.Clamp(fullDist * fraction, panMinDistance, panMaxDistance);

            Vector3 desiredPosition = focusPos - dir * camDistFromFocus;

            mainCamera.position = Vector3.SmoothDamp(
                mainCamera.position,
                desiredPosition,
                ref velocity,
                panPositionSmoothTime
            );

            Quaternion lookRot = Quaternion.LookRotation(focusPos - mainCamera.position, Vector3.up);
            mainCamera.rotation = Quaternion.Slerp(
                mainCamera.rotation,
                lookRot,
                Time.deltaTime * panRotationLerpSpeed
            );

            Vector3 rigDir = focusPos - playerPos;
            if (rigDir.sqrMagnitude > 0.0001f)
            {
                Quaternion rigRot = Quaternion.LookRotation(rigDir, Vector3.up);
                Vector3 euler = rigRot.eulerAngles;
                yaw = euler.y;
                float x = euler.x;
                if (x > 180f) x -= 360f;
                pitch = Mathf.Clamp(x, minPitch, maxPitch);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
        }
        else
        {
            // ----- Normal smoothed dialogue shot (non-hint) -----
            float playerYaw = target.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, playerYaw, 0f);

            float zoom = overrideDialogueZoom ? overrideDialogueZoomValue : dialogueZoom;
            Vector3 offsetWorld = yawRot * (dialogueOffset * zoom);

            Vector3 focusPoint = dialogueTarget.position;
            Vector3 desiredPosition = focusPoint + offsetWorld;

            mainCamera.position = Vector3.SmoothDamp(
                mainCamera.position,
                desiredPosition,
                ref velocity,
                positionSmoothTime
            );
            mainCamera.LookAt(focusPoint + Vector3.up * 1.5f);
        }
    }

    /// <summary>
    /// Handles the Mother Tree first shot cinematic (simple zoom + look-at).
    /// </summary>
    private void HandleMotherTreeSimpleIntroCamera()
    {
        if (motherTreeIntroTarget == null || mainCamera == null) return;

        Vector3 focusPos = motherTreeIntroTarget.position + Vector3.up * motherTreeLookAtHeightOffset;

        mainCamera.position = Vector3.SmoothDamp(
            mainCamera.position,
            motherTreeIntroTargetPos,
            ref motherTreeIntroVelocity,
            motherTreeIntroPositionSmoothTime
        );

        Quaternion lookRot = Quaternion.LookRotation(focusPos - mainCamera.position, Vector3.up);
        mainCamera.rotation = Quaternion.Slerp(
            mainCamera.rotation,
            lookRot,
            Time.deltaTime * motherTreeIntroRotationLerpSpeed
        );
    }

    /// <summary>
    /// Handles the Mother Tree second shot cinematic (zoom, overshoot, orbit).
    /// </summary>
    private void HandleMotherTreeSecondShotCamera()
    {
        if (motherTreeSecondTarget == null || mainCamera == null) return;

        Vector3 focusPos = motherTreeSecondTarget.position + Vector3.up * motherTreeSecondShotHeightOffset;

        if (motherTreeSecondPhase == MotherTreeSecondPhase.None)
            motherTreeSecondPhase = MotherTreeSecondPhase.ZoomIn;

        switch (motherTreeSecondPhase)
        {
            case MotherTreeSecondPhase.ZoomIn:
            {
                mainCamera.position = Vector3.SmoothDamp(
                    mainCamera.position,
                    motherTreeSecondZoomPos,
                    ref motherTreeSecondVelocity,
                    motherTreeSecondPositionSmoothTime
                );

                if (Vector3.Distance(mainCamera.position, motherTreeSecondZoomPos) < 0.25f)
                {
                    motherTreeSecondPhase = MotherTreeSecondPhase.Overshoot;
                    motherTreeSecondVelocity = Vector3.zero;
                }
                break;
            }

            case MotherTreeSecondPhase.Overshoot:
            {
                mainCamera.position = Vector3.SmoothDamp(
                    mainCamera.position,
                    motherTreeSecondOvershootPos,
                    ref motherTreeSecondVelocity,
                    motherTreeSecondPositionSmoothTime
                );

                if (Vector3.Distance(mainCamera.position, motherTreeSecondOvershootPos) < 0.25f)
                {
                    motherTreeSecondPhase = MotherTreeSecondPhase.Orbit;
                    motherTreeSecondVelocity = Vector3.zero;
                }
                break;
            }

            case MotherTreeSecondPhase.Orbit:
            {
                float step = motherTreeSecondOrbitSpeed * Time.deltaTime;
                float remaining = motherTreeSecondOrbitTotalAngle - motherTreeSecondOrbitAccumAngle;
                float deltaAngle = Mathf.Min(step, remaining);

                motherTreeSecondOrbitAccumAngle += deltaAngle;
                float angle = motherTreeSecondOrbitStartAngle + motherTreeSecondOrbitAccumAngle;
                float rad = angle * Mathf.Deg2Rad;

                Vector3 center = motherTreeSecondTarget.position;
                Vector3 orbitPos = new Vector3(
                    center.x + Mathf.Sin(rad) * motherTreeSecondOrbitRadius,
                    center.y + motherTreeSecondOrbitHeightOffset,
                    center.z + Mathf.Cos(rad) * motherTreeSecondOrbitRadius
                );

                mainCamera.position = orbitPos;
                break;
            }
        }

        Quaternion lookRot2 = Quaternion.LookRotation(focusPos - mainCamera.position, Vector3.up);
        mainCamera.rotation = Quaternion.Slerp(
            mainCamera.rotation,
            lookRot2,
            Time.deltaTime * motherTreeSecondRotationLerpSpeed
        );

        if (target != null)
        {
            Vector3 rigDir = focusPos - target.position;
            if (rigDir.sqrMagnitude > 0.0001f)
            {
                Quaternion rigRot = Quaternion.LookRotation(rigDir, Vector3.up);
                Vector3 euler = rigRot.eulerAngles;
                yaw = euler.y;
                float x = euler.x;
                if (x > 180f) x -= 360f;
                pitch = Mathf.Clamp(x, minPitch, maxPitch);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
        }
    }

    // ------------------- FREE CAMERA -------------------
    /// <summary>
    /// Handles free-look camera movement and rotation with smoothing and auto-alignment.
    /// </summary>
    private void HandleFreeCamera()
    {
        Vector2 lookInput = inputActions.Player.Look.ReadValue<Vector2>();

        if (lookInput.sqrMagnitude > 0.01f)
        {
            yaw += lookInput.x * cameraSensitivity * Time.deltaTime;
            pitch -= lookInput.y * cameraSensitivity * Time.deltaTime;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
        else
        {
            Rigidbody rb = target.GetComponent<Rigidbody>();
            Vector3 forward = rb.linearVelocity;
            forward.y = 0;

            if (forward.sqrMagnitude > 0.1f)
            {
                float targetYaw = Quaternion.LookRotation(forward).eulerAngles.y;
                yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawSmoothVelocity, rotationSmoothTime);
            }
        }

        Quaternion targetRot = Quaternion.Euler(pitch, yaw, 0);
        transform.rotation = targetRot;

        Vector3 desiredPosition = target.position + transform.rotation * cameraOffset;
        mainCamera.position = Vector3.SmoothDamp(mainCamera.position, desiredPosition, ref velocity, positionSmoothTime);
    }

    // ------------------- LOCK-ON CAMERA -------------------
    /// <summary>
    /// Handles camera rotation and positioning when locked onto a target.
    /// </summary>
    private void HandleLockOnCamera()
    {
        Transform lockTarget = lockOnManager.CurrentTarget;
        if (lockTarget == null) return;

        Vector3 dir = lockTarget.position - target.position;
        dir.Normalize();

        Quaternion lookRot = Quaternion.LookRotation(dir);
        Vector3 euler = lookRot.eulerAngles;

        yaw = euler.y;
        pitch = euler.x;

        if (pitch > 180f) pitch -= 360f;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Quaternion targetRot = Quaternion.Euler(pitch, yaw, 0);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, lockOnCameraSpeed * Time.deltaTime);

        Vector3 desiredPosition = target.position + transform.rotation * cameraOffset;
        mainCamera.position = Vector3.SmoothDamp(mainCamera.position, desiredPosition, ref velocity, positionSmoothTime);
    }

    /// <summary>
    /// Exits lock-on mode and restores camera rotation to free-look.
    /// </summary>
    void ExitLockOn()
    {
        if (lockOnManager.CurrentTarget != null)
        {
            Vector3 euler = transform.rotation.eulerAngles;
            yaw = euler.y;
            pitch = euler.x;
        }
    }

    // ------------------- PUBLIC DIALOGUE API -------------------

    /// <summary>
    /// Sets the camera to focus on a dialogue target.
    /// Can optionally allow pan-shot branch or timed hint shot.
    /// </summary>
    public void SetDialogueFocus(Transform targetTransform, bool allowPanShot = true)
    {
        if (targetTransform == null)
        {
            Debug.LogWarning($"[CameraFollow] SetDialogueFocus called with NULL target on '{name}'.");
            return;
        }

        if (!useDialogueFocus)
        {
            Debug.LogWarning($"[CameraFollow] SetDialogueFocus called but useDialogueFocus is FALSE on '{name}'. Enabling anyway.");
            useDialogueFocus = true;
        }

        // Clear Mother Tree specials and player-perspective on generic focus
        isMotherTreeSimpleIntro = false;
        motherTreeIntroTarget = null;
        motherTreeIntroVelocity = Vector3.zero;

        isMotherTreeSecondShot = false;
        motherTreeSecondTarget = null;
        motherTreeSecondVelocity = Vector3.zero;
        motherTreeSecondPhase = MotherTreeSecondPhase.None;
        motherTreeSecondOrbitAccumAngle = 0f;

        usePlayerPerspectiveFocus = false;

        if (!isDialogueFocus && mainCamera != null)
        {
            hasSavedState = true;
            savedCamPos  = mainCamera.position;
            savedCamRot  = mainCamera.rotation;
            savedRigRot  = transform.rotation;
            savedYaw     = yaw;
            savedPitch   = pitch;

            primaryDialogueTarget = targetTransform;
            isPanShot = false;
        }
        else
        {
            if (allowPanShot && primaryDialogueTarget != null && targetTransform != primaryDialogueTarget)
            {
                isPanShot = true;
            }
            else
            {
                isPanShot = false;
            }
        }

        dialogueTarget = targetTransform;
        isDialogueFocus = true;

        // Hint-style shot setup (used by timed hint sequence)
        if (!allowPanShot)
        {
            isHintDialogueShot = true;

            float playerYaw = target != null ? target.eulerAngles.y : transform.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, playerYaw, 0f);

            float zoom = overrideDialogueZoom ? overrideDialogueZoomValue : dialogueZoom;
            Vector3 offsetWorld = yawRot * (dialogueOffset * zoom);

            Vector3 focusPoint = targetTransform.position;
            Vector3 lookPoint  = focusPoint + Vector3.up * 1.5f;

            hintTargetPos = focusPoint + offsetWorld;

            Vector3 lookDir = lookPoint - hintTargetPos;
            if (lookDir.sqrMagnitude < 0.0001f)
                lookDir = targetTransform.forward;

            hintTargetRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);

            if (mainCamera != null)
            {
                hintStartPos = mainCamera.position;
                hintStartRot = mainCamera.rotation;
            }
            else
            {
                hintStartPos = hintTargetPos;
                hintStartRot = hintTargetRot;
            }

            hintShotElapsed = 0f;
            hintShotActive  = true;
        }
        else
        {
            isHintDialogueShot = false;
            hintShotActive  = false;
            hintShotElapsed = 0f;
        }

        Debug.Log($"[CameraFollow] Dialogue focus ENABLED on '{name}', target='{dialogueTarget.name}', panShot={isPanShot}, hintShot={hintShotActive}, hintMode={isHintDialogueShot}.");
    }

    /// <summary>
    /// Sets dialogue focus without zooming the camera back.
    /// </summary>
    public void SetDialogueFocusNoZoom(Transform targetTransform)
    {
        overrideDialogueZoom = true;
        overrideDialogueZoomValue = 1f;
        SetDialogueFocus(targetTransform);
    }

    /// <summary>
    /// Sets a player-perspective camera focus.
    /// Camera position stays fixed while rotating to look at the target.
    /// </summary>
    public void SetPlayerPerspectiveFocus(Transform targetTransform)
    {
        if (targetTransform == null)
        {
            Debug.LogWarning($"[CameraFollow] SetPlayerPerspectiveFocus called with NULL target on '{name}'.");
            return;
        }

        if (!useDialogueFocus)
        {
            Debug.LogWarning($"[CameraFollow] SetPlayerPerspectiveFocus called but useDialogueFocus is FALSE on '{name}'. Enabling anyway.");
            useDialogueFocus = true;
        }

        if (mainCamera == null)
        {
            Debug.LogError("[CameraFollow] SetPlayerPerspectiveFocus called but mainCamera is NULL.");
            return;
        }

        if (!isDialogueFocus)
        {
            hasSavedState = true;
            savedCamPos  = mainCamera.position;
            savedCamRot  = mainCamera.rotation;
            savedRigRot  = transform.rotation;
            savedYaw     = yaw;
            savedPitch   = pitch;
        }

        // Reset smoothing state to avoid residual drift/jitter
        velocity = Vector3.zero;
        yawSmoothVelocity = 0f;
        motherTreeIntroVelocity = Vector3.zero;
        motherTreeSecondVelocity = Vector3.zero;

        // Disable other special modes
        isMotherTreeSimpleIntro = false;
        motherTreeIntroTarget = null;
        motherTreeIntroVelocity = Vector3.zero;

        isMotherTreeSecondShot = false;
        motherTreeSecondTarget = null;
        motherTreeSecondVelocity = Vector3.zero;
        motherTreeSecondPhase = MotherTreeSecondPhase.None;
        motherTreeSecondOrbitAccumAngle = 0f;

        overrideDialogueZoom = false;

        dialogueTarget = targetTransform;
        primaryDialogueTarget = targetTransform;
        isDialogueFocus = true;
        isPanShot = false;

        usePlayerPerspectiveFocus = true;
        playerPerspectiveCamPos = mainCamera.position;

        // Ensure hint shot is off
        isHintDialogueShot = false;
        hintShotActive  = false;
        hintShotElapsed = 0f;

        Debug.Log($"[CameraFollow] Player-perspective focus ENABLED on '{name}', fixedCamPos={playerPerspectiveCamPos}, target='{dialogueTarget.name}'.");
    }

    /// <summary>
    /// Hard-freezes the camera at its current world position and rotates it once to look at targetTransform,
    /// then disables this component so no further camera logic can introduce jitter during the shot.
    /// Use this for the Mother Tree intro player-perspective shot.
    /// </summary>
    public void SetPlayerPerspectiveFreeze(Transform targetTransform)
    {
        if (targetTransform == null)
        {
            Debug.LogWarning($"[CameraFollow] SetPlayerPerspectiveFreeze called with NULL target on '{name}'.");
            return;
        }

        if (mainCamera == null)
        {
            Debug.LogError("[CameraFollow] SetPlayerPerspectiveFreeze called but mainCamera is NULL.");
            return;
        }

        // Save state so ClearDialogueFocus can restore us later
        if (!isDialogueFocus)
        {
            hasSavedState = true;
            savedCamPos  = mainCamera.position;
            savedCamRot  = mainCamera.rotation;
            savedRigRot  = transform.rotation;
            savedYaw     = yaw;
            savedPitch   = pitch;
        }

        // Compute one-time look rotation from current camera position toward target
        Vector3 focusPos = targetTransform.position + Vector3.up * 1.5f;
        Vector3 toTarget = focusPos - mainCamera.position;
        if (toTarget.sqrMagnitude < 0.0001f)
            toTarget = mainCamera.forward;

        Quaternion lookRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
        mainCamera.rotation = lookRot;

        // Mark minimal dialogue state so ClearDialogueFocus knows what to do
        dialogueTarget        = targetTransform;
        primaryDialogueTarget = targetTransform;
        isDialogueFocus       = true;
        isPanShot             = false;
        usePlayerPerspectiveFocus = false;    // we are NOT using the dynamic PP branch here

        // Completely freeze CameraFollow logic; camera stays at this pos/rot
        enabled = false;

        Debug.Log(
            $"[CameraFollow] Player-perspective FREEZE enabled on '{name}', " +
            $"camPos={mainCamera.position}, target='{dialogueTarget.name}'."
        );
    }

    // ------------------- PUBLIC MOTHER TREE INTRO API -------------------

    /// <summary>
    /// Sets up the Mother Tree simple intro shot (first cinematic shot).
    /// </summary>
    public void SetMotherTreeSimpleIntro(Transform targetTransform)
    {
        if (targetTransform == null)
        {
            Debug.LogWarning($"[CameraFollow] SetMotherTreeSimpleIntro called with NULL target on '{name}'.");
            return;
        }

        if (!enableMotherTreeSimpleIntro)
        {
            Debug.LogWarning($"[CameraFollow] SetMotherTreeSimpleIntro called but enableMotherTreeSimpleIntro is FALSE on '{name}'. Enabling anyway.");
            enableMotherTreeSimpleIntro = true;
        }

        if (!useDialogueFocus)
        {
            Debug.LogWarning($"[CameraFollow] SetMotherTreeSimpleIntro called but useDialogueFocus is FALSE on '{name}'. Enabling anyway.");
            useDialogueFocus = true;
        }

        if (mainCamera == null)
        {
            Debug.LogError("[CameraFollow] SetMotherTreeSimpleIntro called but mainCamera is NULL.");
            return;
        }

        // Clear player-perspective and hint-shot mode
        usePlayerPerspectiveFocus = false;
        isHintDialogueShot = false;
        hintShotActive  = false;
        hintShotElapsed = 0f;

        if (!isDialogueFocus)
        {
            hasSavedState = true;
            savedCamPos  = mainCamera.position;
            savedCamRot  = mainCamera.rotation;
            savedRigRot  = transform.rotation;
            savedYaw     = yaw;
            savedPitch   = pitch;
        }

        motherTreeIntroStartCamPos = mainCamera.position;

        Vector3 focusPos = targetTransform.position + Vector3.up * motherTreeLookAtHeightOffset;
        Vector3 startToFocus = focusPos - motherTreeIntroStartCamPos;

        float frac = Mathf.Clamp01(motherTreeZoomFraction);
        motherTreeIntroTargetPos = motherTreeIntroStartCamPos + startToFocus * frac;

        motherTreeIntroTarget = targetTransform;
        motherTreeIntroVelocity = Vector3.zero;

        dialogueTarget = targetTransform;
        primaryDialogueTarget = targetTransform;
        isDialogueFocus = true;

        isPanShot = false;
        isMotherTreeSimpleIntro = true;
        isMotherTreeSecondShot = false;

        Debug.Log($"[CameraFollow] Mother Tree SIMPLE intro enabled on '{name}', target='{dialogueTarget.name}', zoomFraction={motherTreeZoomFraction}.");
    }

    /// <summary>
    /// Sets up the Mother Tree second shot (zoom + overshoot + orbit cinematic).
    /// </summary>
    public void SetMotherTreeSecondShot(Transform targetTransform)
    {
        if (targetTransform == null)
        {
            Debug.LogWarning($"[CameraFollow] SetMotherTreeSecondShot called with NULL target on '{name}'.");
            return;
        }

        if (!useDialogueFocus)
        {
            Debug.LogWarning($"[CameraFollow] SetMotherTreeSecondShot called but useDialogueFocus is FALSE on '{name}'. Enabling anyway.");
            useDialogueFocus = true;
        }

        if (mainCamera == null)
        {
            Debug.LogError("[CameraFollow] SetMotherTreeSecondShot called but mainCamera is NULL.");
            return;
        }

        // Clear player-perspective and hint-shot modes
        usePlayerPerspectiveFocus = false;
        isHintDialogueShot = false;
        hintShotActive  = false;
        hintShotElapsed = 0f;

        Vector3 camPosBeforeSecond = mainCamera.position;
        Debug.Log($"[CameraFollow] SetMotherTreeSecondShot ENTER currentCamPos={camPosBeforeSecond}");

        if (!isDialogueFocus)
        {
            hasSavedState = true;
            savedCamPos  = mainCamera.position;
            savedCamRot  = mainCamera.rotation;
            savedRigRot  = transform.rotation;
            savedYaw     = yaw;
            savedPitch   = pitch;
        }

        dialogueTarget = targetTransform;
        motherTreeSecondTarget = targetTransform;
        motherTreeSecondVelocity = Vector3.zero;

        Vector3 firstFocusWorld;
        Vector3 firstFocusLook;
        if (motherTreeIntroTarget != null)
        {
            firstFocusWorld = motherTreeIntroTarget.position;
            firstFocusLook  = motherTreeIntroTarget.position + Vector3.up * motherTreeLookAtHeightOffset;
        }
        else
        {
            firstFocusWorld = motherTreeSecondTarget.position;
            firstFocusLook  = motherTreeSecondTarget.position + Vector3.up * motherTreeSecondShotHeightOffset;
        }

        Vector3 secondFocusPos = motherTreeSecondTarget.position + Vector3.up * motherTreeSecondShotHeightOffset;

        Debug.Log($"[CameraFollow] SetMotherTreeSecondShot ORIGIN firstFocusWorld={firstFocusWorld}, firstFocusLook={firstFocusLook}, secondFocusPos={secondFocusPos}");

        motherTreeSecondStartPos = camPosBeforeSecond;

        Vector3 toFirst = firstFocusLook - camPosBeforeSecond;
        Vector3 dirToFirstNorm;
        bool canMirrorAngle = toFirst.sqrMagnitude > 0.0001f;

        if (canMirrorAngle)
        {
            dirToFirstNorm = toFirst.normalized;

            Vector3 dirDown = new Vector3(
                dirToFirstNorm.x,
                -dirToFirstNorm.y * motherTreeSecondDownAngleMultiplier,
                dirToFirstNorm.z
            );
            dirDown = dirDown.normalized;

            float distToFirst = toFirst.magnitude;
            float mirroredZoomDist = Mathf.Clamp(
                distToFirst,
                motherTreeSecondZoomMin,
                motherTreeSecondZoomMax
            );

            motherTreeSecondZoomPos = secondFocusPos - dirDown * mirroredZoomDist;
            motherTreeSecondZoomPos += Vector3.up * motherTreeSecondZoomExtraHeight;

            Debug.Log(
                $"[CameraFollow] SetMotherTreeSecondShot MIRROR_ANGLE dirToFirst={dirToFirstNorm}, dirDown={dirDown}, " +
                $"distToFirst={distToFirst}, zoomPos={motherTreeSecondZoomPos}"
            );
        }

        Vector3 firstToSecond = secondFocusPos - firstFocusWorld;
        float baseDist = firstToSecond.magnitude;
        Vector3 pathDir;

        if (baseDist < 0.001f)
        {
            pathDir = mainCamera.transform.forward;
            baseDist = 1f;
            Debug.LogWarning("[CameraFollow] SetMotherTreeSecondShot: baseDist < 0.001, using camera.forward as pathDir.");
        }
        else
        {
            pathDir = firstToSecond / baseDist;
        }

        if (!canMirrorAngle)
        {
            float zoomDistFallback = Mathf.Clamp(
                baseDist * Mathf.Clamp01(motherTreeSecondZoomFraction),
                motherTreeSecondZoomMin,
                motherTreeSecondZoomMax
            );
            motherTreeSecondZoomPos = secondFocusPos - pathDir * zoomDistFallback;
            motherTreeSecondZoomPos += Vector3.up * motherTreeSecondZoomExtraHeight;

            Debug.Log($"[CameraFollow] SetMotherTreeSecondShot FALLBACK_ZOOM zoomPos={motherTreeSecondZoomPos}");
        }

        float frac2 = Mathf.Clamp01(motherTreeSecondOvershootFraction);
        float overshootBase = baseDist * frac2;
        float overshoot = Mathf.Clamp(overshootBase, motherTreeSecondOvershootMin, motherTreeSecondOvershootMax);

        motherTreeSecondOvershootPos = secondFocusPos + pathDir * overshoot;

        Vector3 fromCenter = motherTreeSecondOvershootPos - motherTreeSecondTarget.position;
        motherTreeSecondOrbitRadius = fromCenter.magnitude;
        if (motherTreeSecondOrbitRadius < 0.1f)
            motherTreeSecondOrbitRadius = 0.1f;

        motherTreeSecondOrbitStartAngle = Mathf.Atan2(fromCenter.x, fromCenter.z) * Mathf.Rad2Deg;
        motherTreeSecondOrbitAccumAngle = 0f;

        if (target != null)
        {
            Vector3 rigDir = secondFocusPos - target.position;
            if (rigDir.sqrMagnitude > 0.0001f)
            {
                Quaternion rigRot = Quaternion.LookRotation(rigDir, Vector3.up);
                Vector3 euler = rigRot.eulerAngles;
                yaw = euler.y;
                float x = euler.x;
                if (x > 180f) x -= 360f;
                pitch = Mathf.Clamp(x, minPitch, maxPitch);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
        }

        isDialogueFocus = true;
        primaryDialogueTarget = primaryDialogueTarget ?? dialogueTarget;

        isPanShot = false;
        isMotherTreeSimpleIntro = false;
        isMotherTreeSecondShot = true;
        motherTreeSecondPhase = MotherTreeSecondPhase.ZoomIn;

        Debug.Log(
            $"[CameraFollow] Mother Tree SECOND shot enabled on '{name}', " +
            $"startPos={motherTreeSecondStartPos}, firstFocusWorld={firstFocusWorld}, secondFocus={secondFocusPos}, " +
            $"zoomPos={motherTreeSecondZoomPos}, overshootPos={motherTreeSecondOvershootPos}, overshoot={overshoot}, " +
            $"orbitRadius={motherTreeSecondOrbitRadius}."
        );
    }

    /// <summary>
    /// Clears dialogue/cinematic camera focus and restores previous camera state.
    /// </summary>
    public void ClearDialogueFocus()
    {
        Debug.Log($"[CameraFollow] Dialogue focus CLEARED on '{name}'.");

        dialogueTarget = null;
        primaryDialogueTarget = null;
        isDialogueFocus = false;
        isPanShot = false;

        // Reset overrides and special modes
        overrideDialogueZoom = false;
        overrideDialogueZoomValue = 1f;

        usePlayerPerspectiveFocus = false;
        playerPerspectiveCamPos = Vector3.zero;

        isMotherTreeSimpleIntro = false;
        motherTreeIntroTarget = null;
        motherTreeIntroVelocity = Vector3.zero;

        isMotherTreeSecondShot = false;
        motherTreeSecondTarget = null;
        motherTreeSecondVelocity = Vector3.zero;
        motherTreeSecondPhase = MotherTreeSecondPhase.None;
        motherTreeSecondOrbitAccumAngle = 0f;

        // Clear hint-shot state
        isHintDialogueShot = false;
        hintShotActive  = false;
        hintShotElapsed = 0f;

        if (hasSavedState && mainCamera != null && target != null)
        {
            hasSavedState = false;

            yaw   = savedYaw;
            pitch = savedPitch;

            transform.rotation = savedRigRot;
            mainCamera.position = savedCamPos;
            mainCamera.rotation = savedCamRot;

            velocity = Vector3.zero;
            motherTreeIntroVelocity = Vector3.zero;
            motherTreeSecondVelocity = Vector3.zero;
        }
        else if (target != null && mainCamera != null)
        {
            transform.position = target.position;
            Vector3 desired = target.position + transform.rotation * cameraOffset;
            mainCamera.position = desired;
        }
    }
}
