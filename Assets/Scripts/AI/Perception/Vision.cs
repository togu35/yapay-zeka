using UnityEngine;

/// <summary>
/// Görme: görüş açısı ve mesafesi sınırlı bir koni + raycast görüş hattı testi.
/// Engelin arkasındaki hedef görülmez. Pahalı raycast her karede değil, checkInterval aralıkla yapılır.
/// </summary>
public class Vision : MonoBehaviour
{
    [Tooltip("Toplam görüş açısı (derece).")]
    [SerializeField] private float viewAngle = 90f;
    [SerializeField] private float viewDistance = 12f;
    [SerializeField] private float eyeHeight = 1.4f;
    [Tooltip("Görüşü engelleyen katmanlar (duvarlar).")]
    [SerializeField] private LayerMask obstacleMask = ~0;
    [Tooltip("Görüş testinin yapılma aralığı (saniye).")]
    [SerializeField] private float checkInterval = 0.1f;
    [Tooltip("Hedef etiketi.")]
    [SerializeField] private string targetTag = "Player";

    private Transform target;
    private float timer;

    public float ViewAngle { get => viewAngle; set => viewAngle = value; }
    public float ViewDistance { get => viewDistance; set => viewDistance = value; }
    public Transform Target => target;

    /// <summary>Son testte hedef görüldü mü?</summary>
    public bool CanSeeTarget { get; private set; }

    /// <summary>Hedef görüş konisinin içinde mi (görüş hattından bağımsız)?</summary>
    public bool TargetInCone { get; private set; }

    public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;

    private void Awake()
    {
        var go = GameObject.FindGameObjectWithTag(targetTag);
        if (go != null) target = go.transform;
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = checkInterval;
        CanSeeTarget = Check(out bool inCone);
        TargetInCone = inCone;
    }

    private bool Check(out bool inCone)
    {
        inCone = false;
        if (target == null) return false;

        Vector3 eye = EyePosition;
        Vector3 to = target.position - eye;
        Vector3 flat = new Vector3(to.x, 0f, to.z);
        float dist = flat.magnitude;
        if (dist > viewDistance) return false;
        if (Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f) return false;
        inCone = true;

        // Görüş hattı: göz ile hedef arasında engel var mı?
        if (Physics.Raycast(eye, to.normalized, out RaycastHit hit, to.magnitude, obstacleMask, QueryTriggerInteraction.Ignore))
            return hit.transform == target || hit.transform.IsChildOf(target);
        return true;
    }

    public void DrawDebug(AIDebugDraw draw, Color color)
    {
        draw.Cone(transform.position, transform.forward, viewAngle, viewDistance, color);
        if (CanSeeTarget && target != null) draw.Line(transform.position, target.position, Color.red);
    }
}
