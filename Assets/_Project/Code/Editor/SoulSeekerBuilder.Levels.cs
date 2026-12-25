using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SoulSeeker.EditorTools
{
    /// Turns the team's environment scenes into playable levels. The originals are only read, so this can be
    /// run again whenever they change.
    public static partial class SoulSeekerBuilder
    {
        private class IslandPlan
        {
            public string name;
            public float spawnDelay, wispInterval = 12f;
            public bool wispOnFirstKill, teachParry;
            public (string point, float x, float z, int level)[] enemies;   // point "" = the island's centre
        }

        private class LevelPlan
        {
            public string source, name, next = "";
            public Action build;                     // makes the scenery when there is no team scene to copy
            public int entryLevel;
            public Color accent, fog, shade = Color.white;
            public TutorialCards.Card[] cards = new TutorialCards.Card[0];
            public IslandPlan[] islands;
        }

        private static LevelPlan[] Plans() => new[]
        {
            new LevelPlan
            {
                source = "Assets/Scenes/Level1_ShatteredCourtyard.unity", name = "10_Level1", next = "20_Level2", entryLevel = 1, cards = FirstCards(),
                accent = new Color(.949f, .722f, .294f), fog = new Color(1f, .9f, .7f),
                islands = new[]
                {
                    new IslandPlan { name = "Island_Entry", spawnDelay = 9f, enemies = new[] { ("", .3f, 2.2f, 1) } },
                    new IslandPlan { name = "Island_Arena", wispOnFirstKill = true, teachParry = true, enemies = new[] { ("EnemySpawn_1", 0f, 0f, 1), ("EnemySpawn_2", 0f, 0f, 1) } },
                    new IslandPlan { name = "Island_Sanctuary", enemies = new[] { ("GuardianSpawn", 0f, .6f, 2), ("GuardianSpawn", -2.4f, -.3f, 1), ("GuardianSpawn", 2.4f, -.3f, 1) } }
                }
            },
            new LevelPlan
            {
                source = "Assets/Scenes/Level2_AshenGrove.unity", name = "20_Level2", next = "30_Throne", entryLevel = 2,
                cards = new[]
                {
                    Thought("The Grove. I planted these trees.\nSarab burned them white.", TutorialCards.Cue.Start),
                    Thought("I remember their names now.\nEvery soldier I have cut down today.", TutorialCards.Cue.FragmentTaken),
                    Card("You remember your spear\nPress Y to change weapon", TutorialCards.Cue.Start, TutorialCards.Cue.PanelOpened)
                },
                accent = new Color(.91f, .4f, .165f), fog = new Color(1f, .78f, .62f),
                islands = new[]
                {
                    new IslandPlan { name = "Island_Overlook", spawnDelay = 10f, enemies = new[] { ("", -1.7f, 1.6f, 2), ("", 1.7f, 1.6f, 2) } },
                    new IslandPlan { name = "Island_GroveArena", enemies = new[] { ("EnemySpawn_1", 0f, 0f, 2), ("EnemySpawn_2", 0f, 0f, 2), ("EnemySpawn_3", 0f, 0f, 2) } },
                    new IslandPlan { name = "Island_SpiritAltar", enemies = new[] { ("GuardianSpawn", 0f, .6f, 3), ("GuardianSpawn", -2.4f, -.3f, 2), ("GuardianSpawn", 2.4f, -.3f, 2) } }
                }
            },
            new LevelPlan
            {
                build = BuildThroneScenery, name = "30_Throne", entryLevel = 3, shade = new Color(.7f, .67f, .78f),
                accent = new Color(.42f, .247f, .831f), fog = new Color(.86f, .8f, 1f),
                cards = new[]
                {
                    Thought("The Citadel. He built it\nfrom what was left of my palace.", TutorialCards.Cue.Start),
                    Thought("Sarab. You are wearing my crown.", TutorialCards.Cue.BossNear),
                    Thought("Whole. After all this, whole.", TutorialCards.Cue.FragmentTaken)
                },
                islands = new[]
                {
                    new IslandPlan { name = "Island_Gate", enemies = new (string, float, float, int)[0] },
                    new IslandPlan { name = "Island_Throne", wispInterval = 8f, enemies = new[] { ("GuardianSpawn", 0f, 0f, 5), ("GuardianSpawn", -3f, -1.5f, 3), ("GuardianSpawn", 3f, -1.5f, 3) } }
                }
            }
        };

        [MenuItem("Soul Seeker/Steps/8 Levels")]
        public static void BuildLevels()
        {
            var plans = Plans();
            foreach (var p in plans) BuildLevel(p);
            // Our levels are what gets built. The team's own entries stay in the list, switched off.
            var ours = plans.Select(p => Root + "Scenes/" + p.name + ".unity").ToList();
            var list = ours.Select(p => new EditorBuildSettingsScene(p, true)).ToList();
            list.AddRange(EditorBuildSettings.scenes.Where(s => !ours.Contains(s.path) && File.Exists(s.path)).Select(s => new EditorBuildSettingsScene(s.path, false)));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
        }

        private static void BuildLevel(LevelPlan plan)
        {
            string path = Root + "Scenes/" + plan.name + ".unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (plan.build != null) plan.build();
            else
            {
                File.Copy(plan.source, path, true);   // overwriting the file keeps the scene's identity (its .meta)
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                scene = EditorSceneManager.OpenScene(path);
                foreach (var n in new[] { "Main Camera", "SpiritBalls", "Global Volume" }) { var old = GameObject.Find(n); if (old != null) UnityEngine.Object.DestroyImmediate(old); }
            }
            Physics.SyncTransforms();
            Recolour(plan);

            var logic = new GameObject("Game").transform;
            var fxGo = Place(Root + "Prefabs/CombatFx.prefab", Vector3.zero); fxGo.transform.SetParent(logic);
            var islands = plan.islands.Select(p => MakeIsland(p, logic)).ToList();
            LinkPads(islands);

            var start = GameObject.Find("PlayerSpawn").transform;
            var player = Place(Root + "Prefabs/PlayerRig.prefab", Floor(start.position), start.eulerAngles.y);
            var panels = Place(Root + "Prefabs/Panels.prefab", Vector3.zero); panels.transform.SetParent(logic);
            var flow = new GameObject("Game flow").AddComponent<GameFlow>(); flow.transform.SetParent(logic);
            Set(flow, "_nextScene", plan.next); Set(flow, "_fader", player.GetComponent<ScreenFader>()); Set(flow, "_progress", Asset<ProgressData>(Root + "Data/Progress.asset"));
            Set(flow, "_entryLevel", plan.entryLevel); Set(flow, "_accentFog", plan.fog); Set(flow, "_sun", GameObject.Find("Directional Light").GetComponent<Light>());
            Set(flow, "_endPanel", plan.next == "" ? panels.GetComponentInChildren<EndPanel>(true) : null);

            var fragment = FreeSpirit(plan.islands.Last().name, islands.Last(), flow, logic);
            var waiting = new List<Behaviour> { islands[0] };
            foreach (bool thoughts in new[] { false, true })
            {
                var list = plan.cards.Where(k => k.seconds > 0 == thoughts).ToArray();
                if (list.Length > 0) waiting.Add(MakeCards(logic, fragment, panels.GetComponentInChildren<WeaponPanel>(true), list, thoughts));
            }
            if (plan.entryLevel == 1) Set(panels.GetComponentInChildren<MenuPanel>(true), "_waitForBegin", waiting.ToArray());

            var wind = new GameObject("Wind").AddComponent<AudioSource>(); wind.transform.SetParent(logic);
            wind.clip = Clip("Wind"); wind.loop = true; wind.volume = .18f;
            var music = new GameObject("Music").AddComponent<Music>(); music.transform.SetParent(logic);
            foreach (var (field, clip) in new[] { ("_calm", "Music_Calm"), ("_fight", "Music_Fight") })
            {
                var source = music.gameObject.AddComponent<AudioSource>(); source.clip = Clip(clip); source.loop = true; source.playOnAwake = false; Set(music, field, source);
            }
            var sim = Place(Simulator, Vector3.zero); sim.tag = "EditorOnly";
            EditorSceneManager.SaveScene(scene, path);
        }

        /// Swaps the scenery to our shader, which can take its colour back at the end of the level.
        private static void Recolour(LevelPlan plan)
        {
            var strength = new Dictionary<string, float> { { "IslandTop", .55f }, { "RuinsStone", .45f }, { "IslandUnderside", .3f }, { "AshenBark", .75f } };
            var made = new Dictionary<Material, Material>();
            foreach (var root in new[] { "Islands", "BackgroundRocks" })
                foreach (var r in GameObject.Find(root).GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials; bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] == null || !strength.TryGetValue(mats[i].name, out float k)) continue;
                        if (!made.TryGetValue(mats[i], out var m))
                        {
                            var pale = mats[i].GetColor("_BaseColor") * plan.shade;
                            m = MakeMat("World_" + plan.name.Substring(3) + "_" + mats[i].name, "SoulSeeker/World", pale);
                            m.SetColor("_Accent", Color.Lerp(pale, plan.accent, k)); made[mats[i]] = m;
                        }
                        mats[i] = m; changed = true;
                    }
                    if (changed) r.sharedMaterials = mats;
                }
        }

        private static Vector3 Floor(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore) ? hit.point + Vector3.up * .02f : p;

        /// Average distance from the centre to the edge.
        private static float WalkableRadius(Vector3 centre)
        {
            float total = 0f; const int n = 24;
            for (int i = 0; i < n; i++)
            {
                var d = Quaternion.Euler(0, i * 360f / n, 0) * Vector3.forward; float r = 1f;
                while (r < 20f && Physics.Raycast(centre + d * r + Vector3.up * 1.2f, Vector3.down, 2.4f, ~0, QueryTriggerInteraction.Ignore)) r += .25f;
                total += r;
            }
            return total / n;
        }

        private static Island MakeIsland(IslandPlan p, Transform parent)
        {
            var centre = GameObject.Find(p.name).transform.position;
            var go = Child(parent, p.name + " logic"); go.transform.position = centre;
            var spawns = p.enemies.Select(e =>
            {
                var at = (e.point == "" ? centre : GameObject.Find(e.point).transform.position) + new Vector3(e.x, 0, e.z);
                return Enemy(e.level, Floor(at) - centre);
            }).ToArray();
            var island = AddIsland(go, WalkableRadius(centre), spawns);
            Set(island, "_spawnDelay", p.spawnDelay); Set(island, "_wispInterval", p.wispInterval);
            Set(island, "_wispOnFirstKill", p.wispOnFirstKill); Set(island, "_teachParry", p.teachParry);
            return island;
        }

        /// The team placed the pads in pairs: 1 leads to 2, 3 leads to 4. The way is one-directional.
        private static void LinkPads(List<Island> islands)
        {
            var pads = GameObject.Find("JumpPads").transform.Cast<Transform>().Select(t => t.gameObject.AddComponent<LeapPad>()).ToArray();
            var tube = Tube();
            for (int i = 0; i + 1 < pads.Length; i += 2)
            {
                var from = pads[i].transform;
                var beacon = Child(from, "Beacon"); beacon.SetActive(false);
                Shape(beacon.transform, "Light", tube, Mat("MAT_Beacon"), Vector3.zero, Vector3.zero, new Vector3(.95f, 7f, .95f));
                Set(pads[i], "_target", pads[i + 1]); Set(pads[i], "_beacon", beacon);
                Set(pads[i], "_island", islands.OrderBy(k => (k.transform.position - from.position).sqrMagnitude).First());
            }
        }

        private static Mesh Tube()
        {
            const int n = 24; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d); v.Add(d + Vector3.up); uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1));
                if (i < n) { int k = i * 2; t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); }
            }
            string path = Root + "Art/Generated/Mesh_Tube.asset";
            var m = Asset<Mesh>(path); bool isNew = m == null; if (isNew) m = new Mesh();
            m.Clear(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// Takes the spirit out of the team's cage so it can float free when the cage opens.
        private static Fragment FreeSpirit(string islandName, Island island, GameFlow flow, Transform parent)
        {
            var shrine = Deep(GameObject.Find(islandName).transform, "CagedSpirit_Shrine");
            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(shrine.gameObject);
            if (root != null) PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform cage = Deep(shrine, "Cage"), spirit = Deep(shrine, "Spirit");
            foreach (var t in cage.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            var go = Child(parent, "Fragment"); go.transform.position = spirit.position;
            spirit.SetParent(go.transform, true);
            var f = go.AddComponent<Fragment>();
            var toCentre = island.transform.position - go.transform.position; toCentre.y = 0;
            var landing = Floor(go.transform.position + toCentre.normalized * 2.3f) + Vector3.up * 1.3f;
            Set(f, "_island", island); Set(f, "_flow", flow); Set(f, "_shell", cage.gameObject); Set(f, "_openOffset", landing - go.transform.position);
            return f;
        }

        private static TutorialCards.Card Card(string text, TutorialCards.Cue show, TutorialCards.Cue done, TutorialCards.Cue after = TutorialCards.Cue.Start) =>
            new TutorialCards.Card { text = text, show = show, done = done, after = after };

        /// A line from the design's narration script, shown as a subtitle. Its length sets how long it stays.
        private static TutorialCards.Card Thought(string text, TutorialCards.Cue show) =>
            new TutorialCards.Card { text = "\u201c" + text + "\u201d", show = show, done = show, seconds = 1.6f + text.Length * .045f };

        private static TutorialCards.Card[] FirstCards() => new[]
        {
            Thought("Find the pieces. Take it all back.", TutorialCards.Cue.Start),
            Thought("They do not know me. Good.\nI will not have to hesitate.", TutorialCards.Cue.EnemyNear),
            Thought("That light is mine. A scrap of my own soul.\nIf they reach it first, it will serve them.", TutorialCards.Cue.WispNear),
            Thought("I remember this. Strength.", TutorialCards.Cue.BoostTaken),
            Thought("Courage. I had forgotten the weight of it.", TutorialCards.Cue.FragmentTaken),
            Card("Your soul is spent\nTouch a wisp to live ten more seconds", TutorialCards.Cue.Exhausted, TutorialCards.Cue.Renewed),
            Card("Left stick to run\nRight stick to turn", TutorialCards.Cue.Start, TutorialCards.Cue.Walked),
            Card("Tap the right trigger to strike\nThree quick taps make a combo", TutorialCards.Cue.EnemyNear, TutorialCards.Cue.HitsLanded),
            Card("Hold the trigger, then let go\nfor a heavy blow", TutorialCards.Cue.EnemyNear, TutorialCards.Cue.HeavyLanded),
            Card("The way is open\nStand on the glowing ring", TutorialCards.Cue.WayOpen, TutorialCards.Cue.Leapt),
            Card("A lost soul!\nTouch it before the Husk does", TutorialCards.Cue.WispNear, TutorialCards.Cue.BoostTaken),
            Card("Squeeze the right grip to block\nwhen the Husk flashes white", TutorialCards.Cue.EnemyNear, TutorialCards.Cue.Parried, TutorialCards.Cue.HeavyLanded),
            Card("Blocked! While the blade is golden\nstrike at once to counter", TutorialCards.Cue.EnemyNear, TutorialCards.Cue.Countered, TutorialCards.Cue.Parried),
            Card("Last resort: cross your hands, hold,\nthen let go. It costs all your health", TutorialCards.Cue.SoulReady, TutorialCards.Cue.Blasted, TutorialCards.Cue.Leapt),
            Card("The cage is broken\nTouch the Fragment of Heart", TutorialCards.Cue.FragmentFree, TutorialCards.Cue.FragmentTaken)
        };

        /// Hints sit to the left. Thoughts sit low in the middle like subtitles, so they never hold back a hint.
        private static TutorialCards MakeCards(Transform parent, Fragment fragment, WeaponPanel weapons, TutorialCards.Card[] list, bool thoughts)
        {
            var cards = Child(parent, thoughts ? "Thoughts" : "Hints").AddComponent<TutorialCards>();
            var panel = Child(cards.transform, "Card").transform; float width = thoughts ? .98f : .92f, height = thoughts ? .145f : .19f;
            Shape(panel, "Back", Quad, Mat("MAT_Dark"), new Vector3(0, 0, .01f), Vector3.zero, new Vector3(width, height, 1));
            if (!thoughts) Shape(panel, "Edge", Quad, Mat("MAT_Soul"), new Vector3(0, -.099f, .009f), Vector3.zero, new Vector3(width, .008f, 1));
            Set(cards, "_text", Label(panel, "Text", "", Vector3.zero, thoughts ? .037f : .0416f, thoughts ? new Color(.66f, .88f, 1f) : Color.white));
            Set(cards, "_panel", panel); Set(cards, "_fragment", fragment); Set(cards, "_weaponPanel", weapons); Set(cards, "_cards", list);
            if (thoughts) { Set(cards, "_side", 0f); Set(cards, "_drop", .62f); }
            return cards;
        }
    }
}
