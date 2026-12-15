using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// NavMesh'ten yol alır (NavMesh.CalculatePath) ve Vehicle ile yol takibi yapar.
/// Ara noktalarda Seek, son noktada Arrive kullanır: son noktada yavaşlayarak durur.
/// Alan maliyetleri (Çamur, Su) NavMesh tarafından hesaba katılır.
/// </summary>
[RequireComponent(typeof(Vehicle))]
public class PathFollower : MonoBehaviour, IDebuggable
{
    [Tooltip("Bir ara noktaya bu mesafeden yakınsa sonrakine geç.")]
    [SerializeField] private float waypointRadius = 1f;
    [Tooltip("Son noktada yavaşlamaya başlama yarıçapı.")]
    [SerializeField] private float slowingRadius = 3f;
    [Tooltip("Son noktaya bu kadar yakınsa varmış say.")]
    [SerializeField] private float arriveRadius = 0.3f;
    [Tooltip("Yolu bu aralıkla (saniye) yeniden hesapla. 0 = yalnızca istenince.")]
    [SerializeField] private float repathInterval = 0.5f;
    [Tooltip("Bir kapı açılıp kapanınca yolu bu kadar sonra (saniye) yeniden hesapla.")]
    [SerializeField] private float doorRepathDelay = 0.1f;

    private Vehicle vehicle;
    private NavMeshPath navPath;
    private readonly List<Vector3> corners = new List<Vector3>();
    private int index;
    private float repathTimer;

    public bool HasPath { get; private set; }
    public bool Arrived { get; private set; }
    public Vector3 Destination { get; private set; }
    public IReadOnlyList<Vector3> Corners => corners;
    public int CurrentIndex => index;

    /// <summary>Yolun NavMesh alan maliyetleriyle hesaplanmış toplam uzunluğu (hata ayıklama için düz uzunluk).</summary>
    public float PathLength { get; private set; }

    private void Awake()
    {
        vehicle = GetComponent<Vehicle>();
        navPath = new NavMeshPath();
    }

private void OnEnable() { Door.AnyStateChanged += OnDoorChanged; }
    private void OnDisable() { Door.AnyStateChanged -= OnDoorChanged; }

    // Kapı açılıp kapanınca NavMesh oyma (carve) bir sonraki karede güncellenir;
    // bu yüzden yolu hemen değil, kısa bir süre sonra yeniden hesapla.
    private void OnDoorChanged(Door door, bool open)
    {
        if (HasPath) repathTimer = doorRepathDelay;
    }

    /// <summary>Yol, araç yürüsün ya da beklesin, düzenli aralıkla güncellenir.</summary>
    private void Update()
    {
        if (!HasPath || repathInterval <= 0f) return;
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval;
            Recalculate();
        }
    }


    /// <summary>Hedefe yeni bir yol iste. Yol bulunamazsa false döner.</summary>
    public bool SetDestination(Vector3 destination)
    {
        Destination = destination;
        repathTimer = repathInterval;
        return Recalculate();
    }

    public void Clear()
    {
        HasPath = false;
        Arrived = false;
        corners.Clear();
        PathLength = 0f;
    }

    /// <summary>Yolu mevcut hedefe göre yeniden hesaplar (ör. kapı kapandığında).</summary>
    public bool Recalculate()
    {
        corners.Clear();
        index = 0;
        Arrived = false;
        PathLength = 0f;

        if (!NavMesh.SamplePosition(vehicle.Position, out var from, 2f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(Destination, out var to, 2f, NavMesh.AllAreas) ||
            !NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, navPath) ||
            navPath.status == NavMeshPathStatus.PathInvalid)
        {
            HasPath = false;
            return false;
        }

        corners.AddRange(navPath.corners);
        for (int i = 1; i < corners.Count; i++) PathLength += Vector3.Distance(corners[i - 1], corners[i]);
        index = corners.Count > 1 ? 1 : 0;
        HasPath = corners.Count > 0;
        return HasPath;
    }

    /// <summary>Her karede çağrılır: yol boyunca steering kuvvetini Vehicle'a uygular.</summary>
/// <summary>Her karede çağrılır: yol boyunca steering kuvvetini Vehicle'a uygular.</summary>
    public void Tick(float dt)
    {
        if (!HasPath) return;

        Vector3 pos = vehicle.Position;
        bool isLast = index >= corners.Count - 1;
        Vector3 target = corners[Mathf.Min(index, corners.Count - 1)];

        if (!isLast && FlatDistance(pos, target) < waypointRadius)
        {
            index++;
            isLast = index >= corners.Count - 1;
            target = corners[index];
        }

        if (isLast)
        {
            vehicle.AddForce(SteeringBehaviors.Arrive(vehicle, target, slowingRadius, arriveRadius));
            Arrived = FlatDistance(pos, target) <= arriveRadius + 0.2f && vehicle.Speed < 0.3f;
        }
        else
        {
            vehicle.AddForce(SteeringBehaviors.Seek(vehicle, target));
        }
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void OnDrawGizmos()
    {
        if (corners.Count < 2) return;
        Gizmos.color = Color.yellow;
        for (int i = 1; i < corners.Count; i++)
            Gizmos.DrawLine(corners[i - 1] + Vector3.up * 0.2f, corners[i] + Vector3.up * 0.2f);
    }


public void AppendDebugText(System.Text.StringBuilder sb)
    {
        if (!HasPath) return;
        sb.Append("Yol: ").Append(PathLength.ToString("0.0")).Append(" birim, nokta ").Append(index).Append('/').Append(corners.Count - 1).Append('\n');
    }

    public void DrawDebug(AIDebugDraw draw)
    {
        if (!HasPath || corners.Count < 2) return;
        draw.Path(corners, Color.yellow);
        if (index < corners.Count) draw.Line(transform.position, corners[index], new Color(1f, 1f, 0f, 0.5f));
    }
}
