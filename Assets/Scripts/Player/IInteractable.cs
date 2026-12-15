using UnityEngine;

/// <summary>
/// Oyuncunun Interact tuşuyla etkileşebildiği her şey (kapı, anahtar, yardımcı...) bunu uygular.
/// </summary>
public interface IInteractable
{
    /// <summary>Şu anda etkileşime açık mı?</summary>
    bool CanInteract(GameObject interactor);

    /// <summary>Etkileşimi gerçekleştir.</summary>
    void Interact(GameObject interactor);
}
