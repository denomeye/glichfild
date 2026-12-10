using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public float maxHp = 100f;
    public float currentHp;
    public float defense;
    public float magicResist;

    [Header("사망 후 부활 (끄면 사망 시 사라짐)")]
    public bool respawn;
    public float respawnTime = 20f;

    private Vector3 spawnPos;
    private Quaternion spawnRot;

    void Awake()
    {
        spawnPos = transform.position;
        spawnRot = transform.rotation;
    }

    // 부활로 다시 활성화될 때도 체력을 가득 채움
    void OnEnable()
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
        if (currentHp <= 0f) return;

        float finalDamage = DamageCalc.Reduce(damage, type, defense, magicResist, penetration);
        currentHp -= finalDamage;
        Debug.Log($"적 피해({type}): {damage} -> {finalDamage:0.#} / 남은 체력: {currentHp:0.#}");

        if (currentHp > 0f) return;

        Debug.Log("적 사망");
        if (respawn)
        {
            Debug.Log($"{name} 사망, {respawnTime}초 뒤 부활");
            new GameObject("RespawnTimer").AddComponent<RespawnTimer>()
                .Begin(gameObject, spawnPos, spawnRot, respawnTime);
            gameObject.SetActive(false);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
