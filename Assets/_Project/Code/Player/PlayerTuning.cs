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
        [Tooltip("Metres per second")] public float runSpeed = 4f;
        public float boostDamage = 1.3f;
        public float boostAttackSpeed = 1.15f;

        [Header("Block and counter")]
        [Tooltip("Longest block")] public float guardTime = 2f;
        public float guardMinimum = 0.35f, guardCooldown = 0.6f;
        [Tooltip("Degrees to each side of the view that a block covers")] public float guardAngle = 75f;
        [Tooltip("Metres an enemy is thrown by a block")] public float blockKnockback = 2f;
        [Tooltip("Seconds after a block in which an attack becomes the counter")] public float counterWindow = 2f;
        public float counterReach = 7f, counterDashSpeed = 8f, counterSlow = 0.3f;
        [Tooltip("Real seconds of slow motion after the blow")] public float counterAfterglow = 0.45f;

        [Header("Soul Blast (real seconds)")]
        public float blastCrossTime = 1f;
        public float blastSoulTime = 2f, blastAimGrow = 0.6f, blastAimLimit = 5f, blastGrace = 0.12f;
        public float blastSpreadTime = 1f, blastReturnTime = 0.7f;
        public float blastAimSlow = 0.15f, blastBurstSlow = 0.35f;
        [Tooltip("Strong enemies lose this share of their full health")] public float blastHealthShare = 0.5f;
        [Tooltip("...but always keep this share")] public float blastHealthLeft = 0.15f;
        [Tooltip("They land this far outside the blast")] public float blastThrowBeyond = 1f;

        [Header("After the blast")]
        public float exhaustedTime = 10f;
        [Tooltip("Seconds lost to an enemy's hit")] public float exhaustedHitCost = 2f;
        [Tooltip("Seconds until the island sends a wisp, and between wisps, while the player is dying")] public float mercyFirst = 2f, mercyEvery = 5f;
    }
}
