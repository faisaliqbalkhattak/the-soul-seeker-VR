using System.Collections.Generic;
using UnityEngine;

namespace SoulSeeker
{
    /// A drifting piece of soul. Whoever reaches it first, player or enemy, is boosted.
    public class SoulWisp : MonoBehaviour
    {
        [SerializeField] private float _driftSpeed = 1.2f;
        [SerializeField] private float _lifetime = 20f;
        [SerializeField] private float _handRadius = 0.25f;
        [SerializeField] private float _bodyRadius = 0.5f;

        private readonly HashSet<HuskController> _rolled = new HashSet<HuskController>();
        private Island _island;
        private Vector3 _target;
        private float _age, _flying = -1f;
        private Transform _hand;

        public bool Available => gameObject.activeInHierarchy && _flying < 0f;

        public void Init(Island island) { _island = island; PickTarget(); }

        private void PickTarget() =>
            _target = _island != null ? _island.RandomPoint(1.2f) : transform.position + Random.insideUnitSphere;

        /// Each enemy decides only once per wisp whether to go for it.
        public bool RollFor(HuskController husk, float chance) => _rolled.Add(husk) && Random.value < chance;

        private void Update()
        {
            float dt = Time.deltaTime;
            var rig = PlayerRig.Instance;
            if (_flying >= 0f)
            {
                _flying += dt * 4f;
                transform.position = Vector3.Lerp(transform.position, _hand.position, _flying);
                transform.localScale = Vector3.one * Mathf.Clamp01(1f - _flying);
                if (_flying >= 1f) Finish();
                return;
            }
            _age += dt;
            if (_age > _lifetime) { Finish(); return; }
            Vector3 goal = _target + Vector3.up * Mathf.Sin(_age * 2.2f) * 0.12f;
            transform.position = Vector3.MoveTowards(transform.position, goal, _driftSpeed * dt);
            if ((transform.position - goal).sqrMagnitude < 0.05f) PickTarget();
            if (rig == null || rig.stats.IsDead) return;

            Vector3 flat = rig.head.position - transform.position; flat.y = 0f;
            if (Near(rig.rightHand)) Absorb(rig, rig.rightHand, true);
            else if (Near(rig.leftHand)) Absorb(rig, rig.leftHand, false);
            else if (flat.magnitude < _bodyRadius) Absorb(rig, rig.leftHand, false);
        }

        private bool Near(Transform hand) => (hand.position - transform.position).sqrMagnitude < _handRadius * _handRadius;

        private void Absorb(PlayerRig rig, Transform hand, bool right)
        {
            _hand = hand; _flying = 0f;
            rig.stats.AddSoul(rig.stats.Tuning.soulPerWisp);
            rig.stats.StartBoost();
            rig.Pulse(right, 0.7f, 0.25f);
            if (CombatFx.Instance != null) CombatFx.Instance.Wisp(transform.position);
        }

        public void AbsorbedByEnemy()
        {
            if (CombatFx.Instance != null) CombatFx.Instance.Wisp(transform.position);
            Finish();
        }

        private void Finish()
        {
            if (_island != null) _island.WispGone(this);
            Destroy(gameObject);
        }
    }
}
