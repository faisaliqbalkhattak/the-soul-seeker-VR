#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

namespace SoulSeeker
{
    /// Runs in the combat gym: block, counter and Soul Blast against a weak, a strong and a boss enemy.
    /// Log lines start with CHECK. With a folder set it also saves pictures of every step.
    public class MoveChecks : MonoBehaviour
    {
        public string folder = "";
        public HuskController husk, boss;
        public EnemyData weak, strong, king;

        private static readonly Vector3 Left = new Vector3(-0.27f, 1.44f, 0.5f), Right = new Vector3(0.21f, 1.38f, 0.44f);
        private static readonly Vector3 LeftCrossed = new Vector3(0.07f, 1.41f, 0.4f), RightCrossed = new Vector3(-0.07f, 1.46f, 0.44f);
        private VirtualRig _v;
        private PlayerRig _rig;
        private Camera _side;
        private int _passed, _failed, _picture;

        private void Check(string what, bool ok, string measured = "")
        {
            if (ok) _passed++; else _failed++;
            Debug.Log($"CHECK {(ok ? "ok" : "FAILED")}: {what} {measured}");
        }

        private static WaitForSecondsRealtime Wait(float s) => new WaitForSecondsRealtime(s);
        private float Distance(HuskController h) { var d = h.transform.position - _rig.FeetPosition; d.y = 0f; return d.magnitude; }

        private HuskController Spawn(HuskController prefab, EnemyData data, float x, float z)
        {
            var island = Island.All[0];
            var h = Instantiate(prefab, _rig.FeetPosition + new Vector3(x, 0.1f, z), Quaternion.Euler(0f, 180f, 0f), island.transform);
            h.Init(data, island);
            ((System.Collections.Generic.List<HuskController>)island.Enemies).Add(h);
            return h;
        }

        private void Clear() { foreach (var h in FindObjectsByType<HuskController>(FindObjectsSortMode.None)) { Island.All[0].ReturnToken(h); h.gameObject.SetActive(false); } ((System.Collections.Generic.List<HuskController>)Island.All[0].Enemies).Clear(); }

        private void Hands(bool crossed) { _v.ReleaseAll(); _v.left.position = crossed ? LeftCrossed : Left; _v.right.position = crossed ? RightCrossed : Right; }

        private IEnumerator Start()
        {
            _v = VirtualRig.Ensure(); VirtualRig.Scripted = true;
            yield return Wait(1f);
            _rig = PlayerRig.Instance;
            _side = new GameObject("Side camera").AddComponent<Camera>(); _side.enabled = false; _side.fieldOfView = 55f;
            foreach (int weapon in new[] { 0, 1 }) yield return Counter(weapon);
            _rig.weapons.Equip(0);
            yield return Blast();
            Debug.Log($"CHECK finished: {_passed} ok, {_failed} failed");
        }

        private IEnumerator Counter(int weapon)
        {
            _rig.stats.SetLevel(2); _rig.stats.Recover(); _rig.weapons.Equip(weapon); string name = _rig.weapon.Data.displayName;
            foreach (bool isBoss in new[] { false, true })
            {
                Clear(); Home(); Hands(false); yield return Wait(0.2f);
                var foe = Spawn(isBoss ? boss : husk, isBoss ? king : weak, 0f, 2.4f); string who = $"{name}, {(isBoss ? "boss" : "level 1")}";
                bool blocked = false, countered = false; System.Action onBlock = () => blocked = true, onCounter = () => countered = true;
                _rig.abilities.Parried += onBlock; _rig.abilities.Countered += onCounter;
                float health = _rig.stats.Health, limit = Time.realtimeSinceStartup + 12f;
                while (foe.Current != HuskController.State.Telegraph && Time.realtimeSinceStartup < limit) yield return null;
                yield return new WaitForSeconds(0.12f);
                _v.right.grip = true;
                yield return new WaitForSeconds(0.15f); Shoot($"{name}_{(isBoss ? "boss" : "husk")}_1guard");
                while (!blocked && Time.realtimeSinceStartup < limit) yield return null;
                float before = Distance(foe);
                yield return Wait(0.1f); Shoot($"{name}_{(isBoss ? "boss" : "husk")}_2blocked"); yield return Wait(0.45f); _v.right.grip = false;
                Check($"{who}: the block stops the damage", blocked && _rig.stats.Health == health, $"health {_rig.stats.Health:0}");
                Check($"{who}: the block throws it back", Distance(foe) > before + 1f, $"{before:0.0} to {Distance(foe):0.0} m");
                float hp = foe.Health01; Vector3 from = _rig.FeetPosition;
                _v.right.trigger = true; yield return null; yield return null; _v.right.trigger = false;
                float slowest = 1f, end = Time.realtimeSinceStartup + 3f, next = 0f; int n = 3; bool struck = false; float at = 0f;
                float begin = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup < end && (_rig.abilities.Countering || Time.realtimeSinceStartup < begin + 0.1f))
                {
                    slowest = Mathf.Min(slowest, Time.timeScale);
                    if (countered && !struck) { struck = true; at = Distance(foe); }
                    if (Time.realtimeSinceStartup > next) { next = Time.realtimeSinceStartup + 0.22f; Shoot($"{name}_{(isBoss ? "boss" : "husk")}_{n++}counter"); }
                    yield return null;
                }
                float took = Time.realtimeSinceStartup - begin; yield return Wait(0.7f);
                Check($"{who}: attack after the block counters", countered && slowest < 0.4f, $"speed {slowest:0.00}, {took:0.0} s, moved {Vector3.Distance(from, _rig.FeetPosition):0.0} m, struck from {at:0.0} m");
                Check($"{who}: the counter hurts and throws it back", foe.Health01 < hp - 0.05f && (!foe.IsAlive || Distance(foe) > at + 1.2f), $"health {hp:0.00} to {foe.Health01:0.00}, now {Distance(foe):0.0} m away");
                Check($"{who}: normal speed afterwards", Time.timeScale > 0.99f && !_rig.weapon.Busy && !_rig.stats.Invulnerable);
                _rig.abilities.Parried -= onBlock; _rig.abilities.Countered -= onCounter;
            }
        }

