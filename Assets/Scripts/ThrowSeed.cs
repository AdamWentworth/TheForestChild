using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public enum SeedType
{
    Normal,
    Fire
}

public class ThrowSeed : MonoBehaviour
{
    [Header("Seed Prefabs")]
    [SerializeField] private GameObject normalSeedPrefab;
    [SerializeField] private GameObject fireSeedPrefab;

    [Header("Seed Objects")]
    [SerializeField] private AbilitySkill normalSeedSkill;
    [SerializeField] private ConsumableSkill fireSeedSkill;

    [Header("Throw Settings")]
    [SerializeField] private Transform throwOrigin;
    [SerializeField] private float baseThrowForce = 15f;
    [SerializeField] private float maxThrowForce = 30f;
    [SerializeField] private float throwUpwardForce = 5f;
    [SerializeField] private float moveSlowMultiplier = 0.3f;

    [Header("References")]
    [SerializeField] private Animator anim;
    [SerializeField] private LockOnManager lockOnManager;
    [SerializeField] private NemuPlayerController nemuPlayerController;
    [SerializeField] private VineLatchController vineLatchController;

    [Header("Charge Settings")]
    [SerializeField] private float maxChargeTime = 3f;
    [SerializeField] private ChargeEffectController chargeEffect;
    [SerializeField] private GameObject chargedSeedPrefab;
    [SerializeField] private GameObject chargedFireSeedPrefab;

    [Header("Charge Audio")]
    [Tooltip("9s charge clip. 0–3s = intro, 3–6s loop, 6–9s unused.")]
    [SerializeField] private AudioClip chargeSfx;
    [SerializeField] private float chargeSfxVolume = 1f;

    [Tooltip("Time (seconds) where the loop segment starts inside the clip.")]
    [SerializeField] private float chargeLoopStart = 3f;

    [Tooltip("Time (seconds) where the loop segment ends inside the clip.")]
    [SerializeField] private float chargeLoopEnd = 6f;

    private AudioSource chargeSource;

    private InputAction throwAction;
    private InputAction toggleSeedAction;

    private bool isCharging = false;
    private bool isThrowing = false;
    private float chargeTimer;
    private bool isFullyCharged = false;
    private SeedType currentSeedType = SeedType.Normal;

    private void Awake()
    {
        // Create a dedicated AudioSource for the charge SFX
        chargeSource = gameObject.AddComponent<AudioSource>();
        chargeSource.playOnAwake = false;
        chargeSource.loop = false; // manual loop window
        chargeSource.volume = chargeSfxVolume;

        // Try to match spatial settings + mixer group with the player's main AudioSource
        if (nemuPlayerController != null)
        {
            var playerSource = nemuPlayerController.GetComponent<AudioSource>();
            if (playerSource != null)
            {
                chargeSource.outputAudioMixerGroup = playerSource.outputAudioMixerGroup;
                chargeSource.spatialBlend = playerSource.spatialBlend;
            }
        }
    }

    private void Start()
    {
        AbilityUIManager.AbilityInstance.UpdateSelectedSeed(currentSeedType);
    }

    void OnEnable()
    {
        var inputActions = InputManager.Instance.InputActions;

        throwAction = inputActions.Player.ThrowSeed;
        throwAction.performed += OnThrowStarted;
        throwAction.canceled += OnThrowCanceled;
        throwAction.Enable();

        toggleSeedAction = inputActions.Player.ToggleSeed;
        toggleSeedAction.performed += OnToggleSeed;
        toggleSeedAction.Enable();
    }

    void OnDisable()
    {
        if (throwAction != null)
        {
            throwAction.performed -= OnThrowStarted;
            throwAction.canceled -= OnThrowCanceled;
            throwAction.Disable();
        }

        if (toggleSeedAction != null)
        {
            toggleSeedAction.performed -= OnToggleSeed;
            toggleSeedAction.Disable();
        }

        StopChargeAudio();
    }

    // Named callbacks
    private void OnThrowStarted(InputAction.CallbackContext ctx)
    {
        BeginCharge();
    }

    private void OnThrowCanceled(InputAction.CallbackContext ctx)
    {
        ReleaseCharge();
    }

    private void OnToggleSeed(InputAction.CallbackContext ctx)
    {
        ToggleSeedType();
    }

    private void Update()
    {
        UpdateChargeAudioLoop();
    }

    private void FixedUpdate()
    {
        if (isCharging && !isFullyCharged)
        {
            chargeTimer += Time.deltaTime;

            if (chargeTimer > 0.5f)
                nemuPlayerController.SetMoveSpeedMultiplier(moveSlowMultiplier);

            if (chargeTimer >= maxChargeTime)
                chargeTimer = maxChargeTime; // Clamp to full

            if (chargeEffect != null && chargeTimer >= maxChargeTime)
            {
                chargeEffect.FullyCharged();
                isFullyCharged = true;
            }
        }
    }

    /// <summary>
    /// Toggles the currently selected seed type between Normal and Fire.
    /// </summary>
    private void ToggleSeedType()
    {
        if (!isCharging)
        {
            if (currentSeedType == SeedType.Normal && fireSeedSkill.currentCount > 0 && normalSeedSkill.isUnlocked)
                currentSeedType = SeedType.Fire;
            else
                currentSeedType = SeedType.Normal;

            AbilityUIManager.AbilityInstance.UpdateSelectedSeed(currentSeedType);
            Debug.Log("Selected Seed: " + currentSeedType);
        }
    }

