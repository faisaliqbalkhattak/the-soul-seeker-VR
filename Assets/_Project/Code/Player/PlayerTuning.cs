using System;
using UnityEngine;

namespace SoulSeeker
{
    [Serializable]
    public class PlayerLevel
    {
        public float maxHealth = 100f;
        public float damageMultiplier = 1f;
        public float boostDuration = 10f;
        public float blastRadius = 5f;
    }

    [CreateAssetMenu(menuName = "Soul Seeker/Player Tuning")]
    public class PlayerTuning : ScriptableObject
    {
        public PlayerLevel[] levels;
        public float maxSoul = 100f;
        public float startSoul = 30f;
        public float soulPerHit = 8f;
        public float soulPerKill = 15f;
        public float soulPerParry = 10f;
        public float soulPerWisp = 40f;
        public float blastCost = 60f;
        public float blastDamage = 40f;
        public float blastKnockback = 4f;
        public float blastCooldown = 3f;
        public float blastHoldTime = 0.3f;
        public float boostDamage = 1.3f;
        public float boostAttackSpeed = 1.15f;
        public float parryGuardTime = 0.4f;
        public float parryCooldown = 0.6f;
        public float fragmentHeal = 0.5f;
    }
}
