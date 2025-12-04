using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using UnityEngine.Rendering.Universal;

public class SpiderBossController : EnemyController
{
    [Header("Vulnerability State")]
    public bool isVulnerable = false;

    [Header("Jump Attack")]
    [SerializeField] private float jumpCooldown = 5f;
    [SerializeField] private float jumpDuration = 1.5f;
    [SerializeField] private float jumpHeight = 3f;

    [Header("Charge Attack")]
    [SerializeField] private float chargeCooldown = 8f;
    [SerializeField] private float maxChargeDistance = 15f;
    [SerializeField] private float chargeWidth = 3f;
    [SerializeField] private float chargeHeight = 2f; // NEW: Added height parameter
    [SerializeField] private float chargeDuration = 1f;
    [SerializeField] private float chargeSpeed = 15f;

    [Header("Decal Projectors")]
    [SerializeField] private Material jumpDecalMaterial;
    [SerializeField] private Material chargeDecalMaterial;
    [SerializeField] private float decalSize = 3f;
    [SerializeField] private float decalDepth = 5f;
    [SerializeField] private float maxOpacity = 0.8f; // Max opacity for main decal
    [SerializeField] private float secondaryMaxOpacity = 0.9f; // Max opacity for secondary decal

    // Add new materials for secondary decals (optional - can use same material with different colors)
    [SerializeField] private Material secondaryJumpDecalMaterial;
    [SerializeField] private Material secondaryChargeDecalMaterial;

    // Second decal objects
    private GameObject secondaryJumpDecalObject;
    private GameObject secondaryChargeDecalObject;
    private DecalProjector secondaryJumpDecalProjector;
    private DecalProjector secondaryChargeDecalProjector;

    // Targeting timers for opacity animation
    private float currentTargetingTimer = 0f;
    private float currentTargetingDuration = 0f;

    private bool isJumping = false;
    private bool isCharging = false;
    private bool canJump = true;
    private bool canCharge = true;
    private bool isTargeting = false;
    private Vector3 jumpTarget;
    private Vector3 jumpStartPosition;
    private Vector3 chargeTarget;
    private GameObject jumpDecalObject;
    private GameObject chargeDecalObject;
    
    // URP Decal Projector components
    private DecalProjector jumpDecalProjector;
    private DecalProjector chargeDecalProjector;
    
    // Animation hashes
    private readonly int jumpHash = Animator.StringToHash("Jump");
    private readonly int isJumpingHash = Animator.StringToHash("IsJumping");
    private readonly int chargeHash = Animator.StringToHash("Charge");
    private readonly int isChargingHash = Animator.StringToHash("IsCharging");

    protected override void Update()
    {
        if (isDead) return;

        playerInSightRange = Physics.CheckSphere(transform.position, sightRange, playerLayer);
        playerInAttackRange = Physics.CheckSphere(transform.position, attackRange, playerLayer);

        if (!isJumping && !isCharging && !isTargeting)
        {
            if (playerInSightRange && playerInAttackRange)
            {
                AttackPlayer();
            }
            else if (playerInSightRange && !playerInAttackRange)
            {
                ChasePlayer();
            }
            else
            {
                Patrol();
            }
        }

        UpdateAnimation();
        CheckHealth();
    }

    private IEnumerator JumpCooldownRoutine()
    {
        while (!isDead)
        {
            yield return new WaitForSeconds(jumpCooldown);
            
            if (!isDead && playerInSightRange && !playerInAttackRange && canJump && !isJumping && !isCharging && !isTargeting)
            {
                StartJumpTargeting();
            }
        }
    }

    private IEnumerator ChargeCooldownRoutine()
    {
        while (!isDead)
        {
            yield return new WaitForSeconds(chargeCooldown);
            
            if (!isDead && playerInSightRange && !playerInAttackRange && canCharge && !isJumping && !isCharging && !isTargeting)
            {
                StartChargeTargeting();
            }
        }
    }

    #region Jump Ability
    private void StartJumpTargeting()
    {
        if (isJumping || !canJump || isTargeting) return;

        isTargeting = true;
        canJump = false;
        
        CreateJumpDecal();
        StartCoroutine(JumpTargetingSequence());
    }

