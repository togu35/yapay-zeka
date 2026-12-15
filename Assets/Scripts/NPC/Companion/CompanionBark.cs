using UnityEngine;

/// <summary>
/// Yardımcının başının üstünde kısa süre görünen ipucu balonu (Uyarı dalı ve görev rolleri kullanır).
/// </summary>
public class CompanionBark : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.6f, 0f);
    [SerializeField] private float characterSize = 0.15f;
    [SerializeField] private int fontSize = 48;
    [SerializeField] private Color color = Color.white;

    private TextMesh text;
    private float hideAt;

    public string CurrentText => text != null && text.gameObject.activeSelf ? text.text : "";

    private void Awake()
    {
        var go = new GameObject("IpucuBalonu");
        go.transform.SetParent(transform, false);
        text = go.AddComponent<TextMesh>();
        text.anchor = TextAnchor.LowerCenter;
        text.alignment = TextAlignment.Center;
        text.characterSize = characterSize;
        text.fontSize = fontSize;
        text.color = color;
        go.SetActive(false);
    }

    /// <summary>Balonu belirtilen süre boyunca göster.</summary>
    public void Show(string message, float seconds)
    {
        text.text = message;
        text.gameObject.SetActive(true);
        hideAt = Time.time + seconds;
    }

    private void LateUpdate()
    {
        if (!text.gameObject.activeSelf) return;
        if (Time.time >= hideAt) { text.gameObject.SetActive(false); return; }

        var t = text.transform;
        t.position = transform.position + offset;
        if (Camera.main != null)
            t.rotation = Quaternion.LookRotation(t.position - Camera.main.transform.position);
    }
}
