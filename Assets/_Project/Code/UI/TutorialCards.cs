using System;
using UnityEngine;

namespace SoulSeeker
{
    /// Short texts that follow the view: one set for hints, one for the king's thoughts.
    /// Each appears when its moment comes and never returns once done.
    public class TutorialCards : MonoBehaviour
    {
        public enum Cue { Start, Walked, EnemyNear, HitsLanded, HeavyLanded, WayOpen, Leapt, WispNear, Boosted, BoostTaken, Parried, SoulReady, Blasted, FragmentFree, FragmentTaken, PanelOpened, BossNear, Countered, Exhausted, Renewed }

        [Serializable]
        public class Card
        {
            [TextArea] public string text;
            public Cue after;       // must have happened before this hint can appear
            public Cue show, done;
            [Tooltip("Above zero: shown for this many seconds instead of until done")] public float seconds;
            [NonSerialized] public bool finished;
        }

        [SerializeField] private Card[] _cards;
        [SerializeField] private Transform _panel;
        [SerializeField] private TextMesh _text;
        [SerializeField] private Fragment _fragment;
        [SerializeField] private WeaponPanel _weaponPanel;
        [SerializeField] private float _distance = 1.5f, _side = -20f, _drop = 0.32f, _minimumTime = 1.5f;

        private readonly bool[] _happened = new bool[Enum.GetValues(typeof(Cue)).Length];
        private Card _shown;
        private Island _island;
        private Vector3 _lastFeet;
        private float _walked, _shownFor, _size;
        private int _hits;
        private bool _following, _visible;

        public string Current => _shown != null ? _shown.text : "";

        private void Start()
        {
            _happened[(int)Cue.Start] = true;
            var rig = PlayerRig.Instance;
            _lastFeet = rig.FeetPosition;
            rig.weapon.HitLanded += info =>
            {
                if (++_hits >= 3) Happened(Cue.HitsLanded);
                if (info.kind == HitKind.Heavy) Happened(Cue.HeavyLanded);
            };
            rig.stats.BoostStarted += () => Happened(Cue.BoostTaken);
            var abilities = rig.GetComponent<PlayerAbilities>();
            abilities.Parried += () => Happened(Cue.Parried);
            abilities.Countered += () => Happened(Cue.Countered);
            rig.blast.Blasted += () => Happened(Cue.Blasted);
            rig.stats.TimeRenewed += () => Happened(Cue.Renewed);
            rig.GetComponent<PlayerLeap>().Landed += () => Happened(Cue.Leapt);
            if (_weaponPanel != null) _weaponPanel.Opened += () => Happened(Cue.PanelOpened);
            _panel.localScale = Vector3.zero;
        }

        private void Happened(Cue cue) => _happened[(int)cue] = true;

        private bool Is(Cue cue)
        {
            var stats = PlayerRig.Instance.stats;
            switch (cue)
            {
                case Cue.EnemyNear: return _island != null && _island.InCombat;
                case Cue.BossNear: return _island != null && _island.InCombat && _island.HasBoss;
                case Cue.WayOpen: return _island != null && _island.IsCleared;
                case Cue.WispNear: return _island != null && _island.HasWisp;
                case Cue.Boosted: return stats.Boosted && _island != null && _island.InCombat;
                case Cue.SoulReady: return !stats.Exhausted && stats.Health < stats.MaxHealth * 0.5f && _island != null && _island.InCombat;
                case Cue.Exhausted: return stats.Exhausted;
                case Cue.FragmentFree: return _fragment != null && _fragment.IsOpen;
                case Cue.FragmentTaken: return _fragment != null && !_fragment.isActiveAndEnabled;
                default: return _happened[(int)cue];
            }
        }

        private void LateUpdate()
        {
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            Vector3 feet = rig.FeetPosition;
            _walked += Mathf.Min(0.2f, Vector3.Distance(feet, _lastFeet)); _lastFeet = feet;
            if (_walked > 1.5f) Happened(Cue.Walked);
            _island = Island.At(feet);
            bool panelOpen = rig.pointer.Panel != null;     // texts wait behind an open menu
            if (!panelOpen) { _shownFor += Time.deltaTime; Choose(); }
            _visible = _shown != null && !panelOpen;
            Follow(rig.head, Time.deltaTime);
        }

        private void Choose()
        {
            if (_shown != null && _shown.seconds > 0f)
            {
                if (_shownFor < _shown.seconds) return;     // a timed text is never cut short
                _shown.finished = true;
            }
            Card next = null;
            for (int i = 0; i < _cards.Length; i++)
            {
                var c = _cards[i];
                if (c.finished) continue;
                if (c.seconds <= 0f && Is(c.done)) { c.finished = true; continue; }
                if (next == null && Is(c.after) && Is(c.show)) next = c;
            }
            if (next == _shown || (_shown != null && _shownFor < _minimumTime)) return;
            _shown = next; _shownFor = 0f;
            if (_shown == null) return;
            _text.text = _shown.text;
            _following = true;
        }

        /// The card trails behind the view and only moves when the player has clearly turned away from it.
        private void Follow(Transform head, float dt)
        {
            _size = Mathf.MoveTowards(_size, _visible ? 1f : 0f, dt * 5f);
            _panel.localScale = Vector3.one * _size;
            if (_size <= 0f) return;
            Vector3 forward = head.forward; forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f) return;
            Vector3 goal = head.position + Quaternion.Euler(0f, _side, 0f) * forward.normalized * _distance + Vector3.down * _drop;
            float gap = Vector3.Distance(goal, _panel.position);
            if (gap > 3f) _panel.position = goal;
            if (gap > 0.7f) _following = true;
            if (gap < 0.05f) _following = false;
            if (_following) _panel.position = Vector3.Lerp(_panel.position, goal, 1f - Mathf.Exp(-5f * dt));
            _panel.rotation = Quaternion.LookRotation(_panel.position - head.position);
        }
    }
}