    private void CreateJumpDecal()
    {
        // Create/maintain primary jump decal
        if (jumpDecalMaterial != null && jumpDecalObject == null)
        {
            jumpDecalObject = new GameObject("PrimaryJumpDecal");
            jumpDecalProjector = jumpDecalObject.AddComponent<DecalProjector>();
            jumpDecalProjector.material = jumpDecalMaterial;
            jumpDecalProjector.size = new Vector3(decalSize, decalSize, decalDepth);
            jumpDecalProjector.fadeFactor = 0.2f; // Start with low opacity
            jumpDecalProjector.pivot = Vector3.zero;
            jumpDecalProjector.drawDistance = 20f;
            jumpDecalObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // Create/maintain secondary jump decal (growing circle)
        if (secondaryJumpDecalMaterial != null && secondaryJumpDecalObject == null)
        {
            secondaryJumpDecalObject = new GameObject("SecondaryJumpDecal");
            secondaryJumpDecalProjector = secondaryJumpDecalObject.AddComponent<DecalProjector>();
            secondaryJumpDecalProjector.material = secondaryJumpDecalMaterial != null ?
                secondaryJumpDecalMaterial : jumpDecalMaterial; // Fallback to primary material
            secondaryJumpDecalProjector.size = new Vector3(0.1f, 0.1f, decalDepth); // Start very small
            secondaryJumpDecalProjector.fadeFactor = 0f; // Start invisible
            secondaryJumpDecalProjector.pivot = Vector3.zero;
            secondaryJumpDecalProjector.drawDistance = 20f;
            secondaryJumpDecalObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // Activate both decals
        if (jumpDecalObject != null)
        {
            jumpDecalObject.SetActive(true);
            jumpDecalProjector.fadeFactor = 0.2f; // Low initial opacity
        }

        if (secondaryJumpDecalObject != null)
        {
            secondaryJumpDecalObject.SetActive(true);
            secondaryJumpDecalProjector.fadeFactor = 0f; // Start invisible
        }
    }

    private void UpdateJumpDecalPosition()
    {
        if (jumpDecalObject != null)
        {
            Vector3 groundPosition = GetGroundPosition(player.position);
            jumpDecalObject.transform.position = groundPosition + Vector3.up * 2f;

            // Update secondary decal to follow primary
            if (secondaryJumpDecalObject != null)
            {
                secondaryJumpDecalObject.transform.position = groundPosition + Vector3.up * 2.1f; // Slightly higher

                // Grow secondary decal based on targeting progress
                if (currentTargetingDuration > 0)
                {
                    float progress = currentTargetingTimer / currentTargetingDuration;
                    float size = Mathf.Lerp(0.1f, decalSize * 1.5f, progress); // Grow to 1.5x primary size
                    secondaryJumpDecalProjector.size = new Vector3(size, size, decalDepth);

                    // Increase opacity
                    float opacity = Mathf.Lerp(0f, secondaryMaxOpacity, progress);
                    secondaryJumpDecalProjector.fadeFactor = opacity;
                }
            }
        }
    }

    private IEnumerator JumpTargetingSequence()
    {
        float targetingTimer = 0f;
        float targetingDuration = 0.5f;

        // Set current targeting info for decal updates
        currentTargetingTimer = targetingTimer;
        currentTargetingDuration = targetingDuration;

        while (targetingTimer < targetingDuration)
        {
            if (isDead)
            {
                CleanupJumpDecal();
                yield break;
            }

            targetingTimer += Time.deltaTime;
            currentTargetingTimer = targetingTimer; // Update for decal updates
            UpdateJumpDecalPosition();
            yield return null;
        }

        LockJumpTargetAndJump();
    }

    private void LockJumpTargetAndJump()
    {
        jumpTarget = GetJumpTarget();
        jumpStartPosition = transform.position;
        
        if (jumpDecalObject != null)
        {
            Vector3 finalPos = GetGroundPosition(jumpTarget);
            jumpDecalObject.transform.position = finalPos + Vector3.up * 2f;
        }
        
        ExecuteJump();
    }

    private void ExecuteJump()
    {
        isTargeting = false;
        isJumping = true;
        
        Vector3 lookDirection = (jumpTarget - transform.position).normalized;
        lookDirection.y = 0;
        if (lookDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection);
        }
        
        agent.isStopped = true;
        
        if (jumpDecalObject != null)
        {
            jumpDecalObject.SetActive(false);
        }
        
        StartCoroutine(JumpMovement());
        anim.SetTrigger(jumpHash);
        anim.SetBool(isJumpingHash, true);
        StartCoroutine(AutoCompleteJump());
    }

    private IEnumerator JumpMovement()
    {
        float jumpTimer = 0f;
        Vector3 startPosition = transform.position;
        
        while (jumpTimer < jumpDuration && isJumping)
        {
            jumpTimer += Time.deltaTime;
            float progress = jumpTimer / jumpDuration;
            
            float easedProgress = EaseInOutQuad(progress);
            Vector3 newHorizontalPosition = Vector3.Lerp(startPosition, jumpTarget, easedProgress);
            float verticalProgress = Mathf.Sin(progress * Mathf.PI);
            float currentHeight = verticalProgress * jumpHeight;
            
            Vector3 newPosition = new Vector3(
                newHorizontalPosition.x,
                startPosition.y + currentHeight,
                newHorizontalPosition.z
            );
            
            transform.position = newPosition;
            yield return null;
        }
        
        Vector3 finalPosition = new Vector3(jumpTarget.x, startPosition.y, jumpTarget.z);
        transform.position = finalPosition;
    }

    private IEnumerator AutoCompleteJump()
    {
        yield return new WaitForSeconds(jumpDuration);
        if (isJumping) CompleteJump();
    }

    private float EaseInOutQuad(float t)
    {
        return t < 0.5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
    }

    public void OnJumpAnimationEnd()
    {
        // Reserved for future animation events
    }

    private void CompleteJump()
    {
        isJumping = false;
        anim.SetBool(isJumpingHash, false);
        
        Vector3 finalPosition = new Vector3(jumpTarget.x, jumpStartPosition.y, jumpTarget.z);
        transform.position = finalPosition;
        agent.isStopped = false;
        agent.Warp(finalPosition);
        CleanupJumpDecal();

        if (Physics.CheckSphere(transform.position, attackRange, playerLayer))
        {
            AttackPlayer();
        }
        
        StartCoroutine(ResetJumpCooldown());
    }

    private IEnumerator ResetJumpCooldown()
    {
        yield return new WaitForSeconds(1f);
        canJump = true;
    }

    private void CleanupJumpDecal()
    {
        if (jumpDecalObject != null)
        {
            jumpDecalObject.SetActive(false);
        }
        if (secondaryJumpDecalObject != null)
        {
            secondaryJumpDecalObject.SetActive(false);
        }
    }

    #endregion

    #region Charge Ability
    private void StartChargeTargeting()
    {
        if (isCharging || !canCharge || isTargeting) return;

        isTargeting = true;
        canCharge = false;
        
        CreateChargeDecal();
        StartCoroutine(ChargeTargetingSequence());
    }

    private void CreateChargeDecal()
    {
        // Create/maintain primary charge decal
        if (chargeDecalMaterial != null && chargeDecalObject == null)
        {
            chargeDecalObject = new GameObject("PrimaryChargeDecal");
            chargeDecalProjector = chargeDecalObject.AddComponent<DecalProjector>();
            chargeDecalProjector.material = chargeDecalMaterial;

            // Rectangular decal with height parameter
            chargeDecalProjector.size = new Vector3(maxChargeDistance, chargeHeight, chargeWidth);
            chargeDecalProjector.fadeFactor = 0.2f; // Start with low opacity

            // Set pivot offset to move decal forward
            //chargeDecalProjector.pivot = new Vector3(maxChargeDistance * 0.5f, 0, 0);
            chargeDecalProjector.pivot = Vector3.zero; // Centered pivot

            chargeDecalProjector.drawDistance = 20f;
        }

        // Create/maintain secondary charge decal (growing from center)
        if (secondaryChargeDecalMaterial != null && secondaryChargeDecalObject == null)
        {
            secondaryChargeDecalObject = new GameObject("SecondaryChargeDecal");
            secondaryChargeDecalProjector = secondaryChargeDecalObject.AddComponent<DecalProjector>();
            secondaryChargeDecalProjector.material = secondaryChargeDecalMaterial != null ?
                secondaryChargeDecalMaterial : chargeDecalMaterial; // Fallback to primary material

            // Start with very small width that will grow
            secondaryChargeDecalProjector.size = new Vector3(maxChargeDistance, chargeHeight, 0.1f);
            secondaryChargeDecalProjector.fadeFactor = 0f; // Start invisible
            //secondaryChargeDecalProjector.pivot = new Vector3(maxChargeDistance * 0.5f, 0, 0);
            secondaryChargeDecalProjector.pivot = Vector3.zero; // Grow from center
            secondaryChargeDecalProjector.drawDistance = 20f;
        }

        // Activate both decals
        if (chargeDecalObject != null)
        {
            chargeDecalObject.SetActive(true);
            chargeDecalProjector.fadeFactor = 0.2f; // Low initial opacity
            UpdateChargeDecalPosition();
        }

        if (secondaryChargeDecalObject != null)
        {
            secondaryChargeDecalObject.SetActive(true);
            secondaryChargeDecalProjector.fadeFactor = 0f; // Start invisible
            UpdateSecondaryChargeDecal();
        }
    }

    private void UpdateSecondaryChargeDecal()
    {
        if (secondaryChargeDecalObject != null && chargeDecalObject != null)
        {
            // Copy position and rotation from primary charge decal
            secondaryChargeDecalObject.transform.position = chargeDecalObject.transform.position + Vector3.up * 0.05f;
            secondaryChargeDecalObject.transform.rotation = chargeDecalObject.transform.rotation;

            // Grow secondary decal width based on targeting progress
            if (currentTargetingDuration > 0)
            {
                float progress = currentTargetingTimer / currentTargetingDuration;

                // Width grows from center outwards
                float width = Mathf.Lerp(0.1f, chargeWidth * 1.2f, progress); // Grow to 1.2x primary width
                secondaryChargeDecalProjector.size = new Vector3(maxChargeDistance, chargeHeight, width);

                // Increase opacity
                float opacity = Mathf.Lerp(0f, secondaryMaxOpacity, progress);
                secondaryChargeDecalProjector.fadeFactor = opacity;
            }

            // Update height to match primary
            secondaryChargeDecalProjector.size = new Vector3(
                secondaryChargeDecalProjector.size.x,
                chargeHeight,
                secondaryChargeDecalProjector.size.z
            );
        }
    }

    private void UpdateChargeDecalPosition()
    {
        if (chargeDecalObject != null)
        {
            Vector3 directionToPlayer = (player.position - transform.position).normalized;
            directionToPlayer.y = 0;

            if (directionToPlayer == Vector3.zero)
                directionToPlayer = transform.forward;

            // Calculate charge target
            chargeTarget = transform.position + directionToPlayer * maxChargeDistance;

            NavMeshHit hit;
            if (NavMesh.SamplePosition(chargeTarget, out hit, 5.0f, NavMesh.AllAreas))
            {
                chargeTarget = hit.position;
            }

            // Position decal
            Vector3 groundPosition = GetGroundPosition(transform.position);
            Vector3 decalPosition = groundPosition + Vector3.up * 0.1f +
                                    directionToPlayer * (maxChargeDistance * 0.5f);

            chargeDecalObject.transform.position = decalPosition;

            // Calculate rotation
            Quaternion correctedRotation = CalculateCorrectedRotation(directionToPlayer);
            chargeDecalObject.transform.rotation = correctedRotation;

            // Update size
            chargeDecalProjector.size = new Vector3(maxChargeDistance, chargeHeight, chargeWidth);

            // Increase primary decal opacity based on targeting progress
            if (currentTargetingDuration > 0)
            {
                float progress = currentTargetingTimer / currentTargetingDuration;
                float opacity = Mathf.Lerp(0.2f, maxOpacity, progress);
                chargeDecalProjector.fadeFactor = opacity;
            }

            // Update secondary decal
            UpdateSecondaryChargeDecal();
        }
    }

    private Quaternion CalculateCorrectedRotation(Vector3 directionToPlayer)
    {
        Vector3 spiderScale = transform.lossyScale;

        // Start with standard look rotation
        Quaternion baseRotation = Quaternion.LookRotation(directionToPlayer);

        // Rotate to lay flat on ground (90 degrees around X axis)
        //Quaternion decalRotation = baseRotation * Quaternion.Euler(90f, 0f, 0f);

        // If using pivot offset method, you might need different rotation
        // Try this alternative if the decal appears sideways:
         Quaternion decalRotation = Quaternion.LookRotation(directionToPlayer) * Quaternion.Euler(90f, 0f, 0f);

        return decalRotation;
    }

    private IEnumerator ChargeTargetingSequence()
    {
        float targetingTimer = 0f;
        float targetingDuration = 0.8f;

        // Set current targeting info for decal updates
        currentTargetingTimer = targetingTimer;
        currentTargetingDuration = targetingDuration;

        while (targetingTimer < targetingDuration)
        {
            if (isDead)
            {
                CleanupChargeDecal();
                yield break;
            }

            targetingTimer += Time.deltaTime;
            currentTargetingTimer = targetingTimer; // Update for decal updates

            // Update decal position as player moves
            UpdateChargeDecalPosition();

            // Optional: Pulse effect during targeting
            if (chargeDecalProjector != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.1f;
                // Use current fadeFactor instead of overwriting
                chargeDecalProjector.fadeFactor = Mathf.Min(chargeDecalProjector.fadeFactor * pulse, maxOpacity);
            }

            yield return null;
        }

        LockChargeTargetAndCharge();
    }

    private void LockChargeTargetAndCharge()
    {
        // Final position update before charging
        UpdateChargeDecalPosition();
        ExecuteCharge();
    }

    private void ExecuteCharge()
    {
        isTargeting = false;
        isCharging = true;
        
        // Face the charge direction
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        directionToPlayer.y = 0;
        if (directionToPlayer != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(directionToPlayer);
        }
        
        agent.isStopped = true;
        
        // Hide decal when charge starts
        if (chargeDecalObject != null)
        {
            chargeDecalObject.SetActive(false);
        }
        
        // Trigger charge animation
        anim.SetTrigger(chargeHash);
        anim.SetBool(isChargingHash, true);
        
        // Start charge movement
        StartCoroutine(ChargeMovement());
        
        // Auto-complete charge after duration
        StartCoroutine(AutoCompleteCharge());
    }

    private IEnumerator ChargeMovement()
    {
        Vector3 startPosition = transform.position;
        float chargeTimer = 0f;
        
        while (chargeTimer < chargeDuration && isCharging)
        {
            chargeTimer += Time.deltaTime;
            
            Vector3 newPosition = Vector3.MoveTowards(transform.position, chargeTarget, chargeSpeed * Time.deltaTime);
            transform.position = newPosition;
            
            yield return null;
        }
        
        CompleteCharge();
    }

    private IEnumerator AutoCompleteCharge()
    {
        yield return new WaitForSeconds(chargeDuration);
        if (isCharging) CompleteCharge();
    }

    private void CompleteCharge()
    {
        isCharging = false;
        anim.SetBool(isChargingHash, false);
        
        agent.isStopped = false;
        agent.Warp(transform.position);
        CleanupChargeDecal();

        if (Physics.CheckSphere(transform.position, attackRange, playerLayer))
        {
            AttackPlayer();
        }
        
        StartCoroutine(ResetChargeCooldown());
    }

    private IEnumerator ResetChargeCooldown()
    {
        yield return new WaitForSeconds(1f);
        canCharge = true;
    }

    private void CleanupChargeDecal()
    {
        if (chargeDecalObject != null)
        {
            chargeDecalObject.SetActive(false);
        }
        if (secondaryChargeDecalObject != null)
        {
            secondaryChargeDecalObject.SetActive(false);
        }
    }
    #endregion

    #region Utility Methods
    private Vector3 GetJumpTarget()
    {
        Vector3 target = player.position;
        
        NavMeshHit hit;
        if (NavMesh.SamplePosition(target, out hit, 5.0f, NavMesh.AllAreas))
        {
            return hit.position;
        }
        
        return target;
    }

    private Vector3 GetGroundPosition(Vector3 worldPosition)
    {
        RaycastHit hit;
        if (Physics.Raycast(worldPosition + Vector3.up * 10f, Vector3.down, out hit, 20f, groundLayer))
        {
            return hit.point;
        }
        return worldPosition;
    }
    #endregion

    protected override void AttackPlayer()
    {
        if (isJumping || isCharging || isTargeting) return;
        base.AttackPlayer();
    }

    protected override void ChasePlayer()
    {
        if (isJumping || isCharging || isTargeting) return;
        base.ChasePlayer();
    }

    protected override void Start()
    {
        base.Start();
        StartCoroutine(JumpCooldownRoutine());
        StartCoroutine(ChargeCooldownRoutine());
    }

    private void OnDestroy()
    {
        if (jumpDecalObject != null) Destroy(jumpDecalObject);
        if (secondaryJumpDecalObject != null) Destroy(secondaryJumpDecalObject);
        if (chargeDecalObject != null) Destroy(chargeDecalObject);
        if (secondaryChargeDecalObject != null) Destroy(secondaryChargeDecalObject);
    }
}