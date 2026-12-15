using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Kendi araç modelimiz (Reynolds). Kütle, azami hız ve azami kuvvetle hareket eder.
/// Her karede verilen steering kuvveti ivmeye çevrilir, hız güncellenir, konum ilerletilir.
/// Hareket yere paraleldir (XZ düzlemi) ve NavMesh dışına çıkmaz: duvarlara çarpınca kayar.
/// </summary>
public class Vehicle : MonoBehaviour
{
    [Header("Fizik")]
    [SerializeField] private float mass = 1f;
    [SerializeField] private float maxSpeed = 5f;
    [SerializeField] private float maxForce = 15f;
    [Tooltip("Dönüş yumuşaklığı (derece/saniye).")]
    [SerializeField] private float turnSpeed = 540f;

    [Header("Zemin")]
    [Tooltip("NavMesh üzerinde kalmaya zorla (duvarlardan geçmez).")]
    [SerializeField] private bool constrainToNavMesh = true;
    [SerializeField] private float heightOffset = 0.5f;

    public Vector3 Velocity { get; private set; }
    public float Speed => Velocity.magnitude;
    public float MaxSpeed { get => maxSpeed; set => maxSpeed = Mathf.Max(0f, value); }
    public float MaxForce { get => maxForce; set => maxForce = Mathf.Max(0f, value); }
    public Vector3 Position => transform.position;
    public Vector3 Forward => Velocity.sqrMagnitude > 0.0001f ? Velocity.normalized : transform.forward;

    /// <summary>Bu kare için uygulanan son steering kuvveti (hata ayıklama için).</summary>
    public Vector3 LastSteering { get; private set; }

    private Vector3 pendingForce;

    /// <summary>Bu kare uygulanacak kuvvete ekle. Birden fazla davranış toplanabilir.</summary>
    public void AddForce(Vector3 force)
    {
        force.y = 0f;
        pendingForce += force;
    }

    /// <summary>Aracı anında durdurur (ör. kayıt noktasından yeniden başlarken).</summary>
    public void Stop()
    {
        Velocity = Vector3.zero;
        pendingForce = Vector3.zero;
    }

    /// <summary>Aracı bir noktaya ışınlar ve durdurur.</summary>
    public void Warp(Vector3 position, Quaternion rotation)
    {
        Stop();
        if (constrainToNavMesh && NavMesh.SamplePosition(position, out var hit, 2f, NavMesh.AllAreas))
            position = hit.position + Vector3.up * heightOffset;
        transform.SetPositionAndRotation(position, rotation);
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        Vector3 steering = Vector3.ClampMagnitude(pendingForce, maxForce);
        LastSteering = steering;
        pendingForce = Vector3.zero;

        Vector3 acceleration = steering / Mathf.Max(0.0001f, mass);
        Vector3 velocity = Vector3.ClampMagnitude(Velocity + acceleration * dt, maxSpeed);
        velocity.y = 0f;

        Vector3 current = transform.position;
        Vector3 next = current + velocity * dt;

        if (constrainToNavMesh)
        {
            Vector3 from = current - Vector3.up * heightOffset;
            Vector3 to = next - Vector3.up * heightOffset;
            if (NavMesh.Raycast(from, to, out var hit, NavMesh.AllAreas))
            {
                // Duvara çarptı: duvar boyunca kay (hızın duvara dik bileşenini at).
                Vector3 n = hit.normal; n.y = 0f;
                if (n.sqrMagnitude > 0.0001f)
                {
                    n.Normalize();
                    velocity -= Vector3.Dot(velocity, n) * n;
                }
                next = hit.position + Vector3.up * heightOffset + velocity * dt;
                if (NavMesh.Raycast(hit.position, next - Vector3.up * heightOffset, out var hit2, NavMesh.AllAreas))
                    next = hit2.position + Vector3.up * heightOffset;
            }
            if (NavMesh.SamplePosition(next, out var ground, 1.5f, NavMesh.AllAreas))
                next.y = ground.position.y + heightOffset;
        }

        Velocity = velocity;
        transform.position = next;

        if (velocity.sqrMagnitude > 0.01f)
        {
            Quaternion look = Quaternion.LookRotation(velocity.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * dt);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position, transform.position + Velocity);
        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(transform.position, transform.position + LastSteering * 0.2f);
    }
}
