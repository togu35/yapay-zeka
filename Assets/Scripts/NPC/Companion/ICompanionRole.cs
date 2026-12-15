/// <summary>
/// Yardımcının bir görevdeki rolü. Her görev için ayrı bir bileşen bu arayüzü uygular
/// (Görev 1: Rehber, Görev 2: Gizlilik, ...). Davranış ağacı etkin görevin rolünü çalıştırır.
/// </summary>
public interface ICompanionRole
{
    /// <summary>Rolün ait olduğu görev numarası (1-5).</summary>
    int Quest { get; }

    /// <summary>Hata ayıklama görünümünde gösterilecek rol adı.</summary>
    string Label { get; }

    /// <summary>Göreve özgü müdahale gerekiyor mu? (ör. Görev 1'de oyuncu uzun süre yanlış yöne gidiyor)</summary>
    bool WantsIntervention { get; }

    /// <summary>3. dal: göreve özgü sürekli görev.</summary>
    NodeStatus TickRole();

    /// <summary>1. dal: göreve özgü aktif yardım.</summary>
    NodeStatus TickIntervention();

    /// <summary>Görev yeniden başlarken rolü ilk durumuna döndürür.</summary>
    void ResetRole();
}
