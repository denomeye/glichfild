using UnityEngine;

public enum DamageType { Physical, Magic, True }

public static class DamageCalc
{
    // 피해 x 100 / (100 + 방어력 또는 마법저항력). 고정 피해는 감소 없음
    // penetration: 방어력/마저 관통 비율 (0.2 = 20%)
    public static float Reduce(float damage, DamageType type, float defense, float magicResist, float penetration = 0f)
    {
        if (type == DamageType.True) return damage;

        float resist = type == DamageType.Physical ? defense : magicResist;
        resist = Mathf.Max(resist, 0f) * (1f - Mathf.Clamp01(penetration));
        return damage * 100f / (100f + resist);
    }
}
