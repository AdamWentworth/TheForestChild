using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Beanstalk : MonoBehaviour
{
    [Header("Ability Data")]
    public AbilitySkill beanstalkSkill;

    private InputAction beanstalk;
    public Animator anim;

    [SerializeField]
    [Tooltip("The interactable object that player is currently near")]
    private List<GrowPlant> plantsInRange = new List<GrowPlant>();
    public ParticleSystem growParticles;
    public ParticleSystem growParticlesBlue;
    public ParticleSystem leafRightParticles;
    public ParticleSystem LeafLeftParticles;
    public NemuPlayerController nemuPlayerController;

    private void OnEnable()
    {
        var inputActions = InputManager.Instance.InputActions;

        beanstalk = inputActions.Player.Beanstalk;
        beanstalk.performed += OnBeanstalkPerformed;
        beanstalk.Enable();
    }

    private void OnDisable()
    {
        if (beanstalk != null)
        {
            beanstalk.performed -= OnBeanstalkPerformed;
            beanstalk.Disable();
        }
    }

    // Named callback
    private void OnBeanstalkPerformed(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {

        UseBeanstalk();
    }


    void UseBeanstalk()
    {
        if (!beanstalkSkill.isUnlocked) return;
        if (nemuPlayerController != null && (nemuPlayerController.heldBlock != null || nemuPlayerController.isStunned)) return;

        anim.SetTrigger("Beanstalk");
        // play paritcle system
        if (growParticles != null)
            growParticles.Play();

        if (growParticlesBlue != null)
            growParticlesBlue.Play();

        if (leafRightParticles != null)
            leafRightParticles.Play();

        if (LeafLeftParticles != null)
            LeafLeftParticles.Play();

        foreach (var plant in plantsInRange)
        {
            plant.Interact();   // triggers the plant’s own growth logic
            
        }
    }


    private void OnTriggerEnter(Collider other)
    {
        GrowPlant plant = other.GetComponent<GrowPlant>();
        if (plant != null && plant.state == GrowPlant.PlantState.Ready)
        {
            if (!plantsInRange.Contains(plant))
                plantsInRange.Add(plant);
        }
    }


    private void OnTriggerExit(Collider other)
    {
        GrowPlant plant = other.GetComponent<GrowPlant>();
        if (plant != null)
        {
            plantsInRange.Remove(plant);
        }
    }
}
