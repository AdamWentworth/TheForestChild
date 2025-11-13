using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using UnityEngine.Rendering.Universal;

public class SpiderBossController : EnemyController
{
    [Header("Jump Attack")]
    [SerializeField] private float jumpCooldown = 5f;
    [SerializeField] private float jumpAnticipationTime = 0.5f;
    
    [Header("Jump Indicator - Decal Projector")]
    [SerializeField] private Material decalMaterial;
    [SerializeField] private float decalSize = 3f;
    [SerializeField] private float decalDepth = 5f;
    [SerializeField] private float decalFadeFactor = 0.8f;
    
    private bool isJumping = false;
    private bool canJump = true;
    private bool isTargeting = false;
    private Vector3 jumpTarget;
    private GameObject decalProjectorObject;
    
    // URP Decal Projector component
    private DecalProjector decalProjector;
    
    // Animation hashes
    private readonly int jumpHash = Animator.StringToHash("Jump");
    private readonly int isJumpingHash = Animator.StringToHash("IsJumping");

    protected override void Update()
    {
        if (isDead) return;

        playerInSightRange = Physics.CheckSphere(transform.position, sightRange, playerLayer);
        playerInAttackRange = Physics.CheckSphere(transform.position, attackRange, playerLayer);

        // Update decal position during targeting phase
        if (isTargeting && decalProjectorObject != null)
        {
            UpdateDecalPosition();
        }

        if (!isJumping && !isTargeting)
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
            
            if (!isDead && playerInSightRange && !playerInAttackRange && canJump && !isJumping && !isTargeting)
            {
                StartJumpTargeting();
            }
        }
    }

    private void StartJumpTargeting()
    {
        if (isJumping || !canJump || isTargeting) return;

        isTargeting = true;
        canJump = false;
        
        CreateDecalProjector();
        StartCoroutine(TargetingSequence());
    }

    private void CreateDecalProjector()
    {
        if (decalMaterial != null && decalProjectorObject == null)
        {
            // Create GameObject with Decal Projector
            decalProjectorObject = new GameObject("JumpDecalProjector");
            
            // Add Decal Projector component
            decalProjector = decalProjectorObject.AddComponent<DecalProjector>();
            
            // Configure decal projector
            decalProjector.material = decalMaterial;
            decalProjector.size = new Vector3(decalSize, decalSize, decalDepth);
            decalProjector.fadeFactor = 0f; // Start invisible
            
            // Optional: Configure decal projector settings
            decalProjector.pivot = Vector3.zero;
            decalProjector.drawDistance = 20f;
            
            // Position it above ground looking down
            decalProjectorObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
        
        if (decalProjectorObject != null)
        {
            decalProjectorObject.SetActive(true);
            decalProjector.fadeFactor = 0f; // Reset to invisible
        }
    }

    private void UpdateDecalPosition()
    {
        if (decalProjectorObject != null)
        {
            Vector3 groundPosition = GetGroundPosition(player.position);
            decalProjectorObject.transform.position = groundPosition + Vector3.up * 2f; // Position above ground
        }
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

    private IEnumerator TargetingSequence()
    {
        float targetingTimer = 0f;
        
        // Phase 1: Decal follows player with growing intensity
        while (targetingTimer < jumpAnticipationTime)
        {
            if (isDead) 
            {
                CleanupDecal();
                yield break;
            }
            
            targetingTimer += Time.deltaTime;
            float progress = targetingTimer / jumpAnticipationTime;
            
            // Animate decal fade factor (opacity)
            if (decalProjector != null)
            {
                float fade = Mathf.Clamp01(progress) * decalFadeFactor;
                decalProjector.fadeFactor = fade;
            }
            
            // Optional: Pulse effect by scaling slightly
            if (decalProjector != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 10f) * 0.1f;
                decalProjector.size = new Vector3(decalSize * pulse, decalSize * pulse, decalDepth);
            }
            
            yield return null;
        }

        // Phase 2: Lock target and execute jump
        LockTargetAndJump();
    }

    private void LockTargetAndJump()
    {
        // Store the final target position
        jumpTarget = GetJumpTarget();
        
        // Position decal at final target
        if (decalProjectorObject != null)
        {
            Vector3 finalPos = GetGroundPosition(jumpTarget);
            decalProjectorObject.transform.position = finalPos + Vector3.up * 2f;
            
            // Flash effect when locked
            StartCoroutine(DecalLockEffect());
        }
        
        // Start the actual jump
        StartCoroutine(JumpExecution());
    }

    private IEnumerator DecalLockEffect()
    {
        if (decalProjector == null) yield break;
        
        // Quick size pulse to indicate lock
        Vector3 originalSize = decalProjector.size;
        Vector3 pulseSize = originalSize * 1.3f;
        
        decalProjector.size = pulseSize;
        yield return new WaitForSeconds(0.1f);
        decalProjector.size = originalSize;
        yield return new WaitForSeconds(0.1f);
        decalProjector.size = pulseSize;
        yield return new WaitForSeconds(0.1f);
        decalProjector.size = originalSize;
    }

    private IEnumerator JumpExecution()
    {
        isTargeting = false;
        isJumping = true;
        
        // Face the jump target
        Vector3 lookDirection = (jumpTarget - transform.position).normalized;
        lookDirection.y = 0;
        if (lookDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection);
        }
        
        // Stop the NavMeshAgent
        agent.isStopped = true;
        
        // Trigger jump animation
        anim.SetTrigger(jumpHash);
        anim.SetBool(isJumpingHash, true);
        
        // Fade out decal during jump
        yield return StartCoroutine(FadeOutDecal(0.3f));
    }

    private IEnumerator FadeOutDecal(float duration)
    {
        if (decalProjector == null) yield break;
        
        float timer = 0f;
        float startFade = decalProjector.fadeFactor;
        
        while (timer < duration)
        {
            timer += Time.deltaTime;
            float progress = timer / duration;
            decalProjector.fadeFactor = Mathf.Lerp(startFade, 0f, progress);
            yield return null;
        }
        
        if (decalProjectorObject != null)
        {
            decalProjectorObject.SetActive(false);
        }
    }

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

    // Call this method from an Animation Event when the jump animation ends
    public void OnJumpAnimationEnd()
    {
        if (isJumping)
        {
            CompleteJump();
        }
    }

    private void CompleteJump()
    {
        Debug.Log("Jump Finished");
        
        isJumping = false;
        anim.SetBool(isJumpingHash, false);
        
        agent.isStopped = false;
        agent.Warp(transform.position);

        // Ensure decal is cleaned up
        CleanupDecal();

        if (Physics.CheckSphere(transform.position, attackRange, playerLayer))
        {
            AttackPlayer();
        }
        
        StartCoroutine(ResetJumpCooldown());
    }

    private void CleanupDecal()
    {
        if (decalProjectorObject != null)
        {
            decalProjectorObject.SetActive(false);
        }
    }

    private IEnumerator ResetJumpCooldown()
    {
        yield return new WaitForSeconds(1f);
        canJump = true;
    }

    protected override void AttackPlayer()
    {
        if (isJumping || isTargeting) return;
        base.AttackPlayer();
    }

    protected override void ChasePlayer()
    {
        if (isJumping || isTargeting) return;
        base.ChasePlayer();
    }

    protected override void Start()
    {
        base.Start();
        StartCoroutine(JumpCooldownRoutine());
    }

    private void OnDestroy()
    {
        if (decalProjectorObject != null)
        {
            Destroy(decalProjectorObject);
        }
    }
}