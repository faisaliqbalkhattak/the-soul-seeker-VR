using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulSeeker
{
    /// The last resort. Hands crossed: one second, a heartbeat, two seconds of soul pieces circling, then time slows
    /// and a sphere shows the reach. Letting go releases it and costs all health (PlayerStats.Exhaust).
    /// Works by crossing both controllers, or by holding both grips and triggers.
    public class SoulBlast : MonoBehaviour
    {
        public enum Stage { None, Cross, Souls, Aim, Burst }

        [SerializeField] private PlayerRig _rig;
        [SerializeField] private PlayerLeap _leap;
        [SerializeField] private ScreenFader _fader;
        [SerializeField] private Transform _sphere, _ring;
        [SerializeField] private Transform[] _souls;
        [SerializeField] private AudioClip _heartbeat, _charge;

        private readonly HashSet<HuskController> _caught = new HashSet<HuskController>();
        private Vector3 _origin;
        private float _t, _lost, _spin, _out, _reach;
        private bool _mustLetGo, _spent;

        public Stage Current { get; private set; }
        public bool Busy => Current != Stage.None;
        public event Action Blasted;

        private PlayerTuning Tuning => _rig.stats.Tuning;

        private void Update()
        {
            float real = _rig.time.RealDelta;
            if (Current == Stage.Burst) { Burst(real); MoveSouls(real); return; }

            bool asking = HandsCrossed() || FourButtons();
            if (!asking) _mustLetGo = false;
            bool can = !_rig.weapon.Blocked && !_leap.Leaping && !_rig.stats.IsDead && !_rig.stats.Exhausted && !_rig.abilities.Countering;
            if (!can) { if (asking) { if (_rig.stats.Exhausted && !_mustLetGo) _rig.PulseBoth(0.1f, 0.05f); _mustLetGo = true; } if (Busy) Cancel(); MoveSouls(real); return; }
            _lost = asking ? 0f : _lost + real;
            bool held = asking || _lost < Tuning.blastGrace;        // tracking may flicker while the hands overlap
            _t += real;

            switch (Current)
            {
                case Stage.None:
                    if (asking && !_mustLetGo) Go(Stage.Cross);
                    break;
                case Stage.Cross:
                    if (!held) { Cancel(); break; }
                    _rig.PulseBoth(0.25f * _t / Tuning.blastCrossTime, 0.05f);
                    if (_t < Tuning.blastCrossTime) break;
                    Go(Stage.Souls);
                    _fader.Beat();
                    _rig.PulseBoth(1f, 0.2f);
                    Play(_heartbeat, 1f); Play(_charge, 0.7f);
                    break;
                case Stage.Souls:
                    if (!held) { Cancel(); break; }
                    if (_t < Tuning.blastSoulTime) break;
                    Go(Stage.Aim);
                    _rig.time.Slow = Tuning.blastAimSlow;
                    _sphere.gameObject.SetActive(true); _ring.gameObject.SetActive(true);
                    break;
                case Stage.Aim:
                    _origin = _rig.FeetPosition;
                    Show(_rig.stats.Current.blastRadius * Mathf.SmoothStep(0f, 1f, _t / Tuning.blastAimGrow));
                    _rig.PulseBoth(0.3f, 0.05f);
                    if (!held || _t > Tuning.blastAimLimit) { _mustLetGo = true; Release(); }
                    break;
            }
            MoveSouls(real);
        }

        private void Go(Stage next) { Current = next; _t = 0f; }

        private void Cancel()
        {
            Go(Stage.None);
            _rig.time.Slow = 1f;
            _sphere.gameObject.SetActive(false); _ring.gameObject.SetActive(false);
        }

        /// Also used by the debug keys.
        public void Release()
        {
            if (Current == Stage.Burst || _rig.stats.IsDead) return;
            Go(Stage.Burst);
            _origin = _rig.FeetPosition; _reach = _rig.stats.Current.blastRadius;
            _caught.Clear(); _spent = false;
            _rig.stats.Invulnerable = true; _rig.weapon.Busy = true;
            _rig.time.Slow = Tuning.blastBurstSlow;
            _sphere.gameObject.SetActive(true); _ring.gameObject.SetActive(true);
            _rig.PulseBoth(1f, 0.4f);
            if (CombatFx.Instance != null) { CombatFx.Instance.Blast(_origin + Vector3.up); CombatFx.Instance.SoulLight(_origin + Vector3.up * 1.1f); }
            Blasted?.Invoke();
        }

        private void Burst(float real)
        {
            _t += real;
            float spread = Tuning.blastSpreadTime, k = Mathf.Clamp01(_t / spread);
            float radius = _reach * 1.05f * k * k * (3f - 2f * k);
            Show(Mathf.Max(0.3f, radius));
            if (k < 1f || !_spent) Catch(radius);

            // First the light leaves the body, then the energy fills the view, then the world returns.
            float flare = 0.4f * Mathf.Clamp01(1f - _t / 0.35f), full = Mathf.SmoothStep(0f, 1f, (_t - spread * 0.75f) / (spread * 0.4f));
            float back = Mathf.SmoothStep(0f, 1f, (_t - spread * 1.4f) / Tuning.blastReturnTime);
            _fader.SetSoul(Mathf.Max(flare, full * 0.92f) * (1f - back));

            if (!_spent && _t >= spread * 1.35f)
            {
                _spent = true;
                _sphere.gameObject.SetActive(false); _ring.gameObject.SetActive(false);
                _rig.time.Slow = 1f;
                _rig.stats.Exhaust();
            }
            if (back < 1f) return;
            _fader.SetSoul(0f);
            _rig.stats.Invulnerable = false; _rig.weapon.Busy = false;
            Go(Stage.None);
        }

        private void Catch(float radius)
        {
            var islands = Island.All;
            for (int i = 0; i < islands.Count; i++)
            {
                var enemies = islands[i].Enemies;
                for (int e = 0; e < enemies.Count; e++)
                {
                    var husk = enemies[e];
                    if (husk == null || !husk.IsAlive || _caught.Contains(husk)) continue;
                    Vector3 away = husk.transform.position - _origin;
                    if (Mathf.Abs(away.y) > 3f) continue;
                    away.y = 0f;
                    if (away.magnitude > radius) continue;
                    _caught.Add(husk);
                    husk.CaughtInBlast(away.sqrMagnitude > 0.01f ? away.normalized : _rig.transform.forward, _reach + Tuning.blastThrowBeyond - away.magnitude, Tuning.blastHealthShare, Tuning.blastHealthLeft);
                }
            }
        }

        private void Show(float radius)
        {
            _sphere.position = _origin + Vector3.up; _sphere.localScale = Vector3.one * radius * 2f;
            _ring.position = _origin + Vector3.up * 0.06f; _ring.localScale = new Vector3(radius, 0.3f, radius);
        }

        /// The pieces leave the chest, circle the body and fly outward with the blast.
        private void MoveSouls(float real)
        {
            bool circling = Current == Stage.Souls || Current == Stage.Aim;
            _out = Current == Stage.Burst ? _out + real * 7f : Mathf.MoveTowards(_out, circling ? 1f : 0f, real * 1.6f);
            bool visible = _out > 0.01f && !(Current == Stage.Burst && _spent);
            if (!visible && Current != Stage.Burst) _out = 0f;
            _spin += real * (Current == Stage.Aim ? 200f : 110f);
            Vector3 chest = _rig.FeetPosition + Vector3.up * (_rig.head.position.y - _rig.FeetPosition.y) * 0.72f;
            for (int i = 0; i < _souls.Length; i++)
            {
                var s = _souls[i];
                if (s.gameObject.activeSelf != visible)
                {
                    s.position = chest; s.gameObject.SetActive(visible);
                    if (visible && s.TryGetComponent<TrailRenderer>(out var trail)) trail.Clear();
                }
                if (!visible) continue;
                float share = i / (float)_souls.Length;
                Vector3 round = Quaternion.Euler(0f, _spin + share * 360f, 0f) * Vector3.forward * (0.85f + 0.2f * (i % 3));
                float up = Mathf.Sin(_spin * 0.03f + i * 2.1f) * 0.35f + 0.12f;
                s.position = chest + round * _out + Vector3.up * up * Mathf.Min(1f, _out);
            }
        }

        private void Play(AudioClip clip, float volume)
        {
            if (CombatFx.Instance != null) CombatFx.Instance.PlayAt(clip, _rig.head.position, volume);
        }

        private bool FourButtons() => _rig.input.LeftGrip.IsPressed() && _rig.input.Parry.IsPressed() && _rig.input.Attack.IsPressed() && _rig.input.LeftTrigger.IsPressed();

        private bool HandsCrossed()
        {
            Vector3 left = _rig.head.InverseTransformPoint(_rig.leftHand.position), right = _rig.head.InverseTransformPoint(_rig.rightHand.position);
            float slack = Busy ? 0.08f : 0f;        // easier to keep than to start
            return left.x > right.x + 0.05f - slack && Vector3.Distance(left, right) < 0.30f + slack
                && left.z > 0.1f - slack && right.z > 0.1f - slack && left.y < 0f && right.y < 0f;
        }
    }
}
