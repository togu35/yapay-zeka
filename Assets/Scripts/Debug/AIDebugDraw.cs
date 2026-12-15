using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyun ekranına (Game view) çizilecek çizgileri bir kare boyunca toplar.
/// AIDebugView bunları URP kamerası çizdikten sonra GL ile ekrana basar.
/// Yerden biraz yukarıda (lift) çizilir ki zeminle karışmasın.
/// </summary>
public class AIDebugDraw
{
    public struct Segment { public Vector3 a, b; public Color color; }

    private readonly List<Segment> segments = new List<Segment>(2048);
    private const float Lift = 0.08f;

    public IReadOnlyList<Segment> Segments => segments;

    public void Clear() => segments.Clear();

    public void Line(Vector3 a, Vector3 b, Color color)
    {
        segments.Add(new Segment { a = a + Vector3.up * Lift, b = b + Vector3.up * Lift, color = color });
    }

    /// <summary>Yere paralel çember (ör. işitme yarıçapı).</summary>
    public void Circle(Vector3 center, float radius, Color color, int steps = 40)
    {
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps * Mathf.PI * 2f;
            Vector3 p = center + new Vector3(Mathf.Cos(t) * radius, 0f, Mathf.Sin(t) * radius);
            Line(prev, p, color);
            prev = p;
        }
    }

    /// <summary>Görüş konisi: forward yönünde, toplam açısı angle derece, menzili range.</summary>
    public void Cone(Vector3 origin, Vector3 forward, float angle, float range, Color color, int steps = 16)
    {
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();
        float half = angle * 0.5f;
        Vector3 left = Quaternion.Euler(0f, -half, 0f) * forward * range;
        Vector3 right = Quaternion.Euler(0f, half, 0f) * forward * range;
        Line(origin, origin + left, color);
        Line(origin, origin + right, color);
        Vector3 prev = origin + left;
        for (int i = 1; i <= steps; i++)
        {
            float a = Mathf.Lerp(-half, half, i / (float)steps);
            Vector3 p = origin + Quaternion.Euler(0f, a, 0f) * forward * range;
            Line(prev, p, color);
            prev = p;
        }
    }

    /// <summary>Köşe noktalarından oluşan bir yol.</summary>
    public void Path(IReadOnlyList<Vector3> corners, Color color, int fromIndex = 0)
    {
        for (int i = Mathf.Max(1, fromIndex); i < corners.Count; i++)
            Line(corners[i - 1], corners[i], color);
        for (int i = 0; i < corners.Count; i++)
            Cross(corners[i], 0.2f, color);
    }

    /// <summary>Yere paralel dikdörtgen (ör. maliyetli zemin alanı).</summary>
    public void Rect(Bounds b, Color color)
    {
        Vector3 c = b.center; Vector3 e = b.extents;
        Vector3 p1 = new Vector3(c.x - e.x, c.y, c.z - e.z), p2 = new Vector3(c.x + e.x, c.y, c.z - e.z);
        Vector3 p3 = new Vector3(c.x + e.x, c.y, c.z + e.z), p4 = new Vector3(c.x - e.x, c.y, c.z + e.z);
        Line(p1, p2, color); Line(p2, p3, color); Line(p3, p4, color); Line(p4, p1, color);
        Line(p1, p3, color); Line(p2, p4, color);
    }

    public void Cross(Vector3 p, float size, Color color)
    {
        Line(p + new Vector3(-size, 0f, 0f), p + new Vector3(size, 0f, 0f), color);
        Line(p + new Vector3(0f, 0f, -size), p + new Vector3(0f, 0f, size), color);
    }
}