        private void Home()
        {
            var body = _rig.GetComponent<CharacterController>(); body.enabled = false; _rig.transform.position = Island.All[0].transform.position + new Vector3(0f, 0.05f, -2.5f); body.enabled = true;
        }

        private IEnumerator Blast()
        {
            Clear(); Home(); Hands(false); _rig.stats.SetLevel(1); _rig.stats.Recover(); _rig.stats.GodMode = true; yield return Wait(0.2f);
            HuskController a = Spawn(husk, weak, -1.6f, 3.2f), b = Spawn(husk, strong, 1.7f, 3f), c = Spawn(boss, king, 0f, 3.8f);
            float radius = _rig.stats.Current.blastRadius; int shot = 1;
            Hands(true); yield return Wait(0.6f); Shoot("blast_" + shot++ + "cross");
            yield return Wait(0.5f); Shoot("blast_" + shot++ + "pump"); yield return Wait(1f); Shoot("blast_" + shot++ + "souls"); Side("blast_" + shot++ + "souls_side");
            float wait = Time.realtimeSinceStartup + 4f; while (_rig.blast.Current != SoulBlast.Stage.Aim && Time.realtimeSinceStartup < wait) yield return null;
            yield return Wait(0.9f); Shoot("blast_" + shot++ + "aim"); Side("blast_" + shot++ + "aim_side");
            float hb = b.Health01, hc = c.Health01; Hands(false);
            wait = Time.realtimeSinceStartup + 1f; while (_rig.blast.Current != SoulBlast.Stage.Burst && Time.realtimeSinceStartup < wait) yield return null;
            for (int i = 0; i < 9; i++) { yield return Wait(0.12f); Shoot("burst_" + i); if (i % 2 == 0) Side("burst_side_" + i); }
            yield return Wait(1.2f); Shoot("after_1"); _rig.stats.GodMode = false; yield return Wait(0.5f); Shoot("after_2");
            Check("the blast destroys the weak enemy", !a.IsAlive);
            Check("the strong enemy survives, hurt and thrown out", b.IsAlive && b.Health01 < hb, $"health {hb:0.00} to {b.Health01:0.00}, {Distance(b):0.0} m away");
            Check("the boss survives, hurt and thrown out", c.IsAlive && c.Health01 < hc, $"health {hc:0.00} to {c.Health01:0.00}, {Distance(c):0.0} m away, radius {radius:0}");
            Check("all health is gone and the timer runs", _rig.stats.Health == 0f && _rig.stats.Exhausted && !_rig.stats.IsDead, $"{_rig.stats.TimeLeft:0.0} s");
        }

        private void Shoot(string name) => Save(_rig.head.GetComponent<Camera>(), name, 75f);
        private void Side(string name) { _side.transform.position = _rig.FeetPosition + new Vector3(8f, 4f, -4f); _side.transform.LookAt(_rig.FeetPosition + new Vector3(0f, 1f, 1.5f)); Save(_side, name, 60f); }

        private void Save(Camera c, string name, float view)
        {
            if (folder == "") return;
            var rt = RenderTexture.GetTemporary(640, 360, 24); var target = c.targetTexture; float old = c.fieldOfView;
            c.targetTexture = rt; c.fieldOfView = view; c.Render(); RenderTexture.active = rt;
            var t = new Texture2D(640, 360, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); t.Apply();
            RenderTexture.active = null; c.targetTexture = target; c.fieldOfView = old; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes($"{folder}/{_picture++:00}_{name}.jpg", t.EncodeToJPG(85)); Destroy(t);
        }
    }
}
#endif
