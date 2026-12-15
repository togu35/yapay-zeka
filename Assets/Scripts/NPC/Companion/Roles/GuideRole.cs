using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Görev 1 (Yol) rolü.
///  - Görev rolü (3. dal): Oyuncuya çıkışa giden yolu gösterir; önden yürür, oyuncu geride kalırsa durup bekler.
///  - Müdahale (1. dal): Oyuncu uzun süre yanlış yönde ilerlerse (çıkışa olan yol mesafesi artıyorsa)
///    oyuncunun yanına döner ve yolu yeniden başlatır.
/// </summary>
[RequireComponent(typeof(CompanionMovement))]
public class GuideRole : MonoBehaviour, ICompanionRole, IDebuggable
{
    [SerializeField] private int quest = 1;
    [Tooltip("Görev 1'in çıkışı (K1 kapısının önü).")]
    [SerializeField] private Transform exitTarget;

    [Header("Önden yürü / bekle")]
    [Tooltip("Oyuncu bundan uzaktaysa dur ve bekle.")]
    [SerializeField] private float waitForPlayerDistance = 6f;
    [Tooltip("Beklerken oyuncu bu kadar yaklaşınca yürümeye devam et.")]
    [SerializeField] private float resumeDistance = 3.5f;

    [Header("Yanlış yön algılama")]
    [Tooltip("Oyuncunun çıkışa yol mesafesini bu aralıkla (saniye) ölç.")]
    [SerializeField] private float checkInterval = 0.5f;
    [Tooltip("En iyi mesafeden bu kadar fazla uzaklaşırsa yanlış yönde say.")]
    [SerializeField] private float wrongWayMargin = 3f;
    [Tooltip("Bu kadar süre (saniye) yanlış yönde kalırsa müdahale et.")]
    [SerializeField] private float wrongWayTime = 4f;
    [Tooltip("Müdahalede oyuncuya bu kadar yaklaşınca yolu yeniden başlat.")]
    [SerializeField] private float rejoinDistance = 2.5f;

    private CompanionMovement movement;
    private CompanionBark bark;
    private NavMeshPath scratch;
    private bool waiting;
    private float checkTimer;
    private float bestPlayerDistance = float.MaxValue;
    private float wrongTimer;
    private float lastIntervRepath;

    public int Quest => quest;
    public string Label => waiting ? "Rehber: oyuncuyu bekle" : "Rehber: önden yürü";
    public bool WantsIntervention { get; private set; }

    /// <summary>Oyuncunun çıkışa NavMesh yolu uzunluğu (hata ayıklama ve rapor için).</summary>
    public float PlayerDistanceToExit { get; private set; }
    public float WrongWaySeconds => wrongTimer;

    /// <summary>Köpeğin çıkışa NavMesh yolu uzunluğu.</summary>
    public float DogDistanceToExit { get; private set; } = -1f;

    private void Awake()
    {
        movement = GetComponent<CompanionMovement>();
        bark = GetComponent<CompanionBark>();
        scratch = new NavMeshPath();
    }

    private void Update()
    {
        if (exitTarget == null || movement.Player == null) return;
        if (QuestManager.Instance != null && QuestManager.Instance.ActiveQuest != quest) return;

        checkTimer -= Time.deltaTime;
        if (checkTimer > 0f) return;
        checkTimer = checkInterval;

        PlayerDistanceToExit = PathLength(movement.Player.position, exitTarget.position);
        DogDistanceToExit = PathLength(transform.position, exitTarget.position);
        if (PlayerDistanceToExit < 0f) return;

        if (PlayerDistanceToExit < bestPlayerDistance) bestPlayerDistance = PlayerDistanceToExit;

        if (PlayerDistanceToExit > bestPlayerDistance + wrongWayMargin) wrongTimer += checkInterval;
        else wrongTimer = 0f;

        if (wrongTimer >= wrongWayTime) WantsIntervention = true;
    }

public NodeStatus TickRole()
    {
        if (exitTarget == null) return NodeStatus.Failure;

        // Oyuncu çıkışa köpekten daha yakınsa (ör. kısa yoldan, kapıdan geçtiyse) geride kalmış sayılmaz:
        // köpek beklemez, çıkışa yürümeye devam eder.
        float dogToExit = DogDistanceToExit; // her karede değil, Update'te aralıkla ölçülür
        bool playerAhead = PlayerDistanceToExit >= 0f && dogToExit >= 0f && PlayerDistanceToExit + 1f < dogToExit;

        float d = movement.DistanceToPlayer;
        if (playerAhead) waiting = false;
        else if (!waiting && d > waitForPlayerDistance) waiting = true;
        else if (waiting && d < resumeDistance) waiting = false;

        if (waiting)
        {
            movement.Wait();
            return NodeStatus.Running;
        }

        if (movement.CurrentMode != CompanionMovement.Mode.GoTo ||
            (movement.Follower.Destination - exitTarget.position).sqrMagnitude > 0.25f)
            movement.GoTo(exitTarget.position);

        return NodeStatus.Running;
    }

    public NodeStatus TickIntervention()
    {
        if (!WantsIntervention) return NodeStatus.Failure;

        if (movement.DistanceToPlayer <= rejoinDistance)
        {
            if (bark != null) bark.Show("Bu taraftan!", 2f);
            WantsIntervention = false;
            wrongTimer = 0f;
            bestPlayerDistance = PlayerDistanceToExit; // yolu buradan yeniden başlat
            waiting = false;
            movement.GoTo(exitTarget.position);
            return NodeStatus.Success;
        }

        if (Time.time - lastIntervRepath > 0.5f)
        {
            lastIntervRepath = Time.time;
            movement.GoTo(movement.Player.position);
        }
        return NodeStatus.Running;
    }

    public void ResetRole()
    {
        waiting = false;
        WantsIntervention = false;
        wrongTimer = 0f;
        bestPlayerDistance = float.MaxValue;
    }

    private float PathLength(Vector3 from, Vector3 to)
    {
        if (!NavMesh.SamplePosition(from, out var a, 2f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(to, out var b, 2f, NavMesh.AllAreas) ||
            !NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, scratch) ||
            scratch.status != NavMeshPathStatus.PathComplete)
            return -1f;

        float len = 0f;
        var c = scratch.corners;
        for (int i = 1; i < c.Length; i++) len += Vector3.Distance(c[i - 1], c[i]);
        return len;
    }


public void AppendDebugText(System.Text.StringBuilder sb)
    {
        if (QuestManager.Instance != null && QuestManager.Instance.ActiveQuest != quest) return;
        sb.Append("Oyuncu→çıkış: ").Append(PlayerDistanceToExit.ToString("0.0"));
        if (wrongTimer > 0f) sb.Append("  yanlış yön ").Append(wrongTimer.ToString("0.0")).Append("/").Append(wrongWayTime.ToString("0")).Append(" sn");
        sb.Append('\n');
    }

    public void DrawDebug(AIDebugDraw draw)
    {
        if (exitTarget == null) return;
        if (QuestManager.Instance != null && QuestManager.Instance.ActiveQuest != quest) return;
        draw.Circle(exitTarget.position, 0.8f, Color.green);
        if (movement.Player != null)
            draw.Circle(transform.position, waitForPlayerDistance, new Color(0.3f, 0.8f, 1f, 0.5f));
    }
}
