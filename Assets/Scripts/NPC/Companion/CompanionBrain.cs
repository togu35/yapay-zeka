using UnityEngine;

/// <summary>
/// Yardımcının karar katmanı: davranış ağacı.
/// Kök bir Selector'dür; dört dal öncelik sırasıyla denenir, ilk başarılı ya da çalışan dal çalışır:
///   1. Müdahale  — Yardım ihtiyacı "Çok" (ya da göreve özgü müdahale gerekli) → göreve özgü aktif yardım
///   2. Uyarı     — Yardım ihtiyacı "Orta" → ipucu balonu / havlama
///   3. Görev rolü — Etkin görevde bir rolü varsa → göreve özgü sürekli görev
///   4. İzle      — Her zaman → oyuncuyu Arrive ile izle (çok uzaklaşırsa bekle)
/// Yardım ihtiyacı (0-100) bulanık mantık modülünden gelecek; o gelene kadar Inspector'dan ayarlanabilir.
/// </summary>
[RequireComponent(typeof(CompanionMovement))]
public class CompanionBrain : MonoBehaviour, IDebuggable
{
    [Header("Yardım ihtiyacı (bulanık mantık çıktısı)")]
    [Range(0f, 100f)]
    [SerializeField] private float helpNeed;
    [Tooltip("Bu değer ve üstü \"Çok\" sayılır → Müdahale dalı.")]
    [SerializeField] private float highThreshold = 70f;
    [Tooltip("Bu değer ve üstü \"Orta\" sayılır → Uyarı dalı.")]
    [SerializeField] private float mediumThreshold = 40f;

    [Header("Uyarı")]
    [SerializeField] private string warningText = "Hav! Dikkat!";
    [SerializeField] private float warningCooldown = 4f;

    private CompanionMovement movement;
    private CompanionBark bark;
    private ICompanionRole[] roles;
    private Node root;
    private readonly BTContext ctx = new BTContext();
    private float lastWarning = -999f;

    public float HelpNeed { get => helpNeed; set => helpNeed = Mathf.Clamp(value, 0f, 100f); }
    public string HelpLevel => helpNeed >= highThreshold ? "Çok" : helpNeed >= mediumThreshold ? "Orta" : "Az";

    /// <summary>Hata ayıklama görünümü: bu kare çalışan dala giden yol ve etkin düğüm.</summary>
    public string ActivePath => ctx.ActivePath ?? "-";
    public string ActiveNode => ctx.ActiveLeaf ?? "-";

    private void Awake()
    {
        movement = GetComponent<CompanionMovement>();
        bark = GetComponent<CompanionBark>();
        roles = GetComponents<ICompanionRole>();
        root = BuildTree();
    }

    private Node BuildTree()
    {
        return new Selector("Kök",
            new Sequence("1. Müdahale",
                new ConditionNode("İhtiyaç Çok ya da görev müdahalesi", NeedsIntervention),
                new ActionNode("Göreve özgü müdahale", Intervene)),
            new Sequence("2. Uyarı",
                new ConditionNode("İhtiyaç Orta", () => helpNeed >= mediumThreshold),
                new ActionNode("Uyar", Warn)),
            new Sequence("3. Görev rolü",
                new ConditionNode("Etkin görevde rolü var", () => ActiveRole() != null),
                new ActionNode("Görev rolü", () => ActiveRole().TickRole())),
            new ActionNode("4. İzle", FollowPlayer));
    }

    private void Update()
    {
        ctx.BeginTick();
        root.Tick(ctx);
    }

    private ICompanionRole ActiveRole()
    {
        int q = QuestManager.Instance != null ? QuestManager.Instance.ActiveQuest : 0;
        foreach (var r in roles)
            if (r.Quest == q && ((MonoBehaviour)r).enabled) return r;
        return null;
    }

    private bool NeedsIntervention()
    {
        var role = ActiveRole();
        return helpNeed >= highThreshold || (role != null && role.WantsIntervention);
    }

    private NodeStatus Intervene()
    {
        var role = ActiveRole();
        return role != null ? role.TickIntervention() : NodeStatus.Failure;
    }

    private NodeStatus Warn()
    {
        if (bark != null && Time.time - lastWarning > warningCooldown)
        {
            bark.Show(warningText, 2f);
            lastWarning = Time.time;
        }
        movement.Follow(); // uyarırken oyuncunun yanında kal
        return NodeStatus.Running;
    }

    private NodeStatus FollowPlayer()
    {
        if (movement.TooFarFromPlayer) movement.Wait();
        else movement.Follow();
        return NodeStatus.Running;
    }

    /// <summary>Görev yeniden başlarken tüm rolleri sıfırla.</summary>
    public void ResetBrain()
    {
        foreach (var r in roles) r.ResetRole();
        lastWarning = -999f;
    }


public void AppendDebugText(System.Text.StringBuilder sb)
    {
        sb.Append("Dal: ").Append(ActivePath).Append('\n');
        sb.Append("Düğüm: ").Append(ActiveNode).Append('\n');
        sb.Append("Bulanık çıktı (yardım ihtiyacı): ").Append(helpNeed.ToString("0.0")).Append(" → ").Append(HelpLevel).Append('\n');
        sb.Append("Hareket: ").Append(movement.CurrentMode).Append(" / ").Append(movement.StatusText).Append('\n');
    }

    public void DrawDebug(AIDebugDraw draw)
    {
        if (movement.Player != null)
            draw.Line(transform.position, movement.Player.position, new Color(0.6f, 0.6f, 0.6f, 0.6f));
    }
}
