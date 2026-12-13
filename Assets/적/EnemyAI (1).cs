using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("팀")]
    public Team team = Team.Red;

    [Header("이동/공격 (초기값은 임의 값, 직접 조절)")]
    public float moveSpeed = 3f;
    public float detectRange = 8f;      // 이 거리 안의 상대 팀 유닛을 추적
    public float attackRange = 1.5f;
    public float attackDamage = 40f;
    public float attackCooldown = 1f;   // 공격 간격(초)

    private NavMeshAgent agent;
    private PlayerStats target;
    private float lastAttackTime = -999f;
    private float nextSearchTime;
    private float nextRepathTime;
    private float nextZoneSearchTime;
    private CaptureZone objective;
    private bool warned;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.stoppingDistance = attackRange * 0.8f;

        TeamMember member = GetComponent<TeamMember>();
        if (member == null) member = gameObject.AddComponent<TeamMember>();
        member.team = team;
    }

    // 부활로 다시 활성화될 때도 둔화에 걸린 속도를 원래대로 복구
    void OnEnable()
    {
        agent.speed = moveSpeed;
        target = null;
    }

    void Update()
    {
        // 기절(EnemyStatus)로 Agent가 꺼져 있는 동안은 이동도 공격도 하지 않음
        if (!agent.enabled) return;

        if (!agent.isOnNavMesh)
        {
            if (!warned)
            {
                warned = true;
                Debug.LogWarning($"{name}: NavMesh 위에 있지 않아 이동할 수 없음");
            }
            return;
        }

        if (Time.time >= nextSearchTime)
        {
            nextSearchTime = Time.time + 0.25f;
            FindTarget();
        }

        // 탐지 범위 안에 상대가 없으면 점령 목표로 이동
        if (target == null)
        {
            GoToObjective();
            return;
        }

        agent.stoppingDistance = attackRange * 0.8f;

        if (FlatDistance(target.transform.position) > attackRange)
        {
            if (Time.time >= nextRepathTime)
            {
                nextRepathTime = Time.time + 0.2f;
                agent.SetDestination(target.transform.position);
            }
            return;
        }

        agent.ResetPath();

        Vector3 look = target.transform.position - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(look);

        if (Time.time - lastAttackTime >= attackCooldown)
        {
            lastAttackTime = Time.time;
            target.TakeDamage(attackDamage, DamageType.Physical);
        }
    }

    // 점령 가능한(상대 팀 소유, 재점령 대기 아님) 가장 가까운 구역으로 이동해 구역 안에 머무름
    void GoToObjective()
    {
        if (Time.time >= nextZoneSearchTime)
        {
            nextZoneSearchTime = Time.time + 1f;
            objective = FindObjective();
        }

        if (objective == null || objective.Contains(transform.position))
        {
            if (agent.hasPath) agent.ResetPath();
            return;
        }

        if (Time.time < nextRepathTime) return;
        nextRepathTime = Time.time + 0.5f;

        agent.stoppingDistance = 0.3f;
        if (NavMesh.SamplePosition(objective.transform.position, out NavMeshHit hit, 10f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    CaptureZone FindObjective()
    {
        CaptureZone best = null;
        float bestDist = float.MaxValue;

        foreach (CaptureZone z in FindObjectsByType<CaptureZone>(FindObjectsSortMode.None))
        {
            if (z.ownerTeam == team || z.IsLocked) continue;

            float d = FlatDistance(z.transform.position);
            if (d < bestDist)
            {
                bestDist = d;
                best = z;
            }
        }
        return best;
    }

    // 탐지 범위 안에서 가장 가까운 살아 있는 상대 팀 플레이어
    void FindTarget()
    {
        target = null;
        float best = detectRange;

        foreach (TeamMember m in FindObjectsByType<TeamMember>(FindObjectsSortMode.None))
        {
            if (m.team == team) continue;

            PlayerStats stats = m.GetComponent<PlayerStats>();
            if (stats == null || stats.isDead) continue;

            float d = FlatDistance(m.transform.position);
            if (d <= best)
            {
                best = d;
                target = stats;
            }
        }
    }

    float FlatDistance(Vector3 p)
    {
        Vector3 d = p - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
