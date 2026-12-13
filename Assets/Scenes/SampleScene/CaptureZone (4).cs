using UnityEngine;

public class CaptureZone : MonoBehaviour
{
    [Header("구역")]
    public string zoneName = "구역";
    public Team ownerTeam = Team.Red;               // 이 땅의 주인. 반대 팀이 점령
    public Vector3 size = new Vector3(10f, 4f, 10f);
    public int labelRow = 0;                        // 화면 안내 문구 줄 위치 (구역이 여러 개면 0, 1, 2...)

    [Header("점령 (초기값은 임의 값, 직접 조절)")]
    public float captureTime = 10f;   // 점령에 필요한 시간(초)
    public float decayRate = 1f;      // 점령자가 없을 때 진행도 감소 속도 (1 = 올라가는 속도와 같음)
    public float lockTime = 60f;      // 점령 성공 후 재점령 불가 시간(초)
    public float rewardXp = 100f;     // 점령 성공 시 점령 팀 전원에게 지급
    public AudioClip captureSound;

    [Header("상대 점령 시뮬레이션 (알파용, 상대 AI가 생기면 끔)")]
    public bool simulateAttackers;
    public float simulatedInterval = 40f;   // 공격이 끝난 뒤 다음 공격까지 대기 시간(초)
    public float simulatedDuration = 15f;   // 한 번 공격이 유지되는 시간(초)

    private float progress;
    private float lockedUntil = -999f;
    private bool attackerIn;
    private bool ownerIn;
    private string message;
    private float messageUntil;
    private float nextSimStart;
    private float simEnd;

    private Team Attacker => ownerTeam == Team.Blue ? Team.Red : Team.Blue;

    public bool IsLocked => Time.time < lockedUntil;

    // 점령 감지(OverlapBox)와 같은 기준으로 구역 안에 있는지 확인
    public bool Contains(Vector3 worldPos)
    {
        Vector3 local = Quaternion.Inverse(transform.rotation) * (worldPos - transform.position);
        Vector3 half = size * 0.5f;
        return Mathf.Abs(local.x) <= half.x
            && Mathf.Abs(local.y) <= half.y
            && Mathf.Abs(local.z) <= half.z;
    }

    void Start()
    {
        nextSimStart = Time.time + simulatedInterval;
    }

    void Update()
    {
        attackerIn = false;
        ownerIn = false;
        if (Time.time < lockedUntil) return;

        Collider[] hits = Physics.OverlapBox(
            transform.position, size * 0.5f, transform.rotation);

        foreach (Collider c in hits)
        {
            TeamMember m = c.GetComponentInParent<TeamMember>();
            if (m == null) continue;

            if (m.team == ownerTeam) ownerIn = true;
            else attackerIn = true;
        }

        if (simulateAttackers)
        {
            if (Time.time >= nextSimStart)
            {
                simEnd = Time.time + simulatedDuration;
                nextSimStart = simEnd + simulatedInterval;
            }
            if (Time.time < simEnd) attackerIn = true;
        }

        // 주인 팀이 함께 있으면 진행도 정지, 점령자가 없으면 감소
        if (attackerIn && !ownerIn) progress += Time.deltaTime;
        else if (!attackerIn) progress -= Time.deltaTime * decayRate;

        progress = Mathf.Clamp(progress, 0f, captureTime);

        if (progress >= captureTime) Complete(Attacker);
    }

    void Complete(Team capturer)
    {
        progress = 0f;
        lockedUntil = Time.time + lockTime;

        foreach (PlayerExperience p in FindObjectsByType<PlayerExperience>(FindObjectsSortMode.None))
        {
            TeamMember m = p.GetComponent<TeamMember>();
            if (m != null && m.team == capturer) p.AddXp(rewardXp);
        }

        if (captureSound != null)
        {
            Vector3 at = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(captureSound, at);
        }

        message = $"{capturer} 팀이 {zoneName} 점령 성공! 경험치 +{rewardXp}";
        messageUntil = Time.time + 4f;
        Debug.Log($"{capturer} 팀이 {zoneName} 점령 성공! 경험치 +{rewardXp}");
    }

    void OnGUI()
    {
        float x = Screen.width / 2f - 200f;
        float y = 10f + labelRow * 90f;

        float wait = lockedUntil - Time.time;
        GUI.Label(new Rect(x, y, 400f, 24f),
            $"{zoneName} 주인: {ownerTeam}" + (wait > 0f ? $"  (재점령 대기 {wait:0}초)" : ""));

        if (ownerIn && attackerIn)
            GUI.Label(new Rect(x, y + 22f, 400f, 24f), "점령 정지: 주인 팀 유닛이 구역 안에 있음");
        else if (progress > 0f)
            GUI.Label(new Rect(x, y + 22f, 400f, 24f),
                $"{Attacker} 팀 점령 중 {progress / captureTime * 100f:0}%");

        if (Time.time < messageUntil)
            GUI.Label(new Rect(x, y + 44f, 400f, 24f), message);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = ownerTeam == Team.Blue ? Color.blue : Color.red;
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
}
