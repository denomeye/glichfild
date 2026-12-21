using UnityEngine;

public class CaptureZone : MonoBehaviour
{
    [Header("구역")]
    public string zoneName = "구역";
    public Team ownerTeam = Team.Red;               // 이 땅의 주인. 반대 팀이 점령
    public Vector3 size = new Vector3(10f, 4f, 10f);
    public int labelRow = 0;                        // 화면 안내 문구 줄 위치 (구역이 여러 개면 0, 1, 2...)

    [Header("거점 규칙")]
    public bool startsNeutral;       // 켜면 주인 없이 시작 (중앙 거점용). 단독으로 먼저 차지한 팀이 주인이 됨
    public bool flipsOwner;          // 켜면 점령 성공 시 점령한 팀이 새 주인이 됨 (중앙 거점용)
    public bool awardsPoint = true;  // 끄면 점령해도 경기 점수가 오르지 않음 (중앙 거점용)
    public CaptureZone gate;         // 지정하면 그 구역을 소유한 팀만 이 구역을 점령할 수 있음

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
    private Team progressTeam;
    private float lockedUntil = -999f;
    private bool hasOwner;
    private bool attackerIn;
    private bool ownerIn;
    private bool contested;
    private bool gateClosed;
    private string message;
    private float messageUntil;
    private float nextSimStart;
    private float simEnd;

    private Team Attacker => ownerTeam == Team.Blue ? Team.Red : Team.Blue;

    public bool HasOwner => hasOwner;
    public Team OwnerTeam => ownerTeam;
    public bool IsLocked => Time.time < lockedUntil;

    // 지금 이 팀이 점령할 수 있는 구역인지 (재점령 대기, 자기 구역, 잠금 조건 확인)
    public bool CanBeCapturedBy(Team team)
    {
        if (IsLocked) return false;
        if (hasOwner && ownerTeam == team) return false;
        return gate == null || (gate.hasOwner && gate.ownerTeam == team);
    }

    // 점령 감지(OverlapBox)와 같은 기준으로 구역 안에 있는지 확인
    public bool Contains(Vector3 worldPos)
    {
        Vector3 local = Quaternion.Inverse(transform.rotation) * (worldPos - transform.position);
        Vector3 half = size * 0.5f;
        return Mathf.Abs(local.x) <= half.x
            && Mathf.Abs(local.y) <= half.y
            && Mathf.Abs(local.z) <= half.z;
    }

    void Awake()
    {
        hasOwner = !startsNeutral;
    }

    void Start()
    {
        nextSimStart = Time.time + simulatedInterval;
    }

    void Update()
    {
        attackerIn = false;
        ownerIn = false;
        contested = false;
        gateClosed = false;
        if (Time.time < lockedUntil) return;

        bool blueIn = false;
        bool redIn = false;

        Collider[] hits = Physics.OverlapBox(
            transform.position, size * 0.5f, transform.rotation);

        foreach (Collider c in hits)
        {
            TeamMember m = c.GetComponentInParent<TeamMember>();
            if (m == null) continue;

            if (m.team == Team.Blue) blueIn = true;
            else redIn = true;
        }

        Team attacker;
        if (hasOwner)
        {
            // 주인이 있는 구역: 주인 반대 팀이 공격, 주인 팀이 있으면 정지
            attacker = Attacker;
            ownerIn = ownerTeam == Team.Blue ? blueIn : redIn;
            attackerIn = attacker == Team.Blue ? blueIn : redIn;

            if (simulateAttackers)
            {
                if (Time.time >= nextSimStart)
                {
                    simEnd = Time.time + simulatedDuration;
                    nextSimStart = simEnd + simulatedInterval;
                }
                if (Time.time < simEnd) attackerIn = true;
            }
        }
        else
        {
            // 주인 없는 구역: 한 팀만 있으면 그 팀이 점령 진행, 두 팀이 함께 있으면 정지
            attacker = blueIn ? Team.Blue : Team.Red;
            attackerIn = blueIn != redIn;
            if (blueIn && redIn)
            {
                ownerIn = true;
                attackerIn = true;
            }
        }

        contested = ownerIn && attackerIn;
        bool gateOpen = gate == null || (gate.hasOwner && gate.ownerTeam == attacker);
        gateClosed = attackerIn && !contested && !gateOpen;

        if (!contested && attackerIn && gateOpen)
        {
            if (progressTeam != attacker)
            {
                progress = 0f;
                progressTeam = attacker;
            }
            progress += Time.deltaTime;
        }
        else if (!contested)
        {
            // 점령하는 팀이 없거나 잠겨 있으면 진행도 감소
            progress -= Time.deltaTime * decayRate;
        }

        progress = Mathf.Clamp(progress, 0f, captureTime);

        if (progress >= captureTime) Complete(progressTeam);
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

        if (awardsPoint && MatchManager.Instance != null)
            MatchManager.Instance.AddCapturePoint(capturer);

        // 점령한 팀이 새 주인이 되고, 재점령 대기 후 상대 팀이 점령할 수 있음
        if (flipsOwner)
        {
            ownerTeam = capturer;
            hasOwner = true;
        }

        if (captureSound != null)
        {
            Vector3 at = Camera.main != null ? Camera.main.transform.position : transform.position;
            AudioSource.PlayClipAtPoint(captureSound, at);
        }

        message = $"{capturer} 팀이 {zoneName} 점령 성공! 경험치 +{rewardXp}" + (awardsPoint ? ", 점수 획득" : "");
        messageUntil = Time.time + 4f;
        Debug.Log($"{capturer} 팀이 {zoneName} 점령 성공! 경험치 +{rewardXp}");
    }

    void OnGUI()
    {
        float x = Screen.width / 2f - 200f;
        float y = 10f + labelRow * 90f;

        float wait = lockedUntil - Time.time;
        string owner = hasOwner ? ownerTeam.ToString() : "없음";
        GUI.Label(new Rect(x, y, 400f, 24f),
            $"{zoneName} 주인: {owner}" + (wait > 0f ? $"  (재점령 대기 {wait:0}초)" : ""));

        if (contested)
            GUI.Label(new Rect(x, y + 22f, 400f, 24f),
                hasOwner ? "점령 정지: 주인 팀 유닛이 구역 안에 있음" : "점령 정지: 두 팀이 함께 있음");
        else if (gateClosed)
            GUI.Label(new Rect(x, y + 22f, 400f, 24f), $"잠김: {gate.zoneName}을(를) 먼저 차지해야 함");
        else if (progress > 0f)
            GUI.Label(new Rect(x, y + 22f, 400f, 24f),
                $"{progressTeam} 팀 점령 중 {progress / captureTime * 100f:0}%");

        if (Time.time < messageUntil)
            GUI.Label(new Rect(x, y + 44f, 400f, 24f), message);
    }

    void OnDrawGizmos()
    {
        bool owned = Application.isPlaying ? hasOwner : !startsNeutral;
        Gizmos.color = !owned ? Color.gray : (ownerTeam == Team.Blue ? Color.blue : Color.red);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
}
