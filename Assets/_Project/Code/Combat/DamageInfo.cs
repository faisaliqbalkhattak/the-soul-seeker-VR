using UnityEngine;

namespace SoulSeeker
{
    public enum HitKind { Light, Heavy, Blast, Counter }

    public struct DamageInfo
    {
        public float amount;
        public Vector3 point;
        public Vector3 direction;
        public HitKind kind;
        public bool ignoreArmour;
        public float knockback;   // metres the target is pushed
        public bool stagger;
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        bool TakeDamage(DamageInfo info);
    }
}
