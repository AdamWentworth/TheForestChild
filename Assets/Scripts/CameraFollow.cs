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

    private void Start()
    {
        // Set default camera orientation
        yaw = 270f; // default Y rotation
        pitch = Mathf.Clamp(0f, minPitch, maxPitch); // or whatever starting pitch you want

        // Apply it to the rig immediately
        transform.rotation = Quaternion.Euler(pitch, yaw, 0);

        // Optional: place the camera at the correct offset right away
        if (target != null && mainCamera != null)
        {
            Vector3 desiredPosition = target.position + transform.rotation * cameraOffset;
            mainCamera.position = desiredPosition;
        }
    }

    private void Awake()
    {
        inputActions = new InputActions();
    }

    private void OnEnable()
    {
        inputActions.Player.Look.Enable();
    }

    private void OnDisable()
    {
        inputActions.Player.Look.Disable();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        transform.position = target.position;

        if (lockOnManager != null && lockOnManager.IsLockedOn())
        {
            HandleLockOnCamera();
        }
        else
        {
            HandleFreeCamera();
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
       
        //New
        Vector3 desiredPosition = target.position + transform.rotation * cameraOffset;
        

        mainCamera.position = Vector3.SmoothDamp(mainCamera.position, desiredPosition, ref velocity, positionSmoothTime);

        /*
        // --- Apply rotation to CameraRig ---
        transform.rotation = Quaternion.Euler(pitch, yaw, 0);

        // --- Smooth camera position with offset ---
        Vector3 desiredPosition = target.position + transform.rotation * cameraOffset;
        mainCamera.position = Vector3.SmoothDamp(mainCamera.position, desiredPosition, ref velocity, positionSmoothTime);

        // Look at player with height offset
        mainCamera.LookAt(target.position + Vector3.up * 1.5f);
        */
    }

    // ------------------- LOCK-ON CAMERA -------------------
    private void HandleLockOnCamera()
    {
        // Get the lock-on target
        Transform lockTarget = lockOnManager.CurrentTarget;
        if (lockTarget == null) return;

        // --- Calculate direction from player to target ---
        Vector3 dir = lockTarget.position - target.position;
        dir.Normalize();

        // --- Convert direction into yaw/pitch angles ---
        Quaternion lookRot = Quaternion.LookRotation(dir);
       
        Vector3 euler = lookRot.eulerAngles;

        yaw = euler.y;
        pitch = euler.x;

        // Normalize pitch range (-180 to 180) so clamp works
        if (pitch > 180f) pitch -= 360f;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        // Smooth rotate rig
        Quaternion targetRot = Quaternion.Euler(pitch, yaw, 0);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, lockOnCameraSpeed * Time.deltaTime);

        // Keep position consistent with free camera
        
        //New
        Vector3 desiredPosition = target.position + transform.rotation * cameraOffset;
        
        mainCamera.position = Vector3.SmoothDamp(mainCamera.position, desiredPosition, ref velocity, positionSmoothTime);


        /*
        // --- Apply rotation to camera rig ---
        Quaternion clampedRot = Quaternion.Euler(pitch, yaw, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, clampedRot, lockOnCameraSpeed * Time.deltaTime);

        // --- Update camera position using same offset logic as free camera ---
        Vector3 desiredPosition = target.position + transform.rotation * cameraOffset;
        mainCamera.position = Vector3.SmoothDamp(mainCamera.position, desiredPosition, ref velocity, positionSmoothTime);

        // --- Keep looking at target ---
        mainCamera.LookAt(lockTarget.position + Vector3.up * 1.5f);
        */
        /*
        // Look at the target
        Quaternion targetRot = Quaternion.LookRotation(lockTarget.position - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, lockOnCameraSpeed * Time.deltaTime);

        // Compute the yaw/pitch based on current camera orientation
        Vector3 euler = transform.rotation.eulerAngles;
        yaw = euler.y;
        pitch = euler.x;
        */
    }

    // When exiting lock-on mode
    void ExitLockOn()
    {
        if (lockOnManager.CurrentTarget != null)
        {
            // Compute the yaw/pitch based on current camera orientation
            Vector3 euler = transform.rotation.eulerAngles;
            yaw = euler.y;
            pitch = euler.x;
        }
    }

   

}
