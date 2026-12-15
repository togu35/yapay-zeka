using UnityEngine;

/// <summary>
/// İşitme: koşan oyuncunun ürettiği ses belirli bir yarıçapta duyulur; sessiz yürüyen oyuncu duyulmaz.
/// Oyuncunun ses çıkarıp çıkarmadığı PlayerController.CurrentNoiseRadius'tan okunur.
/// Duvarlar sesi engellemez (ses duvarların üstünden duyulur).
/// </summary>
public class Hearing : MonoBehaviour
{
    [Tooltip("Bu yarıçap içinde koşan oyuncu duyulur.")]
    [SerializeField] private float hearingRadius = 9f;
    [SerializeField] private float checkInterval = 0.2f;

    private PlayerController player;
    private float timer;

    public float HearingRadius { get => hearingRadius; set => hearingRadius = value; }

    /// <summary>Son testte oyuncu duyuldu mu?</summary>
    public bool HeardTarget { get; private set; }
    public Vector3 HeardPosition { get; private set; }

    private void Awake()
    {
        var go = GameObject.FindGameObjectWithTag("Player");
        if (go != null) player = go.GetComponent<PlayerController>();
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = checkInterval;

        HeardTarget = false;
        if (player == null || player.CurrentNoiseRadius <= 0f) return;

        Vector3 d = player.transform.position - transform.position; d.y = 0f;
        if (d.magnitude <= hearingRadius)
        {
            HeardTarget = true;
            HeardPosition = player.transform.position;
        }
    }

    public void DrawDebug(AIDebugDraw draw, Color color)
    {
        draw.Circle(transform.position, hearingRadius, HeardTarget ? Color.red : color);
    }
}
