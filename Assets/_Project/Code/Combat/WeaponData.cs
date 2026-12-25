using System;
using UnityEngine;

namespace SoulSeeker
{
    /// One authored swing. Poses are local to the hand: the blade points along +Z.
    [Serializable]
    public class AttackMove
    {
        public string name;
        public float damage = 20f;
        public float windUp = 0.08f;
        public float active = 0.15f;
        public float recovery = 0.2f;
        public HitKind kind = HitKind.Light;
        public float knockback;
        public bool stagger;
        public Vector3 readyPosition, readyEuler;
        public Vector3 endPosition, endEuler;
    }

    [CreateAssetMenu(menuName = "Soul Seeker/Weapon")]
    public class WeaponData : ScriptableObject
    {
        public string displayName;
        public float reach = 1f;
        public AttackMove[] lightCombo;
        public AttackMove heavy;
        [Tooltip("From below, after a block. Poses are relative to the direction of the enemy")] public AttackMove counter;
        [Tooltip("Metres from the enemy at which the counter lands")] public float counterDistance = 1.3f;
        public float comboReset = 0.8f;
        public float heavyHoldTime = 0.5f;
        public Vector3 restPosition;
        public Vector3 restEuler = new Vector3(-50f, 0f, 0f);
        [Tooltip("Weapon held across the body while blocking")]
        public Vector3 guardPosition = new Vector3(0.05f, 0.05f, 0.05f);
        public Vector3 guardEuler = new Vector3(-22f, -78f, 0f);
        [Tooltip("Metres along the weapon where the left hand supports it")] public float guardSupport = 0.6f;
        [Tooltip("Out of the way of an open panel")]
        public Vector3 loweredEuler = new Vector3(115f, 0f, 0f);
        public int requiredPlayerLevel = 1;
    }
}
