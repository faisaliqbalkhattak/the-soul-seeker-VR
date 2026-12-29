using System;
using UnityEngine;

namespace SoulSeeker
{
    /// Enemy state machine. Movement uses a CharacterController so enemies can be knocked off an island.
    [RequireComponent(typeof(CharacterController))]
    public class HuskController : MonoBehaviour, IDamageable
    {
        public enum State { Watch, Alert, Chase, Circle, Telegraph, Strike, Recover, SeekWisp, Hit, Staggered, Airborne, Dying, Dead, Consumed, Braced }

        [Serializable]
        public class AttackAnimation
        {
            public string state = "AttackA";
            [Tooltip("Seconds into the clip where the blade lands")] public float impactTime = 0.4f;
            [Tooltip("Longer than 1 = easier to see coming")] public float telegraph = 1f;
            [Tooltip("Index of the attack that follows at once, or -1")] public int then = -1;
        }

        [SerializeField] private EnemyData _data;
        [SerializeField] private Animator _animator;
        [SerializeField] private Renderer[] _renderers;
        [SerializeField] private bool _textured;              // keeps its own colours instead of the red body
        [SerializeField] private Transform _blade;
        [SerializeField] private GameObject[] _armourPieces;   // one more is shown per level
        [SerializeField] private GameObject[] _pips;           // one per level, on the chest
        [SerializeField] private GameObject _healthBar;
        [SerializeField] private Transform _healthFill;
        [SerializeField] private AttackAnimation[] _attacks;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int ActionSpeedId = Animator.StringToHash("ActionSpeed");
        private static readonly int BaseColourId = Shader.PropertyToID("_BaseColor");

        private CharacterController _body;
        private MaterialPropertyBlock _block;
        private Island _island;
        private SoulWisp _wisp;
        private Vector3 _knock, _modelHome;
        private Transform _hips, _skull;
        private float _health, _stateTime, _verticalSpeed, _flash, _hitStop, _boost, _strafeSign = 1f, _wispCheck, _planarSpeed;
        private float _window, _lead;
        private bool _struck, _hasToken, _calledWisps, _stayOn;
        private Vector3 _consumedAway;
        private int _then = -1;

        public State Current { get; private set; }
        public EnemyData Data => _data;
        public bool IsAlive => Current != State.Dead && Current != State.Dying && Current != State.Consumed;
        public bool HasNoticed => IsAlive && Current != State.Watch;
        public bool Boosted => _boost > 0f;
        public bool CanBeParried => Current == State.Telegraph;
        public float TimeInState => _stateTime;
        public float Health01 => Mathf.Clamp01(_health / _data.maxHealth);
        public event Action<HuskController> Died;

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            _block = new MaterialPropertyBlock();
            _modelHome = _animator.transform.localPosition;
            _hips = _animator.GetBoneTransform(HumanBodyBones.Hips); _skull = _animator.GetBoneTransform(HumanBodyBones.Head);
        }

        private void Start() => Apply();

        public void Init(EnemyData data, Island island)
        {
            _data = data; _island = island;
            if (_block != null) Apply();
        }

        private void Apply()
        {
            _health = _data.maxHealth;
            transform.localScale = Vector3.one * _data.scale;
            _strafeSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            for (int i = 0; i < _armourPieces.Length; i++) _armourPieces[i].SetActive(i < _data.level - 1);
            for (int i = 0; i < _pips.Length; i++) _pips[i].SetActive(i < _data.level);
            if (_healthBar != null) _healthBar.SetActive(false);
            Tint(_data.bodyColour);
            Enter(State.Watch);
        }

        // ---------------------------------------------------------------- update

        private void Update()
        {
            if (Current == State.Dead) return;
            var rig = PlayerRig.Instance;
            float dt = Time.deltaTime;
            _stateTime += dt;
            if (_boost > 0f) _boost -= dt;
            UpdateHitStopAndFlash(dt);

            if (Current == State.Consumed) { if (_stateTime >= _data.consumeTime) Die(_consumedAway); return; }

            Vector3 move = Vector3.zero;
            if (rig != null && !rig.stats.IsDead) move = Think(rig, dt);
            else if (Current != State.Airborne && Current != State.Dying && Current != State.Braced) Enter(State.Watch);
            if (Current != State.Dead) Step(move, dt);
        }

