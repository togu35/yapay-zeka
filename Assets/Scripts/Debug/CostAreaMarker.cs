using System.Text;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Maliyetli zemin (Çamur, Su) alanını F1 görünümünde çizer ve NavMesh maliyetini yazar.
/// </summary>
[RequireComponent(typeof(Renderer))]
public class CostAreaMarker : MonoBehaviour, IDebuggable
{
    [Tooltip("NavMesh alan adı (Project Settings > Navigation > Areas).")]
    [SerializeField] private string areaName = "Camur";
    [SerializeField] private Color color = new Color(1f, 0.6f, 0.1f);

    private Renderer rend;
    private int areaIndex = -1;

    private void Awake()
    {
        rend = GetComponent<Renderer>();
        areaIndex = NavMesh.GetAreaFromName(areaName);
    }

    public void AppendDebugText(StringBuilder sb)
    {
        if (areaIndex < 0) return;
        sb.Append("Alan: ").Append(areaName).Append("  maliyet ×").Append(NavMesh.GetAreaCost(areaIndex).ToString("0.#")).Append('\n');
    }

    public void DrawDebug(AIDebugDraw draw)
    {
        draw.Rect(rend.bounds, color);
    }
}
