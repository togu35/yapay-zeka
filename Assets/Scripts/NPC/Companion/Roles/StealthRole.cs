using System.Text;
using UnityEngine;

/// <summary>
/// Görev 2 (Gizlilik) rolü.
///  - Görev rolü (3. dal): Oyuncunun yakınında sessizce kalır. Bekçiler yardımcıyı görmez
///    (bekçinin Vision bileşeni yalnızca oyuncuyu hedefler).
///  - Müdahale (1. dal): Bir bekçi oyuncuya yaklaşırken (alarmdaysa ya da threatRadius içindeyse)
///    bekçilerin göremediği en yakın saklanma noktasına gider ve oyuncuya işaret eder.
/// </summary>
[RequireComponent(typeof(CompanionMovement))]
public class StealthRole : MonoBehaviour, ICompanionRole, IDebuggable
{
    [SerializeField] private int quest = 2;
    [Tooltip("Bölgedeki saklanma noktaları (duvar arkaları).")]
    [SerializeField] private Transform[] hidingSpots;
    [Tooltip("Bir bekçi oyuncuya bu mesafeden yakınsa tehdit sayılır.")]
    [SerializeField] private float threatRadius = 8f;
    [SerializeField] private float barkCooldown = 3f;
    [SerializeField] private string barkText = "Buraya saklan!";

    private CompanionMovement movement;
    private CompanionBark bark;
    private float lastBark = -999f;

    public int Quest => quest;
    public string Label => "Gizlilik: yanında sessizce kal";

    /// <summary>Şu an önerilen saklanma noktası (yoksa null).</summary>
    public Transform SuggestedSpot { get; private set; }
    public Guard NearestThreat { get; private set; }

    public bool WantsIntervention
    {
        get
        {
            NearestThreat = FindThreat();
            return NearestThreat != null;
        }
    }

    private void Awake()
    {
        movement = GetComponent<CompanionMovement>();
        bark = GetComponent<CompanionBark>();
    }

    public NodeStatus TickRole()
    {
        SuggestedSpot = null;
        if (movement.TooFarFromPlayer) movement.Wait();
        else movement.Follow();
        return NodeStatus.Running;
    }

    public NodeStatus TickIntervention()
    {
        var threat = NearestThreat ?? FindThreat();
        if (threat == null) { SuggestedSpot = null; return NodeStatus.Failure; }

        SuggestedSpot = BestHidingSpot();
        if (SuggestedSpot == null) return NodeStatus.Failure;

        movement.GoTo(SuggestedSpot.position);
        if (bark != null && Time.time - lastBark > barkCooldown)
        {
            bark.Show(barkText, 2f);
            lastBark = Time.time;
        }
        return NodeStatus.Running;
    }

    public void ResetRole()
    {
        SuggestedSpot = null;
        NearestThreat = null;
        lastBark = -999f;
    }

    private Guard FindThreat()
    {
        if (movement.Player == null) return null;
        Guard best = null;
        float bestD = float.MaxValue;
        foreach (var g in Guard.All)
        {
            if (g.Quest != quest) continue;
            float d = g.DistanceToPlayer;
            bool threatening = g.IsAlerted || d <= threatRadius;
            if (threatening && d < bestD) { bestD = d; best = g; }
        }
        return best;
    }

    /// <summary>Oyuncuya en yakın, hiçbir bekçinin görüş hattında olmayan saklanma noktası.</summary>
    private Transform BestHidingSpot()
    {
        if (hidingSpots == null || movement.Player == null) return null;
        Transform best = null;
        float bestD = float.MaxValue;
        foreach (var s in hidingSpots)
        {
            if (s == null || IsVisibleToAnyGuard(s.position)) continue;
            float d = (s.position - movement.Player.position).sqrMagnitude;
            if (d < bestD) { bestD = d; best = s; }
        }
        return best;
    }

    private bool IsVisibleToAnyGuard(Vector3 point)
    {
        foreach (var g in Guard.All)
        {
            if (g.Quest != quest) continue;
            Vector3 eye = g.Vision.EyePosition;
            Vector3 target = point + Vector3.up;
            Vector3 dir = target - eye;
            if (dir.magnitude > g.Vision.ViewDistance) continue;
            if (!Physics.Raycast(eye, dir.normalized, dir.magnitude, ~0, QueryTriggerInteraction.Ignore))
                return true; // arada engel yok → görülür
        }
        return false;
    }

    public void AppendDebugText(StringBuilder sb)
    {
        if (QuestManager.Instance != null && QuestManager.Instance.ActiveQuest != quest) return;
        if (SuggestedSpot != null) sb.Append("Saklanma önerisi: ").Append(SuggestedSpot.name).Append('\n');
    }

    public void DrawDebug(AIDebugDraw draw)
    {
        if (QuestManager.Instance != null && QuestManager.Instance.ActiveQuest != quest) return;
        if (hidingSpots != null)
            foreach (var s in hidingSpots)
                if (s != null) draw.Circle(s.position, 0.7f, s == SuggestedSpot ? Color.green : new Color(0.3f, 1f, 0.3f, 0.35f), 16);
        if (SuggestedSpot != null && movement.Player != null)
            draw.Line(movement.Player.position, SuggestedSpot.position, Color.green);
    }
}