        /// Attack clips lunge about a metre. Hold the body back so it never fills the player's view.
        private void LateUpdate()
        {
            var rig = PlayerRig.Instance;
            if (rig == null || _hips == null || !IsAlive) return;
            var model = _animator.transform;
            model.localPosition = _modelHome;
            Vector3 eyes = rig.head.position;
            Vector3 push = PushBack(_skull.position, eyes), other = PushBack(_hips.position, eyes);
            model.position += push.sqrMagnitude > other.sqrMagnitude ? push : other;
        }

        private Vector3 PushBack(Vector3 bone, Vector3 eyes)
        {
            Vector3 away = bone - eyes; away.y = 0f;
            float d = away.magnitude, wanted = _data.personalSpace * _data.scale;
            return d >= wanted ? Vector3.zero : (d > 0.05f ? away / d : -transform.forward) * (wanted - d);
        }

        private Vector3 Think(PlayerRig rig, float dt)
        {
            Vector3 toPlayer = rig.FeetPosition - transform.position; 
            float heightGap = Mathf.Abs(toPlayer.y); toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            Vector3 dir = distance > 0.01f ? toPlayer / distance : transform.forward;
            float speed = _data.runSpeed * (Boosted ? 1.2f : 1f);

            switch (Current)
            {
                case State.Watch:
                    bool sameIsland = _island == null || _island.Contains(rig.FeetPosition);
                    if (sameIsland && distance < _data.noticeRange && heightGap < 2.5f) Enter(State.Alert);
                    return Vector3.zero;

                case State.Alert:
                    Face(dir, dt);
                    if (_stateTime >= _data.reactionTime) Enter(State.Chase);
                    return Vector3.zero;

                case State.Chase:
                    Face(dir, dt);
                    if (LookForWisp(distance)) { Enter(State.SeekWisp); return Vector3.zero; }
                    if (distance <= _data.circleDistance) { Enter(State.Circle); return Vector3.zero; }
                    return (dir + Separation()) * speed;

                case State.Circle:
                {
                    Face(dir, dt);
                    if (distance > _data.circleDistance + 1.5f) { Enter(State.Chase); return Vector3.zero; }
                    if (LookForWisp(distance)) { Enter(State.SeekWisp); return Vector3.zero; }
                    if (_hasToken || (_stateTime > 0.35f && (_island == null || _island.TryTakeToken(this))))
                    {
                        _hasToken = true;
                        if (distance <= _data.attackRange) { BeginAttack(UnityEngine.Random.Range(0, _attacks.Length)); return Vector3.zero; }
                        return dir * speed;             // step in
                    }
                    Vector3 side = Vector3.Cross(Vector3.up, dir) * _strafeSign;
                    float correction = Mathf.Clamp(distance - _data.circleDistance, -1f, 1f);
                    return (side * 0.9f + dir * correction + Separation()) * 1.1f;
                }

                case State.Telegraph:
                    Face(dir, dt, 200f);
                    if (_stateTime >= _window - _lead) _animator.SetFloat(ActionSpeedId, 1f);
                    if (_stateTime >= _window) Strike(rig, distance, dir, heightGap);
                    return distance > 1.1f ? dir * _data.windUpStep : Vector3.zero;

                case State.Strike:
                    if (_stateTime < 0.15f) return Vector3.zero;
                    if (_then >= 0) BeginAttack(_then); else Enter(State.Recover);
                    return Vector3.zero;

                case State.Recover:
                    if (_stateTime >= _data.recoverTime) { ReleaseToken(); Enter(State.Chase); }
                    return Vector3.zero;

                case State.SeekWisp:
                {
                    if (_wisp == null || !_wisp.Available) { _wisp = null; Enter(State.Chase); return Vector3.zero; }
                    Vector3 toWisp = _wisp.transform.position - transform.position; toWisp.y = 0f;
                    if (toWisp.magnitude < 0.8f)
                    {
                        _wisp.AbsorbedByEnemy(); _wisp = null; _boost = 10f;
                        Enter(State.Chase); return Vector3.zero;
                    }
                    Face(toWisp.normalized, dt);
                    return toWisp.normalized * speed;
                }

                case State.Hit:
                    if (_stateTime >= _data.flinchTime) Enter(State.Chase);
                    return Vector3.zero;

                case State.Staggered:
                    if (_stateTime >= _data.staggerTime) Enter(State.Chase);
                    return Vector3.zero;

                case State.Braced:
                    if (_stateTime >= _data.braceTime) Stagger();
                    return Vector3.zero;

                case State.Airborne:
                    if (_health <= 0f && _stateTime > 0.4f) Die(-transform.forward);
                    else if (_stateTime > 0.2f && _body.isGrounded) Enter(State.Staggered);
                    return Vector3.zero;

                case State.Dying:
                    if (_stateTime >= _data.dyingTime) Die(Vector3.up);
                    return Vector3.zero;
            }
            return Vector3.zero;
        }

