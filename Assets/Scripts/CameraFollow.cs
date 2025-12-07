using Unity.VisualScripting;
using UnityEngine;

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

    // --- Mother Tree intro (SECOND SHOT – panorama) ---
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
    private Vector3 motherTreeSecondZoomPos;      // where we zoom to (in front/above second target)
    private Vector3 motherTreeSecondOvershootPos; // where we overshoot past second target
    private Vector3 motherTreeSecondStartPos;     // starting cam pos for second shot (for logs)

    // Orbit state
    private float motherTreeSecondOrbitRadius;
    private float motherTreeSecondOrbitStartAngle;   // starting angle in XZ plane
    private float motherTreeSecondOrbitAccumAngle;   // accumulated orbit angle

    private Transform dialogueTarget;
    private Transform primaryDialogueTarget; // first focus of this dialogue (the NPC)
    private bool isDialogueFocus = false;
    private bool isPanShot = false;

    // Saved state so we can restore EXACTLY after dialogue
    private bool hasSavedState = false;
    private Vector3 savedCamPos;
    private Quaternion savedCamRot;
    private Quaternion savedRigRot;
    private float savedYaw;
    private float savedPitch;

    private void Awake()
    {
        inputActions = new InputActions();
        Debug.Log($"[CameraFollow] Awake on '{name}'. target={(target ? target.name : "null")}, mainCamera={(mainCamera ? mainCamera.name : "null")}");
    }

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

    private void OnEnable()
    {
        inputActions.Player.Look.Enable();
        Debug.Log($"[CameraFollow] OnEnable on '{name}'.");
    }

    private void OnDisable()
    {
        inputActions.Player.Look.Disable();
        Debug.Log($"[CameraFollow] OnDisable on '{name}'.");
    }

    private void LateUpdate()
    {
        if (mainCamera == null) return;

        if (target != null)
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

        // Player-perspective focus: keep camera position exactly where it was, just rotate to look at target.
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

            // Keep rig roughly aligned with camera so restoring to gameplay is clean
            Vector3 euler = mainCamera.rotation.eulerAngles;
            yaw = euler.y;
            float x = euler.x;
            if (x > 180f) x -= 360f;
            pitch = Mathf.Clamp(x, minPitch, maxPitch);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

            return;
        }

        if (isPanShot)
        {
            // Generic NPC pan (still uses player->target line)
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
            // Generic dialogue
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

    private void HandleMotherTreeSecondShotCamera()
    {
        if (motherTreeSecondTarget == null || mainCamera == null) return;

        // Focus point for look direction (second target)
        Vector3 focusPos = motherTreeSecondTarget.position + Vector3.up * motherTreeSecondShotHeightOffset;

        if (motherTreeSecondPhase == MotherTreeSecondPhase.None)
            motherTreeSecondPhase = MotherTreeSecondPhase.ZoomIn;

        switch (motherTreeSecondPhase)
        {
            case MotherTreeSecondPhase.ZoomIn:
            {
                // Move from current camera position toward zoom position (in front/above second target)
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
                // Move past the second target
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
                // Orbit around the second focus, always looking at it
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

                // Once orbit is complete, optionally stop
                if (motherTreeSecondOrbitAccumAngle >= motherTreeSecondOrbitTotalAngle - 0.01f)
                {
                    // motherTreeSecondPhase = MotherTreeSecondPhase.None;
                }
                break;
            }
        }

        // Rotate camera to look at the second focus point
        Quaternion lookRot2 = Quaternion.LookRotation(focusPos - mainCamera.position, Vector3.up);
        mainCamera.rotation = Quaternion.Slerp(
            mainCamera.rotation,
            lookRot2,
            Time.deltaTime * motherTreeSecondRotationLerpSpeed
        );

        // Keep rig aligned so returning to gameplay camera is clean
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

    void ExitLockOn()
    {
        if (lockOnManager.CurrentTarget != null)
        {
            Vector3 euler = transform.rotation.eulerAngles;
            yaw = euler.y;
            pitch = euler.x;
        }
    }

    // ------------------- PUBLIC DIALOGUE API (generic NPCs) -------------------

    public void SetDialogueFocus(Transform targetTransform)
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
            if (primaryDialogueTarget != null && targetTransform != primaryDialogueTarget)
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

        Debug.Log($"[CameraFollow] Dialogue focus ENABLED on '{name}', target='{dialogueTarget.name}', panShot={isPanShot}.");
    }

    public void SetDialogueFocusNoZoom(Transform targetTransform)
    {
        overrideDialogueZoom = true;
        overrideDialogueZoomValue = 1f;
        SetDialogueFocus(targetTransform);
    }

    // Player-perspective focus: freeze camera position, only rotate to look at target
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

        // Save current state once for later restore
        if (!isDialogueFocus)
        {
            hasSavedState = true;
            savedCamPos  = mainCamera.position;
            savedCamRot  = mainCamera.rotation;
            savedRigRot  = transform.rotation;
            savedYaw     = yaw;
            savedPitch   = pitch;
        }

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

        Debug.Log($"[CameraFollow] Player-perspective focus ENABLED on '{name}', fixedCamPos={playerPerspectiveCamPos}, target='{dialogueTarget.name}'.");
    }

    // ------------------- PUBLIC MOTHER TREE INTRO API -------------------

    // First Mother Tree shot: simple look-at + small zoom from current camera position.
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

        // Clear player-perspective mode
        usePlayerPerspectiveFocus = false;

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

    // Second Mother Tree shot: continuous from current camera position,
    // zoom above 2nd target with mirrored (and steeper) look-down angle,
    // then overshoot + orbit for panorama.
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

        // Clear player-perspective mode
        usePlayerPerspectiveFocus = false;

        Vector3 camPosBeforeSecond = mainCamera.position;
        Debug.Log($"[CameraFollow] SetMotherTreeSecondShot ENTER currentCamPos={camPosBeforeSecond}");

        // Save state if not already in dialogue focus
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

        // ORIGIN for PATH logic: EXACT coords of FIRST FOCUS TARGET (if available)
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

        // SECOND focus point (used for look direction)
        Vector3 secondFocusPos = motherTreeSecondTarget.position + Vector3.up * motherTreeSecondShotHeightOffset;

        Debug.Log($"[CameraFollow] SetMotherTreeSecondShot ORIGIN firstFocusWorld={firstFocusWorld}, firstFocusLook={firstFocusLook}, secondFocusPos={secondFocusPos}");

        // CONTINUOUS: start at current camera position
        motherTreeSecondStartPos = camPosBeforeSecond;

        // --- Mirrored & steeper look-down angle for zoom position ---
        Vector3 toFirst = firstFocusLook - camPosBeforeSecond;
        Vector3 dirToFirstNorm;
        bool canMirrorAngle = toFirst.sqrMagnitude > 0.0001f;

        if (canMirrorAngle)
        {
            dirToFirstNorm = toFirst.normalized;

            // Mirror vertical + exaggerate for steeper down angle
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

        // --- Path axis and overshoot use FIRST->SECOND line ---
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

        // Fallback zoom if we couldn't mirror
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

        // Overshoot: past second focus along pathDir
        float frac2 = Mathf.Clamp01(motherTreeSecondOvershootFraction);
        float overshootBase = baseDist * frac2;
        float overshoot = Mathf.Clamp(overshootBase, motherTreeSecondOvershootMin, motherTreeSecondOvershootMax);

        motherTreeSecondOvershootPos = secondFocusPos + pathDir * overshoot;

        // Orbit setup
        Vector3 fromCenter = motherTreeSecondOvershootPos - motherTreeSecondTarget.position;
        motherTreeSecondOrbitRadius = fromCenter.magnitude;
        if (motherTreeSecondOrbitRadius < 0.1f)
            motherTreeSecondOrbitRadius = 0.1f;

        motherTreeSecondOrbitStartAngle = Mathf.Atan2(fromCenter.x, fromCenter.z) * Mathf.Rad2Deg;
        motherTreeSecondOrbitAccumAngle = 0f;

        // Align rig yaw/pitch roughly to focus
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
