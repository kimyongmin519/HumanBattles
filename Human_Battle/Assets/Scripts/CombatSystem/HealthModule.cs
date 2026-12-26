using System;
using KimLib.ModuleSystems;
using UnityEngine;

namespace CombatSystem
{
    public class HealthModule : MonoBehaviour, IModule
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        public event Action<float, float> OnHealthChanged;
        public event Action OnDeath;
        public float CurrentHealth { get; private set; }
        public float MaxHealth => maxHealth;
        public bool IsDead => CurrentHealth <= 0f;

        public void Initialize(ModuleOwner owner)
        {
            CurrentHealth = maxHealth;
        }

        public bool TakeDamage(float damage)
        {
            if (IsDead || damage < 0f) return false;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            if (IsDead) OnDeath?.Invoke();
            return true;
        }
    }
}
