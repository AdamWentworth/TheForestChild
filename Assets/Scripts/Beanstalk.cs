using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles beanstalk growth ability, triggering growth on nearby GrowPlant objects.
/// </summary>
public class Beanstalk : MonoBehaviour
{
    [Header("Ability Data")]
    public AbilitySkill beanstalkSkill;         // Unlock requirement

    private InputAction beanstalk;              // Input reference
    public Animator anim;                       // Player animation controller

    [SerializeField]
    [Tooltip("Plants the player can currently grow")]
    private List<GrowPlant> plantsInRange = new List<GrowPlant>();

    [Header("Particles")]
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

    /// <summary>
    /// Input callback—attempts to use ability.
    /// </summary>
    private void OnBeanstalkPerformed(UnityEngine.InputSystem.InputAction.CallbackContext ctx)
    {

        UseBeanstalk();
    }

    /// <summary>
    /// Attempts to grow all plants in range; blocked if locked or holding object.
    /// </summary>
    void UseBeanstalk()
    {
        if (!beanstalkSkill.isUnlocked) return;

        // Prevent growth while carrying objects or stunned
        if (nemuPlayerController != null && 
            (nemuPlayerController.heldBlock != null || nemuPlayerController.isStunned)) 
            return;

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

        // Grow all plants currently in range
        foreach (var plant in plantsInRange)
        {
            plant.Interact();   // triggers the plant’s own growth logic
            
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        GrowPlant plant = other.GetComponent<GrowPlant>();

        // Only add plants ready to grow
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
