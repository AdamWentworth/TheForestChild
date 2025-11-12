using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class VineLatchController : MonoBehaviour
{
    [Header("Ability Data")]
    public AbilitySkill vineSkill;

    [Header("Components")]
    public LineRenderer vineLine;
    public Transform attachPoint; // e.g. player hand
    private Rigidbody rb;
    private SpringJoint springJoint;
    private LockOnManager lockOnManager;

    [Header("Swing Settings")]
    public float ropeSpring = 40f;
    public float ropeDamper = 3f;
    public float maxDistance = 25f;
    public float minDistanceMultiplier = 0.6f;
    public float maxDistanceMultiplier = 0.8f;

    private Transform latchTarget;
    public bool isSwinging;

    private NemuPlayerController nemuPlayerController;

    private InputAction vineLatchAction;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (vineLine != null) vineLine.enabled = false;
        lockOnManager = GetComponent<LockOnManager>();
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

    // Named callback
    private void OnVineLatch(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {
        VineLatch();
    }


    void Update()
    {
        // Update rope visual
        if (isSwinging && vineLine != null)
        {
            vineLine.SetPosition(0, attachPoint.position);
            vineLine.SetPosition(1, latchTarget.position);
        }
    }

    void VineLatch()
    {
        // Skip if ability is locked
        if (!vineSkill.isUnlocked) return;

        // Start swing if target exists
        if (lockOnManager.CurrentTarget != null)
        {
            latchTarget = lockOnManager.CurrentTarget.transform;
            if (isSwinging)
            {
                StopLatch();
                StartLatch();
            }
            else
            {
                StartLatch();
            }
        }

    }

    void StartLatch()
    {
        float distanceToTarget = Vector3.Distance(transform.position, latchTarget.position);
        if (distanceToTarget > maxDistance) return;

        // Create spring joint dynamically
        springJoint = gameObject.AddComponent<SpringJoint>();
        springJoint.autoConfigureConnectedAnchor = false;
        springJoint.connectedAnchor = latchTarget.position;

        float distance = Vector3.Distance(attachPoint.position, latchTarget.position);
        springJoint.maxDistance = distance * maxDistanceMultiplier;
        springJoint.minDistance = distance * minDistanceMultiplier;

        springJoint.spring = ropeSpring;
        springJoint.damper = ropeDamper;
        springJoint.massScale = 1f;

        rb.useGravity = true;
        rb.linearDamping = 0.5f;

        isSwinging = true;

        if (vineLine != null)
        {
            vineLine.enabled = true;
            vineLine.positionCount = 2;
        }

        Debug.Log($"🌿 Latched to {latchTarget.name}");
    }

    public void StopLatch()
    {
        if (springJoint != null)
            Destroy(springJoint);

        isSwinging = false;

        if (vineLine != null)
            vineLine.enabled = false;

        Debug.Log("💨 Released vine latch");
    }

    void LateUpdate()
    {
        // Keeps rope anchor updated even if target moves slightly
        if (isSwinging && springJoint != null)
        {
            springJoint.connectedAnchor = latchTarget.position;
        }
    }
}
