using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class EnemyController : MonoBehaviour
{
    [Header("References")]
    public Healthbar _healthBar;
    public NavMeshAgent agent;
    public Transform player;
    public LayerMask groundLayer, playerLayer;
    public Transform patrolCenter;              // Center point for patrolling

    [Header("Combat")]
    public float _maxHealth = 15f;
    public float _currentHealth;
    public float sightRange = 10f;              // How far the enemy can see the player
    public float attackRange = 3f;              // How close the enemy needs to be to attack
    public float timeBetweenAttacks = 2f;
    
    [Header("Patrol Settings")]
    public float sphereRange = 10f;
    public float maxRange = 1.0f;
    public float minStopTime = 1.0f;            // Minimum time to stop before walking again
    public float maxStopTime = 3.0f;            // Maximum time to stop before walking again
    public float minWalkTime = 2.0f;            // Minimum time to walk before stopping again
    public float maxWalkTime = 5.0f;            // Maximum time to walk before stopping again

    [Header("Death")]
    public float deathAnimationTime = 2f;

    protected Animator anim;

    public bool isPurified = false;
    private bool alreadyAttacked = false;
    private bool isMoving = false;
    private float actionTimer = 0f;
    private float currentActionTime = 0f;
    public bool playerInSightRange, playerInAttackRange;

    /* Animation hashes for performance */
    private readonly int speedHash = Animator.StringToHash("Speed");
    private readonly int deadHash = Animator.StringToHash("Dead");
    private readonly int chasingHash = Animator.StringToHash("Chasing");
    private readonly int attackHash = Animator.StringToHash("Attack");

    [Header("Purification Effects")]
    public Collider hitbox;
    public Collider hurtbox;
    public Collider targetbox;                  // For lock-on targeting
    public ParticleSystem evilParticles;
    public ParticleSystem healParticles;

    [Header("Alert")]
    public GameObject alertObject;              // Indicator shown when the enemy spots the player
    public GameObject questionObject;           // Indicator shown when the enemy loses sight of the player
    public bool foundPlayer = false;
    public EnemyGroup group;

    protected virtual void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        
        if (patrolCenter == null) patrolCenter = transform;

        if (group != null)
            group.RegisterEnemy(this);
        else
            Debug.Log($"{name} has no enemy group assigned!");
    }

    protected virtual void Start()
    {
        _currentHealth = _maxHealth;
        _healthBar.UpdateHealthBar(_maxHealth, _currentHealth);

        SetIdle();
    }

    protected virtual void Update()
    {
        if (isPurified) return;

        // Check for player in sight and attack range within a radius
        playerInSightRange = Physics.CheckSphere(transform.position, sightRange, playerLayer);
        playerInAttackRange = Physics.CheckSphere(transform.position, attackRange, playerLayer);

        if (playerInSightRange && playerInAttackRange)
        {
            AttackPlayer();
        }
        else if (playerInSightRange && !playerInAttackRange || (group != null && group.isAlerted))
        {
            ChasePlayer();
            if (!foundPlayer)
            {
                foundPlayer = true;

                // Alert ONLY this group
                EnemyGameManager.Instance.AlertGroup(group, player);

                if (alertObject != null) StartCoroutine(AlertPlayer());
            }
            
        }
        else
        {
            Patrol();
            if (foundPlayer)
            {
                foundPlayer = false;
                if (questionObject != null) StartCoroutine(QuestionPlayer());
            }
        }

        UpdateAnimation();
        CheckHealth();
    }

    private IEnumerator AlertPlayer()
    {
        questionObject.SetActive(false);
        alertObject.SetActive(true);
        yield return new WaitForSeconds(2f);
        alertObject.SetActive(false);
    }

    public IEnumerator QuestionPlayer()
    {
        alertObject.SetActive(false);
        questionObject.SetActive(true);
        yield return new WaitForSeconds(2f);
        questionObject.SetActive(false);
    }

    public void OnGroupAlert(Transform player)
    {
        foundPlayer = true;
        agent.isStopped = false;
        agent.SetDestination(player.position);
        anim.SetTrigger(chasingHash);

        if (alertObject != null)
            StartCoroutine(AlertPlayer());
    }

    /// <summary>
    /// Controls the patrol behavior of the agent, alternating between moving to a random destination  and idling based
    /// on a timer or proximity to the destination.
    /// </summary>
    protected void Patrol()
    {
        actionTimer += Time.deltaTime;

        if (isMoving)
        {
            if (agent.remainingDistance <= agent.stoppingDistance || actionTimer >= currentActionTime)
            {
                SetIdle();
            }
        }
        else
        {
            if (actionTimer >= currentActionTime)
            {
                SetRandomDestination();
            }
        }
    }

    private void SetIdle()
    {
        isMoving = false;
        agent.isStopped = true;
        actionTimer = 0f;
        currentActionTime = Random.Range(minStopTime, maxStopTime);
    }

    /// <summary>
    /// Sets a random destination within a specified range for the agent to move toward.
    /// </summary>
    private void SetRandomDestination()
    {
        Vector3 point;
        if (RandomPoint(patrolCenter.position, sphereRange, out point))
        {
            agent.isStopped = false;
            agent.SetDestination(point);
            
            isMoving = true;
            actionTimer = 0f;
            currentActionTime = Random.Range(minWalkTime, maxWalkTime);
        }
        else
        {
            actionTimer = currentActionTime - 0.5f;
        }
    }

    protected virtual void ChasePlayer()
    {
        isMoving = true;
        agent.isStopped = false;
        
        agent.SetDestination(player.position);
        anim.SetTrigger(chasingHash);
    }

    protected virtual void AttackPlayer()
    {
        agent.isStopped = true;
        transform.LookAt(player);

        if (!alreadyAttacked)
        {
            anim.SetTrigger(attackHash);
            
            alreadyAttacked = true;
            Invoke(nameof(ResetAttack), timeBetweenAttacks);
        }
    }

    private void ResetAttack()
    {
        alreadyAttacked = false;
    }

    protected void UpdateAnimation()
    {
        float speed = agent.velocity.magnitude;
        anim.SetFloat(speedHash, speed);
    }

    protected void CheckHealth()
    {
        if (_currentHealth <= 0 && !isPurified)
        {
            PurifyEnemy();
        }
    }

    /// <summary>
    /// Disables enemy behavior and plays purification effects.
    /// </summary>
    private void PurifyEnemy()
    {
        isPurified = true;
        playerInSightRange = false;

        if (agent != null && agent.isActiveAndEnabled)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
        
        anim.SetBool(deadHash, true);
        
        Collider collider = GetComponent<Collider>();
        if (collider != null)
            collider.enabled = false;

        if (player != null && player.GetComponent<LockOnManager>() != null)
            player.GetComponent<LockOnManager>().RemoveTarget(this.transform);

        CancelInvoke();
        StartCoroutine(PutSpiderToSleep());
    }

    private IEnumerator PutSpiderToSleep()
    {
        if (healParticles != null) healParticles.Play();
        _healthBar.gameObject.SetActive(false);
        if (hitbox != null) hitbox.enabled = false;
        if (hurtbox != null) hurtbox.enabled = false;
        if (targetbox != null) targetbox.enabled = false;
        yield return new WaitForSeconds(deathAnimationTime);
        if(evilParticles != null) evilParticles.Stop();
        
    }

    /// <summary>
    /// Attempts to find a random valid point on the NavMesh within a specified range of a given center.
    /// </summary>
    /// <param name="center">The center of a radius to calculate the random point.</param>
    /// <param name="range">The maximum distance from the center to find the random point.</param>
    /// <param name="result">When this method returns, contains the position of the valid point on the NavMesh if the operation succeeds</param>
    /// <returns> whether a valid point on the NavMesh was found </returns>
    private bool RandomPoint(Vector3 center, float range, out Vector3 result)
    {
        Vector3 randomPoint = center + Random.insideUnitSphere * range;
        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomPoint, out hit, maxRange, NavMesh.AllAreas))
        { 
            result = hit.position;
            return true;
        }

        result = Vector3.zero;
        return false;
    }

    public void TakeDamage(float damage)
    {
        _currentHealth -= damage;
        _healthBar.UpdateHealthBar(_maxHealth, _currentHealth);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = Color.green;
        if (patrolCenter != null) Gizmos.DrawWireSphere(patrolCenter.position, sphereRange);
    }
}