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
    [SerializeField] private float jumpChargeUpTime = 0.5f;
    [SerializeField] private float jumpDuration = 1.5f;
    [SerializeField] private float jumpHeight = 3f;

    [Header("Charge Attack")]
    [SerializeField] private float chargeCooldown = 8f;
    [SerializeField] private float chargeChargeUpTime = 0.8f;
    [SerializeField] private float maxChargeDistance = 15f;
    [SerializeField] private float chargeWidth = 3f;
    [SerializeField] private float chargeHeight = 2f;
    [SerializeField] private float chargeDuration = 1f;
    [SerializeField] private float chargeSpeed = 15f;

    [Header("Decal Projectors")]
    [SerializeField] private Material jumpDecalMaterial;                        // Main jump decal for projector
    [SerializeField] private Material chargeDecalMaterial;                      // Main charge decal for projector
    [SerializeField] private float decalSize = 3f;
    [SerializeField] private float decalDepth = 5f;
    [SerializeField] private float maxOpacity = 0.8f;
    [SerializeField] private float secondaryMaxOpacity = 0.9f;
    private float decalProjectorDrawDistance = 20f;
    private float decalFadeFactor = 0.2f;
    private float secondaryDecalFadeFactor = 0.0f;

    [SerializeField] private Material secondaryJumpDecalMaterial;               // Jump decal for projector representing growing behaviour
    [SerializeField] private Material secondaryChargeDecalMaterial;             // Charge decal for projector representing growing behaviour

    /* Decal Projectors representing the growing behaviour of indicator */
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

    /* Main Decal Projectors representing the indicator itself */
    private DecalProjector jumpDecalProjector;
    private DecalProjector chargeDecalProjector;

    protected override void Start()
    {
        base.Start();
        StartCoroutine(JumpCooldownRoutine());
        StartCoroutine(ChargeCooldownRoutine());
    }

    protected override void Update()
    {
        if (isPurified) return;

        // Check for player in sight and attack range within a radius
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

    /// <summary>
    /// Only jump when conditions are met and cooldown has elapsed
    /// </summary>
    private IEnumerator JumpCooldownRoutine()
    {
        while (!isPurified)
        {
            yield return new WaitForSeconds(jumpCooldown);
            
            if (!isPurified && playerInSightRange && !playerInAttackRange && canJump && !isJumping && !isCharging && !isTargeting)
            {
                StartJumpTargeting();
            }
        }
    }

    /// <summary>
    /// Only charge when conditions are met and cooldown has elapsed
    /// </summary>
    private IEnumerator ChargeCooldownRoutine()
    {
        while (!isPurified)
        {
            yield return new WaitForSeconds(chargeCooldown);
            
            if (!isPurified && playerInSightRange && !playerInAttackRange && canCharge && !isJumping && !isCharging && !isTargeting)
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

    /// <summary>
    /// Initializes the jump decal projectors
    /// </summary>
    private void CreateJumpDecal()
    {
        if (jumpDecalMaterial != null && jumpDecalObject == null)
        {
            jumpDecalObject = new GameObject("PrimaryJumpDecal");
            jumpDecalProjector = jumpDecalObject.AddComponent<DecalProjector>();
            jumpDecalProjector.material = jumpDecalMaterial;
            jumpDecalProjector.size = new Vector3(decalSize, decalSize, decalDepth);
            jumpDecalProjector.fadeFactor = decalFadeFactor;
            jumpDecalProjector.pivot = Vector3.zero;
            jumpDecalProjector.drawDistance = decalProjectorDrawDistance;
            jumpDecalObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        if (secondaryJumpDecalMaterial != null && secondaryJumpDecalObject == null)
        {
            secondaryJumpDecalObject = new GameObject("SecondaryJumpDecal");
            secondaryJumpDecalProjector = secondaryJumpDecalObject.AddComponent<DecalProjector>();
            secondaryJumpDecalProjector.material = secondaryJumpDecalMaterial != null ?
                secondaryJumpDecalMaterial : jumpDecalMaterial;
            secondaryJumpDecalProjector.size = new Vector3(0.1f, 0.1f, decalDepth);
            secondaryJumpDecalProjector.fadeFactor = secondaryDecalFadeFactor;
            secondaryJumpDecalProjector.pivot = Vector3.zero;
            secondaryJumpDecalProjector.drawDistance = decalProjectorDrawDistance;
            secondaryJumpDecalObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }

        if (jumpDecalObject != null)
        {
            jumpDecalObject.SetActive(true);
            jumpDecalProjector.fadeFactor = decalFadeFactor;
        }

        if (secondaryJumpDecalObject != null)
        {
            secondaryJumpDecalObject.SetActive(true);
            secondaryJumpDecalProjector.fadeFactor = secondaryDecalFadeFactor;
        }
    }

    /// <summary>
    /// Position jump decal projector at the projected ground position below the player.
    /// Grow secondary decal size and increase opacity over targeting duration.
    /// </summary>
    private void UpdateJumpDecalPosition()
    {
        if (jumpDecalObject != null)
        {
            Vector3 groundPosition = GetGroundPosition(player.position);
            jumpDecalObject.transform.position = groundPosition + Vector3.up * 2f;

            if (secondaryJumpDecalObject != null)
            {
                secondaryJumpDecalObject.transform.position = groundPosition + Vector3.up * 2.1f;

                if (currentTargetingDuration > 0)
                {
                    float progress = currentTargetingTimer / currentTargetingDuration;
                    float size = Mathf.Lerp(0, decalSize, progress);
                    secondaryJumpDecalProjector.size = new Vector3(size, size, decalDepth);
                    secondaryJumpDecalProjector.fadeFactor = secondaryMaxOpacity;
                    
                    float primaryOpacity = Mathf.Lerp(0, maxOpacity, progress);
                    jumpDecalProjector.fadeFactor = primaryOpacity;
                }
            }
        }
    }

    /// <summary>
    /// Represents the actual jump targetting sequence
    /// while enemy is preparing to jump.
    /// </summary>
    private IEnumerator JumpTargetingSequence()
    {
        float targetingTimer = 0f;
        float targetingDuration = jumpChargeUpTime;

        currentTargetingTimer = targetingTimer;
        currentTargetingDuration = targetingDuration;

        while (targetingTimer < targetingDuration)
        {
            if (isPurified)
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

    /// <summary>
    /// Sets the jump target position and starts the jump.
    /// </summary>
    private void LockJumpTargetAndJump()
    {
        jumpTarget = GetJumpTarget();
        jumpStartPosition = transform.position;
        
        if (jumpDecalObject != null)
        {
            Vector3 finalPos = GetGroundPosition(jumpTarget);
            jumpDecalObject.transform.position = finalPos + Vector3.up * 2f;
        }
        
        PerformJump();
    }

    private void PerformJump()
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
        StartCoroutine(AutoCompleteJump());
    }

    /// <summary>
    /// Update spider position over jump duration with parabolic arc
    /// </summary>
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

    /// <summary>
    /// Consider jump completed after jump duration has elapsed
    /// </summary>
    private IEnumerator AutoCompleteJump()
    {
        yield return new WaitForSeconds(jumpDuration);
        if (isJumping) CompleteJump();
    }

    /// <summary>
    /// Support method for quadratic ease-in-out
    /// </summary>
    /// <param name="t">Normalized time from 0 to 1</param>
    /// <returns>Value between 0 and 1</returns>
    private float EaseInOutQuad(float t)
    {
        return t < 0.5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
    }


    /// <summary>
    /// Completes jump and resets jumping states.
    /// </summary>
    private void CompleteJump()
    {
        isJumping = false;
        
        Vector3 finalPosition = new Vector3(jumpTarget.x, jumpStartPosition.y, jumpTarget.z);
        transform.position = finalPosition;
        agent.isStopped = false;
        agent.Warp(finalPosition);
        CleanupJumpDecal();

        if (Physics.CheckSphere(transform.position, attackRange, playerLayer))
        {
            AttackPlayer();
        }

        canJump = true;
    }

    /// <summary>
    /// Disables jump decal projectors after jump is complete
    /// </summary>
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

    /// <summary>
    /// Returns a valid jump target position on the NavMesh near the player.
    /// </summary>
    /// <returns>jump target position</returns>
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

    /// <summary>
    /// Initializes charge decal projectors
    /// </summary>
    private void CreateChargeDecal()
    {
        if (chargeDecalMaterial != null && chargeDecalObject == null)
        {
            chargeDecalObject = new GameObject("PrimaryChargeDecal");
            chargeDecalProjector = chargeDecalObject.AddComponent<DecalProjector>();
            chargeDecalProjector.material = chargeDecalMaterial;
            chargeDecalProjector.size = new Vector3(0.1f, chargeHeight, chargeWidth);
            chargeDecalProjector.fadeFactor = decalFadeFactor;
            chargeDecalProjector.pivot = Vector3.zero;
            chargeDecalProjector.drawDistance = decalProjectorDrawDistance;
        }

        if (secondaryChargeDecalMaterial != null && secondaryChargeDecalObject == null)
        {
            secondaryChargeDecalObject = new GameObject("SecondaryChargeDecal");
            secondaryChargeDecalProjector = secondaryChargeDecalObject.AddComponent<DecalProjector>();
            secondaryChargeDecalProjector.material = secondaryChargeDecalMaterial != null ?
                secondaryChargeDecalMaterial : chargeDecalMaterial;
            secondaryChargeDecalProjector.size = new Vector3(0.1f, chargeHeight, chargeWidth * 1.2f);
            secondaryChargeDecalProjector.fadeFactor = secondaryDecalFadeFactor;

            // Set pivot to negative half of max distance (so decal "grows" from spider position)
            // Max distance is set negative bceause spider boss x-scale is negative
            secondaryChargeDecalProjector.pivot = new Vector3(-maxChargeDistance * 0.5f, 0, 0);
            secondaryChargeDecalProjector.drawDistance = decalProjectorDrawDistance;
        }

        if (chargeDecalObject != null)
        {
            chargeDecalObject.SetActive(true);
            chargeDecalProjector.fadeFactor = decalFadeFactor;
            UpdateChargeDecalPosition();
        }

        if (secondaryChargeDecalObject != null)
        {
            secondaryChargeDecalObject.SetActive(true);
            secondaryChargeDecalProjector.fadeFactor = secondaryDecalFadeFactor;
            UpdateSecondaryChargeDecal();
        }
    }

    /// <summary>
    /// Update secondary charge decal to "grow" from spider position
    /// </summary>
    private void UpdateSecondaryChargeDecal()
    {
        if (secondaryChargeDecalObject != null && chargeDecalObject != null)
        {
            Vector3 groundPosition = GetGroundPosition(transform.position);
            secondaryChargeDecalObject.transform.position = groundPosition + Vector3.up * 0.05f;
            secondaryChargeDecalObject.transform.rotation = chargeDecalObject.transform.rotation;

            if (currentTargetingDuration > 0)
            {
                float progress = currentTargetingTimer / currentTargetingDuration;
                float length = Mathf.Lerp(0.1f, maxChargeDistance, progress);
                secondaryChargeDecalProjector.size = new Vector3(length, chargeHeight, chargeWidth);
                secondaryChargeDecalProjector.fadeFactor = secondaryMaxOpacity;

                // Set pivot to negative half of max distance (so decal "grows" from spider position)
                // Max distance is set negative bceause spider boss x-scale is negative
                secondaryChargeDecalProjector.pivot = new Vector3(-length * 0.5f, 0, 0);
            }
            else
            {
                secondaryChargeDecalProjector.size = new Vector3(0.1f, chargeHeight, chargeWidth);
                secondaryChargeDecalProjector.fadeFactor = secondaryDecalFadeFactor;
                secondaryChargeDecalProjector.pivot = new Vector3(-maxChargeDistance * 0.5f, 0, 0);
            }
        }
    }

    /// <summary>
    /// Update charge decal position and size based on player position
    /// </summary>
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
            Vector3 decalPosition = groundPosition + Vector3.up * 0.1f;
            
            chargeDecalObject.transform.position = decalPosition;
            
            Quaternion decalRotation = Quaternion.LookRotation(directionToPlayer) * Quaternion.Euler(90f, 90f, 0f);
            chargeDecalObject.transform.rotation = decalRotation;
            
            if (currentTargetingDuration > 0)
            {
                float progress = currentTargetingTimer / currentTargetingDuration;
                float length = Mathf.Lerp(0.1f, maxChargeDistance, progress);
                chargeDecalProjector.size = new Vector3(length, chargeHeight, chargeWidth);
                
                float opacity = Mathf.Lerp(0.2f, maxOpacity, progress);
                chargeDecalProjector.fadeFactor = opacity;
            }
            else
            {
                chargeDecalProjector.size = new Vector3(0.1f, chargeHeight, chargeWidth);
            }
            
            UpdateSecondaryChargeDecal();
        }
    }

    /// <summary>
    /// Represents the charge targetting behaviour while
    /// enemy is preparing to charge.
    /// </summary>
    private IEnumerator ChargeTargetingSequence()
    {
        float targetingTimer = 0f;
        float targetingDuration = chargeChargeUpTime;

        currentTargetingTimer = targetingTimer;
        currentTargetingDuration = targetingDuration;

        while (targetingTimer < targetingDuration)
        {
            if (isPurified)
            {
                CleanupChargeDecal();
                yield break;
            }

            targetingTimer += Time.deltaTime;
            currentTargetingTimer = targetingTimer;

            UpdateChargeDecalPosition();

            if (chargeDecalProjector != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.1f;
                chargeDecalProjector.fadeFactor = Mathf.Min(chargeDecalProjector.fadeFactor * pulse, maxOpacity);
            }

            yield return null;
        }

        LockChargeTargetAndCharge();
    }

    /// <summary>
    /// Set charge decal position and start charge
    /// </summary>
    private void LockChargeTargetAndCharge()
    {
        UpdateChargeDecalPosition();
        PerformCharge();
    }

    /// <summary>
    /// Charges towards the locked target position after rotating towards the player.
    /// </summary>
    private void PerformCharge()
    {
        isTargeting = false;
        isCharging = true;
        
        // Rotate spider towards player
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        directionToPlayer.y = 0;
        if (directionToPlayer != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(directionToPlayer);
        }
        
        // Calculate charge target using the spider's forward direction
        Vector3 spiderForward = transform.forward;
        spiderForward.y = 0;
        spiderForward.Normalize();
        
        // Update target to be in front of the spider
        chargeTarget = transform.position + spiderForward * maxChargeDistance;
        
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
        
        StartCoroutine(ChargeMovement());
        StartCoroutine(AutoCompleteCharge());
    }

    /// <summary>
    /// Charge towards the target position for the charge duration
    /// </summary>
    private IEnumerator ChargeMovement()
    {
        Vector3 chargeDirection = transform.forward;
        chargeDirection.y = 0;
        chargeDirection.Normalize();

        float chargeTimer = 0f;

        while (chargeTimer < chargeDuration && isCharging)
        {
            chargeTimer += Time.deltaTime;

            Vector3 newPosition = transform.position + chargeDirection * (chargeSpeed * Time.deltaTime);
            transform.position = newPosition;

            yield return null;
        }

        CompleteCharge();
    }

    /// <summary>
    /// Consider the charge completed after the charge duration has elapsed
    /// </summary>
    private IEnumerator AutoCompleteCharge()
    {
        yield return new WaitForSeconds(chargeDuration);
        if (isCharging) CompleteCharge();
    }

    /// <summary>
    /// Starts cooldown of charge
    /// </summary>
    private void CompleteCharge()
    {
        isCharging = false;
        
        agent.isStopped = false;
        agent.Warp(transform.position);
        CleanupChargeDecal();

        if (Physics.CheckSphere(transform.position, attackRange, playerLayer))
        {
            AttackPlayer();
        }

        canCharge = true;
    }

    /// <summary>
    /// Disables charge decal projectors after charge is complete
    /// </summary>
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

    /// <summary>
    /// Support method to get ground position for decal projection.
    /// </summary>
    /// <param name="worldPosition">Position in world to project decals on</param>
    /// <returns>Position from raycast or original position if a ground is not found.</returns>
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
}
