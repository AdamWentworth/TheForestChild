using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using UnityEngine.Rendering.Universal;

public class SpiderBossController : EnemyController
{
    [Header("Jump Attack")]
    [SerializeField] private float jumpCooldown = 5f;
    
    [Header("Charge Attack")]
    [SerializeField] private float chargeCooldown = 8f;
    [SerializeField] private float chargeDistance = 15f;
    [SerializeField] private float chargeWidth = 3f;
    [SerializeField] private float chargeDuration = 1.5f;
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

        // Update decal positions during targeting phases
        if (isTargeting && jumpDecalObject != null)
        {
            UpdateJumpDecalPosition();
        }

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
            yield return null;
        }

        LockJumpTargetAndJump();
    }

    private void LockJumpTargetAndJump()
    {
        jumpTarget = GetJumpTarget();
        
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
        
        anim.SetTrigger(jumpHash);
        anim.SetBool(isJumpingHash, true);
    }

    public void OnJumpAnimationEnd()
    {
        if (isJumping)
        {
            CompleteJump();
        }
    }

    private void CompleteJump()
    {
        isJumping = false;
        anim.SetBool(isJumpingHash, false);
        
        Vector3 finalPosition = new Vector3(jumpTarget.x, transform.position.y, jumpTarget.z);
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
            
            // Rectangular decal for charge (long and narrow)
            chargeDecalProjector.size = new Vector3(chargeWidth, chargeDistance, decalDepth);
            chargeDecalProjector.fadeFactor = 0.8f;
            chargeDecalProjector.pivot = new Vector3(0, 0, chargeDistance * 0.5f); // Center the decal in front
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
            // Calculate direction to player
            Vector3 directionToPlayer = (player.position - transform.position).normalized;
            directionToPlayer.y = 0; // Keep it horizontal
            
            // Calculate charge end point (15 units in front of spider towards player)
            chargeTarget = transform.position + directionToPlayer * chargeDistance;
            
            // Ensure charge target is on NavMesh
            NavMeshHit hit;
            if (NavMesh.SamplePosition(chargeTarget, out hit, 5.0f, NavMesh.AllAreas))
            {
                chargeTarget = hit.position;
            }
            
            // Position decal between spider and charge target
            Vector3 decalPosition = transform.position + directionToPlayer * (chargeDistance * 0.5f);
            Vector3 groundPosition = GetGroundPosition(decalPosition);
            
            chargeDecalObject.transform.position = groundPosition + Vector3.up * 2f;
            chargeDecalObject.transform.rotation = Quaternion.LookRotation(directionToPlayer);
        }
    }

    private IEnumerator ChargeTargetingSequence()
    {
        float targetingTimer = 0f;
        float targetingDuration = 0.8f; // Slightly longer for charge telegraphing
        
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
            
            // Optional: Pulse effect
            if (chargeDecalProjector != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.1f;
                chargeDecalProjector.size = new Vector3(chargeWidth * pulse, chargeDistance, decalDepth);
            }
            
            yield return null;
        }

        LockChargeTargetAndCharge();
    }

    private void LockChargeTargetAndCharge()
    {
        // Final position update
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
        
        // Stop NavMeshAgent - we'll handle movement manually during charge
        agent.isStopped = true;
        
        // Hide decal
        if (chargeDecalObject != null)
        {
            chargeDecalObject.SetActive(false);
        }
        
        // Trigger charge animation (you'll need to create this)
        anim.SetTrigger(chargeHash);
        anim.SetBool(isChargingHash, true);
        
        // Start charge movement
        StartCoroutine(ChargeMovement());
    }

    private IEnumerator ChargeMovement()
    {
        Vector3 startPosition = transform.position;
        float chargeTimer = 0f;
        
        while (chargeTimer < chargeDuration && isCharging)
        {
            chargeTimer += Time.deltaTime;
            
            // Move towards charge target
            Vector3 newPosition = Vector3.MoveTowards(transform.position, chargeTarget, chargeSpeed * Time.deltaTime);
            transform.position = newPosition;
            
            yield return null;
        }
        
        CompleteCharge();
    }

    private void CompleteCharge()
    {
        isCharging = false;
        anim.SetBool(isChargingHash, false);
        
        // Re-enable NavMeshAgent
        agent.isStopped = false;
        agent.Warp(transform.position); // Sync agent with current position
        
        CleanupChargeDecal();

        // Check if player is in attack range after charge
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