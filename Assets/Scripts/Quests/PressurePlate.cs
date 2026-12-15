using System;
using System.Text;
using UnityEngine;

/// <summary>
/// Basınç plakası. Oyuncu üzerine basınca bağlı kapının kilidini açar ve kapıyı açar.
/// Kök nesnede bir trigger collider bulunur; görsel parça basılınca biraz aşağı iner ve renk değiştirir.
/// </summary>
[RequireComponent(typeof(Collider))]
public class PressurePlate : MonoBehaviour, IDebuggable
{
    [Tooltip("Plakaya basılınca açılacak kapı (ör. K1).")]
    [SerializeField] private Door targetDoor;
    [Tooltip("Plakayı yalnızca bu etiketteki nesneler tetikler.")]
    [SerializeField] private string triggerTag = "Player";
    [Tooltip("Bir kez basıldıktan sonra basılı kalsın mı?")]
    [SerializeField] private bool stayPressed = true;

    [Header("Görsel")]
    [SerializeField] private Transform visual;
    [SerializeField] private float pressDepth = 0.04f;
    [SerializeField] private Color idleColor = new Color(0.8f, 0.7f, 0.2f);
    [SerializeField] private Color pressedColor = new Color(0.3f, 0.8f, 0.3f);

    public bool IsPressed { get; private set; }

    /// <summary>Plakaya basıldığında. Görev sistemi bunu dinleyerek görevi tamamlayabilir.</summary>
    public event Action<PressurePlate> Pressed;

    private Renderer visualRenderer;
    private Vector3 visualStart;
    private MaterialPropertyBlock block;
    private int occupants;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
        if (visual != null)
        {
            visualRenderer = visual.GetComponent<Renderer>();
            visualStart = visual.localPosition;
        }
        block = new MaterialPropertyBlock();
        ApplyVisual();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(triggerTag)) return;
        occupants++;
        if (IsPressed) return;

        IsPressed = true;
        ApplyVisual();
        if (targetDoor != null) targetDoor.Unlock(openNow: true);
        Pressed?.Invoke(this);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(triggerTag)) return;
        occupants = Mathf.Max(0, occupants - 1);
        if (stayPressed || occupants > 0) return;

        IsPressed = false;
        ApplyVisual();
        if (targetDoor != null) targetDoor.Lock();
    }

    /// <summary>Kayıt noktasından yeniden başlarken plakayı ve kapıyı ilk durumuna döndürür.</summary>
    public void ResetPlate()
    {
        IsPressed = false;
        occupants = 0;
        ApplyVisual();
        if (targetDoor != null) targetDoor.Lock();
    }

    private void ApplyVisual()
    {
        if (visual == null) return;
        visual.localPosition = visualStart - (IsPressed ? Vector3.up * pressDepth : Vector3.zero);
        if (visualRenderer != null)
        {
            visualRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", IsPressed ? pressedColor : idleColor);
            visualRenderer.SetPropertyBlock(block);
        }
    }

    public void AppendDebugText(StringBuilder sb)
    {
        sb.Append(IsPressed ? "Basılı" : "Basılmadı");
        if (targetDoor != null) sb.Append(" → ").Append(targetDoor.name);
        sb.Append('\n');
    }

    public void DrawDebug(AIDebugDraw draw)
    {
        var col = GetComponent<Collider>();
        draw.Rect(col.bounds, IsPressed ? Color.green : Color.yellow);
        if (targetDoor != null) draw.Line(transform.position, targetDoor.transform.position, new Color(1f, 1f, 0f, 0.5f));
    }
}
