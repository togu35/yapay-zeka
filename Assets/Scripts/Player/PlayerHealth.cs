using System;
using UnityEngine;

/// <summary>
/// Oyuncunun canı. Arayüzde gösterilir; yardımcının bulanık mantık modülü bu değeri girdi olarak kullanır.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;

    public float MaxHealth => maxHealth;
    public float Current { get; private set; }

    /// <summary>0–1 arası can oranı.</summary>
    public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;

    /// <summary>Can değiştiğinde (yeni değer, en yüksek değer).</summary>
    public event Action<float, float> Changed;

    /// <summary>Can sıfıra indiğinde.</summary>
    public event Action Died;

    private void Awake()
    {
        Current = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (amount <= 0f || Current <= 0f) return;
        Current = Mathf.Max(0f, Current - amount);
        Changed?.Invoke(Current, maxHealth);
        if (Current <= 0f) Died?.Invoke();
    }

    public void Heal(float amount)
    {
        if (amount <= 0f) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        Changed?.Invoke(Current, maxHealth);
    }

    /// <summary>Kayıt noktasından yeniden başlarken canı doldurur.</summary>
    public void ResetHealth()
    {
        Current = maxHealth;
        Changed?.Invoke(Current, maxHealth);
    }
}
