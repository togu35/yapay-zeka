# Tunic

Dijital Oyunlarda Yapay Zekâ dersi (2026–2027 Güz) dönem sonu projesi.

Ormanlık ve çimenlik bir alanda geçen, beş görevden oluşan bir oyun. Oyuncu, sadık köpeği eşliğinde her görevde farklı bir yapay zekâ tekniğiyle davranan NPC'lerle karşılaşır.

## Ekip

| Üye | Sorumlu olduğu NPC'ler | Diğer modüller |
| --- | --- | --- |
| Tolga Koç | Görev 2 Bekçiler, Görev 4 Sürü, Görev 5 Hırsız, Yardımcı NPC | Kayıt sistemi, Input System, F1 YZ hata ayıklama görünümü |
| Elif Dila Alakay | Görev 1 Yol, Görev 3 Kaçak | Bitiş ekranı, görev yazısı, seviye tasarımı |

## Görevler

| Görev | NPC | YZ teknikleri |
| --- | --- | --- |
| 1. Yol | Yardımcı köpek | NavMesh (`NavMesh.CalculatePath`), maliyetli zemin, dinamik kapı (`NavMeshObstacle`), yol takibi |
| 2. Gizlilik | Orman bekçileri | State desenli FSM, görüş konisi + raycast, işitme, duyusal bellek, Pursuit |
| 3. Kovalamaca | Ürkek tavşan | Wander, Evade, Hide, engelden kaçınma |
| 4. Sürü | Kuş sürüsü | Ayrılma, hizalanma, birleşme, Flee, ızgara uzamsal bölümleme |
| 5. Hırsız | Elmas hırsızı | GOAP, yeniden planlama |
| Tüm görevler | Yardımcı köpek | Davranış ağacı, bulanık mantık, Arrive |

## Kontroller

| Eylem | Klavye | Gamepad |
| --- | --- | --- |
| Hareket | WASD / ok tuşları | Sol çubuk |
| Koşma (ses çıkarır) | Sol Shift | Sol tetik |
| Etkileşim (kapı, eşya, yardımcı) | E | A / Çarpı |
| YZ hata ayıklama görünümü | **F1** | Select |

Girişler yalnızca Input System paketiyle tanımlıdır (`Assets/Input/PlayerControls.inputactions`). Eski Input Manager kullanılmaz.

## Teknik bilgiler

- **Unity sürümü:** Unity 6 (6000.3.10f1), URP
- **Paketler:** Input System 1.18, AI Navigation 2.0
- **Ana sahne:** `Assets/Scenes/Tunic.unity`

## Projeyi açma

1. Depoyu klonlayın: `git clone https://github.com/togu35/yapay-zeka.git`
2. Unity Hub'da **Add → Add project from disk** ile klasörü seçin ve Unity 6000.3.10f1 ile açın.
3. `Assets/Scenes/Tunic.unity` sahnesini açıp Play'e basın.

## Derlemeyi çalıştırma

1. Windows derlemesini GitHub **Releases** sayfasından ya da depodaki `Builds/` klasöründen indirin.
2. Zip dosyasını bir klasöre çıkarın.
3. `Tunic.exe` dosyasını çalıştırın.

## Klasör yapısı

```
Assets/
  Scripts/
    AI/          Steering, Perception, FSM, BehaviourTree, GOAP, Fuzzy, Pathfinding
    NPC/         Companion, Guard, Runaway, Flock, Thief
    Player/      Oyuncu hareketi, can, kamera
    Quests/      Görevler ve kapılar
    UI/
    Debug/       F1 YZ hata ayıklama görünümü
  Input/         PlayerControls.inputactions
  Scenes/        Tunic.unity ve NavMesh verisi
  Materials/
  Prefabs/
Docs/            Teknik rapor (PDF)
```

## Süreç takibi

- Trello panosu: https://trello.com/b/vHspYI4f/can-hoca-yz
- Commit mesajı biçimi: `[Görev/NPC] ne yapıldığı`, örnek: `[G1-Yol] dinamik kapı eklendi`

## Kaynaklar

Kullanılan varlıklar ve kaynaklar `CREDITS.md` dosyasında listelenir.
