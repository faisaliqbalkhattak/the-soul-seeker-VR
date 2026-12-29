using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulSeeker
{
    /// Trigger press plays an authored swing on the weapon pivot. The hand stays tracked,
    /// so the swing always goes where the player points.
    public class WeaponController : MonoBehaviour
    {
        public enum Phase { Idle, WindUp, Active, Recovery }

        [SerializeField] private PlayerRig _rig;
        [SerializeField] private WeaponData _data;
        [SerializeField] private Transform _pivot;
        [SerializeField] private Transform _bladeBase, _bladeTip;
        [SerializeField] private TrailRenderer _trail;
        [SerializeField] private AudioClip _swingClip;
        [SerializeField] private float _bladeRadius = 0.07f;

        private const int SweepPoints = 5;
        private readonly Vector3[] _previous = new Vector3[SweepPoints];
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly HashSet<IDamageable> _alreadyHit = new HashSet<IDamageable>();

        private AttackMove _move;
        private int _comboIndex;
        private float _phaseTime, _sinceAttack = 99f, _heldFor;
        private bool _held, _buffered;
        private Vector3 _fromPosition;
        private Quaternion _fromRotation = Quaternion.identity;
        private HuskController _foe;                 // set during a counter
        private Quaternion _towards = Quaternion.identity;

        public Phase CurrentPhase { get; private set; }
        public string CurrentMoveName => _move != null && CurrentPhase != Phase.Idle ? _move.name : "-";
        public WeaponData Data => _data;
        public bool GuardPose { get; set; }
        public bool Blocked { get; set; }           // a panel uses the trigger
        public bool Busy { get; set; }              // a counter or the Soul Blast is running
        public bool CounterStruck { get; private set; }
        public Vector3 Middle => Vector3.Lerp(_bladeBase.position, _bladeTip.position, 0.3f);
        public Vector3 Support => _pivot.TransformPoint(0f, -0.03f, _data.guardSupport);
        public event Action<DamageInfo> HitLanded;

        private void Start() => ApplyPose(_data.restPosition, Quaternion.Euler(_data.restEuler));

        public void Equip(WeaponData data, Transform pivot, Transform bladeBase, Transform bladeTip, TrailRenderer trail)
        {
            if (_pivot != null && _pivot != pivot) _pivot.gameObject.SetActive(false);
            _data = data; _pivot = pivot; _bladeBase = bladeBase; _bladeTip = bladeTip; _trail = trail;
            _pivot.gameObject.SetActive(true);
            CurrentPhase = Phase.Idle; _comboIndex = 0; _foe = null;
            ApplyPose(_data.restPosition, Quaternion.Euler(_data.restEuler));
        }

        private void Update()
        {
            ReadInput();
            float speed = _rig.stats.AttackSpeed;
            _sinceAttack += Time.deltaTime;
            if (CurrentPhase == Phase.Idle)
            {
                if (_sinceAttack > _data.comboReset) _comboIndex = 0;
                float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);     // also while the game is paused
                ApplyPose(Vector3.Lerp(_pivot.localPosition, GuardPose ? _data.guardPosition : _data.restPosition, k),
                    Quaternion.Slerp(_pivot.localRotation, Quaternion.Euler(Blocked ? _data.loweredEuler : GuardPose ? _data.guardEuler : _data.restEuler), k));
                if (_buffered) StartLight();
                return;
            }
            _phaseTime += Time.deltaTime * speed;
            StepSwing();
        }

        private void ReadInput()
        {
            if (Blocked || Busy) { _held = _buffered = false; return; }
            var attack = _rig.input.Attack;
            if (attack.WasPressedThisFrame()) { _held = true; _heldFor = 0f; }
            if (_held) _heldFor += Time.deltaTime;
            if (_held && attack.WasReleasedThisFrame())
            {
                _held = false;
                if (_heldFor >= _data.heavyHoldTime && CurrentPhase == Phase.Idle) Begin(_data.heavy);
                else _buffered = true;
            }
        }

        /// Used by tests and debug keys.
        public void DebugLight() => _buffered = true;
        public void DebugHeavy() { if (CurrentPhase == Phase.Idle) Begin(_data.heavy); }

        /// Drops the current swing, so a block can always be raised.
        public void Interrupt()
        {
            if (_trail != null) _trail.emitting = false;
            CurrentPhase = Phase.Idle; _held = _buffered = false; _foe = null;
        }

        public void Counter(HuskController foe)
        {
            Interrupt();
            Busy = true; CounterStruck = false;
            _foe = foe; Aim();
            Begin(_data.counter);
            var back = Quaternion.Inverse(_towards);
            _fromPosition = back * (_pivot.position - _pivot.parent.position); _fromRotation = back * _pivot.rotation;
        }

        public void EndCounter() { Busy = false; if (_foe != null) FreeBlade(); }

        /// The counter always goes toward the enemy, wherever the controller points. The view is never turned.
        private void Aim()
        {
            Vector3 to = _foe.transform.position - _rig.FeetPosition; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) _towards = Quaternion.LookRotation(to);
        }

        /// Hands the blade back to the controller, from wherever it is now.
        private void FreeBlade() { _foe = null; _fromPosition = _pivot.localPosition; _fromRotation = _pivot.localRotation; }

        private void StartLight()
        {
            _buffered = false;
            var move = _data.lightCombo[_comboIndex % _data.lightCombo.Length];
            _comboIndex++;
            Begin(move);
        }

        private void Begin(AttackMove move)
        {
            _move = move;
            _alreadyHit.Clear();
            _fromPosition = _pivot.localPosition; _fromRotation = _pivot.localRotation;
            CurrentPhase = Phase.WindUp;
            _phaseTime = 0f;
        }

        private void StepSwing()
        {
            var rest = Quaternion.Euler(_data.restEuler);
            var ready = Quaternion.Euler(_move.readyEuler);
            var end = Quaternion.Euler(_move.endEuler);
            if (_foe != null) Aim();
            switch (CurrentPhase)
            {
                case Phase.WindUp:
                {
                    float t = Mathf.Clamp01(_phaseTime / _move.windUp);
                    ApplyPose(Vector3.Lerp(_fromPosition, _move.readyPosition, t), Quaternion.Slerp(_fromRotation, ready, t));
                    if (t >= 1f)
                    {
                        CurrentPhase = Phase.Active; _phaseTime = 0f;
                        StorePoints();
                        if (_trail != null)
                        {
                            _trail.startColor = _rig.stats.Boosted ? new Color(0.25f, 0.72f, 1f, 0.9f) : new Color(1f, 1f, 1f, 0.8f);
                            _trail.Clear(); _trail.emitting = true;
                        }
                        if (CombatFx.Instance != null) CombatFx.Instance.PlayAt(_swingClip, _bladeTip.position, 0.6f, UnityEngine.Random.Range(0.95f, 1.1f));
                    }
                    break;
                }
                case Phase.Active:
                {
                    float t = Mathf.Clamp01(_phaseTime / _move.active);
                    float eased = t * t * (3f - 2f * t);
                    ApplyPose(Vector3.Lerp(_move.readyPosition, _move.endPosition, eased), Quaternion.Slerp(ready, end, eased));
                    if (_foe == null) Sweep(); else if (t >= 0.45f && !CounterStruck) StrikeFoe();
                    if (t >= 1f)
                    {
                        CurrentPhase = Phase.Recovery; _phaseTime = 0f;
                        FreeBlade();
                        if (_trail != null) _trail.emitting = false;
                    }
                    break;
                }
                case Phase.Recovery:
                {
                    float t = Mathf.Clamp01(_phaseTime / _move.recovery);
                    ApplyPose(Vector3.Lerp(_fromPosition, _data.restPosition, t), Quaternion.Slerp(_fromRotation, rest, t));
                    // A buffered tap may chain from half way through the recovery.
                    if (t >= 1f || (t > 0.5f && _buffered)) { CurrentPhase = Phase.Idle; _sinceAttack = 0f; }
                    break;
                }
            }
        }

        private void ApplyPose(Vector3 position, Quaternion rotation)
        {
            if (_foe != null) { _pivot.SetPositionAndRotation(_pivot.parent.position + _towards * position, _towards * rotation); return; }
            _pivot.localPosition = position;
            _pivot.localRotation = rotation;
        }

        private Vector3 PointOnBlade(int i) =>
            Vector3.Lerp(_bladeBase.position, _bladeTip.position, i / (SweepPoints - 1f));

        private void StorePoints() { for (int i = 0; i < SweepPoints; i++) _previous[i] = PointOnBlade(i); }

        /// Sweeps from last frame's blade position to this one, so a fast swing cannot skip a target.
        private void Sweep()
        {
            for (int i = 0; i < SweepPoints; i++)
            {
                Vector3 now = PointOnBlade(i), from = _previous[i], delta = now - from;
                float distance = delta.magnitude;
                if (distance > 0.0001f)
                {
                    // Start slightly behind so targets already touching the blade are found too.
                    Vector3 dir = delta / distance;
                    int count = Physics.SphereCastNonAlloc(from - dir * 0.15f, _bladeRadius, dir, _hits, distance + 0.15f, ~0, QueryTriggerInteraction.Ignore);
                    for (int h = 0; h < count; h++) TryHit(_hits[h], dir);
                }
                _previous[i] = now;
            }
        }

        private void TryHit(RaycastHit hit, Vector3 swingDirection)
        {
            var target = hit.collider.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive || !_alreadyHit.Add(target)) return;
            Vector3 point = hit.point == Vector3.zero ? hit.collider.ClosestPoint(_bladeTip.position) : hit.point;
            Deal(target, hit.collider.transform.position, point);
        }

        private void StrikeFoe()
        {
            CounterStruck = true;
            if (_foe.IsAlive) Deal(_foe, _foe.transform.position, _foe.transform.position + Vector3.up * 1.1f);
        }

        private void Deal(IDamageable target, Vector3 where, Vector3 point)
        {
            Vector3 push = where - _rig.FeetPosition; push.y = 0f;
            var info = new DamageInfo
            {
                amount = _move.damage * _rig.stats.DamageMultiplier,
                point = point, direction = push.normalized, kind = _move.kind,
                knockback = _move.knockback, stagger = _move.stagger
            };
            if (!target.TakeDamage(info)) return;
            bool killed = !target.IsAlive;
            if (killed) _rig.Pulse(true, 0.8f, 0.2f);
            else if (_move.kind != HitKind.Light) _rig.Pulse(true, 0.6f, 0.12f);
            else _rig.Pulse(true, 0.3f, 0.06f);
            HitLanded?.Invoke(info);
        }
    }
}
