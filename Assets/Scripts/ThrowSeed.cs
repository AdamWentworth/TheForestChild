using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class ThrowSeed : MonoBehaviour
{
    [SerializeField] private GameObject seedPrefab;
    [SerializeField] private Transform throwOrigin;
    [SerializeField] private float throwForce = 15f;
    [SerializeField] private float throwUpwardForce = 5f;
    [SerializeField] private Animator anim;
    [SerializeField] private LockOnManager lockOnManager;
    [SerializeField] private NemuPlayerController nemuPlayerController;

    private InputActions inputActions;
    private InputAction throwAction;

    private bool isThrowing;

    private void Awake()
    {
        inputActions = new InputActions();
    }

    void OnEnable()
    {
        throwAction = inputActions.Player.ThrowSeed;
        throwAction.performed += ctx => Throw();
        throwAction.Enable();
    }

    void OnDisable()
    {
        throwAction.performed -= ctx => Throw();
        throwAction.Disable();

    }

    public void Throw()
    {
        if (isThrowing || nemuPlayerController.heldBlock != null || nemuPlayerController.isGliding) return;
        StartCoroutine(ThrowSeedRoutine());
    }

    private IEnumerator ThrowSeedRoutine()
    {
        isThrowing = true;

        anim.SetTrigger("throwBomb");
        //anim.SetTrigger("throwSeed");
        yield return new WaitForSeconds(0.4f); // Adjust for animation timing

        GameObject seed = Instantiate(seedPrefab, throwOrigin.position, Quaternion.identity);

        // Ignore collision with player
        Collider playerCollider = GetComponent<Collider>();
        Collider seedCollider = seed.GetComponent<Collider>();
        if (playerCollider != null && seedCollider != null)
        {
            Physics.IgnoreCollision(seedCollider, playerCollider, true);
        }

        // Position the seed near the character’s hand or origin
        Vector3 spawnPos = throwOrigin ? throwOrigin.position : transform.position + new Vector3(0, 2, 0);
        seed.transform.position = spawnPos;

        // Get Rigidbody
        Rigidbody rb = seed.GetComponent<Rigidbody>();

        // Check if locked on to a target
        Transform target = lockOnManager.CurrentTarget;
        Vector3 direction;

        if (target != null)
        {
            Vector3 startPos = throwOrigin.position;
            Vector3 targetPos = target.position;
            Vector3 toTarget = targetPos - startPos;

            float distance = toTarget.magnitude;
            float timeToHit = Mathf.Clamp(distance / 10f, 0.5f, 2f);

            Vector3 horizontal = new Vector3(toTarget.x, 0, toTarget.z);
            Vector3 velocityXZ = horizontal / timeToHit;
            float velocityY = toTarget.y / timeToHit + 0.5f * Mathf.Abs(Physics.gravity.y) * timeToHit;

            rb.linearVelocity = velocityXZ + Vector3.up * velocityY;
        }
        else
        {
            // 🚶‍♂️ Throw in facing direction (based on character forward)
            direction = transform.forward;
            // Apply throw velocity
            rb.linearVelocity = direction * throwForce + Vector3.up * throwUpwardForce;
        }

        

        yield return new WaitForSeconds(0.5f);
        isThrowing = false;
    }

}
