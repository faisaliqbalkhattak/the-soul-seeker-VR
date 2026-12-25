using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoulSeeker
{
    /// One arena: spawns its enemies, hands out attack tokens, releases wisps, and opens the way on when cleared.
    public class Island : MonoBehaviour
    {
        [Serializable]
        public class Spawn { public HuskController prefab, fallback; public EnemyData data; public Vector3 localPosition; public float yaw = 180f; }

        [SerializeField] private Spawn[] _spawns;
        [SerializeField] private SoulWisp _wispPrefab;
        [SerializeField] private float _radius = 7f;
        [SerializeField] private float _wispInterval = 12f;
        [SerializeField] private int _maxWisps = 2;
        [SerializeField] private int _attackTokens = 2;
        [SerializeField] private float _spawnDelay;
        [Tooltip("Sends one wisp after the first kill, to teach boosting")]
        [SerializeField] private bool _wispOnFirstKill;
        [Tooltip("Attacks are telegraphed for twice as long until the player has blocked once")]
        [SerializeField] private bool _teachParry;

        private static readonly List<Island> Active = new List<Island>();
        public static IReadOnlyList<Island> All => Active;

        private readonly List<HuskController> _enemies = new List<HuskController>();
        private readonly List<SoulWisp> _wisps = new List<SoulWisp>();
        private readonly HashSet<HuskController> _tokens = new HashSet<HuskController>();
        private float _wispTimer, _age, _mercy;
        private bool _spawned, _sentFirstWisp, _parryLearned;

        public IReadOnlyList<HuskController> Enemies => _enemies;
        public bool IsCleared { get; private set; }
        public float Radius => _radius;
        public event Action<Island> Cleared;

        public bool InCombat
        {
            get { for (int i = 0; i < _enemies.Count; i++) if (_enemies[i] != null && _enemies[i].HasNoticed) return true; return false; }
        }

        public bool HasBoss { get { for (int i = 0; i < _enemies.Count; i++) if (_enemies[i] != null && _enemies[i].Data.isBoss) return true; return false; } }
        public bool HasWisp => _wisps.Count > 0;
        public bool SlowTelegraphs => _teachParry && !_parryLearned;
        public void ParryLearned() => _parryLearned = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();

        private void OnEnable() => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        /// True for a point standing on this island.
        public bool Contains(Vector3 point)
        {
            Vector3 d = point - transform.position;
            float reach = _radius + 1.5f;
            return d.x * d.x + d.z * d.z < reach * reach && Mathf.Abs(d.y) < 1.7f;
        }

        public static Island At(Vector3 point)
        {
            for (int i = 0; i < Active.Count; i++) if (Active[i].Contains(point)) return Active[i];
            return null;
        }

        public void SpawnAll()
        {
            _spawned = true;
            foreach (var s in _spawns)
            {
                // The boss model is not in the shared repository, so a teammate's copy uses the fallback.
                var source = s.prefab != null ? s.prefab : s.fallback;
                if (source == null) continue;
                var husk = Instantiate(source, transform.TransformPoint(s.localPosition), Quaternion.Euler(0f, s.yaw, 0f), transform);
                husk.Init(s.data, this);
                husk.Died += OnDied;
                if (_spawnDelay > 0f && CombatFx.Instance != null) CombatFx.Instance.Hit(husk.transform.position + Vector3.up, Vector3.up, s.data.bodyColour, true);
                _enemies.Add(husk);
            }
            IsCleared = _enemies.Count == 0;
        }

        private void Update()
        {
            if (!_spawned)
            {
                _age += Time.deltaTime;
                if (_age >= _spawnDelay) SpawnAll();
                return;
            }
            Mercy();
            if (IsCleared || !InCombat) return;
            _wispTimer += Time.deltaTime;
            if (_wispTimer < _wispInterval || _wisps.Count >= _maxWisps) return;
            _wispTimer = 0f;
            SpawnWisp(RandomPoint(1.2f));
        }

        /// A dying player gets wisps here, also after the fight, so the next part of the soul can be reached.
        private void Mercy()
        {
            var rig = PlayerRig.Instance;
            if (rig == null || !rig.stats.Exhausted || rig.stats.IsDead || !Contains(rig.FeetPosition)) { _mercy = -1f; return; }
            if (_mercy < 0f) _mercy = rig.stats.Tuning.mercyFirst;
            _mercy -= Time.deltaTime;
            if (_mercy > 0f) return;
            _mercy = rig.stats.Tuning.mercyEvery;
            if (_wisps.Count < _maxWisps) SpawnWisp(RandomPoint(1.2f));
        }

        public SoulWisp SpawnWisp(Vector3 position)
        {
            if (_wispPrefab == null) return null;
            var wisp = Instantiate(_wispPrefab, position, Quaternion.identity);
            wisp.Init(this);
            _wisps.Add(wisp);
            return wisp;
        }

        /// The boss fight sends extra wisps at half health.
        public void ReleaseWisps(int count) { for (int i = 0; i < count; i++) SpawnWisp(RandomPoint(1.2f)); }

        public void WispGone(SoulWisp wisp) => _wisps.Remove(wisp);

        public SoulWisp NearestWisp(Vector3 from, float range)
        {
            SoulWisp best = null; float bestSqr = range * range;
            for (int i = 0; i < _wisps.Count; i++)
            {
                var w = _wisps[i];
                if (w == null || !w.Available) continue;
                float d = (w.transform.position - from).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = w; }
            }
            return best;
        }

        public Vector3 RandomPoint(float height)
        {
            var p = UnityEngine.Random.insideUnitCircle * _radius * 0.7f;
            return transform.position + new Vector3(p.x, height, p.y);
        }

        public bool TryTakeToken(HuskController husk)
        {
            if (_tokens.Contains(husk)) return true;
            if (_tokens.Count >= _attackTokens) return false;
            _tokens.Add(husk);
            return true;
        }

        public void ReturnToken(HuskController husk) => _tokens.Remove(husk);

        public void KillAll()
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
                if (_enemies[i] != null && _enemies[i].IsAlive)
                    _enemies[i].TakeDamage(new DamageInfo { amount = 9999f, ignoreArmour = true, direction = Vector3.up, point = _enemies[i].transform.position });
        }

        private void OnDied(HuskController husk)
        {
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i] == null || _enemies[i].Current == HuskController.State.Dead) continue;
                if (!_wispOnFirstKill || _sentFirstWisp) return;
                _sentFirstWisp = true;
                Vector3 from = PlayerRig.Instance != null ? PlayerRig.Instance.FeetPosition : transform.position;
                SpawnWisp(Vector3.Lerp(from, transform.position, 0.5f) + Vector3.up * 1.2f);
                return;
            }
            if (IsCleared) return;
            IsCleared = true;
            if (CombatFx.Instance != null) CombatFx.Instance.Clear(transform.position + Vector3.up);
            Cleared?.Invoke(this);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(transform.position, _radius);
            if (_spawns == null) return;
            Gizmos.color = Color.red;
            foreach (var s in _spawns) Gizmos.DrawWireSphere(transform.TransformPoint(s.localPosition) + Vector3.up, 0.4f);
        }
    }
}
