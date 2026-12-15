using System;
using UnityEngine;

/// <summary>
/// Etkin görevi tutar. Diğer sistemler (yardımcı, arayüz, kapılar) etkin görevi buradan okur.
/// Görev yazısı, kayıt noktası ve bitiş ekranı bu sınıfın üzerine eklenecek.
/// </summary>
public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Tooltip("1-5 arası etkin görev. 0 = görev yok.")]
    [SerializeField] private int activeQuest = 1;

    [Header("Kayıt noktaları")]
    [Tooltip("Her görevin başındaki kayıt noktası (0 = Görev 1, 1 = Görev 2, ...).")]
    [SerializeField] private Transform[] checkpoints;
    [Tooltip("Yeniden başlarken yardımcı oyuncunun bu kadar arkasına konur.")]
    [SerializeField] private float companionSpawnOffset = 1.5f;

    public int ActiveQuest => activeQuest;

    /// <summary>Toplam yakalanma / başarısızlık sayısı (bitiş ekranı için).</summary>
    public int CaptureCount { get; private set; }

    [Tooltip("Yeniden başladıktan sonra NPC'lerin oyuncuyu algılamadığı süre (saniye).")]
    [SerializeField] private float respawnGrace = 2f;
    private float graceUntil = -1f;

    /// <summary>Yeniden başlama koruması sürüyor mu? (NPC'ler bu sürede oyuncuyu algılamaz.)</summary>
    public bool InRespawnGrace => Time.time < graceUntil;

    /// <summary>Bir görev başarısız olduğunda (görev numarası). NPC'ler buna göre başlangıç durumuna döner.</summary>
    public event Action<int> QuestFailed;

    /// <summary>Etkin görev değişince (yeni görev numarası).</summary>
    public event Action<int> QuestChanged;

    private void Awake()
    {
        Instance = this;
    }

    public void SetActiveQuest(int quest)
    {
        if (quest == activeQuest) return;
        activeQuest = quest;
        QuestChanged?.Invoke(activeQuest);
    }


/// <summary>
    /// Görev başarısız (yakalandı, canı bitti, hırsız kaçtı): oyuncu görevin başındaki kayıt noktasından
    /// yeniden başlar, NPC'ler QuestFailed olayıyla görevin başlangıç durumuna döner.
    /// </summary>
    public void FailQuest(int quest)
    {
        if (quest != activeQuest) return;
        CaptureCount++;
        graceUntil = Time.time + respawnGrace;

        var cp = (checkpoints != null && quest - 1 >= 0 && quest - 1 < checkpoints.Length) ? checkpoints[quest - 1] : null;
        if (cp != null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                var cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.SetPositionAndRotation(cp.position + Vector3.up, cp.rotation);
                if (cc != null) cc.enabled = true;
                var health = player.GetComponent<PlayerHealth>();
                if (health != null) health.ResetHealth();
            }

            var companion = FindFirstObjectByType<CompanionBrain>();
            if (companion != null)
            {
                var v = companion.GetComponent<Vehicle>();
                if (v != null) v.Warp(cp.position - cp.forward * companionSpawnOffset, cp.rotation);
                companion.ResetBrain();
            }
        }

        QuestFailed?.Invoke(quest);
    }
}
