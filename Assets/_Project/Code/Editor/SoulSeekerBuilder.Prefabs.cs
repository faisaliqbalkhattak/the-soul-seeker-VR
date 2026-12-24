using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace SoulSeeker.EditorTools
{
    public static partial class SoulSeekerBuilder
    {
        // ------------------------------------------------------------ generated meshes

        private static Mesh SaveMesh(string name, List<Vector3> v, List<int> tri)
        {
            // Unshared vertices give hard, flat-shaded facets.
            var verts = tri.Select(i => v[i]).ToArray();
            string dir = Root + "Art/Generated"; if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(Root + "Art", "Generated");
            string path = dir + "/" + name + ".asset";
            var m = Asset<Mesh>(path); bool isNew = m == null; if (isNew) m = new Mesh { name = name };
            m.Clear(); m.vertices = verts; m.triangles = Enumerable.Range(0, verts.Length).ToArray();
            m.uv = verts.Select(p => new Vector2(p.x, p.z)).ToArray(); m.RecalculateNormals(); m.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        /// A blade along +Z with a diamond cross-section that tapers to a point and curves upward.
        private static Mesh Blade(string name, float from, float to, float height, float thickness, float curve, int segments)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float f = i / (float)segments, z = Mathf.Lerp(from, to, f);
                float s = f > 0.82f ? Mathf.Lerp(1f, 0.05f, (f - 0.82f) / 0.18f) : 1f;
                float y = curve * f * f;
                v.Add(new Vector3(0, y + height * 0.5f * s, z)); v.Add(new Vector3(thickness * 0.5f * s, y, z));
                v.Add(new Vector3(0, y - height * 0.5f * s, z)); v.Add(new Vector3(-thickness * 0.5f * s, y, z));
            }
            for (int i = 0; i < segments; i++)
                for (int k = 0; k < 4; k++)
                {
                    int a = i * 4 + k, b = i * 4 + (k + 1) % 4, c = a + 4, d = b + 4;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            t.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
            int e = segments * 4; t.AddRange(new[] { e, e + 2, e + 1, e, e + 3, e + 2 });
            return SaveMesh(name, v, t);
        }

        private static Mesh Ring(string name, float inner, float outer, int segments)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(d * inner); v.Add(d * outer); v.Add(d * outer + Vector3.up * 0.25f);
            }
            for (int i = 0; i < segments; i++)
            {
                int a = i * 3, b = ((i + 1) % segments) * 3;
                t.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1, a, a + 1, b, b, a + 1, b + 1, a + 1, b + 1, a + 2, b + 1, b + 2, a + 2, a + 1, a + 2, b + 1, b + 1, a + 2, b + 2 });
            }
            return SaveMesh(name, v, t);
        }

        private static Transform[] MakeWeapon(Transform hand, string name, Mesh blade, float bladeFrom, float bladeTo, float gripFrom, float gripTo, float gripWidth, bool guard)
        {
            var pivot = Child(hand, name).transform;
            var len = gripTo - gripFrom;
            Shape(pivot, "Grip", Cylinder, Mat("MAT_Grip"), new Vector3(0, 0, (gripFrom + gripTo) / 2), new Vector3(90, 0, 0), new Vector3(gripWidth, len / 2, gripWidth));
            if (guard) Shape(pivot, "Guard", Cylinder, Mat("MAT_Grip"), new Vector3(0, 0, gripTo), new Vector3(90, 0, 0), new Vector3(.085f, .006f, .085f));
            Shape(pivot, "Blade", blade, Mat("MAT_Metal"), Vector3.zero, Vector3.zero, Vector3.one);
            var a = Child(pivot, "BladeBase", new Vector3(0, 0, bladeFrom)).transform;
            var b = Child(pivot, "BladeTip", new Vector3(0, 0, bladeTo)).transform;
            var trail = b.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Mat("MAT_Trail"); trail.time = 0.14f; trail.minVertexDistance = 0.02f; trail.emitting = false;
            trail.startWidth = 0.11f; trail.endWidth = 0f; trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(.6f, .85f, 1f), 1) }, new[] { new GradientAlphaKey(.8f, 0), new GradientAlphaKey(0, 1) });
            trail.colorGradient = g;
            return new[] { pivot, a, b };
        }

        // ------------------------------------------------------------ prefabs

        [MenuItem("Soul Seeker/Steps/6 Prefabs")]
        public static void BuildPrefabs()
        {
            BuildWisp(); BuildFx(); BuildHusk(false);
            if (Asset<GameObject>(Kuero) != null) BuildHusk(true);
            BuildPlayer();
            AssetDatabase.SaveAssets();
        }

        private static GameObject Save(GameObject go, string name)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(go, Root + "Prefabs/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return p;
        }

        private static void BuildWisp()
        {
            var go = new GameObject("SoulWisp");
            Shape(go.transform, "Core", Sphere, Mat("MAT_White"), Vector3.zero, Vector3.zero, Vector3.one * .11f);
            Shape(go.transform, "Glow", Sphere, Mat("MAT_Soul"), Vector3.zero, Vector3.zero, Vector3.one * .16f).GetComponent<MeshRenderer>().sharedMaterial = Mat("MAT_Soul");
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Mat("MAT_Trail"); trail.time = .5f; trail.startWidth = .13f; trail.endWidth = 0f;
            trail.startColor = new Color(.25f, .72f, 1f, .7f); trail.endColor = new Color(.25f, .72f, 1f, 0f);
            var s = go.AddComponent<AudioSource>(); s.clip = Clip("WispHum"); s.loop = true; s.spatialBlend = 1; s.maxDistance = 9; s.volume = .5f;
            go.AddComponent<SoulWisp>();
            Save(go, "SoulWisp");
        }

        private static ParticleSystem Particles(Transform parent, string name, float life, float gravity)
        {
            var ps = Child(parent, name).AddComponent<ParticleSystem>();
            ps.Stop();
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.startLifetime = life; main.maxParticles = 300; main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.startRotation3D = true;
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.enabled = false;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(.6f, .8f), new Keyframe(1, 0)));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true; rot.x = 4; rot.y = 5; rot.z = 3;
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Cube; r.sharedMaterial = Mat("MAT_Shard");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        private static void BuildFx()
        {
            var go = new GameObject("CombatFx"); var fx = go.AddComponent<CombatFx>();
            Set(fx, "_shards", Particles(go.transform, "Shards", 1.3f, 1f)); Set(fx, "_sparks", Particles(go.transform, "Sparks", .45f, .3f));
            Set(fx, "_hitClip", Clip("Hit")); Set(fx, "_heavyClip", Clip("HeavyHit")); Set(fx, "_shatterClip", Clip("Shatter")); Set(fx, "_telegraphClip", Clip("Telegraph"));
            Set(fx, "_parryClip", Clip("Parry")); Set(fx, "_wispClip", Clip("Wisp")); Set(fx, "_blastClip", Clip("Blast")); Set(fx, "_hurtClip", Clip("Hurt")); Set(fx, "_clearClip", Clip("Clear"));
            Save(go, "CombatFx");
        }

        private static void BuildHusk(bool boss)
        {
            var root = new GameObject(boss ? "Sarab" : "Husk");
            var body = root.AddComponent<CharacterController>(); body.height = 1.8f; body.radius = .32f; body.center = new Vector3(0, .92f, 0); body.stepOffset = .3f;
            var husk = root.AddComponent<HuskController>();
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(boss ? Kuero : Ual1), root.transform);
            model.name = "Model";
            var skins = model.GetComponentsInChildren<Renderer>(true);
            if (skins.Length == 0) throw new Exception("The model has no mesh: " + model.name);
            // Fit the model to 1.8 m, whatever units the file used.
            var b = skins[0].bounds; foreach (var s in skins) b.Encapsulate(s.bounds);
            if (!boss) model.transform.localScale *= 1.8f / Mathf.Max(.01f, b.size.y);
            foreach (var s in skins) { s.sharedMaterials = Enumerable.Repeat(Mat(boss ? "MAT_Kuero" : "MAT_Husk"), s.sharedMaterials.Length).ToArray(); s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var anim = model.GetComponent<Animator>(); if (anim == null) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = Asset<RuntimeAnimatorController>(Root + "Animation/Husk.controller"); anim.applyRootMotion = false;
            if (!anim.isHuman) throw new Exception(root.name + " has no valid humanoid avatar");

            // The mannequin is modelled facing -Z. Turn it to +Z while parts are attached; the clips set the final facing.
            var rest = model.transform.localRotation;
            var across = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position; across.y = 0;
            model.transform.Rotate(0, -Vector3.SignedAngle(Vector3.forward, Vector3.Cross(across.normalized, Vector3.up), Vector3.up), 0, Space.World);

            Transform hand = anim.GetBoneTransform(HumanBodyBones.RightHand), chest = anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest), head = anim.GetBoneTransform(HumanBodyBones.Head);
            Transform blade = hand;
            var armour = new List<GameObject>();
            if (!boss)
            {
                // World-aligned attachments: the model is in a T-pose facing +Z here.
                blade = Attach(hand, "Crystal blade", Blade("Mesh_HuskBlade", -.12f, .85f, .09f, .03f, .06f, 6), "MAT_HuskBlade", hand.position + root.transform.right * .06f, Quaternion.LookRotation(Vector3.forward, Vector3.up), Vector3.one).transform;
                var plate = Blade("Mesh_Plate", -.12f, .16f, .2f, .13f, -.03f, 3);
                var ls = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm); var rs = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var shoulders = Attach(ls, "Armour L", plate, "MAT_HuskArmour", ls.position + new Vector3(-.03f, .07f, 0), Quaternion.LookRotation(Vector3.left), Vector3.one);
                var right = Attach(rs, "Armour R", plate, "MAT_HuskArmour", rs.position + new Vector3(.03f, .07f, 0), Quaternion.LookRotation(Vector3.right), Vector3.one);
                var chestPlate = Attach(chest, "Armour chest", plate, "MAT_HuskArmour", chest.position + new Vector3(0, .0f, .1f), Quaternion.LookRotation(Vector3.down, Vector3.forward), new Vector3(2.1f, .8f, 1.1f));
                var crest = Attach(head, "Armour head", plate, "MAT_HuskArmour", head.position + new Vector3(0, .17f, 0), Quaternion.LookRotation(Vector3.back), new Vector3(.7f, .7f, 1f));
                armour.AddRange(new[] { shoulders, right, chestPlate, crest });
            }
            else
            {
                var crown = new List<Vector3>(); var ct = new List<int>();
                for (int i = 0; i < 7; i++)
                {
                    float a = i * Mathf.PI * 2 / 7, w = .28f; int n = crown.Count;
                    crown.Add(new Vector3(Mathf.Cos(a - w), 0, Mathf.Sin(a - w)) * .125f); crown.Add(new Vector3(Mathf.Cos(a + w), 0, Mathf.Sin(a + w)) * .125f);
                    crown.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .14f + Vector3.up * (.13f + .05f * (i % 2)));
                    ct.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 1 });
                }
                Attach(head, "Crown", SaveMesh("Mesh_Crown", crown, ct), "MAT_White", head.position + new Vector3(0, .19f, 0), Quaternion.identity, Vector3.one);
            }

            model.transform.localRotation = rest;

            var bar = Child(root.transform, "Health bar", new Vector3(0, 2.08f, 0)); bar.AddComponent<FaceCamera>();
            Shape(bar.transform, "Back", Quad, Mat("MAT_Dark"), Vector3.zero, Vector3.zero, new Vector3(.52f, .06f, 1));
            var fill = Child(bar.transform, "Fill", new Vector3(-.25f, 0, -.005f));
            Shape(fill.transform, "Bar", Quad, Mat("MAT_Health"), new Vector3(.25f, 0, 0), Vector3.zero, new Vector3(.5f, .04f, 1));

            Set(husk, "_animator", anim); Set(husk, "_renderers", skins); Set(husk, "_blade", blade); Set(husk, "_armourPieces", armour.ToArray());
            Set(husk, "_healthBar", bar); Set(husk, "_healthFill", fill.transform); Set(husk, "_data", Asset<EnemyData>(Root + "Data/Enemy_L" + (boss ? 5 : 1) + ".asset"));
            var attacks = new List<HuskController.AttackAnimation> { new HuskController.AttackAnimation { state = "AttackA", impactTime = .3f }, new HuskController.AttackAnimation { state = "AttackB", impactTime = .3f } };
            if (boss) attacks.Add(new HuskController.AttackAnimation { state = "AttackC", impactTime = .55f });
            Set(husk, "_attacks", attacks.ToArray());
            Save(root, boss ? "Sarab" : "Husk");
        }

        private static GameObject Attach(Transform bone, string name, Mesh mesh, string mat, Vector3 pos, Quaternion rot, Vector3 size)
        {
            var go = Shape(bone, name, mesh, Mat(mat), Vector3.zero, Vector3.zero, Vector3.one);
            go.transform.SetPositionAndRotation(pos, rot);
            var l = bone.lossyScale; go.transform.localScale = new Vector3(size.x / l.x, size.y / l.y, size.z / l.z);
            return go;
        }

        private static void BuildPlayer()
        {
            var rigAsset = Asset<GameObject>(Rig); if (rigAsset == null) throw new Exception("XR rig prefab not found");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(rigAsset); go.name = "PlayerRig"; go.tag = "Player";
            Transform head = Deep(go.transform, "Main Camera"), left = Deep(go.transform, "Left Controller"), right = Deep(go.transform, "Right Controller"), loco = Deep(go.transform, "Locomotion");

            // The right stick is for turning and, later, aiming a leap: no teleport ray.
            foreach (var hand in new[] { left, right })
                foreach (var m in hand.GetComponents<MonoBehaviour>())
                {
                    if (m == null || m.GetType().Name != "ControllerInputActionManager") continue;
                    var so = new SerializedObject(m); var p = so.FindProperty("m_TeleportInteractor"); if (p != null) p.objectReferenceValue = null;
                    var smooth = so.FindProperty("m_SmoothMotionEnabled"); if (smooth != null) smooth.boolValue = hand == left;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == "Teleport Interactor") t.gameObject.SetActive(false);

            var stats = go.AddComponent<PlayerStats>(); Set(stats, "_tuning", Asset<PlayerTuning>(Root + "Data/PlayerTuning.asset"));
            var input = go.AddComponent<SoulInput>(); var rig = go.AddComponent<PlayerRig>(); var weapon = go.AddComponent<WeaponController>();
            var abilities = go.AddComponent<PlayerAbilities>(); var leap = go.AddComponent<PlayerLeap>(); var debug = go.AddComponent<DebugKeys>();
            rig.head = head; rig.leftHand = left; rig.rightHand = right; rig.stats = stats; rig.input = input; rig.weapon = weapon;
            rig.leftHaptics = left.GetComponentInChildren<HapticImpulsePlayer>(true); rig.rightHaptics = right.GetComponentInChildren<HapticImpulsePlayer>(true);

            var katana = MakeWeapon(right, "Katana", Blade("Mesh_Katana", .14f, 1f, .045f, .014f, .07f, 10), .16f, 1f, -.12f, .14f, .03f, true);
            var spear = MakeWeapon(right, "Spear", Blade("Mesh_SpearTip", 1.3f, 1.65f, .09f, .03f, 0f, 4), .7f, 1.65f, -.75f, 1.32f, .03f, false);
            spear[0].gameObject.SetActive(false);
            Set(weapon, "_rig", rig); Set(weapon, "_data", Asset<WeaponData>(Root + "Data/Weapon_Katana.asset")); Set(weapon, "_pivot", katana[0]);
            Set(weapon, "_bladeBase", katana[1]); Set(weapon, "_bladeTip", katana[2]); Set(weapon, "_trail", katana[2].GetComponent<TrailRenderer>()); Set(weapon, "_swingClip", Clip("Swing"));

            var overlay = Shape(head, "Eye overlay", Quad, Mat("MAT_EyeOverlay"), new Vector3(0, 0, .32f), Vector3.zero, new Vector3(1.6f, 1.6f, 1));
            overlay.GetComponent<Renderer>().enabled = false;
            var fader = go.AddComponent<ScreenFader>(); Set(fader, "_quad", overlay.GetComponent<Renderer>()); Set(fader, "_stats", stats);

            var ring = Shape(go.transform, "Blast ring", Ring("Mesh_BlastRing", .93f, 1f, 48), Mat("MAT_Soul"), Vector3.zero, Vector3.zero, Vector3.one); ring.SetActive(false);
            Set(abilities, "_rig", rig); Set(abilities, "_blastRing", ring.transform);
            Set(leap, "_rig", rig); Set(leap, "_body", go.GetComponent<CharacterController>()); Set(leap, "_locomotion", loco != null ? loco.gameObject : null); Set(leap, "_fader", fader);
            Set(debug, "_rig", rig); Set(debug, "_abilities", abilities);

            // Wrist display: three bars above the left controller, tilted toward the face.
            var hud = Child(left, "Wrist HUD", new Vector3(0, .07f, -.04f), new Vector3(55, 0, 0)); var w = hud.AddComponent<WristHud>();
            Shape(hud.transform, "Panel", Quad, Mat("MAT_Dark"), new Vector3(0, 0, .002f), Vector3.zero, new Vector3(.15f, .062f, 1));
            Transform Bar(string n, string mat, float y) { var f = Child(hud.transform, n, new Vector3(-.065f, y, 0)); Shape(f.transform, "Bar", Quad, Mat(mat), new Vector3(.065f, 0, 0), Vector3.zero, new Vector3(.13f, .012f, 1)); return f.transform; }
            Set(w, "_stats", stats); Set(w, "_health", Bar("Health", "MAT_Health", .018f)); Set(w, "_soul", Bar("Soul", "MAT_Soul", 0)); Set(w, "_boost", Bar("Boost", "MAT_White", -.018f));
            Shape(hud.transform, "Blast notch", Quad, Mat("MAT_White"), new Vector3(-.065f + .13f * .6f, 0, -.001f), Vector3.zero, new Vector3(.0015f, .016f, 1));
            Save(go, "PlayerRig");
        }

        // ------------------------------------------------------------ test arena

        private static GameObject Place(string prefab, Vector3 pos, float yaw = 0)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(prefab)); go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); return go;
        }

        private static Island.Spawn Enemy(int level, Vector3 local, float yaw = 180) => new Island.Spawn
        {
            prefab = Asset<GameObject>(Root + "Prefabs/" + (level == 5 && Asset<GameObject>(Root + "Prefabs/Sarab.prefab") != null ? "Sarab" : "Husk") + ".prefab").GetComponent<HuskController>(),
            data = Asset<EnemyData>(Root + "Data/Enemy_L" + level + ".asset"), localPosition = local, yaw = yaw
        };

        private static Island AddIsland(GameObject go, float radius, params Island.Spawn[] spawns)
        {
            var i = go.GetComponent<Island>(); if (i == null) i = go.AddComponent<Island>();
            Set(i, "_spawns", spawns); Set(i, "_radius", radius); Set(i, "_wispPrefab", Asset<GameObject>(Root + "Prefabs/SoulWisp.prefab").GetComponent<SoulWisp>());
            return i;
        }

        [MenuItem("Soul Seeker/Steps/7 Combat gym scene")]
        public static void BuildGym()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.None; sun.transform.rotation = Quaternion.Euler(48, -35, 0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.62f, .64f, .7f);
            RenderSettings.skybox = Asset<Material>("Assets/Materials/Skybox_Courtyard.mat"); RenderSettings.sun = sun;
            var floor = Place("Assets/Prefabs/Island_Large.prefab", Vector3.zero); floor.name = "Arena";
            var island = new GameObject("Island logic");
            AddIsland(island, 6f, Enemy(1, new Vector3(0, .1f, 5f)), Enemy(2, new Vector3(-2.5f, .1f, 5.5f)));
            Place(Root + "Prefabs/CombatFx.prefab", Vector3.zero);
            Place(Root + "Prefabs/PlayerRig.prefab", new Vector3(0, .05f, -3f));
            var sim = Place(Simulator, Vector3.zero); sim.tag = "EditorOnly";
            EditorSceneManager.SaveScene(scene, Root + "Scenes/90_CombatGym.unity");
        }
    }
}
