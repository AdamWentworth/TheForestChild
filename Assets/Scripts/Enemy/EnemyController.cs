using UnityEngine;
using UnityEngine.AI;
using System.Collections;

public class EnemyController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Healthbar _healthBar;
    public NavMeshAgent agent;
    public Transform player;
    public LayerMask groundLayer, playerLayer;
    public Transform patrolCenter;

    [Header("Combat")]
    [SerializeField] private float _maxHealth = 15f;
    private float _currentHealth;
    public float sightRange = 10f;
    public float attackRange = 3f;
    public float timeBetweenAttacks = 2f;
    
    [Header("Patrol Settings")]
    public float sphereRange = 10f;
    public float maxRange = 1.0f;
    public float minStopTime = 1.0f;
    public float maxStopTime = 3.0f;
    public float minWalkTime = 2.0f;
    public float maxWalkTime = 5.0f;
    
    [Header("Death")]
    public float deathAnimationTime = 2f;

    protected Animator anim;

    public bool isDead = false;
    private bool alreadyAttacked = false;
    private bool isMoving = false;
    private float actionTimer = 0f;
    private float currentActionTime = 0f;
    public bool playerInSightRange, playerInAttackRange;

    // Animation hashes for better performance
    private readonly int speedHash = Animator.StringToHash("Speed");
    private readonly int deadHash = Animator.StringToHash("Dead");
    private readonly int chasingHash = Animator.StringToHash("Chasing");
    private readonly int attackHash = Animator.StringToHash("Attack");

    public Collider hitbox;
    public Collider hurtbox;
    public Collider targetbox;
    public ParticleSystem evilParticles;
    public ParticleSystem healParticles;

    [Header("Alert")]
    public GameObject alertObject;
    public GameObject questionObject;
    public bool foundPlayer = false;
    public EnemyGroup group;

    [Header("Variable Properties")]
    public Healthbar Healthbar => _healthBar;
    public float MaxHealth => _maxHealth;
    public float CurrentHealth => _currentHealth;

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
        if (isDead) return;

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
        if (_currentHealth <= 0 && !isDead)
        {
            Die();
        }
    }

    private void Die()
    {
        isDead = true;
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
        StartCoroutine(DestroyAfterDeath());
    }

    private IEnumerator DestroyAfterDeath()
    {
        if (healParticles != null) healParticles.Play();
        _healthBar.gameObject.SetActive(false);
        if (hitbox != null) hitbox.enabled = false;
        if (hurtbox != null) hurtbox.enabled = false;
        if (targetbox != null) targetbox.enabled = false;
        yield return new WaitForSeconds(deathAnimationTime);
        //Destroy(gameObject);
        if(evilParticles != null) evilParticles.Stop();
        
    }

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
        Gizmos.DrawWireSphere(patrolCenter.position, sphereRange);
    }
}