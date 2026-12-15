using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Görev 2 bekçisi. Karar katmanı State desenli bir FSM'dir (Devriye, Şüphelen, Kovala, Ara).
/// Hareket: Vehicle (kendi araç modelimiz) + PathFollower; Devriye yol takibi, Kovala Pursuit kullanır.
/// Algı: Vision (koni + görüş hattı), Hearing (koşan oyuncu), SensoryMemory (son konum + zaman).
/// </summary>
[RequireComponent(typeof(Vehicle), typeof(PathFollower))]
[RequireComponent(typeof(Vision), typeof(Hearing), typeof(SensoryMemory))]
public class Guard : MonoBehaviour, IDebuggable
{
    public static readonly List<Guard> All = new List<Guard>();

    [Header("Görev")]
    [SerializeField] private int quest = 2;

    [Header("Devriye")]
    [Tooltip("Devriye rotası (sırayla, döngü).")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float patrolSpeed = 2.5f;

    [Header("Şüphelen / Ara")]
    [SerializeField] private float suspectSpeed = 3f;
    [Tooltip("Görülen oyuncu için farkındalık artış hızı (1/sn). Farkındalık 1 olunca Kovala.")]
    [SerializeField] private float awarenessRate = 1.6f;
    [Tooltip("Oyuncu bu mesafeden yakında görülürse anında Kovala.")]
    [SerializeField] private float instantChaseDistance = 4f;
    [SerializeField] private float awarenessDecay = 0.4f;
    [SerializeField] private float searchDuration = 6f;
    [SerializeField] private float searchRadius = 4f;

    [Header("Kovala")]
    [SerializeField] private float chaseSpeed = 5.5f;
    [Tooltip("Oyuncu bu mesafeye girerse yakalanır, görev başarısız olur.")]
    [SerializeField] private float captureDistance = 1.2f;
    [Tooltip("Oyuncuyu bu kadar süre görmezse Ara'ya geç.")]
    [SerializeField] private float lostSightTime = 1.5f;

    public Vehicle Vehicle { get; private set; }
    public PathFollower Follower { get; private set; }
    public Vision Vision { get; private set; }
    public Hearing Hearing { get; private set; }
    public SensoryMemory Memory { get; private set; }
    public StateMachine<Guard> FSM { get; private set; }
    public Transform Player { get; private set; }
    public Vector3 PlayerVelocity { get; private set; }

    /// <summary>0-1 arası farkındalık. Görüldükçe artar, görülmeyince azalır.</summary>
    public float Awareness { get; private set; }
    public float TimeSinceSeen => Time.time - lastSeenTime;
    public int Quest => quest;

    public float PatrolSpeed => patrolSpeed;
    public float SuspectSpeed => suspectSpeed;
    public float ChaseSpeed => chaseSpeed;
    public float CaptureDistance => captureDistance;
    public float LostSightTime => lostSightTime;
    public float SearchDuration => searchDuration;
    public float SearchRadius => searchRadius;
    public int WaypointCount => waypoints != null ? waypoints.Length : 0;
    public int WaypointIndex { get; set; }

    /// <summary>Bekçi oyuncuya tehdit oluşturuyor mu (Şüphelen ya da Kovala ya da Ara)?</summary>
    public bool IsAlerted => FSM != null && !FSM.IsIn(GuardPatrol.Instance);

    private enum Move { None, Path, Pursuit }
    private Move move;
    private float lastSeenTime = -999f;
    private Vector3 lastPlayerPos;
    private Vector3 startPos;
    private Quaternion startRot;

    private void Awake()
    {
        Vehicle = GetComponent<Vehicle>();
        Follower = GetComponent<PathFollower>();
        Vision = GetComponent<Vision>();
        Hearing = GetComponent<Hearing>();
        Memory = GetComponent<SensoryMemory>();
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { Player = p.transform; lastPlayerPos = Player.position; }
        startPos = transform.position;
        startRot = transform.rotation;
        FSM = new StateMachine<Guard>(this);
    }

    private void Start()
    {
        FSM.ChangeState(GuardPatrol.Instance);
        if (QuestManager.Instance != null) QuestManager.Instance.QuestFailed += OnQuestFailed;
    }

    private void OnEnable() { All.Add(this); }
    private void OnDisable() { All.Remove(this); }

    private void OnDestroy()
    {
        if (QuestManager.Instance != null) QuestManager.Instance.QuestFailed -= OnQuestFailed;
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        // Algı → bellek ve farkındalık (yeniden başlama korumasında oyuncu algılanmaz)
        bool grace = QuestManager.Instance != null && QuestManager.Instance.InRespawnGrace;
        if (Vision.CanSeeTarget && !grace)
        {
            Memory.Record(Player.position, SensoryMemory.Sense.Sight);
            lastSeenTime = Time.time;
            float d = Flat(Player.position - transform.position).magnitude;
            Awareness = d <= instantChaseDistance ? 1f : Mathf.Min(1f, Awareness + awarenessRate * dt);
        }
        else
        {
            Awareness = Mathf.Max(0f, Awareness - awarenessDecay * dt);
        }
        if (Hearing.HeardTarget && !grace) Memory.Record(Hearing.HeardPosition, SensoryMemory.Sense.Sound);

        FSM.Update(dt);
    }

    private void FixedUpdate()
    {
        if (Player != null)
        {
            PlayerVelocity = (Player.position - lastPlayerPos) / Time.fixedDeltaTime;
            lastPlayerPos = Player.position;
        }

        switch (move)
        {
            case Move.Path: Follower.Tick(Time.fixedDeltaTime); break;
            case Move.Pursuit: Vehicle.AddForce(SteeringBehaviors.Pursuit(Vehicle, Player.position, PlayerVelocity)); break;
            default: Vehicle.AddForce(-Vehicle.Velocity); break;
        }
    }

    // ---- Durumların kullandığı hareket komutları ----

    public void MoveTo(Vector3 destination, float speed)
    {
        Vehicle.MaxSpeed = speed;
        if (move != Move.Path || (Follower.Destination - destination).sqrMagnitude > 0.5f)
            Follower.SetDestination(destination);
        move = Move.Path;
    }

    public void PursuePlayer(float speed)
    {
        Vehicle.MaxSpeed = speed;
        move = Move.Pursuit;
    }

    public void StopMoving()
    {
        move = Move.None;
    }

    public Vector3 CurrentWaypoint => waypoints[WaypointIndex % waypoints.Length].position;

    public void NextWaypoint() => WaypointIndex = (WaypointIndex + 1) % Mathf.Max(1, waypoints.Length);

    public float DistanceToPlayer => Player != null ? Flat(Player.position - transform.position).magnitude : float.MaxValue;

    /// <summary>Bir noktanın çevresinde NavMesh üzerinde rastgele bir arama noktası.</summary>
    public Vector3 RandomSearchPoint(Vector3 around)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector2 r = Random.insideUnitCircle * searchRadius;
            Vector3 p = around + new Vector3(r.x, 0f, r.y);
            if (NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas)) return hit.position;
        }
        return around;
    }

    /// <summary>Oyuncu yakalandı: görev başarısız.</summary>
    public void CapturePlayer()
    {
        if (QuestManager.Instance != null) QuestManager.Instance.FailQuest(quest);
    }

    private void OnQuestFailed(int failedQuest)
    {
        if (failedQuest == quest) ResetGuard();
    }

    /// <summary>Görevin başlangıç durumuna dön (kayıt noktasından yeniden başlarken).</summary>
    public void ResetGuard()
    {
        Vehicle.Warp(startPos, startRot);
        Memory.Forget();
        Awareness = 0f;
        lastSeenTime = -999f;
        WaypointIndex = 0;
        Follower.Clear();
        move = Move.None;
        FSM.ChangeState(GuardPatrol.Instance);
        // aynı duruma ChangeState yapılmaz; Devriye'deysek yeniden başlat
        GuardPatrol.Instance.Enter(this);
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    // ---- F1 hata ayıklama görünümü ----

    public void AppendDebugText(StringBuilder sb)
    {
        sb.Append("Durum: ").Append(FSM.Current != null ? FSM.Current.Name : "-")
          .Append(" (").Append(FSM.TimeInState.ToString("0.0")).Append(" sn)\n");
        sb.Append("Farkındalık: ").Append(Awareness.ToString("0.00"));
        if (Vision.CanSeeTarget) sb.Append("  [GÖRÜYOR]");
        if (Hearing.HeardTarget) sb.Append("  [DUYUYOR]");
        sb.Append('\n');
        if (Memory.HasMemory)
            sb.Append("Bellek: ").Append(Memory.LastSense == SensoryMemory.Sense.Sight ? "görme" : "ses")
              .Append(", ").Append(Memory.Age.ToString("0.0")).Append("/").Append(Memory.MemorySpan.ToString("0")).Append(" sn\n");
    }

    public void DrawDebug(AIDebugDraw draw)
    {
        Color c = FSM.Current == GuardChase.Instance ? Color.red
                : FSM.Current == GuardPatrol.Instance ? new Color(1f, 1f, 1f, 0.8f)
                : new Color(1f, 0.6f, 0.1f);
        Vision.DrawDebug(draw, c);
        Hearing.DrawDebug(draw, new Color(0.6f, 0.6f, 1f, 0.7f));
        Memory.DrawDebug(draw);
        if (waypoints != null && waypoints.Length > 1)
            for (int i = 0; i < waypoints.Length; i++)
                draw.Line(waypoints[i].position, waypoints[(i + 1) % waypoints.Length].position, new Color(1f, 1f, 1f, 0.25f));
    }
}
