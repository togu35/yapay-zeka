using UnityEngine;

// Bekçinin dört durumu (State deseni). Her durum tekil (singleton) bir nesnedir;
// bekçiye özgü veriler Guard'da tutulur, böylece iki bekçi aynı durum nesnelerini paylaşır.
//
// Geçişler:
//   Devriye   → Şüphelen : ses duyuldu ya da oyuncu kısa süre görüldü (0 < farkındalık < 1)
//   Devriye   → Kovala   : farkındalık 1 (uzun süre ya da çok yakından görüldü)
//   Şüphelen  → Kovala   : farkındalık 1
//   Şüphelen  → Ara      : şüpheli noktaya varıldı, kimse yok ("nokta boş")
//   Kovala    → Ara      : oyuncu lostSightTime boyunca görülmedi
//   Ara       → Kovala   : oyuncu yeniden görüldü (farkındalık 1)
//   Ara       → Devriye  : bellek unutuldu ya da arama süresi bitti
//   Kovala    → (yakalandı) : oyuncu captureDistance içinde → görev başarısız

/// <summary>Devriye: rota noktaları arasında yol takibiyle dolaş.</summary>
public class GuardPatrol : State<Guard>
{
    public static readonly GuardPatrol Instance = new GuardPatrol();
    public override string Name => "Devriye";

    public override void Enter(Guard g)
    {
        if (g.WaypointCount > 0) g.MoveTo(g.CurrentWaypoint, g.PatrolSpeed);
    }

    public override void Execute(Guard g)
    {
        if (g.Awareness >= 1f) { g.FSM.ChangeState(GuardChase.Instance); return; }
        if (g.Awareness > 0f || (g.Hearing.HeardTarget && g.Memory.HasMemory)) { g.FSM.ChangeState(GuardSuspect.Instance); return; }

        if (g.WaypointCount == 0) { g.StopMoving(); return; }
        if (g.Follower.Arrived || !g.Follower.HasPath)
        {
            g.NextWaypoint();
            g.MoveTo(g.CurrentWaypoint, g.PatrolSpeed);
        }
    }
}

/// <summary>Şüphelen: duyulan sese ya da kısa görülen noktaya git.</summary>
public class GuardSuspect : State<Guard>
{
    public static readonly GuardSuspect Instance = new GuardSuspect();
    public override string Name => "Şüphelen";

    public override void Enter(Guard g)
    {
        g.MoveTo(g.Memory.LastKnownPosition, g.SuspectSpeed);
    }

    public override void Execute(Guard g)
    {
        if (g.Awareness >= 1f) { g.FSM.ChangeState(GuardChase.Instance); return; }
        if (!g.Memory.HasMemory) { g.FSM.ChangeState(GuardPatrol.Instance); return; }

        // Bellek güncellendiyse (yeni ses / yeni görüntü) hedefi güncelle.
        g.MoveTo(g.Memory.LastKnownPosition, g.SuspectSpeed);

        Vector3 d = g.Memory.LastKnownPosition - g.transform.position; d.y = 0f;
        if (g.Follower.Arrived || d.magnitude < 1f)
            g.FSM.ChangeState(GuardSearch.Instance); // nokta boş
    }
}

/// <summary>Kovala: oyuncuyu Pursuit ile takip et; yakalarsa görev başarısız.</summary>
public class GuardChase : State<Guard>
{
    public static readonly GuardChase Instance = new GuardChase();
    public override string Name => "Kovala";

    public override void Enter(Guard g)
    {
        g.PursuePlayer(g.ChaseSpeed);
    }

    public override void Execute(Guard g)
    {
        if (g.DistanceToPlayer <= g.CaptureDistance && !(QuestManager.Instance != null && QuestManager.Instance.InRespawnGrace))
        {
            g.CapturePlayer();
            return;
        }

        if (g.Vision.CanSeeTarget)
        {
            g.PursuePlayer(g.ChaseSpeed); // görüyorsa doğrudan Pursuit
        }
        else if (g.TimeSinceSeen > g.LostSightTime)
        {
            g.FSM.ChangeState(GuardSearch.Instance); // görüş kayboldu
        }
        else
        {
            g.MoveTo(g.Memory.LastKnownPosition, g.ChaseSpeed); // köşeyi dön: son görülen noktaya yol
        }
    }
}

/// <summary>Ara: duyusal bellekteki son konuma git, çevresinde rastgele noktalara bak.</summary>
public class GuardSearch : State<Guard>
{
    public static readonly GuardSearch Instance = new GuardSearch();
    public override string Name => "Ara";

    public override void Enter(Guard g)
    {
        g.MoveTo(g.Memory.LastKnownPosition, g.SuspectSpeed);
    }

    public override void Execute(Guard g)
    {
        if (g.Awareness >= 1f) { g.FSM.ChangeState(GuardChase.Instance); return; }
        if (!g.Memory.HasMemory || g.FSM.TimeInState > g.SearchDuration)
        {
            g.FSM.ChangeState(GuardPatrol.Instance); // bellek unutuldu / arama bitti
            return;
        }

        if (g.Hearing.HeardTarget)
        {
            g.MoveTo(g.Memory.LastKnownPosition, g.SuspectSpeed);
            return;
        }

        if (g.Follower.Arrived || !g.Follower.HasPath)
            g.MoveTo(g.RandomSearchPoint(g.Memory.LastKnownPosition), g.SuspectSpeed);
    }
}
