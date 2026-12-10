using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    public GameObject attackPrefab;
    public Transform attackPoint;
    public float attackCooldown = 0.5f;

    private float lastAttackTime;
    private PlayerStats stats;
    private AmiyaQ amiyaQ;
    private KakaruPassive kakaruPassive;
    private JinchuuPassive jinchuuPassive;
    private JinchuuE jinchuuE;
    private AmiyaPassive amiyaPassive;
    private AmiyaW amiyaW;

    void Start()
    {
        stats = GetComponent<PlayerStats>();
        amiyaQ = GetComponent<AmiyaQ>();
        kakaruPassive = GetComponent<KakaruPassive>();
        jinchuuPassive = GetComponent<JinchuuPassive>();
        jinchuuE = GetComponent<JinchuuE>();
        amiyaPassive = GetComponent<AmiyaPassive>();
        amiyaW = GetComponent<AmiyaW>();
    }

    public void DoAttack(GameObject target)
    {
        if (Time.time - lastAttackTime < attackCooldown) return;
        lastAttackTime = Time.time;
        if (target == null) return;

        if (attackPoint == null || attackPrefab == null)
        {
            Debug.LogError($"{name}: Attack Point 또는 Attack Prefab이 비어 있어 평타를 쏠 수 없음");
            return;
        }
        Debug.Log($"평타 발사: {target.name}");

        GameObject atk = Instantiate(
            attackPrefab, attackPoint.position, Quaternion.identity);
        Vector3 dir = (target.transform.position
            - attackPoint.position).normalized;
        atk.transform.forward = dir;

        Bullet bullet = atk.GetComponent<Bullet>();
        if (bullet != null)
        {
            bullet.SetTarget(target);
            if (stats != null)
            {
                // 아미야 Q 중에는 평타가 마법 피해로 전환
                bool magic = amiyaQ != null && amiyaQ.IsActive;
                bullet.SetDamage(stats.attackPower,
                    magic ? DamageType.Magic : DamageType.Physical);
            }
        }

        if (kakaruPassive != null) kakaruPassive.OnAttackHit(target);
        if (jinchuuPassive != null) jinchuuPassive.OnHit();
        if (jinchuuE != null && jinchuuE.IsEmpowered)
            jinchuuE.OnEmpoweredHit(target);
        if (amiyaPassive != null) amiyaPassive.OnHit();
        if (amiyaW != null) amiyaW.RegisterHit(target);
    }
}
