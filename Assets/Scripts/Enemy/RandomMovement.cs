using UnityEngine;
using UnityEngine.AI;

public class RandomMovement : MonoBehaviour
{
    private NavMeshAgent agent;
    private Animator anim;
 
    public float sphereRange;
    public float maxRange = 1.0f;
    public Transform centrePoint;

    [Header("Patrol Settings")]
    public float minStopTime = 1.0f;
    public float maxStopTime = 3.0f;
    public float minWalkTime = 2.0f;
    public float maxWalkTime = 5.0f;

    private bool isMoving = false;
    private float actionTimer = 0f;
    private float currentActionTime = 0f;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        
        SetIdle();
    }

    void Update()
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

        UpdateAnimation();
    }

    void SetIdle()
    {
        isMoving = false;
        agent.isStopped = true;
        actionTimer = 0f;
        currentActionTime = Random.Range(minStopTime, maxStopTime);
    }

    void SetRandomDestination()
    {
        Vector3 point;
        if (RandomPoint(centrePoint.position, sphereRange, out point))
        {
            Debug.DrawRay(point, Vector3.up, Color.blue, 1.0f);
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

    void UpdateAnimation()
    {
        float speed = agent.velocity.magnitude;
        anim.SetFloat("Speed", speed);
    }

    bool RandomPoint(Vector3 center, float range, out Vector3 result)
    {
        // Documentation Example:
        
        // for (int i = 0; i < 30; i++)
        // {
        //     Vector3 randomPoint = center + Random.insideUnitSphere * range;
        //     NavMeshHit hit;
        //     if (NavMesh.SamplePosition(randomPoint, out hit, 1.0f, NavMesh.AllAreas))
        //     {
        //         result = hit.position;
        //         return true;
        //     }
        // }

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
}
