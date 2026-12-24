using System;
using UnityEngine;

namespace SoulSeeker
{
    /// Parry (only while boosted) and Soul Blast (cross both controllers, or hold both grips and triggers).
    public class PlayerAbilities : MonoBehaviour
    {
        [SerializeField] private PlayerRig _rig;
        [SerializeField] private Transform _blastRing;
        [SerializeField] private float _parryRange = 3.2f;

        private readonly Collider[] _found = new Collider[32];
        private float _guard, _pose, _parryCooldown, _blastCooldown, _hold, _ring = -1f;
        private bool _firedThisHold;

        public event Action Parried;
        public event Action ParryRefused;
        public event Action Blasted;
        public bool Guarding => _guard > 0f;
        public float BlastCharge => Mathf.Clamp01(_hold / _rig.stats.Tuning.blastHoldTime);

        private void Update()
        {
            float dt = Time.deltaTime;
            _parryCooldown -= dt; _blastCooldown -= dt;
            if (_rig.weapon.Blocked) { _hold = 0f; UpdateRing(dt); return; }   // a panel is open
            if (_rig.input.Parry.WasPressedThisFrame()) TryParry();
            if (_guard > 0f) { _guard -= dt; CheckParry(); }
            if (_pose > 0f) _pose -= dt;
            _rig.weapon.GuardPose = _pose > 0f;
            UpdateGesture(dt);
            UpdateRing(dt);
        }

        public void TryParry()
        {
            if (_parryCooldown > 0f || BothHandsGripping()) return;
            if (!_rig.stats.Boosted) { _rig.Pulse(true, 0.1f, 0.03f); ParryRefused?.Invoke(); return; }
            _guard = _pose = _rig.stats.Tuning.parryGuardTime;
            _parryCooldown = _rig.stats.Tuning.parryCooldown;
        }

        private void CheckParry()
        {
            int n = Physics.OverlapSphereNonAlloc(_rig.FeetPosition + Vector3.up, _parryRange, _found, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var husk = _found[i].GetComponentInParent<HuskController>();
                if (husk == null || !husk.CanBeParried) continue;
                husk.Parried();
                _guard = 0f; _pose = 0.3f;
                _rig.stats.AddSoul(_rig.stats.Tuning.soulPerParry);
                _rig.PulseBoth(0.7f, 0.15f);
                if (CombatFx.Instance != null) CombatFx.Instance.Parry(_rig.rightHand.position + _rig.rightHand.forward * 0.4f);
                Parried?.Invoke();
                return;
            }
        }

        private bool BothHandsGripping() => _rig.input.LeftGrip.IsPressed() && _rig.input.Parry.IsPressed();

        private bool HandsCrossed()
        {
            Vector3 left = _rig.head.InverseTransformPoint(_rig.leftHand.position);
            Vector3 right = _rig.head.InverseTransformPoint(_rig.rightHand.position);
            return left.x > right.x + 0.05f && Vector3.Distance(left, right) < 0.30f
                && left.z > 0.1f && right.z > 0.1f && left.y < 0f && right.y < 0f;
        }

        private void UpdateGesture(float dt)
        {
            bool fallback = BothHandsGripping() && _rig.input.Attack.IsPressed() && _rig.input.LeftTrigger.IsPressed();
            if (!HandsCrossed() && !fallback) { _hold = 0f; _firedThisHold = false; return; }
            if (_firedThisHold || _blastCooldown > 0f) return;
            _hold += dt;
            _rig.PulseBoth(0.5f * BlastCharge, 0.05f);
            if (_hold < _rig.stats.Tuning.blastHoldTime) return;
            _firedThisHold = true; _hold = 0f;
            FireBlast(false);
        }

        public void FireBlast(bool free)
        {
            var t = _rig.stats.Tuning;
            if (!free && !_rig.stats.TrySpendSoul(t.blastCost)) { _rig.PulseBoth(0.1f, 0.05f); return; }
            _blastCooldown = t.blastCooldown;
            Blasted?.Invoke();
            float radius = _rig.stats.Current.blastRadius;
            Vector3 centre = _rig.FeetPosition;
            int n = Physics.OverlapSphereNonAlloc(centre + Vector3.up, radius, _found, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var husk = _found[i].GetComponentInParent<HuskController>();
                if (husk == null || !husk.IsAlive) continue;
                Vector3 away = husk.transform.position - centre; away.y = 0f;
                husk.TakeDamage(new DamageInfo
                {
                    amount = t.blastDamage * _rig.stats.Current.damageMultiplier, ignoreArmour = true, kind = HitKind.Blast,
                    knockback = t.blastKnockback, direction = away.normalized, point = husk.transform.position + Vector3.up
                });
            }
            _rig.PulseBoth(1f, 0.3f);
            if (CombatFx.Instance != null) CombatFx.Instance.Blast(centre + Vector3.up);
            if (_blastRing != null) { _ring = 0f; _blastRing.position = centre + Vector3.up * 0.4f; _blastRing.gameObject.SetActive(true); }
        }

        private void UpdateRing(float dt)
        {
            if (_ring < 0f || _blastRing == null) return;
            _ring += dt / 0.4f;
            float r = _rig.stats.Current.blastRadius * Mathf.Clamp01(_ring);
            _blastRing.localScale = new Vector3(r, 1f, r);
            if (_ring >= 1f) { _ring = -1f; _blastRing.gameObject.SetActive(false); }
        }
    }
}
