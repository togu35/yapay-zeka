using UnityEngine;

/// <summary>
/// Oyuncu bu alana girince etkin görevi değiştirir ve istenirse bir kapının kilidini açar.
/// Örnek: Bölge 2'nin girişi → Görev 2 başlar; Bölge 2'nin çıkışı → K2 açılır, Görev 3 başlar.
/// </summary>
[RequireComponent(typeof(Collider))]
public class QuestTrigger : MonoBehaviour
{
    [Tooltip("Girilince etkin görev bu olur. 0 = değiştirme.")]
    [SerializeField] private int setActiveQuest;
    [Tooltip("Yalnızca bu görev etkinken tetiklenir. 0 = her zaman.")]
    [SerializeField] private int requiredQuest;
    [Tooltip("Girilince kilidi açılıp açılacak kapı (isteğe bağlı).")]
    [SerializeField] private Door unlockDoor;
    [SerializeField] private bool once = true;

    private bool fired;

    private void Awake()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (fired && once) return;
        if (!other.CompareTag("Player")) return;
        var qm = QuestManager.Instance;
        if (qm == null) return;
        if (requiredQuest > 0 && qm.ActiveQuest != requiredQuest) return;

        fired = true;
        if (unlockDoor != null) unlockDoor.Unlock(openNow: true);
        if (setActiveQuest > 0) qm.SetActiveQuest(setActiveQuest);
    }
}
