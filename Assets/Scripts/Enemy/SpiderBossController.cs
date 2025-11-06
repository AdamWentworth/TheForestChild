using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class SpiderBossController : EnemyController
{
    [Header("Jump Attack")]
    [SerializeField] private float jumpCooldown = 5f;
    [SerializeField] private float jumpAnticipationTime = 0.5f;
    
    private bool isJumping = false;
    private bool canJump = true;
    private Vector3 jumpTarget;
    
    // Animation hashes
    private readonly int jumpHash = Animator.StringToHash("Jump");
    private readonly int isJumpingHash = Animator.StringToHash("IsJumping");

    protected override void Update()
    {
        if (isDead) return;

        playerInSightRange = Physics.CheckSphere(transform.position, sightRange, playerLayer);
        playerInAttackRange = Physics.CheckSphere(transform.position, attackRange, playerLayer);

        if (!isJumping)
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
            
            if (!isDead && playerInSightRange && !playerInAttackRange && canJump && !isJumping)
            {
                StartJump();
            }
        }
    }

    private void StartJump()
    {
        if (isJumping || !canJump) return;

        isJumping = true;
        canJump = false;
        
        jumpTarget = GetJumpTarget();
        
        agent.isStopped = true;
        
        StartCoroutine(JumpSequence());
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

    private IEnumerator JumpSequence()
    {
        Vector3 lookDirection = (jumpTarget - transform.position).normalized;
        lookDirection.y = 0;
        if (lookDirection != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection);
        }
        
        yield return new WaitForSeconds(jumpAnticipationTime);

        anim.SetTrigger(jumpHash);
        anim.SetBool(isJumpingHash, true);
        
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
        Debug.Log("Jump Finished. Insert Screen Shake Here");
        
        isJumping = false;
        anim.SetBool(isJumpingHash, false);
        
        agent.isStopped = false;
        agent.Warp(transform.position);
        
        StartCoroutine(ResetJumpCooldown());
        
        if (Physics.CheckSphere(transform.position, attackRange, playerLayer))
        {
            AttackPlayer();
        }
    }

    private IEnumerator ResetJumpCooldown()
    {
        yield return new WaitForSeconds(1f);
        canJump = true;
    }

    protected override void AttackPlayer()
    {
        if (isJumping) return;
        base.AttackPlayer();
    }

    protected override void ChasePlayer()
    {
        if (isJumping) return;
        base.ChasePlayer();
    }

    protected override void Start()
    {
        base.Start();
        StartCoroutine(JumpCooldownRoutine());
    }
}