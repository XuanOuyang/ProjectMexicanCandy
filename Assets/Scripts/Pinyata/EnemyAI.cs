using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    [Header("Targeting Settings")]
    public string[] playerTags = new string[] { "Player 1", "Player 2" };

    [Header("Attack Settings")]
    public float attackRange = 1.5f;
    public float maxAttackHeight = 2f;      // Allowed height difference between pivots
    [Range(0.1f, 1f)]
    public float stopAtRangeFraction = 0.8f; // Stop slightly inside attack range
    public int damage = 1;
    public float attackCooldown = 1f;
    public float targetUpdateRate = 0.2f;

    private NavMeshAgent agent;
    private Transform currentTarget;
    private float lastAttackTime;
    private float nextTargetUpdateTime;

    private Pinyata pinyata;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        pinyata = GetComponent<Pinyata>();

        // Keeps the enemy from walking into the middle of the player
        if (agent != null) agent.stoppingDistance = attackRange * stopAtRangeFraction;
    }

    void Update()
    {
        // Don't run AI destination calls if agent isn't active or on the NavMesh yet
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        if (Time.time >= nextTargetUpdateTime)
        {
            nextTargetUpdateTime = Time.time + targetUpdateRate;
            currentTarget = GetClosestValidPlayer();

            if (currentTarget != null)
                agent.SetDestination(currentTarget.position);
            else
                agent.ResetPath();
        }

        if (IsValidTarget(currentTarget) && IsInAttackRange(currentTarget))
        {
            TryAttack(currentTarget);
        }
    }

    bool IsInAttackRange(Transform target)
    {
        Vector3 offset = target.position - transform.position;
        if (Mathf.Abs(offset.y) > maxAttackHeight) return false;

        offset.y = 0f; // Measure range along the ground
        return offset.magnitude <= attackRange;
    }

    Transform GetClosestValidPlayer()
    {
        Transform closest = null;
        float closestDistance = Mathf.Infinity;

        foreach (string playerTag in playerTags)
        {
            foreach (GameObject playerObj in GameObject.FindGameObjectsWithTag(playerTag))
            {
                Transform playerTransform = playerObj.transform;
                if (!IsValidTarget(playerTransform)) continue;

                float distance = Vector3.Distance(transform.position, playerTransform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = playerTransform;
                }
            }
        }

        return closest;
    }

    bool IsValidTarget(Transform player)
    {
        if (player == null) return false;

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        if (health == null) return false;

        return !health.isDead && !health.isDowned;
    }

    void TryAttack(Transform target)
    {
        if (Time.time - lastAttackTime < attackCooldown) return;

        lastAttackTime = Time.time;
        if (pinyata != null) pinyata.PlayScalePunch();
        target.GetComponent<PlayerHealth>().TakeDamage(damage);
    }
}