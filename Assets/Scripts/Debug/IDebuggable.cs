using System.Text;
using UnityEngine;

/// <summary>
/// F1 YZ hata ayıklama görünümünde bilgi gösteren her bileşen bunu uygular.
/// Aynı nesnedeki birden fazla bileşenin yazısı tek bir etikette birleştirilir.
/// </summary>
public interface IDebuggable
{
    /// <summary>Etiketin üst satırına yazılacak bilgi (ör. etkin durum, etkin düğüm, plan adımı). Boşsa eklenmez.</summary>
    void AppendDebugText(StringBuilder sb);

    /// <summary>Oyun ekranına çizgi, çember, koni, yol çizer.</summary>
    void DrawDebug(AIDebugDraw draw);
}
