using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ModifiedPlayerController : MonoBehaviour
{
    [Header("Player Camera")]
    [SerializeField] private Transform cameraTransform;

    [SerializeField] private bool shouldFaceMovingDirection;
    
    //create private internal references
    public float jumpforce = 5f;
    public float moveSpeed = 10f;
    public float maxSpeed = 5f;
    private InputActions inputActions;
    private InputAction movement;
    Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>(); //get rigidbody, responsible for enabling collision with other colliders
        inputActions = new InputActions(); //create new InputActions
    }

    //called when script enabled
    private void OnEnable()
    {
        movement = inputActions.Player.Movement; //get reference to movement action
        movement.Enable();

        //create a DoJump callback function
        //DoJump automatically called when Jump binding performed
        inputActions.Player.Jump.performed += DoJump;
        inputActions.Player.Jump.Enable();
    }

    //called when script disabled
    private void OnDisable()
    {
        movement.Disable();
        inputActions.Player.Jump.Disable();
    }

    private void DoJump(InputAction.CallbackContext obj)
    {
        Debug.Log("Jump"); //called when jump performed
        Vector3 jump = new Vector3(0, jumpforce, 0);
        rb.AddForce(jump, ForceMode.Impulse);
    }

    private void Update()
    {
        MoveCamera();
    }

    private void MoveCamera()
    {

    }

    //called every physics update
    private void FixedUpdate()
    {
        Vector2 v2 = movement.ReadValue<Vector2>();
    
        // Get camera directions, ignoring vertical tilt
        Vector3 camForward = cameraTransform.forward;
        Vector3 camRight = cameraTransform.right;
        camForward.y = 0;
        camRight.y = 0;
        camForward.Normalize();
        camRight.Normalize();

        // Convert input into camera-relative movement
        Vector3 moveDirection = (camForward * v2.y + camRight * v2.x).normalized;

        // Add force for acceleration
        rb.AddForce(moveDirection * moveSpeed, ForceMode.Acceleration);

        // Clamp max speed (so you don’t accelerate forever)
        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        if (flatVel.magnitude > maxSpeed)
        {
            Vector3 limitedVel = flatVel.normalized * maxSpeed;
            rb.linearVelocity = new Vector3(limitedVel.x, rb.linearVelocity.y, limitedVel.z);
        }

        if (shouldFaceMovingDirection && moveDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.fixedDeltaTime * 10f);
        }
    }
}
