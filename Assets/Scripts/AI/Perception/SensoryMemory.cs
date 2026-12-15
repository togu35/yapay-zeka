using UnityEngine;

/// <summary>
/// Duyusal bellek: hedefin en son nerede ve ne zaman algılandığını (görme ya da işitme) tutar.
/// Bellek memorySpan saniye sonra unutulur. Ara durumu bu bellekten beslenir.
/// </summary>
public class SensoryMemory : MonoBehaviour
{
    public enum Sense { None, Sight, Sound }

    [Tooltip("Bu kadar süre (saniye) yeni algı gelmezse bellek unutulur.")]
    [SerializeField] private float memorySpan = 8f;

    public float MemorySpan { get => memorySpan; set => memorySpan = value; }
    public Vector3 LastKnownPosition { get; private set; }
    public float LastSensedTime { get; private set; } = -999f;
    public Sense LastSense { get; private set; } = Sense.None;

    /// <summary>Son algıdan bu yana geçen süre.</summary>
    public float Age => Time.time - LastSensedTime;

    /// <summary>Bellekte geçerli (unutulmamış) bir kayıt var mı?</summary>
    public bool HasMemory => LastSense != Sense.None && Age <= memorySpan;

    public void Record(Vector3 position, Sense sense)
    {
        LastKnownPosition = position;
        LastSensedTime = Time.time;
        LastSense = sense;
    }

    public void Forget()
    {
        LastSense = Sense.None;
        LastSensedTime = -999f;
    }

    public void DrawDebug(AIDebugDraw draw)
    {
        if (!HasMemory) return;
        float t = 1f - Mathf.Clamp01(Age / memorySpan);
        var c = new Color(1f, 0.3f, 0.9f, 0.4f + 0.6f * t);
        draw.Cross(LastKnownPosition, 0.6f, c);
        draw.Circle(LastKnownPosition, 0.6f * t + 0.2f, c, 16);
    }
}
