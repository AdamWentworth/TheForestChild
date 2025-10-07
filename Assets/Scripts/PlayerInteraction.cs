using ChibiCharacter;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour
{
    private InteractableObject currentInteractable;
    private InputAction interactAction;

    public Animator anim;
    private InputActions inputActions;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        inputActions = new InputActions();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnEnable()
    {
        interactAction = inputActions.Player.Interact;
        interactAction.performed += ctx => Interact();
        interactAction.Enable();
    }

    private void OnDisable()
    {
        interactAction.performed -= ctx => Interact();
        interactAction.Disable();
    }
    // -------------------- INTERACTION --------------------
    private void Interact()
    {
        if (currentInteractable != null)
        {
            anim.SetTrigger(currentInteractable.getAnimationTriggerName());
            currentInteractable.interact();
        }
    }



    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out InteractableObject interactable))
        {
            currentInteractable = interactable;
        }

    }

    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent(out InteractableObject interactable))
        {
            if (currentInteractable == interactable) currentInteractable = null;
        }

    }


}
