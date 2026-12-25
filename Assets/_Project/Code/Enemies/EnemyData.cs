using UnityEngine;

namespace SoulSeeker
{
    [CreateAssetMenu(menuName = "Soul Seeker/Enemy")]
    public class EnemyData : ScriptableObject
    {
        [Range(1, 5)] public int level = 1;
        public float maxHealth = 60f;
        public float damage = 10f;
        public float runSpeed = 2.5f;
        public float reactionTime = 0.8f;
        [Range(0f, 0.9f)] public float armour;
        public float scale = 1f;
        public float parryWindow = 0.5f;
        public bool isBoss;
        [Tooltip("Blocks the Soul Blast: hurt and thrown back, but never killed by it")] public bool survivesBlast;
        [Tooltip("Boss only: seconds of cracking before he bursts")] public float dyingTime = 2f;

        [Header("Shared behaviour")]
        public float noticeRange = 12f;
        public float circleDistance = 3f;
        public float attackRange = 1.7f;
        [Tooltip("Added to the attack range when the blade lands. Smaller = easier to step away from")] public float strikeSlack = 0.15f;
        [Tooltip("Metres per second toward the player while winding up")] public float windUpStep = 0f;
        [Tooltip("The model never comes closer to the player's eyes than this")] public float personalSpace = 0.8f;
        public float recoverTime = 0.6f;
        public float staggerTime = 1.5f;
        public float flinchTime = 0.3f;
        [Tooltip("Seconds to dissolve in a Soul Blast, and to hold a block against it")] public float consumeTime = 0.3f, braceTime = 0.7f;
        public Color bodyColour = new Color(0.878f, 0.149f, 0.110f);
        public Color armourColour = new Color(0.478f, 0.078f, 0.063f);
    }
}
