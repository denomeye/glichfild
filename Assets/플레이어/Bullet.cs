using UnityEngine;
using static UnityEngine.GraphicsBuffer;

public class Bullet : MonoBehaviour
{
    public float speed = 20f;
    public float damage = 30f; // 발사한 쪽이 SetDamage로 덮어씀 (안 쓰면 기본값)

    private GameObject target;
    private DamageType damageType = DamageType.Physical;

    // 타겟 지정 함수 추가
    public void SetTarget(GameObject t)
    {
        target = t;
    }

    public void SetDamage(float amount, DamageType type = DamageType.Physical)
    {
        damage = amount;
        damageType = type;
    }

    void Update()
    {
        if (target != null)
        {
            // 타겟 방향으로 이동
            Vector3 dir = (target.transform.position - transform.position).normalized;
            transform.position += dir * speed * Time.deltaTime;

            // 근접하면 적중
            if (Vector3.Distance(transform.position, target.transform.position) < 1.2f)
            {
                EnemyHealth eh = target.GetComponent<EnemyHealth>();
                if (eh != null) eh.TakeDamage(damage, damageType);
                else Debug.LogWarning($"평타 적중했지만 {target.name}에 EnemyHealth가 없음");
                Destroy(gameObject);
            }
        }
        else
        {
            // 타겟 없으면 기존처럼 직진
            transform.position += transform.forward * speed * Time.deltaTime;
        }
    }

    void Start()
    {
        Destroy(gameObject, 3f);
    }
}
