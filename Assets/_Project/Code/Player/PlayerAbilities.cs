using System;
using UnityEngine;

namespace SoulSeeker
{
    /// Block with the weapon across the body (right grip). Attacking soon after a block closes the distance
    /// and answers with one heavy blow from below, in slow motion.
    public class PlayerAbilities : MonoBehaviour
    {
        [SerializeField] private PlayerRig _rig;
        [SerializeField] private PlayerLeap _leap;
        [SerializeField] private CharacterController _body;

        private HuskController _target;
        private float _guard, _guardAge, _cooldown, _window, _counterAge, _sinceStruck;

        public event Action Parried;        // an attack was blocked
        public event Action Countered;
        public bool Guarding => _guard > 0f;
        public bool Countering { get; private set; }
        public bool CounterReady => _window > 0f && InReach(_target);

        private bool InReach(HuskController husk)
        {
            if (husk == null || !husk.IsAlive) return false;
            Vector3 to = husk.transform.position - _rig.FeetPosition;
            return Mathf.Abs(to.y) < 1.5f && Flat(to).magnitude < _rig.stats.Tuning.counterReach;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        private void Update()
        {
            if (Countering) { UpdateCounter(_rig.time.RealDelta); return; }
            float dt = Time.deltaTime;
            _cooldown -= dt; _window -= dt;
            if (_rig.weapon.Blocked || _rig.blast.Busy || _leap.Leaping || _rig.stats.IsDead) { EndGuard(); return; }
            if (CounterReady && _rig.input.Attack.WasPressedThisFrame()) { BeginCounter(); return; }
            if (_rig.input.Parry.WasPressedThisFrame()) TryGuard();
            if (Guarding)
            {
                _guard -= dt; _guardAge += dt;
                bool letGo = !_rig.input.Parry.IsPressed() && _guardAge > _rig.stats.Tuning.guardMinimum;
                bool struck = _rig.weapon.CurrentPhase != WeaponController.Phase.Idle;
                if (letGo || struck || !Guarding) EndGuard();
            }
            _rig.weapon.GuardPose = Guarding;
        }

        public void TryGuard()
        {
            if (Guarding || _cooldown > 0f || _rig.input.LeftGrip.IsPressed()) return;     // both grips belong to the Soul Blast
            _rig.weapon.Interrupt();
            _guard = _rig.stats.Tuning.guardTime; _guardAge = 0f;
            _rig.Pulse(true, 0.2f, 0.05f);
        }

        private void EndGuard()
        {
            if (Guarding || _guardAge > 0f) _cooldown = _rig.stats.Tuning.guardCooldown;
            _guard = _guardAge = 0f;
            _rig.weapon.GuardPose = false;
        }

        /// Called by an enemy whose blade is about to land. True = the player blocked it.
        public bool TryBlock(HuskController attacker)
        {
            if (!Guarding) return false;
            Vector3 to = Flat(attacker.transform.position - _rig.FeetPosition);
            if (Vector3.Angle(Flat(_rig.head.forward), to) > _rig.stats.Tuning.guardAngle) return false;
            attacker.Blocked(to.normalized, _rig.stats.Tuning.blockKnockback);
            _target = attacker; _window = _rig.stats.Tuning.counterWindow;
            _rig.PulseBoth(0.7f, 0.15f);
            if (CombatFx.Instance != null) CombatFx.Instance.Parry(_rig.weapon.Middle);
            Parried?.Invoke();
            return true;
        }

        private void BeginCounter()
        {
            EndGuard(); _cooldown = 0f; _window = 0f;
            Countering = true; _counterAge = 0f; _sinceStruck = -1f;
            _rig.stats.Invulnerable = true;
            _rig.time.Slow = _rig.stats.Tuning.counterSlow;
            _rig.weapon.Counter(_target);
        }

        private void UpdateCounter(float real)
        {
            var t = _rig.stats.Tuning;
            _counterAge += real;
            if (_target != null && _target.IsAlive && !_rig.weapon.CounterStruck)
            {
                Vector3 to = Flat(_target.transform.position - _rig.FeetPosition);
                float gap = to.magnitude - _rig.weapon.Data.counterDistance;
                if (gap > 0.01f && _body.enabled) _body.Move(to.normalized * Mathf.Min(gap, t.counterDashSpeed * real));
            }
            if (_rig.weapon.CounterStruck && _sinceStruck < 0f) { _sinceStruck = 0f; Countered?.Invoke(); }
            if (_sinceStruck >= 0f) _sinceStruck += real;
            if (_sinceStruck < t.counterAfterglow && _counterAge < 2.5f) return;
            Countering = false;
            _rig.stats.Invulnerable = false; _rig.time.Slow = 1f; _rig.weapon.EndCounter();
        }
    }
}
