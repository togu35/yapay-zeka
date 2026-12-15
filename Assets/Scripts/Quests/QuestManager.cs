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

    public int ActiveQuest => activeQuest;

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
}
