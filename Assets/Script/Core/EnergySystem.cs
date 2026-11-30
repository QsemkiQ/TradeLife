using System;
using UnityEngine;

// Энергия игрока: тратится на открытие магазина и сделки, восстанавливается утром и во сне.
public class EnergySystem : MonoBehaviour
{
    public static EnergySystem Instance { get; private set; }

    [SerializeField] private float maxEnergy = 100f;
    [SerializeField] private float startingEnergy = 100f;

    public float Energy { get; private set; }
    public float MaxEnergy => maxEnergy;
    public float Normalized => maxEnergy <= 0f ? 0f : Mathf.Clamp01(Energy / maxEnergy);

    public event Action<float, float> OnEnergyChanged; // (current, max)

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Energy = Mathf.Clamp(startingEnergy, 0f, maxEnergy);
    }

    private void Start() => OnEnergyChanged?.Invoke(Energy, maxEnergy);

    public bool Spend(float amount)
    {
        if (amount <= 0f) return true;
        if (Energy + 0.001f < amount) return false;

        Energy = Mathf.Max(0f, Energy - amount);
        OnEnergyChanged?.Invoke(Energy, maxEnergy);
        return true;
    }

    public void Restore(float amount)
    {
        if (amount <= 0f) return;
        Energy = Mathf.Min(maxEnergy, Energy + amount);
        OnEnergyChanged?.Invoke(Energy, maxEnergy);
    }

    public void Refill() => SetEnergy(maxEnergy);

    public void SetEnergy(float value)
    {
        Energy = Mathf.Clamp(value, 0f, maxEnergy);
        OnEnergyChanged?.Invoke(Energy, maxEnergy);
    }
}