        private void Step(Vector3 planar, float dt)
        {
            bool pushed = _knock.sqrMagnitude > 0.05f;
            // Enemies never walk off an island by themselves. Only a knockback can carry them over.
            if (!pushed && planar.sqrMagnitude > 0.001f) planar = Steer(planar);
            _planarSpeed = Mathf.Lerp(_planarSpeed, planar.magnitude, 12f * dt);
            _animator.SetFloat(SpeedId, _planarSpeed);

            _verticalSpeed = _body.isGrounded && _verticalSpeed < 0f ? -2f : _verticalSpeed - 9.81f * dt;
            Vector3 velocity = (_hitStop > 0f ? Vector3.zero : planar) + _knock;
            velocity.y = _verticalSpeed;
            _body.Move(velocity * dt);
            _knock = Vector3.Lerp(_knock, Vector3.zero, 5f * dt);
            if (_stayOn && !GroundAhead(_knock.normalized)) _knock = Vector3.zero;       // stop at the edge
            if (!pushed) _stayOn = false;

            float floor = _island != null ? _island.transform.position.y : 0f;
            if (transform.position.y < floor - 12f) Die(Vector3.down);
        }

        private bool GroundAhead(Vector3 dir) =>
            Physics.Raycast(transform.position + dir * 0.7f + Vector3.up, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore);

        private static readonly float[] SteerAngles = { 0f, 40f, -40f, 80f, -80f };

        /// Goes round pillars and along edges: takes the first direction with floor and no scenery in the way.
        private Vector3 Steer(Vector3 planar)
        {
            float speed = planar.magnitude; Vector3 dir = planar / speed;
            for (int i = 0; i < SteerAngles.Length; i++)
            {
                Vector3 d = Quaternion.Euler(0f, SteerAngles[i] * _strafeSign, 0f) * dir;
                if (GroundAhead(d) && !SceneryAhead(d)) return d * speed;
            }
            _strafeSign = -_strafeSign;
            return Vector3.zero;
        }

        private bool SceneryAhead(Vector3 dir) =>
            Physics.SphereCast(transform.position + Vector3.up * 0.9f, 0.3f, dir, out var hit, 0.9f, ~0, QueryTriggerInteraction.Ignore)
            && !(hit.collider is CharacterController);

        private Vector3 Separation()
        {
            if (_island == null) return Vector3.zero;
            Vector3 push = Vector3.zero;
            var others = _island.Enemies;
            for (int i = 0; i < others.Count; i++)
            {
                var o = others[i];
                if (o == null || o == this || !o.IsAlive) continue;
                Vector3 away = transform.position - o.transform.position; away.y = 0f;
                float d = away.magnitude;
                if (d < 1.4f && d > 0.01f) push += away / d * (1.4f - d);
            }
            return push;
        }