    /// <summary>
    /// Begins charging a seed throw.
    /// </summary>
    private void BeginCharge()
    {
        if (nemuPlayerController == null)
        {
            Debug.LogError("❌ ThrowSeed: Missing reference to NemuPlayerController.");
            return;
        }

        if (chargeEffect == null)
        {
            Debug.LogError("❌ ThrowSeed: Missing reference to ChargeEffectController.");
            return;
        }

        if (!normalSeedSkill.isUnlocked) return;

        if (isThrowing || nemuPlayerController.heldBlock != null || nemuPlayerController.isGliding || vineLatchController.isSwinging || nemuPlayerController.isStunned)
            return;

        if (currentSeedType == SeedType.Fire && fireSeedSkill.currentCount <= 0)
        {
            currentSeedType = SeedType.Normal;
            AbilityUIManager.AbilityInstance.UpdateSelectedSeed(currentSeedType);
        }
        chargeEffect.SetSeedType(currentSeedType);

        // Start charging
        chargeTimer = 0f;
        isCharging = true;
        isFullyCharged = false;

        // Start particle effect
        if (chargeEffect != null)
            chargeEffect.Play();

        // Start charge SFX
        StartChargeAudio();

        anim.SetBool("isChargingThrow", true);
    }

    /// <summary>
    /// Releases a charged seed throw.
    /// </summary>
    private void ReleaseCharge()
    {
        if (!isCharging || isThrowing) return;

        isCharging = false;

        if (chargeEffect != null)
            chargeEffect.Stop();

        // Stop charge SFX
        StopChargeAudio();

        anim.SetBool("isChargingThrow", false);

        float chargePercent = Mathf.Clamp01(chargeTimer / maxChargeTime);
        float finalForce = Mathf.Lerp(baseThrowForce, maxThrowForce, chargePercent);

        StartCoroutine(ThrowSeedRoutine(finalForce));
    }

    /// <summary>
    /// Coroutine that instantiates and throws the seed.
    /// </summary>
    private IEnumerator ThrowSeedRoutine(float finalForce)
    {
        isThrowing = true;

        anim.SetTrigger("throwSeed");
        yield return new WaitForSeconds(0.4f); // Sync with animation

        // play throw SFX at release
        if (nemuPlayerController != null)
            nemuPlayerController.PlaySeedThrowSfx();

        if (currentSeedType == SeedType.Fire)
            fireSeedSkill.Use();

        nemuPlayerController.SetMoveSpeedMultiplier(1f); // Restore movement speed

        GameObject prefabToThrow;

        if (isFullyCharged)
            prefabToThrow = currentSeedType == SeedType.Fire ? chargedFireSeedPrefab : chargedSeedPrefab;
        else
            prefabToThrow = currentSeedType == SeedType.Fire ? fireSeedPrefab : normalSeedPrefab;

        GameObject seed = Instantiate(prefabToThrow, throwOrigin.position, Quaternion.identity);

        // give the seed a reference to the player for hit SFX
        Seed seedComponent = seed.GetComponent<Seed>();
        if (seedComponent != null)
            seedComponent.Init(nemuPlayerController);

        Collider playerCollider = GetComponent<Collider>();
        Collider seedCollider = seed.GetComponent<Collider>();
        if (playerCollider && seedCollider)
            Physics.IgnoreCollision(seedCollider, playerCollider, true);

        Rigidbody rb = seed.GetComponent<Rigidbody>();
        Transform target = lockOnManager.CurrentTarget;

        if (target != null)
        {
            // Face target
            Vector3 lookDir = (target.position - transform.position).normalized;
            lookDir.y = 0;
            transform.forward = lookDir;

            // Throw directly toward target
            Vector3 direction = (target.position - throwOrigin.position).normalized;
            rb.linearVelocity = direction * finalForce + Vector3.up * throwUpwardForce;
        }
        else
        {
            // Throw straight ahead
            Vector3 direction = transform.forward;
            rb.linearVelocity = direction * finalForce + Vector3.up * throwUpwardForce;
        }

        yield return new WaitForSeconds(0.5f);
        isThrowing = false;
    }

    // ----------------- Charge Audio helpers -----------------
    /// <summary>
    /// Coroutine that instantiates and throws the seed.
    /// </summary>
    private void StartChargeAudio()
    {
        if (chargeSource == null || chargeSfx == null) return;

        chargeSource.clip = chargeSfx;
        chargeSource.volume = chargeSfxVolume;
        chargeSource.time = 0f;   // play intro once
        chargeSource.Play();
    }

    /// <summary>
    /// Stop the charge audio playback.
    /// </summary>
    private void StopChargeAudio()
    {
        if (chargeSource != null && chargeSource.isPlaying)
            chargeSource.Stop();
    }

    /// <summary>
    /// Updates the charge audio loop manually to loop a specific segment of the clip.
    /// </summary>
    private void UpdateChargeAudioLoop()
    {
        if (!isCharging) return;
        if (chargeSource == null || !chargeSource.isPlaying) return;
        if (chargeSfx == null) return;

        // Safety clamp so loop window is valid
        float start = Mathf.Clamp(chargeLoopStart, 0f, chargeSfx.length);
        float end   = Mathf.Clamp(chargeLoopEnd, start, chargeSfx.length);

        if (chargeSource.time >= end)
        {
            // Jump back into the loop segment
            chargeSource.time = start;
        }
    }
}
