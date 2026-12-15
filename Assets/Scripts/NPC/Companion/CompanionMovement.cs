using UnityEngine;

/// <summary>
/// Yardımcı köpeğin hareket katmanı. Davranış ağacı (BT) "ne yapılacağını" seçer,
/// bu bileşen "nasıl hareket edileceğini" uygular. Şimdilik BT yokken varsayılan mod İzle'dir.
///
/// Modlar:
///  - Follow: Oyuncunun biraz arkasındaki bir noktaya Arrive yapar; oyuncu durunca yanında durur.
///  - GoTo:   NavMesh'ten yol alır ve yol takibiyle uzak bir noktaya gider.
///  - Wait:   Yerinde durur.
/// Oyuncudan waitDistance'tan fazla uzaklaşırsa (ör. 15 birim) beklemeye geçer.
/// </summary>
[RequireComponent(typeof(Vehicle), typeof(PathFollower))]
public class CompanionMovement : MonoBehaviour
{
    public enum Mode { Follow, GoTo, Wait }

    [Header("Hedef")]
    [SerializeField] private Transform player;

    [Header("İzle")]
    [Tooltip("Oyuncunun arkasında durulacak mesafe.")]
    [SerializeField] private float followDistance = 2f;
    [Tooltip("Oyuncunun yanına bu kadar yakınsa dur (itmez, önünü kesmez).")]
    [SerializeField] private float personalSpace = 1.5f;
    [SerializeField] private float slowingRadius = 3f;
    [Tooltip("Oyuncuya düz çizgide ulaşılamıyorsa NavMesh yolunu kullan.")]
    [SerializeField] private float pathFollowThreshold = 4f;

    [Header("Bekle")]
    [Tooltip("Oyuncudan bundan fazla uzaklaşırsa bekler.")]
    [SerializeField] private float waitDistance = 15f;

    private Vehicle vehicle;
    private PathFollower follower;
    private Vector3 lastPlayerPos;
    private Vector3 playerVelocity;

    public Mode CurrentMode { get; private set; } = Mode.Follow;
    public Transform Player => player;
    public float DistanceToPlayer => player ? Flat(player.position - transform.position).magnitude : 0f;
    public bool TooFarFromPlayer => DistanceToPlayer > waitDistance;
    public bool HasArrived => CurrentMode == Mode.GoTo && follower.Arrived;
    public PathFollower Follower => follower;

    /// <summary>Hata ayıklama görünümünde gösterilecek kısa durum yazısı.</summary>
    public string StatusText { get; private set; } = "";

    private void Awake()
    {
        vehicle = GetComponent<Vehicle>();
        follower = GetComponent<PathFollower>();
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (player != null) lastPlayerPos = player.position;
    }

    /// <summary>Oyuncuyu izle (BT'nin 4. dalı).</summary>
    public void Follow()
    {
        if (CurrentMode != Mode.Follow) follower.Clear();
        CurrentMode = Mode.Follow;
    }

    /// <summary>Uzak bir noktaya NavMesh yoluyla git (ör. Görev 1'de çıkışa önden yürüme).</summary>
    public bool GoTo(Vector3 destination)
    {
        CurrentMode = Mode.GoTo;
        return follower.SetDestination(destination);
    }

    /// <summary>Yerinde bekle.</summary>
/// <summary>Yerinde bekle. Planlanan yol silinmez (hata ayıklama görünümünde görünsün diye), sadece takip edilmez.</summary>
    public void Wait()
    {
        CurrentMode = Mode.Wait;
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (player != null)
        {
            playerVelocity = (player.position - lastPlayerPos) / Mathf.Max(0.0001f, dt);
            lastPlayerPos = player.position;
        }

        switch (CurrentMode)
        {
            case Mode.Follow: TickFollow(dt); break;
            case Mode.GoTo: follower.Tick(dt); StatusText = follower.Arrived ? "Hedefe vardı" : "Yol takibi"; break;
            case Mode.Wait: vehicle.AddForce(-vehicle.Velocity); StatusText = "Bekliyor"; break;
        }
    }

    private void TickFollow(float dt)
    {
        if (player == null) { vehicle.AddForce(-vehicle.Velocity); return; }

        // Oyuncunun arkasındaki nokta: oyuncu hareket ediyorsa hareket yönünün tersinde,
        // duruyorsa köpeğin bulunduğu taraftan oyuncuya followDistance kadar uzakta.
        Vector3 back = playerVelocity.sqrMagnitude > 0.25f
            ? -Flat(playerVelocity).normalized
            : Flat(transform.position - player.position).normalized;
        if (back.sqrMagnitude < 0.01f) back = -player.forward;
        Vector3 slot = player.position + back * followDistance;

        float distToPlayer = DistanceToPlayer;
        if (distToPlayer <= personalSpace)
        {
            vehicle.AddForce(-vehicle.Velocity); // oyuncunun dibinde: dur, itme
            StatusText = "İzle (yanında)";
            return;
        }

        // Duvarın arkasında kaldıysa düz Arrive takılır; NavMesh yolunu kullan.
        bool blocked = UnityEngine.AI.NavMesh.Raycast(transform.position, slot, out _, UnityEngine.AI.NavMesh.AllAreas);
        if (blocked || distToPlayer > pathFollowThreshold + followDistance)
        {
            if (!follower.HasPath || Flat(follower.Destination - slot).sqrMagnitude > 1f)
                follower.SetDestination(slot);
            follower.Tick(dt);
            StatusText = "İzle (yol)";
        }
        else
        {
            follower.Clear();
            vehicle.AddForce(SteeringBehaviors.Arrive(vehicle, slot, slowingRadius, 0.3f));
            StatusText = "İzle (Arrive)";
        }
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    private void OnDrawGizmosSelected()
    {
        if (player == null) return;
        Gizmos.color = new Color(1f, 1f, 0f, 0.3f);
        Gizmos.DrawWireSphere(player.position, waitDistance);
    }
}
