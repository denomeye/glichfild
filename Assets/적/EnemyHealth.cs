using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public float maxHp = 100f;
    public float currentHp;
    public float defense;
    public float magicResist;

    void Start()
    {
        currentHp = maxHp;
    }

    // 기존 스킬 호출용: 이미 계산된 값이라 감소 없이 그대로 적용
    public void TakeDamage(int damage)
    {
        TakeDamage((float)damage, DamageType.True);
    }

    public void TakeDamage(float damage, DamageType type, float penetration = 0f)
    {
        float finalDamage = DamageCalc.Reduce(damage, type, defense, magicResist, penetration);
        currentHp -= finalDamage;
        Debug.Log($"적 피해({type}): {damage} -> {finalDamage:0.#} / 남은 체력: {currentHp:0.#}");

        if (currentHp <= 0)
        {
            Debug.Log("적 사망");
            Destroy(gameObject);
        }
    }
}
