using UnityEngine;

/// <summary>
/// Reynolds steering davranışları. Her metot bir steering kuvveti (istenen hız - mevcut hız) döndürür.
/// Kuvvet Vehicle.AddForce ile uygulanır; birden fazla davranış ağırlıklı toplanabilir.
/// </summary>
public static class SteeringBehaviors
{
    /// <summary>Hedefe azami hızla yönel.</summary>
    public static Vector3 Seek(Vehicle v, Vector3 target)
    {
        Vector3 desired = Flat(target - v.Position).normalized * v.MaxSpeed;
        return desired - v.Velocity;
    }

    /// <summary>Hedeften azami hızla uzaklaş. panicDistance dışındaysa kuvvet sıfırdır.</summary>
    public static Vector3 Flee(Vehicle v, Vector3 threat, float panicDistance = float.PositiveInfinity)
    {
        Vector3 away = Flat(v.Position - threat);
        if (away.sqrMagnitude > panicDistance * panicDistance) return Vector3.zero;
        Vector3 desired = away.normalized * v.MaxSpeed;
        return desired - v.Velocity;
    }

    /// <summary>
    /// Hedefe varırken yavaşla. slowingRadius içinde hız mesafeyle orantılı azalır,
    /// stopRadius içinde araç durmaya çalışır.
    /// </summary>
    public static Vector3 Arrive(Vehicle v, Vector3 target, float slowingRadius, float stopRadius = 0.1f)
    {
        Vector3 toTarget = Flat(target - v.Position);
        float distance = toTarget.magnitude;

        if (distance <= stopRadius)
            return -v.Velocity; // fren

        float speed = v.MaxSpeed;
        if (distance < slowingRadius)
            speed = v.MaxSpeed * ((distance - stopRadius) / Mathf.Max(0.0001f, slowingRadius - stopRadius));

        Vector3 desired = toTarget / distance * speed;
        return desired - v.Velocity;
    }

    /// <summary>Hedefin gelecekteki konumunu tahmin edip ona yönel.</summary>
    public static Vector3 Pursuit(Vehicle v, Vector3 targetPos, Vector3 targetVelocity, float maxPrediction = 2f)
    {
        float distance = Flat(targetPos - v.Position).magnitude;
        float speed = Mathf.Max(0.1f, v.Speed);
        float t = Mathf.Min(distance / speed, maxPrediction);
        return Seek(v, targetPos + targetVelocity * t);
    }

    /// <summary>Takipçinin gelecekteki konumundan kaç.</summary>
    public static Vector3 Evade(Vehicle v, Vector3 pursuerPos, Vector3 pursuerVelocity, float panicDistance, float maxPrediction = 2f)
    {
        float distance = Flat(pursuerPos - v.Position).magnitude;
        if (distance > panicDistance) return Vector3.zero;
        float speed = Mathf.Max(0.1f, v.Speed);
        float t = Mathf.Min(distance / speed, maxPrediction);
        return Flee(v, pursuerPos + pursuerVelocity * t);
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}
