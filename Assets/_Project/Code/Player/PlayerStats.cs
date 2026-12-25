using System;
using UnityEngine;

namespace SoulSeeker
{
    /// Health, level, boost and the seconds left after a Soul Blast. Everything else listens to its events.
    public class PlayerStats : MonoBehaviour
    {
        [SerializeField] private PlayerTuning _tuning;
        [SerializeField, Range(1, 3)] private int _startLevel = 1;

        public PlayerTuning Tuning => _tuning;
        public int Level { get; private set; } = 1;
        public float Health { get; private set; }
        /// The Soul Blast took all health: dead when TimeLeft runs out.
        public bool Exhausted { get; private set; }
        public float TimeLeft { get; private set; }
        public float BoostRemaining { get; private set; }
        public bool GodMode { get; set; }
        public bool Invulnerable { get; set; }   // set during a leap, a counter and the blast
        public bool IsDead { get; private set; }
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
        public event Action BecameExhausted;
        public event Action TimeRenewed;

        private void Awake()
        {
            Level = _startLevel;
            Health = MaxHealth;
        }

        private void Update()
        {
            if (Exhausted && !IsDead && !GodMode) { TimeLeft -= Time.deltaTime; if (TimeLeft <= 0f) Die(); }
            if (!Boosted) return;
            BoostRemaining = Mathf.Max(0f, BoostRemaining - Time.deltaTime);
            if (!Boosted) BoostEnded?.Invoke();
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || GodMode || Invulnerable) return;
            if (Exhausted) TimeLeft -= _tuning.exhaustedHitCost;        // no health left to lose, so a hit costs time
            else Health = Mathf.Max(0f, Health - amount);
            Hurt?.Invoke(amount);
            Changed?.Invoke();
            if (Exhausted ? TimeLeft <= 0f : Health <= 0f) Die();
        }

        private void Die()
        {
            if (IsDead) return;
            IsDead = true; TimeLeft = 0f;
            Died?.Invoke();
        }

        /// The price of a Soul Blast.
        public void Exhaust()
        {
            if (IsDead || Exhausted) return;
            Health = 0f; Exhausted = true; TimeLeft = _tuning.exhaustedTime;
            BecameExhausted?.Invoke();
            Changed?.Invoke();
        }

        /// A wisp gives the full time again, but no health.
        public void RenewTime()
        {
            if (!Exhausted || IsDead) return;
            TimeLeft = _tuning.exhaustedTime;
            TimeRenewed?.Invoke();
        }

        /// A part of the king's soul makes him whole.
        public void Recover()
        {
            if (IsDead) return;
            Exhausted = false; TimeLeft = 0f; Health = MaxHealth;
            Changed?.Invoke();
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
            Exhausted = IsDead = false; TimeLeft = 0f;
            Changed?.Invoke();
        }

        public void LevelUp()
        {
            SetLevel(Level + 1);
            Recover();
        }
    }
}
