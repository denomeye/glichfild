using UnityEngine;

[RequireComponent(typeof(PlayerExperience))]
public class AlphaDebug : MonoBehaviour
{
    public bool debugEnabled = true;

    private PlayerStats stats;
    private PlayerExperience exp;
    private SkillBase[] skills; // Q, W, E, R
    private bool noCooldown;
    private bool showHelp = true;
    private TeamMember teamMember;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        exp = GetComponent<PlayerExperience>();

        SkillController sc = GetComponent<SkillController>();
        skills = new SkillBase[] { sc.skillQ, sc.skillW, sc.skillE, sc.skillR };
    }

    void Update()
    {
        if (!debugEnabled) return;

        if (teamMember == null) teamMember = GetComponent<TeamMember>();

        if (Input.GetKeyDown(KeyCode.F2)) exp.LevelUp();

        if (Input.GetKeyDown(KeyCode.F3))
        {
            stats.Heal(stats.maxHp);
            stats.ChargeMana(stats.maxMana);
        }

        if (Input.GetKeyDown(KeyCode.F4)) ResetCooldowns();
        if (Input.GetKeyDown(KeyCode.F5)) noCooldown = !noCooldown;
        if (Input.GetKeyDown(KeyCode.F6)) exp.xpPaused = !exp.xpPaused;
        if (Input.GetKeyDown(KeyCode.F7)) stats.TakeDamage(100f, DamageType.Physical);
        if (Input.GetKeyDown(KeyCode.F8)) stats.TakeDamage(100f, DamageType.Magic);
        if (Input.GetKeyDown(KeyCode.Delete)) stats.TakeDamage(99999f, DamageType.True);
        if (Input.GetKeyDown(KeyCode.F9)) showHelp = !showHelp;
        if (Input.GetKeyDown(KeyCode.F10) && teamMember != null)
            teamMember.team = teamMember.team == Team.Blue ? Team.Red : Team.Blue;

        if (noCooldown) ResetCooldowns();
    }

    void ResetCooldowns()
    {
        foreach (SkillBase s in skills)
            if (s != null) s.ResetCooldown();
    }

    void OnGUI()
    {
        if (!debugEnabled || !showHelp) return;

        float need = stats.level < PlayerStats.MaxLevel && stats.level - 1 < exp.xpToNextLevel.Length
            ? exp.xpToNextLevel[stats.level - 1] : 0f;

        GUI.Label(new Rect(10, 10, 480, 140),
            $"Lv {stats.level}  HP {stats.currentHp:0}/{stats.maxHp:0}  XP {exp.currentXp:0}/{need:0}  SP {exp.skillPoints}  Team {(teamMember != null ? teamMember.team.ToString() : "-")}\n" +
            "F2 레벨업 / F3 체력,마나 회복 / F4 쿨타임 초기화\n" +
            $"F5 쿨타임 무제한 [{(noCooldown ? "ON" : "OFF")}] / F6 경험치 정지 [{(exp.xpPaused ? "ON" : "OFF")}]\n" +
            "F7 물리100 피해 / F8 마법100 피해 / Delete 즉사\n" +
            "F9 이 창 숨기기 / F10 팀 전환(Blue/Red)\n" +
            "Ctrl+Q,W,E,R 스킬 습득");
    }
}
