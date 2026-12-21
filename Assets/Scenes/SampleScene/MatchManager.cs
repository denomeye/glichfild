using UnityEngine;
using UnityEngine.SceneManagement;

public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance { get; private set; }

    [Header("경기 설정")]
    public float matchTime = 1800f;     // 제한 시간 30분
    public float overtimeTime = 600f;   // 연장전 1회당 10분
    public int pointsPerCapture = 1;    // 점령 1회당 점수
    public string mainMenuScene = "MainMenu";

    private enum State { Playing, Voting, Finished }

    private State state = State.Playing;
    private float remaining;
    private int blueScore;
    private int redScore;
    private bool isDraw;
    private Team winner;
    private Team localTeam = Team.Blue;

    private GUIStyle titleStyle, bodyStyle, buttonStyle, hudStyle;

    void Awake()
    {
        Instance = this;
        remaining = matchTime;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (state != State.Playing) return;

        remaining -= Time.deltaTime;
        if (remaining <= 0f) EndOfTime();
    }

    // CaptureZone에서 점령에 성공할 때 호출
    public void AddCapturePoint(Team team)
    {
        if (state == State.Finished) return;

        if (team == Team.Blue) blueScore += pointsPerCapture;
        else redScore += pointsPerCapture;
    }

    void EndOfTime()
    {
        remaining = 0f;

        if (blueScore != redScore)
        {
            Finish(false, blueScore > redScore ? Team.Blue : Team.Red);
            return;
        }

        // 동점이면 경기를 멈추고 연장전 투표
        state = State.Voting;
        Time.timeScale = 0f;
    }

    // 알파에서는 사람이 한 명이라 그 한 명의 선택이 곧 투표 결과
    void Vote(bool accept)
    {
        if (accept)
        {
            remaining = overtimeTime;
            state = State.Playing;
            Time.timeScale = 1f;
        }
        else
        {
            Finish(true, Team.Blue);
        }
    }

    void Finish(bool draw, Team winningTeam)
    {
        state = State.Finished;
        isDraw = draw;
        winner = winningTeam;

        PlayerExperience player = FindFirstObjectByType<PlayerExperience>();
        TeamMember member = player != null ? player.GetComponent<TeamMember>() : null;
        if (member != null) localTeam = member.team;

        Time.timeScale = 0f;
    }

    void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    // ---------------- 화면 ----------------

    void EnsureStyles()
    {
        if (titleStyle != null) return;

        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20 };
        hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.UpperRight };
    }

    void OnGUI()
    {
        EnsureStyles();

        int sec = Mathf.CeilToInt(Mathf.Max(remaining, 0f));
        GUI.Label(new Rect(Screen.width - 270f, 10f, 260f, 60f),
            $"남은 시간 {sec / 60:00}:{sec % 60:00}\nBlue {blueScore} : {redScore} Red", hudStyle);

        if (state == State.Playing) return;

        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float w = 460f, h = 260f;
        Rect box = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);
        GUI.Box(box, GUIContent.none);

        if (state == State.Voting) DrawVote(box);
        else DrawResult(box);
    }

    void DrawVote(Rect box)
    {
        GUI.Label(new Rect(box.x, box.y + 20f, box.width, 60f), "무승부", titleStyle);
        GUI.Label(new Rect(box.x + 20f, box.y + 90f, box.width - 40f, 70f),
            $"Blue {blueScore} : {redScore} Red\n연장전을 진행할까요? (수락 시 {Mathf.RoundToInt(overtimeTime / 60f)}분 추가)", bodyStyle);

        if (GUI.Button(new Rect(box.x + 30f, box.y + 180f, 190f, 50f), "수락", buttonStyle)) Vote(true);
        if (GUI.Button(new Rect(box.x + 240f, box.y + 180f, 190f, 50f), "거절 (무승부로 종료)", buttonStyle)) Vote(false);
    }

    void DrawResult(Rect box)
    {
        string title = isDraw ? "무승부" : (winner == localTeam ? "승리!" : "패배");

        GUI.Label(new Rect(box.x, box.y + 20f, box.width, 60f), title, titleStyle);
        GUI.Label(new Rect(box.x + 20f, box.y + 100f, box.width - 40f, 50f),
            $"Blue {blueScore} : {redScore} Red", bodyStyle);

        if (GUI.Button(new Rect(box.x + 30f, box.y + 180f, 190f, 50f), "다시 시작", buttonStyle)) Restart();
        if (GUI.Button(new Rect(box.x + 240f, box.y + 180f, 190f, 50f), "메인 메뉴", buttonStyle)) GoToMenu();
    }
}
