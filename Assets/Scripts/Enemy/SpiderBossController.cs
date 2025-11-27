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
    [SerializeField] private float chargeDuration = 1f;
    [SerializeField] private float chargeSpeed = 15f;
    
    [Header("Decal Projectors")]
    [SerializeField] private Material jumpDecalMaterial;
    [SerializeField] private Material chargeDecalMaterial;
    [SerializeField] private float decalSize = 3f;
    [SerializeField] private float decalDepth = 5f;
    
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
            jumpDecalObject = new GameObject("JumpDecalProjector");
            jumpDecalProjector = jumpDecalObject.AddComponent<DecalProjector>();
            jumpDecalProjector.material = jumpDecalMaterial;
            jumpDecalProjector.size = new Vector3(decalSize, decalSize, decalDepth);
            jumpDecalProjector.fadeFactor = 0.8f;
            jumpDecalProjector.pivot = Vector3.zero;
            jumpDecalProjector.drawDistance = 20f;
            jumpDecalObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
        
        if (jumpDecalObject != null)
        {
            jumpDecalObject.SetActive(true);
            jumpDecalProjector.fadeFactor = 0.8f;
        }
    }

    private void UpdateJumpDecalPosition()
    {
        if (jumpDecalObject != null)
        {
            Vector3 groundPosition = GetGroundPosition(player.position);
            jumpDecalObject.transform.position = groundPosition + Vector3.up * 2f;
        }
    }

    private IEnumerator JumpTargetingSequence()
    {
        float targetingTimer = 0f;
        float targetingDuration = 0.5f;
        
        while (targetingTimer < targetingDuration)
        {
            if (isDead) 
            {
                CleanupJumpDecal();
                yield break;
            }
            
            targetingTimer += Time.deltaTime;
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
            chargeDecalObject = new GameObject("ChargeDecalProjector");
            chargeDecalProjector = chargeDecalObject.AddComponent<DecalProjector>();
            chargeDecalProjector.material = chargeDecalMaterial;
            
            // Rectangular decal with short side facing player
            chargeDecalProjector.size = new Vector3(maxChargeDistance, decalDepth, chargeWidth);
            chargeDecalProjector.fadeFactor = 0.8f;
            chargeDecalProjector.pivot = Vector3.zero;
            chargeDecalProjector.drawDistance = 20f;
        }
        
        if (chargeDecalObject != null)
        {
            chargeDecalObject.SetActive(true);
            chargeDecalProjector.fadeFactor = 0.8f;
            UpdateChargeDecalPosition();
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
            
            // Position decal at spider's position
            Vector3 groundPosition = GetGroundPosition(transform.position);
            chargeDecalObject.transform.position = groundPosition + Vector3.up * 0.1f;
            
            // Calculate rotation that accounts for negative scale
            Quaternion correctedRotation = CalculateCorrectedRotation(directionToPlayer);
            chargeDecalObject.transform.rotation = correctedRotation;
        }
    }

    private Quaternion CalculateCorrectedRotation(Vector3 directionToPlayer)
    {
        // Get the spider's scale to determine if we need to compensate for negative values
        Vector3 spiderScale = transform.lossyScale;
        
        // Calculate the base rotation toward the player
        Quaternion baseRotation = Quaternion.LookRotation(directionToPlayer);
        
        // Apply the standard decal rotation (lay flat)
        Quaternion decalRotation = baseRotation * Quaternion.Euler(90f, 0f, 0f);
        
        // If the spider has negative scale on X and Z, we need to adjust the rotation
        // to compensate for the mirrored coordinate system
        if (spiderScale.x < 0 && spiderScale.z < 0)
        {
            // When both X and Z are negative, it's like a 180-degree rotation
            // We need to rotate the decal 90 degrees differently to account for this
            decalRotation = baseRotation * Quaternion.Euler(90f, 90f, 0f);
        }
        else if (spiderScale.x < 0)
        {
            // If only X is negative, adjust accordingly
            decalRotation = baseRotation * Quaternion.Euler(90f, 180f, 0f);
        }
        else if (spiderScale.z < 0)
        {
            // If only Z is negative, adjust accordingly
            decalRotation = baseRotation * Quaternion.Euler(90f, 0f, 180f);
        }
        
        return decalRotation;
    }

    // Alternative simpler method - try this if the above doesn't work
    private Quaternion CalculateSimpleCorrectedRotation(Vector3 directionToPlayer)
    {
        // Simple approach: just add 180 degrees to compensate for negative scale
        Quaternion baseRotation = Quaternion.LookRotation(directionToPlayer);
        return baseRotation * Quaternion.Euler(90f, 180f, 0f);
    }

    private IEnumerator ChargeTargetingSequence()
    {
        float targetingTimer = 0f;
        float targetingDuration = 0.8f;
        
        while (targetingTimer < targetingDuration)
        {
            if (isDead) 
            {
                CleanupChargeDecal();
                yield break;
            }
            
            targetingTimer += Time.deltaTime;
            
            // Update decal position as player moves
            UpdateChargeDecalPosition();
            
            // Optional: Pulse effect during targeting
            if (chargeDecalProjector != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.1f;
                chargeDecalProjector.fadeFactor = 0.8f * pulse;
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
        if (chargeDecalObject != null) Destroy(chargeDecalObject);
    }
}