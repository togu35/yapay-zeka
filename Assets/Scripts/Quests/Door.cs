using System;
using UnityEngine;

/// <summary>
/// Açılıp kapanabilen kapı. Oyuncu Interact ile açar/kapatır; kilitliyse açılmaz.
/// Kapalıyken "Kanat" bir NavMeshObstacle (carve) olduğu için NavMesh'te delik açar,
/// böylece kapı kapanınca yol yeniden hesaplanmak zorunda kalır (Görev 1 kabul ölçütü).
/// Kök nesnede, kapıya yaklaşınca etkileşimi algılayan bir trigger collider bulunur.
/// </summary>
public class Door : MonoBehaviour, IInteractable, IDebuggable
{
    [Tooltip("Kapının fiziksel kanadı: collider + NavMeshObstacle + görsel.")]
    [SerializeField] private GameObject leaf;
    [SerializeField] private bool startOpen;
    [Tooltip("Kilitli kapı Interact ile açılmaz; bir görev tamamlanınca Unlock() çağrılır.")]
    [SerializeField] private bool locked;

    public bool IsOpen { get; private set; }
    public bool IsLocked => locked;

    /// <summary>Kapı açıldığında ya da kapandığında (yeni durum: açık mı).</summary>
    public event Action<Door, bool> StateChanged;

    /// <summary>Herhangi bir kapı açılıp kapandığında (NPC'lerin yolu yeniden hesaplaması için).</summary>
    public static event Action<Door, bool> AnyStateChanged;

    private void Awake()
    {
        SetOpen(startOpen, notify: false);
    }

    public bool CanInteract(GameObject interactor) => !locked;

    public void Interact(GameObject interactor)
    {
        if (locked) return;
        SetOpen(!IsOpen);
    }

    public void Unlock(bool openNow = true)
    {
        locked = false;
        if (openNow) SetOpen(true);
    }

    public void Lock()
    {
        SetOpen(false);
        locked = true;
    }

public void SetOpen(bool open, bool notify = true)
    {
        IsOpen = open;
        if (leaf != null) leaf.SetActive(!open);
        if (notify)
        {
            StateChanged?.Invoke(this, open);
            AnyStateChanged?.Invoke(this, open);
        }
    }

    /// <summary>Kayıt noktasından yeniden başlarken kapıyı ilk durumuna döndürür.</summary>
    public void ResetState(bool lockedAtStart)
    {
        locked = lockedAtStart;
        SetOpen(startOpen, notify: true);
    }


public void AppendDebugText(System.Text.StringBuilder sb)
    {
        sb.Append(IsOpen ? "Açık" : "Kapalı").Append(locked ? " (kilitli)" : "").Append('\n');
    }

    public void DrawDebug(AIDebugDraw draw)
    {
        if (leaf == null) return;
        var b = new Bounds(transform.position, new Vector3(leaf.transform.lossyScale.x, 0f, leaf.transform.lossyScale.z));
        draw.Rect(b, IsOpen ? Color.green : Color.red);
    }
}