        private void Face(Vector3 dir, float dt, float degrees = 420f)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), degrees * dt);
        }

        private bool LookForWisp(float playerDistance)
        {
            if (Boosted || _island == null || Time.time < _wispCheck) return false;
            _wispCheck = Time.time + 1f;
            var wisp = _island.NearestWisp(transform.position, 6f);
            if (wisp == null || !wisp.RollFor(this, 0.3f + 0.1f * _data.level)) return false;
            ReleaseToken();
            _wisp = wisp;
            return true;
        }

        // ---------------------------------------------------------------- attacks

        private void BeginAttack(int index)
        {
            var attack = _attacks[index];
            _then = attack.then;
            Enter(State.Telegraph);
            _struck = false;
            // Stretch the wind-up, then swing at full speed, so the blade lands exactly when the parry window closes.
            _window = _data.parryWindow * attack.telegraph * (_island != null && _island.SlowTelegraphs ? 2f : 1f);
            _lead = Mathf.Min(0.1f, attack.impactTime * 0.5f);
            _animator.SetFloat(ActionSpeedId, (attack.impactTime - _lead) / Mathf.Max(0.05f, _window - _lead));
            _animator.CrossFadeInFixedTime(attack.state, 0.08f);
            if (CombatFx.Instance != null) CombatFx.Instance.Telegraph(_blade != null ? _blade.position : transform.position + Vector3.up);
        }

        private void Strike(PlayerRig rig, float distance, Vector3 dir, float heightGap)
        {
            Enter(State.Strike);
            _animator.SetFloat(ActionSpeedId, 1f);
            if (_struck) return;
            _struck = true;
            bool inReach = distance <= _data.attackRange + _data.strikeSlack && heightGap < 1.5f;
            bool inFront = Vector3.Dot(transform.forward, dir) > 0.4f;
            if (!inReach || !inFront || rig.abilities.TryBlock(this)) return;
            rig.stats.TakeDamage(_data.damage * (Boosted ? 1.3f : 1f));
        }

        /// The player's weapon stopped the blade: thrown back, but never off the island.
        public void Blocked(Vector3 away, float metres)
        {
            ReleaseToken();
            _knock = away * metres * 5f; _stayOn = true;
            Stagger();
            if (_island != null) _island.ParryLearned();
        }

        /// The Soul Blast reached this enemy. Weak ones dissolve in it. Strong ones block it, are hurt and slide out of its reach.
        public void CaughtInBlast(Vector3 away, float metresOut, float share, float left)
        {
            if (!IsAlive) return;
            ReleaseToken();
            _hitStop = 0f; _animator.speed = 1f;
            if (!_data.survivesBlast)
            {
                _consumedAway = away; _knock = Vector3.zero;
                Enter(State.Consumed);
                _animator.speed = 0f;
                if (_healthBar != null) _healthBar.SetActive(false);
                return;
            }
            float full = _data.maxHealth;
            _health = Mathf.Max(_health - full * share, Mathf.Min(_health, full * left));
            ShowHealth();
            _knock = away * Mathf.Max(1f, metresOut) * 5f; _stayOn = true;
            transform.rotation = Quaternion.LookRotation(-away);
            Enter(State.Braced);
            _animator.SetFloat(ActionSpeedId, 1f);
            _animator.CrossFadeInFixedTime("Block", 0.06f);
            if (CombatFx.Instance != null) CombatFx.Instance.Parry(transform.position + (Vector3.up * 1.2f - away * 0.5f) * _data.scale);
        }

        private void ShowHealth()
        {
            if (_healthBar != null) _healthBar.SetActive(true);
            if (_healthFill != null) _healthFill.localScale = new Vector3(Health01, 1f, 1f);
            if (_data.isBoss && !_calledWisps && Health01 <= 0.5f && _island != null) { _calledWisps = true; _island.ReleaseWisps(2); }
        }

        private void Stagger()
        {
            Enter(State.Staggered);
            _animator.SetFloat(ActionSpeedId, 1f);
            _animator.CrossFadeInFixedTime("Stagger", 0.08f);
        }

        private void ReleaseToken()
        {
            if (!_hasToken) return;
            _hasToken = false;
            if (_island != null) _island.ReturnToken(this);
        }

        // ---------------------------------------------------------------- damage

        public bool TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return false;
            float amount = info.amount * (info.ignoreArmour ? 1f : 1f - _data.armour);
            _health -= amount;
            ShowHealth();

            var fx = CombatFx.Instance;
            bool thrown = info.kind == HitKind.Counter && !_data.isBoss;       // flies back first, then shatters
            if (_health <= 0f && !thrown)
            {
                if (!_data.isBoss) { Die(info.direction); return true; }
                ReleaseToken(); _knock = Vector3.zero; _healthBar.SetActive(false);
                Enter(State.Dying);
                _animator.CrossFadeInFixedTime("Stagger", 0.1f);
                if (fx != null) fx.Telegraph(transform.position + Vector3.up * 1.4f);
                return true;
            }

            if (fx != null) fx.Hit(info.point, info.direction, _data.bodyColour, info.kind != HitKind.Light);
            _flash = 0.1f;
            _hitStop = info.kind == HitKind.Light ? 0.05f : 0.09f;
            // knock is a speed that decays at 5/s, so distance = speed / 5
            float push = (info.knockback + (info.kind == HitKind.Heavy ? 0.5f : 0.1f)) * (_data.isBoss && info.kind != HitKind.Counter ? 0.5f : 1f);
            _knock += info.direction * push * 5f;

            if (info.kind == HitKind.Counter) { ReleaseToken(); _verticalSpeed = 3.2f; _stayOn = _data.isBoss; Enter(State.Airborne); _animator.CrossFadeInFixedTime("Knockdown", 0.05f); }
            else if (info.stagger && !_data.isBoss) { ReleaseToken(); Stagger(); }   // only a block or a counter stops the boss
            else if (!Boosted && !_data.isBoss && Current != State.Staggered)
            {
                ReleaseToken(); Enter(State.Hit);
                _animator.SetFloat(ActionSpeedId, 1f);
                _animator.CrossFadeInFixedTime("Hit", 0.05f);
            }
            else if (Current == State.Watch || Current == State.Alert) Enter(State.Chase);
            return true;
        }

        private void Die(Vector3 direction)
        {
            if (Current == State.Dead) return;
            ReleaseToken();
            Enter(State.Dead);
            _body.enabled = false;
            var fx = CombatFx.Instance;
            bool consumed = _consumedAway != Vector3.zero;
            if (fx != null && consumed) fx.Consumed(transform.position + Vector3.up * 0.95f * _data.scale, direction, 1.7f * _data.scale);
            else if (fx != null) fx.Shatter(transform.position + Vector3.up * 0.95f * _data.scale, direction, _data.bodyColour, 1.7f * _data.scale);
            if (Boosted && _island != null) _island.SpawnWisp(transform.position + Vector3.up * 1.2f);
            Died?.Invoke(this);
            gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- visuals

        private void UpdateHitStopAndFlash(float dt)
        {
            if (_hitStop > 0f) { _hitStop -= dt; _animator.speed = _hitStop > 0f ? 0f : 1f; }
            if (_flash > 0f) _flash -= dt;
            Color target = _data.bodyColour;
            if (Boosted) target = Color.Lerp(target, new Color(0.25f, 0.72f, 1f), 0.55f);
            if (Current == State.Telegraph) target = Color.Lerp(target, Color.white, 0.35f + 0.35f * Mathf.PingPong(_stateTime * 8f, 1f));
            if (Current == State.Dying) target = Color.Lerp(target, Color.white, 0.4f + 0.6f * Mathf.PingPong(_stateTime * (3f + 5f * _stateTime), 1f));
            if (_flash > 0f) target = Color.white;
            if (Current == State.Consumed) target = Color.Lerp(new Color(0.25f, 0.72f, 1f), Color.white, _stateTime / _data.consumeTime);
            Tint(target);
        }

        private void Tint(Color colour)
        {
            if (_textured && !Boosted && _flash <= 0f && Current != State.Telegraph && Current != State.Dying && Current != State.Consumed) colour = Color.white;
            _block.SetColor(BaseColourId, colour);
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].SetPropertyBlock(_block);
        }

        private void Enter(State next)
        {
            bool wasAction = Current == State.Hit || Current == State.Staggered || Current == State.Recover || Current == State.Airborne;
            Current = next; _stateTime = 0f;
            if (wasAction && (next == State.Chase || next == State.Watch)) _animator.CrossFadeInFixedTime("Locomotion", 0.15f);
        }
    }
}
