using System;
using UnityEngine;

namespace SoulSeeker
{
    /// Health, soul energy, level and boost. Everything else listens to its events.
    public class PlayerStats : MonoBehaviour
    {
        [SerializeField] private PlayerTuning _tuning;
        [SerializeField, Range(1, 3)] private int _startLevel = 1;

        public PlayerTuning Tuning => _tuning;
        public int Level { get; private set; } = 1;
        public float Health { get; private set; }
        public float Soul { get; private set; }
        public float BoostRemaining { get; private set; }
        public bool GodMode { get; set; }
        public bool Invulnerable { get; set; }   // set during a leap
        public bool IsDead => Health <= 0f;
        public bool Boosted => BoostRemaining > 0f;
        public PlayerLevel Current => _tuning.levels[Mathf.Clamp(Level, 1, _tuning.levels.Length) - 1];
        public float MaxHealth => Current.maxHealth;
        public float DamageMultiplier => Current.damageMultiplier * (Boosted ? _tuning.boostDamage : 1f);
        public float AttackSpeed => Boosted ? _tuning.boostAttackSpeed : 1f;

        public event Action Changed;
        public event Action<float> Hurt;
        public event Action Died;
        public event Action BoostStarted;
        public event Action BoostEnded;

        private void Awake()
        {
            Level = _startLevel;
            Health = MaxHealth;
            Soul = _tuning.startSoul;
        }

        private void Update()
        {
            if (!Boosted) return;
            BoostRemaining = Mathf.Max(0f, BoostRemaining - Time.deltaTime);
            if (!Boosted) BoostEnded?.Invoke();
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || GodMode || Invulnerable) return;
            Health = Mathf.Max(0f, Health - amount);
            Hurt?.Invoke(amount);
            Changed?.Invoke();
            if (IsDead) Died?.Invoke();
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            Health = Mathf.Min(MaxHealth, Health + amount);
            Changed?.Invoke();
        }

        public void AddSoul(float amount)
        {
            Soul = Mathf.Clamp(Soul + amount, 0f, _tuning.maxSoul);
            Changed?.Invoke();
        }

        public bool TrySpendSoul(float amount)
        {
            if (Soul < amount) return false;
            AddSoul(-amount);
            return true;
        }

        public void StartBoost()
        {
            BoostRemaining = Current.boostDuration;
            BoostStarted?.Invoke();
        }

        public void SetLevel(int level)
        {
            Level = Mathf.Clamp(level, 1, _tuning.levels.Length);
            Health = Mathf.Min(Health, MaxHealth);
            Changed?.Invoke();
        }

        /// Starts a level with the values saved at its entrance. Health below zero means full.
        public void Restore(int level, float health)
        {
            Level = Mathf.Clamp(level, 1, _tuning.levels.Length);
            Health = health < 0f ? MaxHealth : Mathf.Clamp(health, 1f, MaxHealth);
            Soul = _tuning.startSoul;
            Changed?.Invoke();
        }

        public void LevelUp()
        {
            SetLevel(Level + 1);
            Heal(MaxHealth * _tuning.fragmentHeal);
        }
    }
}
