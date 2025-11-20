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

    // --- Dialogue Focus ---
    [Header("Dialogue Focus")]
    [Tooltip("Enable special camera behavior when a dialogue is active.")]
    public bool useDialogueFocus = true;

    [Tooltip("Base camera offset relative to the interactable during dialogue.")]
    public Vector3 dialogueOffset = new Vector3(0f, 4f, -10f);

    [Tooltip("Multiplier for dialogueOffset in normal dialogue. >1 = further back, <1 = closer.")]
    public float dialogueZoom = 1.4f;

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

    [Tooltip("Rotation lerp speed for pan shots.")]
    public float panRotationLerpSpeed = 3f;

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
        // Set default camera orientation
        yaw = 270f; // default Y rotation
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

        // Always keep rig at player position, even during dialogue
        if (target != null)
            transform.position = target.position;

        // Dialogue focus overrides all normal behavior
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

        if (isPanShot)
        {
            // === PAN SHOT: move camera along player→target line, from the player's side, and zoom in ===
            Vector3 playerPos = target.position;
            Vector3 focusPos = dialogueTarget.position + Vector3.up * panHeightOffset;

            Vector3 dir = focusPos - playerPos;
            float fullDist = dir.magnitude;
            if (fullDist < 0.001f) fullDist = 0.001f;
            dir /= fullDist; // normalize

            // Interpret panZoomMultiplier as fraction of full distance from focus.
            // Larger fraction => further from the target (less zoom).
            float fraction = Mathf.Clamp(panZoomMultiplier, 0.05f, 0.95f);
            float camDistFromFocus = Mathf.Clamp(fullDist * fraction, panMinDistance, panMaxDistance);

            // Camera stays on the line between player and target, on the player's side
            Vector3 desiredPosition = focusPos - dir * camDistFromFocus;

            // Slower smoothing specifically for pan shots
            mainCamera.position = Vector3.SmoothDamp(
                mainCamera.position,
                desiredPosition,
                ref velocity,
                panPositionSmoothTime
            );

            // Rotate camera to look at the focus, but ease the rotation too
            Quaternion lookRot = Quaternion.LookRotation(focusPos - mainCamera.position, Vector3.up);
            mainCamera.rotation = Quaternion.Slerp(
                mainCamera.rotation,
                lookRot,
                Time.deltaTime * panRotationLerpSpeed
            );

            // Keep rig yaw/pitch roughly aligned with this look so exiting feels natural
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
            // === NORMAL DIALOGUE: "better dialog target focus" version ===
            float playerYaw = target.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, playerYaw, 0f);

            float zoom = dialogueZoom;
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

    // ------------------- FREE CAMERA -------------------
    private void HandleFreeCamera()
    {
        Vector2 lookInput = inputActions.Player.Look.ReadValue<Vector2>();

        // --- Manual Look ---
        if (lookInput.sqrMagnitude > 0.01f)
        {
            yaw += lookInput.x * cameraSensitivity * Time.deltaTime;
            pitch -= lookInput.y * cameraSensitivity * Time.deltaTime;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }
        // --- Auto-align behind player ---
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

        // Apply rotation to camera rig
        Quaternion targetRot = Quaternion.Euler(pitch, yaw, 0);
        transform.rotation = targetRot;

        // Smooth position with offset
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

    // ------------------- PUBLIC DIALOGUE API -------------------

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

        // First time entering dialogue focus
        if (!isDialogueFocus && mainCamera != null)
        {
            hasSavedState = true;
            savedCamPos  = mainCamera.position;
            savedCamRot  = mainCamera.rotation;
            savedRigRot  = transform.rotation;
            savedYaw     = yaw;
            savedPitch   = pitch;

            primaryDialogueTarget = targetTransform; // this is the main NPC
            isPanShot = false;
        }
        else
        {
            // Already in dialogue: this is likely a pan to cameraPanTargetOverride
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

    public void ClearDialogueFocus()
    {
        Debug.Log($"[CameraFollow] Dialogue focus CLEARED on '{name}'.");

        dialogueTarget = null;
        primaryDialogueTarget = null;
        isDialogueFocus = false;
        isPanShot = false;

        // Restore EXACT previous state if we saved one
        if (hasSavedState && mainCamera != null && target != null)
        {
            hasSavedState = false;

            yaw   = savedYaw;
            pitch = savedPitch;

            transform.rotation = savedRigRot;
            mainCamera.position = savedCamPos;
            mainCamera.rotation = savedCamRot;

            velocity = Vector3.zero;
        }
        else if (target != null && mainCamera != null)
        {
            // Fallback: snap to regular follow offset
            transform.position = target.position;
            Vector3 desired = target.position + transform.rotation * cameraOffset;
            mainCamera.position = desired;
        }
    }
}
