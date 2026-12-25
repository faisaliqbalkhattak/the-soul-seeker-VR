#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoulSeeker
{
    /// Keyboard shortcuts for testing without a headset (see GAME_DESIGN.md section 6).
    public class DebugKeys : MonoBehaviour
    {
        [SerializeField] private PlayerRig _rig;
        [SerializeField] private PlayerAbilities _abilities;
        private bool _overlay;                                  // F9
        private float _fps;

        private void Awake() => useGUILayout = false;

        private void Update()
        {
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            var k = Keyboard.current;
            if (k == null) return;
            var s = _rig.stats;
            if (k.f1Key.wasPressedThisFrame) s.Recover();
            if (k.f2Key.wasPressedThisFrame) s.Exhaust();
            if (k.f3Key.wasPressedThisFrame) { var i = Nearest(); if (i != null) i.SpawnWisp(_rig.head.position + Flat(_rig.head.forward) * 2f - Vector3.up * 0.3f); }
            if (k.f4Key.wasPressedThisFrame) _rig.blast.Release();
            if (k.f5Key.wasPressedThisFrame) { var i = Nearest(); if (i != null) i.KillAll(); }
            if (k.f6Key.wasPressedThisFrame) s.StartBoost();
            if (k.f7Key.wasPressedThisFrame) { var f = FindAnyObjectByType<GameFlow>(); if (f != null) f.LoadNext(); }
            if (k.f8Key.wasPressedThisFrame) s.GodMode = !s.GodMode;
            if (k.f9Key.wasPressedThisFrame) _overlay = !_overlay;
            if (k.f10Key.wasPressedThisFrame) _rig.weapon.DebugLight();
            if (k.f11Key.wasPressedThisFrame) _rig.weapon.DebugHeavy();
            if (k.f12Key.wasPressedThisFrame) _abilities.TryGuard();
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }

        private Island Nearest()
        {
            Island best = null; float d = float.MaxValue;
            foreach (var i in Island.All)
            {
                float m = (i.transform.position - _rig.FeetPosition).sqrMagnitude;
                if (m < d) { d = m; best = i; }
            }
            return best;
        }

        private void OnGUI()
        {
            if (!_overlay) return;
            var s = _rig.stats; var i = Nearest();
            string enemies = "";
            if (i != null) foreach (var e in i.Enemies) if (e != null && e.IsAlive) enemies += $"\n  L{e.Data.level} {e.Current} {e.Health01 * 100f:0}%{(e.Boosted ? " BOOSTED" : "")}";
            GUI.Label(new Rect(10, 10, 420, 400),
                $"FPS {_fps:0}   Level {s.Level}   HP {s.Health:0}/{s.MaxHealth:0}   {(s.Exhausted ? $"DYING {s.TimeLeft:0.0}" : "")}   Boost {s.BoostRemaining:0.0}{(s.GodMode ? "   GOD" : "")}\n" +
                $"Attack {_rig.weapon.CurrentPhase} {_rig.weapon.CurrentMoveName}{(i != null && i.IsCleared ? "   ISLAND CLEARED" : "")}{enemies}");
        }
    }
}
#endif
