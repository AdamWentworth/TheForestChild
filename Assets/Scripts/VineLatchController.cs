using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles the vine latching ability, allowing the player to swing from latch points.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class VineLatchController : MonoBehaviour
{
    [Header("Ability Data")]
    public AbilitySkill vineSkill;

    [Header("Components")]
    public LineRenderer vineLine;
    public ParticleSystem leafRightParticles;
    public Transform attachPoint; // player hand or similar
    private Rigidbody rb;
    private LockOnManager lockOnManager;
    private NemuPlayerController nemuPlayerController;
    public Transform mainCamera;

    [Header("Swing Settings")]
    public float ropeLength = 25f;
    public float swingAcceleration = 12f;      // how fast the player can push the swing
    public float gravityScale = 1f;
    public float releaseBoost = 1.3f;
    public float ropeStiffness = 20f;
    public float ropeDamping = 8f;

    [Header("Debug")]
    public bool isSwinging;
    private Transform latchTarget;
    private Vector3 swingAnchor;

    public ParticleSystem vineTravelParticles;
    public float travelSpeed = 6f;
    private float travelT = 0f;
    public ParticleSystem latchBurstParticlesPrefab;

    private InputAction vineLatchAction;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        if (vineLine != null) vineLine.enabled = false;

        lockOnManager = GetComponent<LockOnManager>();
        nemuPlayerController = GetComponent<NemuPlayerController>();
        mainCamera = nemuPlayerController?.mainCamera;
    }

    void OnEnable()
    {
        var inputActions = InputManager.Instance.InputActions;

        vineLatchAction = inputActions.Player.VineLatch;
        vineLatchAction.performed += OnVineLatch;
        vineLatchAction.Enable();
    }

    void OnDisable()
    {
        if (vineLatchAction != null)
            vineLatchAction.performed -= OnVineLatch;
        vineLatchAction?.Disable();
    }

    /// <summary>
    /// Called when vine latch input is triggered.
    /// </summary>
    private void OnVineLatch(InputAction.CallbackContext ctx)
    {
        HandleVineLatch();
    }

    /// <summary>
    /// Updates vine line and travel particle position each frame.
    /// </summary>
    void Update()
    {
        if (isSwinging && vineLine != null && latchTarget != null)
        {
            vineLine.SetPosition(0, attachPoint.position);
            vineLine.SetPosition(1, swingAnchor);

            UpdateTravelParticles();
        }
    }

    /// <summary>
    /// Applies physics forces for swinging each fixed update.
    /// </summary>
    void FixedUpdate()
    {
        if (isSwinging)
            ApplySwingPhysics();
    }

    /// <summary>
    /// Updates the position of vine travel particles along the rope.
    /// </summary>
    private void UpdateTravelParticles()
    {
        if (vineTravelParticles == null) return;

        travelT += Time.deltaTime * travelSpeed;
        if (travelT > 1f) travelT = 0f;

        Vector3 pos = Vector3.Lerp(attachPoint.position, swingAnchor, travelT);
        vineTravelParticles.transform.position = pos;

        if (!vineTravelParticles.isPlaying)
            vineTravelParticles.Play();
    }

    /// <summary>
    /// Spawns a burst particle effect at the given position when latching.
    /// </summary>
    private void SpawnLatchBurst(Vector3 position)
    {
        if (latchBurstParticlesPrefab == null) return;

        ParticleSystem burst = Instantiate(latchBurstParticlesPrefab, position, Quaternion.identity);
        burst.Play();
        Destroy(burst.gameObject, 2f); // cleanup
    }

    /// <summary>
    /// Handles vine latch input and determines whether to start, stop, or switch swing targets.
    /// </summary>
    private void HandleVineLatch()
    {
        if (!vineSkill.isUnlocked) return;
        if (nemuPlayerController.heldBlock != null || nemuPlayerController.isStunned) return;

        if (nemuPlayerController.isGliding)
        {
            nemuPlayerController.StopGlide();
        }

        Transform currentTarget = lockOnManager.CurrentTarget;
        if (currentTarget == null || !currentTarget.CompareTag("Latch Hook")) return;

        // If already swinging and target is different, switch
        if (isSwinging && currentTarget != latchTarget)
        {
            SwitchTarget(currentTarget);
            return;
        }

        // If already swinging and same target, release
        if (isSwinging)
        {
            StopSwing();
            return;
        }

        // Start swinging
        StartSwing(currentTarget);
    }

    /// <summary>
    /// Starts swinging from the given latch target.
    /// </summary>
    private void StartSwing(Transform target)
    {
        latchTarget = target;
        swingAnchor = latchTarget.position;

        // Clamp rope length
        float distance = Vector3.Distance(transform.position, swingAnchor);
        ropeLength = Mathf.Min(distance, ropeLength);

        // Disable target
        Targetable t = latchTarget.GetComponent<Targetable>();
        if (t != null) t.SetTargetable(false);
        lockOnManager?.RemoveTarget(latchTarget);

        // Enable line
        if (vineLine != null)
        {
            vineLine.enabled = true;
            vineLine.positionCount = 2;
        }

        if (leafRightParticles != null)
            leafRightParticles.Play();

        SpawnLatchBurst(swingAnchor);

        isSwinging = true;
        rb.useGravity = false;

        Debug.Log($"🌿 Latched to {target.name}");
    }

    /// <summary>
    /// Applies physics forces to simulate swinging, rope constraint, and player input.
    /// </summary>
    private void ApplySwingPhysics()
    {
        if (latchTarget == null) { StopSwing(); return; }

        Vector3 toAnchor = swingAnchor - transform.position;
        float currentLength = toAnchor.magnitude;

        // Rope constraint (spring)
        float lengthError = currentLength - ropeLength;
        Vector3 pull = toAnchor.normalized * lengthError * ropeStiffness;
        rb.AddForce(pull, ForceMode.Acceleration);

        // Damping along rope
        Vector3 alongRopeVel = Vector3.Project(rb.linearVelocity, toAnchor.normalized);
        rb.AddForce(-alongRopeVel * ropeDamping, ForceMode.Acceleration);

        // Swing plane
        Vector3 tangent = Vector3.Cross(Vector3.up, toAnchor).normalized;

        // Player input
        Vector2 input = InputManager.Instance.InputActions.Player.Movement.ReadValue<Vector2>();
        if (mainCamera != null)
        {
            Vector3 camForward = mainCamera.transform.forward; camForward.y = 0; camForward.Normalize();
            Vector3 camRight = mainCamera.transform.right; camRight.y = 0; camRight.Normalize();
            Vector3 inputDir = camForward * input.y + camRight * input.x;

            float tangentInput = Vector3.Dot(inputDir, tangent);
            rb.AddForce(tangent * tangentInput * swingAcceleration, ForceMode.Acceleration);

            Vector3 perpendicular = Vector3.Cross(toAnchor.normalized, tangent).normalized;
            float perpInput = Vector3.Dot(inputDir, perpendicular);
            rb.AddForce(perpendicular * perpInput * swingAcceleration * 0.5f, ForceMode.Acceleration);
        }

        // Gravity
        rb.AddForce(Physics.gravity * gravityScale, ForceMode.Acceleration);
    }

    /// <summary>
    /// Switches the swing to a new target while already swinging.
    /// </summary>
    private void SwitchTarget(Transform newTarget)
    {
        // Delay resetting previous target without stopping any existing coroutine
        if (latchTarget != null)
        {
            StartCoroutine(ResetTargetableDelayed(latchTarget, 1f));
        }

        latchTarget = newTarget;
        swingAnchor = newTarget.position;

        Targetable t = newTarget.GetComponent<Targetable>();
        if (t != null) t.SetTargetable(false);
        lockOnManager?.RemoveTarget(newTarget);

        if (leafRightParticles != null)
            leafRightParticles.Play();

        SpawnLatchBurst(swingAnchor);

        Debug.Log($"🔄 Switched latch to {newTarget.name}");
    }

    /// <summary>
    /// Resets a target to be targetable after a delay.
    /// </summary>
    private IEnumerator ResetTargetableDelayed(Transform target, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (target != null)
        {
            Targetable t = target.GetComponent<Targetable>();
            if (t != null)
                t.isTargetable = true;
        }
    }

    /// <summary>
    /// Stops swinging, re-enables gravity, and applies release momentum.
    /// </summary>
    public void StopSwing()
    {
        if (latchTarget != null)
        {
            Targetable t = latchTarget.GetComponent<Targetable>();
            if (t != null) t.SetTargetable(true);
            //lockOnManager?.AddTarget(latchTarget);
        }

        isSwinging = false;
        rb.useGravity = true;

        // Add release momentum
        rb.linearVelocity *= releaseBoost;

        if (vineLine != null)
            vineLine.enabled = false;

        latchTarget = null;

        travelT = 0f;
        if (vineTravelParticles != null)
            vineTravelParticles.Stop();

        Debug.Log("💨 Released vine latch");
    }
}
