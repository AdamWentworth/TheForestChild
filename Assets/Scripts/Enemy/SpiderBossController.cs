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
    [SerializeField] private float jumpChargeUpTime = 0.5f; // NEW: Charge-up time before jumping
    [SerializeField] private float jumpDuration = 1.5f;
    [SerializeField] private float jumpHeight = 3f;

    [Header("Charge Attack")]
    [SerializeField] private float chargeCooldown = 8f;
    [SerializeField] private float chargeChargeUpTime = 0.8f; // NEW: Charge-up time before charging
    [SerializeField] private float maxChargeDistance = 15f;
    [SerializeField] private float chargeWidth = 3f;
    [SerializeField] private float chargeHeight = 2f;
    [SerializeField] private float chargeDuration = 1f;
    [SerializeField] private float chargeSpeed = 15f;

    [Header("Decal Projectors")]
    [SerializeField] private Material jumpDecalMaterial;
    [SerializeField] private Material chargeDecalMaterial;
    [SerializeField] private float decalSize = 3f;
    [SerializeField] private float decalDepth = 5f;
    [SerializeField] private float maxOpacity = 0.8f;
    [SerializeField] private float secondaryMaxOpacity = 0.9f;

    [SerializeField] private Material secondaryJumpDecalMaterial;
    [SerializeField] private Material secondaryChargeDecalMaterial;

    private GameObject secondaryJumpDecalObject;
    private GameObject secondaryChargeDecalObject;
    private DecalProjector secondaryJumpDecalProjector;
    private DecalProjector secondaryChargeDecalProjector;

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
        if (jumpDecalMaterial != null && jumpDecalObject == null)
        {
            jumpDecalObject = new GameObject("PrimaryJumpDecal");
            jumpDecalProjector = jumpDecalObject.AddComponent<DecalProjector>();
            jumpDecalProjector.material = jumpDecalMaterial;
            jumpDecalProjector.size = new Vector3(decalSize, decalSize, decalDepth);
            jumpDecalProjector.fadeFactor = 0.2f;
            jumpDecalProjector.pivot = Vector3.zero;
            jumpDecalProjector.drawDistance = 20f;
            jumpDecalObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        if (secondaryJumpDecalMaterial != null && secondaryJumpDecalObject == null)
        {
            secondaryJumpDecalObject = new GameObject("SecondaryJumpDecal");
            secondaryJumpDecalProjector = secondaryJumpDecalObject.AddComponent<DecalProjector>();
            secondaryJumpDecalProjector.material = secondaryJumpDecalMaterial != null ?
                secondaryJumpDecalMaterial : jumpDecalMaterial;
            secondaryJumpDecalProjector.size = new Vector3(0.1f, 0.1f, decalDepth);
            secondaryJumpDecalProjector.fadeFactor = 0f;
            secondaryJumpDecalProjector.pivot = Vector3.zero;
            secondaryJumpDecalProjector.drawDistance = 20f;
            secondaryJumpDecalObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        if (jumpDecalObject != null)
        {
            jumpDecalObject.SetActive(true);
            jumpDecalProjector.fadeFactor = 0.2f;
        }

        if (secondaryJumpDecalObject != null)
        {
            secondaryJumpDecalObject.SetActive(true);
            secondaryJumpDecalProjector.fadeFactor = 0f;
        }
    }

    private void UpdateJumpDecalPosition()
    {
        if (jumpDecalObject != null)
        {
            Vector3 groundPosition = GetGroundPosition(player.position);
            jumpDecalObject.transform.position = groundPosition + Vector3.up * 2f;

            if (secondaryJumpDecalObject != null)
            {
                // Position secondary at same location
                secondaryJumpDecalObject.transform.position = groundPosition + Vector3.up * 2.1f;

                if (currentTargetingDuration > 0)
                {
                    float progress = currentTargetingTimer / currentTargetingDuration;
                    
                    // Secondary decal grows from center outward
                    float size = Mathf.Lerp(0.1f, decalSize * 1.5f, progress);
                    secondaryJumpDecalProjector.size = new Vector3(size, size, decalDepth);
                    
                    // Keep constant high opacity for filling effect
                    secondaryJumpDecalProjector.fadeFactor = secondaryMaxOpacity;
                    
                    // Primary decal increases opacity
                    float primaryOpacity = Mathf.Lerp(0.2f, maxOpacity, progress);
                    jumpDecalProjector.fadeFactor = primaryOpacity;
                }
            }
        }
    }

    private IEnumerator JumpTargetingSequence()
    {
        float targetingTimer = 0f;
        float targetingDuration = jumpChargeUpTime; // Use the new parameter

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
            currentTargetingTimer = targetingTimer;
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
        // If jump animation is implemented... (not likely)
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
        if (chargeDecalMaterial != null && chargeDecalObject == null)
        {
            chargeDecalObject = new GameObject("PrimaryChargeDecal");
            chargeDecalProjector = chargeDecalObject.AddComponent<DecalProjector>();
            chargeDecalProjector.material = chargeDecalMaterial;

            // Start with zero length, will grow
            chargeDecalProjector.size = new Vector3(0.1f, chargeHeight, chargeWidth);
            chargeDecalProjector.fadeFactor = 0.2f;

            // Center pivot so it grows from the center
            chargeDecalProjector.pivot = Vector3.zero;

            chargeDecalProjector.drawDistance = 20f;
        }

        if (secondaryChargeDecalMaterial != null && secondaryChargeDecalObject == null)
        {
            secondaryChargeDecalObject = new GameObject("SecondaryChargeDecal");
            secondaryChargeDecalProjector = secondaryChargeDecalObject.AddComponent<DecalProjector>();
            secondaryChargeDecalProjector.material = secondaryChargeDecalMaterial != null ?
                secondaryChargeDecalMaterial : chargeDecalMaterial;

            // Start with very small length that will grow FROM THE SPIDER
            secondaryChargeDecalProjector.size = new Vector3(0.1f, chargeHeight, chargeWidth * 1.2f);
            secondaryChargeDecalProjector.fadeFactor = 0f;
            
            // Set pivot to negative half of max distance so it grows FROM spider position
            // This makes the decal extend from the pivot point
            secondaryChargeDecalProjector.pivot = new Vector3(-maxChargeDistance * 0.5f, 0, 0);
            
            secondaryChargeDecalProjector.drawDistance = 20f;
        }

        if (chargeDecalObject != null)
        {
            chargeDecalObject.SetActive(true);
            chargeDecalProjector.fadeFactor = 0.2f;
            UpdateChargeDecalPosition();
        }

        if (secondaryChargeDecalObject != null)
        {
            secondaryChargeDecalObject.SetActive(true);
            secondaryChargeDecalProjector.fadeFactor = 0f;
            UpdateSecondaryChargeDecal();
        }
    }

    private void UpdateSecondaryChargeDecal()
    {
        if (secondaryChargeDecalObject != null && chargeDecalObject != null)
        {
            // Position at spider's feet (same as primary decal)
            Vector3 groundPosition = GetGroundPosition(transform.position);
            secondaryChargeDecalObject.transform.position = groundPosition + Vector3.up * 0.05f;
            secondaryChargeDecalObject.transform.rotation = chargeDecalObject.transform.rotation;

            if (currentTargetingDuration > 0)
            {
                float progress = currentTargetingTimer / currentTargetingDuration;

                // The secondary decal grows in length FROM THE SPIDER POSITION
                // Since we set pivot to -half max distance, the decal extends from pivot point
                float length = Mathf.Lerp(0.1f, maxChargeDistance, progress);
                
                // Set the size (length grows, width stays constant or can grow too)
                secondaryChargeDecalProjector.size = new Vector3(length, chargeHeight, chargeWidth * 1.2f);
                
                // Constant high opacity for the filling effect
                secondaryChargeDecalProjector.fadeFactor = secondaryMaxOpacity;
                
                // IMPORTANT: Update pivot position as the decal grows
                // This keeps the "starting point" at the spider's position
                // Pivot of -half length means the decal extends forward from origin
                secondaryChargeDecalProjector.pivot = new Vector3(-length * 0.5f, 0, 0);
            }
            else
            {
                // Reset to minimum when not targeting
                secondaryChargeDecalProjector.size = new Vector3(0.1f, chargeHeight, chargeWidth * 1.2f);
                secondaryChargeDecalProjector.fadeFactor = 0f;
                secondaryChargeDecalProjector.pivot = new Vector3(-maxChargeDistance * 0.5f, 0, 0);
            }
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
            
            chargeTarget = transform.position + directionToPlayer * maxChargeDistance;
            
            NavMeshHit hit;
            if (NavMesh.SamplePosition(chargeTarget, out hit, 5.0f, NavMesh.AllAreas))
            {
                chargeTarget = hit.position;
            }
            
            Vector3 groundPosition = GetGroundPosition(transform.position);
            
            // Position the decal at the spider's feet
            // With the pivot set to -half distance, this will make it grow from here
            Vector3 decalPosition = groundPosition + Vector3.up * 0.1f;
            
            chargeDecalObject.transform.position = decalPosition;
            
            Quaternion decalRotation = Quaternion.LookRotation(directionToPlayer) * Quaternion.Euler(90f, 90f, 0f);
            chargeDecalObject.transform.rotation = decalRotation;
            
            // Make primary decal grow over time too
            if (currentTargetingDuration > 0)
            {
                float progress = currentTargetingTimer / currentTargetingDuration;
                
                // Grow length from spider position
                float length = Mathf.Lerp(0.1f, maxChargeDistance, progress);
                chargeDecalProjector.size = new Vector3(length, chargeHeight, chargeWidth);
                
                // Increase opacity
                float opacity = Mathf.Lerp(0.2f, maxOpacity, progress);
                chargeDecalProjector.fadeFactor = opacity;
            }
            else
            {
                // Reset to minimum size when not targeting
                chargeDecalProjector.size = new Vector3(0.1f, chargeHeight, chargeWidth);
            }
            
            UpdateSecondaryChargeDecal();
        }
    }

    private IEnumerator ChargeTargetingSequence()
    {
        float targetingTimer = 0f;
        float targetingDuration = chargeChargeUpTime; // Use the new parameter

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
            currentTargetingTimer = targetingTimer;

            UpdateChargeDecalPosition();

            // Pulse Effect, if needed
            if (chargeDecalProjector != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.1f;
                chargeDecalProjector.fadeFactor = Mathf.Min(chargeDecalProjector.fadeFactor * pulse, maxOpacity);
            }

            yield return null;
        }

        LockChargeTargetAndCharge();
    }

    private void LockChargeTargetAndCharge()
    {
        UpdateChargeDecalPosition();
        ExecuteCharge();
    }

    private void ExecuteCharge()
    {
        isTargeting = false;
        isCharging = true;
        
        // Face the player first
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        directionToPlayer.y = 0;
        if (directionToPlayer != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(directionToPlayer);
        }
        
        // Now recalculate charge target using the spider's forward direction (which now points at player)
        Vector3 spiderForward = transform.forward;
        spiderForward.y = 0;
        spiderForward.Normalize();
        
        // Update chargeTarget to be in front of the spider (not necessarily exactly at player position)
        chargeTarget = transform.position + spiderForward * maxChargeDistance;
        
        // Validate with NavMesh
        NavMeshHit hit;
        if (NavMesh.SamplePosition(chargeTarget, out hit, 5.0f, NavMesh.AllAreas))
        {
            chargeTarget = hit.position;
        }
        
        agent.isStopped = true;
        
        if (chargeDecalObject != null)
        {
            chargeDecalObject.SetActive(false);
        }
        
        anim.SetTrigger(chargeHash);
        anim.SetBool(isChargingHash, true);
        
        StartCoroutine(ChargeMovement());
        StartCoroutine(AutoCompleteCharge());
    }

    private IEnumerator ChargeMovement()
    {
        Vector3 startPosition = transform.position;
        float chargeTimer = 0f;
        
        // Get the forward direction at the start of the charge
        Vector3 chargeDirection = transform.forward;
        chargeDirection.y = 0;
        chargeDirection.Normalize();
        
        while (chargeTimer < chargeDuration && isCharging)
        {
            chargeTimer += Time.deltaTime;
            
            // Charge forward in the direction the spider is facing
            Vector3 newPosition = transform.position + chargeDirection * (chargeSpeed * Time.deltaTime);
            
            // Optional: Add a check to prevent going through walls or obstacles
            RaycastHit hit;
            if (!Physics.Raycast(transform.position + Vector3.up * 0.5f, chargeDirection, out hit, 1f))
            {
                transform.position = newPosition;
            }
            else
            {
                // Hit an obstacle, stop early
                CompleteCharge();
                yield break;
            }
            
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
