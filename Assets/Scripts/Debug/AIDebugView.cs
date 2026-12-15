using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// F1 ile açılıp kapanan YZ hata ayıklama görünümü (PDF 2.4).
/// Açıkken oyun ekranında (yalnızca Sahne görünümünde değil):
///  - her NPC'nin üzerinde etkin durum / etkin davranış ağacı düğümü / etkin plan adımı,
///  - bekçilerin görüş konileri ve işitme yarıçapları,
///  - NPC'lerin izlediği yollar ve maliyetli bölgeler,
///  - yardımcının bulanık mantık çıktısı (sayı)
/// gösterilir. Bilgiyi IDebuggable uygulayan bileşenler sağlar.
/// </summary>
public class AIDebugView : MonoBehaviour
{
    [SerializeField] private bool visibleAtStart;
    [Tooltip("Sahnedeki IDebuggable bileşenleri bu aralıkla (saniye) yeniden tara.")]
    [SerializeField] private float rescanInterval = 1f;
    [SerializeField] private int fontSize = 13;
    [SerializeField] private Vector3 labelOffset = new Vector3(0f, 2.2f, 0f);

    public bool Visible { get; private set; }

    private PlayerControls controls;
    private readonly AIDebugDraw draw = new AIDebugDraw();
    private readonly Dictionary<GameObject, List<IDebuggable>> targets = new Dictionary<GameObject, List<IDebuggable>>();
    private readonly StringBuilder sb = new StringBuilder(256);
    private float rescanTimer;
    private Material lineMaterial;
    private GUIStyle labelStyle;
    private GUIStyle hintStyle;
    private readonly List<UnityEngine.Rect> placed = new List<UnityEngine.Rect>();

    private void Awake()
    {
        Visible = visibleAtStart;
        controls = new PlayerControls();
        var shader = Shader.Find("Hidden/Internal-Colored");
        lineMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        lineMaterial.SetInt("_ZTest", (int)CompareFunction.Always);
        lineMaterial.SetInt("_ZWrite", 0);
        lineMaterial.SetInt("_Cull", (int)CullMode.Off);
    }

private void OnEnable()
    {
        if (controls == null) controls = new PlayerControls(); // oyun modunda kod yeniden derlenirse
        controls.Player.Enable();
        controls.Player.ToggleDebug.performed += OnToggle;
        RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
    }

private void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
        if (controls == null) return;
        controls.Player.ToggleDebug.performed -= OnToggle;
        controls.Player.Disable();
    }

    private void OnDestroy()
    {
        controls.Dispose();
        if (lineMaterial != null) Destroy(lineMaterial);
    }

    private void OnToggle(UnityEngine.InputSystem.InputAction.CallbackContext _) => Visible = !Visible;

    public void SetVisible(bool visible) => Visible = visible;

    private void Update()
    {
        rescanTimer -= Time.unscaledDeltaTime;
        if (rescanTimer <= 0f)
        {
            rescanTimer = rescanInterval;
            Rescan();
        }
    }

    private void Rescan()
    {
        targets.Clear();
        var all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        foreach (var mb in all)
        {
            if (mb is IDebuggable d && mb.isActiveAndEnabled)
            {
                if (!targets.TryGetValue(mb.gameObject, out var list))
                    targets[mb.gameObject] = list = new List<IDebuggable>();
                list.Add(d);
            }
        }
    }

    private void LateUpdate()
    {
        draw.Clear();
        if (!Visible) return;
        foreach (var kv in targets)
        {
            if (kv.Key == null || !kv.Key.activeInHierarchy) continue;
            foreach (var d in kv.Value) d.DrawDebug(draw);
        }
    }

    private void OnEndCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        if (!Visible || cam != Camera.main || draw.Segments.Count == 0) return;

        lineMaterial.SetPass(0);
        GL.PushMatrix();
        GL.LoadProjectionMatrix(cam.projectionMatrix);
        GL.modelview = cam.worldToCameraMatrix;
        GL.Begin(GL.LINES);
        foreach (var s in draw.Segments)
        {
            GL.Color(s.color);
            GL.Vertex(s.a);
            GL.Vertex(s.b);
        }
        GL.End();
        GL.PopMatrix();
    }

    private void OnGUI()
    {
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.box) { fontSize = fontSize, alignment = TextAnchor.UpperLeft, wordWrap = false, richText = true };
            labelStyle.normal.textColor = Color.white;
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = fontSize };
            hintStyle.normal.textColor = Color.white;
        }

        GUI.Label(new UnityEngine.Rect(10, Screen.height - 24, 400, 22),
            Visible ? "F1: YZ görünümünü kapat" : "F1: YZ hata ayıklama görünümü", hintStyle);

        if (!Visible) return;
        placed.Clear();
        var cam = Camera.main;
        if (cam == null) return;

        foreach (var kv in targets)
        {
            var go = kv.Key;
            if (go == null || !go.activeInHierarchy) continue;

            sb.Clear();
            foreach (var d in kv.Value) d.AppendDebugText(sb);
            if (sb.Length == 0) continue;
            if (sb[sb.Length - 1] == '\n') sb.Length--;

            Vector3 screen = cam.WorldToScreenPoint(go.transform.position + labelOffset);
            if (screen.z < 0f) continue;

            var content = new GUIContent($"<b>{go.name}</b>\n{sb}");
            Vector2 size = labelStyle.CalcSize(content);
            var rect = new UnityEngine.Rect(screen.x - size.x * 0.5f, Screen.height - screen.y - size.y, size.x, size.y);
            // Çakışan etiketleri yukarı kaydır.
            for (int guard = 0; guard < 20; guard++)
            {
                bool hit = false;
                foreach (var r in placed)
                    if (r.Overlaps(rect)) { rect.y = r.y - rect.height - 2f; hit = true; }
                if (!hit) break;
            }
            placed.Add(rect);
            GUI.Box(rect, content, labelStyle);
        }
    }
}
