using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace SoulSeeker.EditorTools
{
    /// Generates data, animators, prefabs and scenes from code, so the project can be rebuilt
    /// in another Unity version: Soul Seeker > Build Everything.
    public static partial class SoulSeekerBuilder
    {
        public const string Root = "Assets/_Project/";
        private const string Ual1 = Root + "Art/Quaternius/UAL1.fbx";
        private const string Ual2 = Root + "Art/Quaternius/UAL2.fbx";
        private const string HuskBody = Root + "Art/Generated/Husk.fbx";       // made by tools/blender/make_husk.py
        private const string Kuero = Root + "Art/Kuero/Kuero.fbx";
        private const string Rig = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        private const string WomanBody = Root + "Art/Generated/Woman.fbx";     // made by tools/blender/make_woman.py
        private const string Simulator = "Assets/Samples/XR Interaction Toolkit/3.6.1/XR Interaction Simulator/XR Interaction Simulator.prefab";

        [MenuItem("Soul Seeker/Build Everything")]
        public static void BuildEverything()
        {
            ConfigureXR(); ImportSettings(); BuildMaterials(); BuildData(); BuildAnimator(); BuildPrefabs(); BuildPanels(); BuildGym(); BuildKing(); BuildStoryPeople(); BuildLevels(); BuildStory(); CheckEnemies();
            Debug.Log("Soul Seeker: build everything finished");
        }

        /// An enemy without its animation controller still walks and fights, but frozen in one pose. Easy to miss, so check.
        private static void CheckEnemies()
        {
            foreach (var n in new[] { "Husk", "Boss", "Sarab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/" + n + ".prefab");
                if (prefab == null) continue;       // Sarab is not in the repository
                var a = prefab.GetComponentInChildren<Animator>(true);
                if (a.runtimeAnimatorController == null || a.avatar == null || !a.avatar.isValid) throw new Exception(n + " has no working animation. Reimport Assets/_Project/Prefabs and build again.");
            }
        }

        // ------------------------------------------------------------ helpers

        private static void Set(object target, string field, object value)
        {
            for (var t = target.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (f == null) continue;
                f.SetValue(target, value);
                if (target is UnityEngine.Object o)
                {
                    EditorUtility.SetDirty(o);
                    if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
                }
                return;
            }
            throw new Exception($"{target.GetType().Name} has no field {field}");
        }

        private static T Asset<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);

        private static T CreateOrLoad<T>(string path) where T : ScriptableObject
        {
            var a = Asset<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static Transform Deep(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

        private static GameObject Child(Transform parent, string name, Vector3 pos = default, Vector3 euler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localEulerAngles = euler;
            return go;
        }

        private static GameObject Shape(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 euler, Vector3 scale)
        {
            var go = Child(parent, name, pos, euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private static Mesh Cube => Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        private static Mesh Cylinder => Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        private static Mesh Sphere => Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        private static Mesh Quad => Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        private static AudioClip Clip(string n) => Asset<AudioClip>(Root + "Audio/" + n + ".wav");
        private static Material Mat(string n) => Asset<Material>(Root + "Materials/" + n + ".mat");

        // ------------------------------------------------------------ XR and import

        [MenuItem("Soul Seeker/Steps/1 Configure XR")]
        public static void ConfigureXR()
        {
            PlayerSettings.runInBackground = true; // otherwise the view freezes when a headset menu takes focus
            PlayerSettings.productName = "The Soul Seeker"; PlayerSettings.companyName = "Soul Seeker Team";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.soulseekerteam.soulseeker");
            var general = AssetDatabase.LoadMainAssetAtPath("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            if (general != null) EditorBuildSettings.AddConfigObject("com.unity.xr.management.loader_settings", general, true);
            var openxr = AssetDatabase.LoadMainAssetAtPath("Assets/XR/Settings/OpenXR Package Settings.asset");
            if (openxr != null) EditorBuildSettings.AddConfigObject("com.unity.xr.openxr.settings4", openxr, true);
        }

        [MenuItem("Soul Seeker/Steps/2 Import settings")]
        public static void ImportSettings()
        {
            Humanoid(Ual1, null); Humanoid(Ual2, null); Humanoid(HuskBody, null); Humanoid(WomanBody, null);
            if (AssetImporter.GetAtPath(Kuero) != null)
            {
                Humanoid(Kuero, KueroBones());
                var n = (TextureImporter)AssetImporter.GetAtPath(Root + "Art/Kuero/T_Ninja_N.png");
                n.textureType = TextureImporterType.NormalMap; n.maxTextureSize = 1024; n.SaveAndReimport();
                var d = (TextureImporter)AssetImporter.GetAtPath(Root + "Art/Kuero/T_Ninja_D.png");
                d.maxTextureSize = 1024; d.SaveAndReimport();
            }
        }

        private static Dictionary<string, string> KueroBones()
        {
            var m = new Dictionary<string, string> { { "Hips", "Pelvis" }, { "Spine", "Spine_01" }, { "Chest", "Spine_02" }, { "UpperChest", "Spine_03" }, { "Neck", "Neck" }, { "Head", "Head" } };
            foreach (var (side, s) in new[] { ("Left", "L"), ("Right", "R") })
            {
                m[side + "UpperLeg"] = "Thigh_" + s; m[side + "LowerLeg"] = "Calf_" + s; m[side + "Foot"] = "Foot_" + s; m[side + "Toes"] = "Toe_" + s;
                m[side + "Shoulder"] = "Clavicle_" + s; m[side + "UpperArm"] = "UpperArm_" + s; m[side + "LowerArm"] = "Forearm_" + s; m[side + "Hand"] = "Hand_" + s;
            }
            return m.ToDictionary(k => k.Key, k => "b_MF_" + k.Value);
        }

        private static void Humanoid(string path, Dictionary<string, string> bones)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(path);
            if (mi == null) throw new Exception("Missing model " + path);
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.skinWeights = ModelImporterSkinWeights.Custom; mi.maxBonesPerVertex = 2;
            if (bones != null)
            {
                var go = Asset<GameObject>(path);
                var hd = mi.humanDescription;
                hd.human = bones.Select(b => new HumanBone { humanName = b.Key, boneName = b.Value, limit = new HumanLimit { useDefaultValues = true } }).ToArray();
                hd.skeleton = go.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray();
                mi.humanDescription = hd;
            }
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.takeName.Split('|').Last();
                c.loopTime = c.name.EndsWith("_Loop") || c.name == "Sword_Idle";
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
                c.rotationOffset = 180f; // the library is animated facing -Z
            }
            if (clips.Length > 0) mi.clipAnimations = clips;
            mi.SaveAndReimport();
        }

        // ------------------------------------------------------------ materials and data

        [MenuItem("Soul Seeker/Steps/3 Materials")]
        public static void BuildMaterials()
        {
            foreach (var (n, colour, gloss) in new[] { ("MAT_Husk", new Color(0.878f, 0.149f, 0.110f), .45f), ("MAT_HuskArmour", new Color(0.478f, 0.078f, 0.063f), .5f), ("MAT_HuskBlade", new Color(1f, 0.45f, 0.4f), .7f) })
            {
                var m = MakeMat(n, "Universal Render Pipeline/Simple Lit", colour);      // small highlights, so the facets glint like crystal
                m.SetColor("_SpecColor", new Color(1f, .72f, .68f)); m.SetFloat("_Smoothness", gloss); m.EnableKeyword("_SPECULAR_COLOR");
            }
            MakeMat("MAT_Metal", "Universal Render Pipeline/Simple Lit", new Color(0.86f, 0.89f, 0.93f));
            MakeMat("MAT_Grip", "Universal Render Pipeline/Simple Lit", new Color(0.13f, 0.14f, 0.2f));
            MakeMat("MAT_Soul", "Universal Render Pipeline/Unlit", new Color(0.247f, 0.722f, 1f));
            MakeMat("MAT_White", "Universal Render Pipeline/Unlit", Color.white);
            MakeMat("MAT_Dark", "Universal Render Pipeline/Unlit", new Color(0.08f, 0.09f, 0.12f));
            MakeMat("MAT_Health", "Universal Render Pipeline/Unlit", new Color(0.9f, 0.2f, 0.16f));
            MakeMat("MAT_Shard", "Universal Render Pipeline/Particles/Unlit", Color.white);
            var trail = MakeMat("MAT_Trail", "Universal Render Pipeline/Particles/Unlit", Color.white);
            trail.SetFloat("_Surface", 1f); trail.SetFloat("_ZWrite", 0f); trail.SetOverrideTag("RenderType", "Transparent"); trail.renderQueue = 3000;
            trail.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); trail.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            trail.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            MakeMat("MAT_Locked", "Universal Render Pipeline/Unlit", new Color(0.32f, 0.34f, 0.38f));
            MakeMat("MAT_EyeOverlay", "SoulSeeker/EyeOverlay", Color.white);
            MakeMat("MAT_SoulSphere", "SoulSeeker/SoulSphere", new Color(0.24f, 0.66f, 1f, 0.62f));
            MakeMat("MAT_Beacon", "SoulSeeker/Glow", new Color(0.247f, 0.722f, 1f, 0.55f));
            var blob = MakeMat("MAT_Blob", "SoulSeeker/Glow", new Color(0.05f, 0.07f, 0.15f, 0.5f));
            blob.SetFloat("_Disc", 1f); blob.SetFloat("_Blend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (Asset<Texture2D>(Root + "Art/Kuero/T_Ninja_D.png") != null)
            {
                var k = MakeMat("MAT_Kuero", "Universal Render Pipeline/Simple Lit", Color.white);
                k.SetTexture("_BaseMap", Asset<Texture2D>(Root + "Art/Kuero/T_Ninja_D.png"));
                k.SetTexture("_BumpMap", Asset<Texture2D>(Root + "Art/Kuero/T_Ninja_N.png"));
                k.EnableKeyword("_NORMALMAP");
            }
            AssetDatabase.SaveAssets();
        }

        private static Material MakeMat(string name, string shader, Color colour)
        {
            string path = Root + "Materials/" + name + ".mat";
            var m = Asset<Material>(path);
            var s = Shader.Find(shader);
            if (s == null) throw new Exception("Shader not found: " + shader);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s; m.enableInstancing = true;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static AttackMove Move(string name, float dmg, float up, float act, float rec, Vector3 ready, Vector3 end,
            HitKind kind = HitKind.Light, float knock = 0f, bool stagger = false, Vector3 readyPos = default, Vector3 endPos = default) =>
            new AttackMove { name = name, damage = dmg, windUp = up, active = act, recovery = rec, readyEuler = ready, endEuler = end, kind = kind, knockback = knock, stagger = stagger, readyPosition = readyPos, endPosition = endPos };

        [MenuItem("Soul Seeker/Steps/4 Data")]
        public static void BuildData()
        {
            var katana = CreateOrLoad<WeaponData>(Root + "Data/Weapon_Katana.asset");
            katana.displayName = "Katana"; katana.reach = 1f; katana.restEuler = new Vector3(-50, 0, 0);
            katana.lightCombo = new[]
            {
                Move("Right diagonal", 20, .08f, .15f, .20f, new Vector3(-60, 55, 0), new Vector3(35, -55, 0)),
                Move("Left diagonal", 20, .08f, .15f, .20f, new Vector3(-60, -55, 0), new Vector3(35, 55, 0)),
                Move("Overhead", 30, .08f, .15f, .20f, new Vector3(-105, 0, 0), new Vector3(45, 0, 0))
            };
            katana.heavy = Move("Rising slash", 45, .05f, .2f, .4f, new Vector3(55, 45, 0), new Vector3(-75, -35, 0), HitKind.Heavy, 0f, true);
            katana.counter = Move("Counter", 50, .1f, .22f, .3f, new Vector3(68, 28, 0), new Vector3(-78, -22, 0), HitKind.Counter, 3.5f, readyPos: new Vector3(.02f, -.3f, .05f), endPos: new Vector3(-.05f, .2f, .3f));
            katana.counterDistance = 1.3f; katana.guardPosition = new Vector3(0, .1f, .1f); katana.guardEuler = new Vector3(-12, -84, 0); katana.guardSupport = .62f;
            EditorUtility.SetDirty(katana);

            var spear = CreateOrLoad<WeaponData>(Root + "Data/Weapon_Spear.asset");
            spear.displayName = "Spear"; spear.reach = 2.2f; spear.restEuler = new Vector3(-20, 0, 0); spear.requiredPlayerLevel = 2;
            spear.loweredEuler = new Vector3(0, -80, 0);      // sideways: pointing it down would raise its back end
            spear.lightCombo = new[]
            {
                Move("Thrust", 28, .15f, .12f, .35f, Vector3.zero, Vector3.zero, readyPos: new Vector3(0, 0, -.35f), endPos: new Vector3(0, 0, .7f)),
                Move("Second thrust", 28, .15f, .12f, .35f, new Vector3(-6, 6, 0), Vector3.zero, readyPos: new Vector3(0, 0, -.35f), endPos: new Vector3(0, 0, .75f))
            };
            spear.heavy = Move("Sweep", 35, .05f, .25f, .5f, new Vector3(0, 75, 0), new Vector3(0, -75, 0), HitKind.Heavy, 2f);
            spear.counter = Move("Rising thrust", 50, .1f, .22f, .3f, new Vector3(48, 6, 0), new Vector3(-24, 0, 0), HitKind.Counter, 3.5f, readyPos: new Vector3(.02f, -.25f, -.4f), endPos: new Vector3(0, .1f, .45f));
            spear.counterDistance = 1.9f; spear.guardPosition = new Vector3(0, .1f, .1f); spear.guardEuler = new Vector3(-8, -84, 0); spear.guardSupport = .52f;
            EditorUtility.SetDirty(spear);

            // level, health, damage, speed, reaction, armour, scale, parry window
            var rows = new[]
            {
                (1, 60f, 10f, 2.5f, .80f, 0f, 1f, .50f), (2, 90f, 14f, 2.8f, .65f, .1f, 1.08f, .45f), (3, 130f, 18f, 3.1f, .50f, .2f, 1.16f, .42f),
                (4, 180f, 22f, 3.4f, .40f, .3f, 1.25f, .38f), (5, 400f, 28f, 3.6f, .30f, .35f, 1.35f, .35f)
            };
            foreach (var r in rows)
            {
                var e = CreateOrLoad<EnemyData>(Root + $"Data/Enemy_L{r.Item1}.asset");
                e.level = r.Item1; e.maxHealth = r.Item2; e.damage = r.Item3; e.runSpeed = r.Item4; e.reactionTime = r.Item5;
                e.armour = r.Item6; e.scale = r.Item7; e.parryWindow = r.Item8; e.isBoss = r.Item1 == 5; e.survivesBlast = r.Item1 >= 3; e.attackRange = r.Item1 == 5 ? 2.1f : 1.7f;
                EditorUtility.SetDirty(e);
            }

            var p = CreateOrLoad<PlayerTuning>(Root + "Data/PlayerTuning.asset");
            p.levels = new[]
            {
                new PlayerLevel { maxHealth = 100, damageMultiplier = 1f, boostDuration = 10, blastRadius = 5 },
                new PlayerLevel { maxHealth = 130, damageMultiplier = 1.25f, boostDuration = 12, blastRadius = 5 },
                new PlayerLevel { maxHealth = 160, damageMultiplier = 1.5f, boostDuration = 14, blastRadius = 6 }
            };
            EditorUtility.SetDirty(p);
            CreateOrLoad<ProgressData>(Root + "Data/Progress.asset");
            CreateOrLoad<ComfortSettings>(Root + "Data/Comfort.asset");
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------ animator

        private static AnimationClip Anim(string name)
        {
            foreach (var path in new[] { Ual1, Ual2 })
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (a is AnimationClip c && c.name == name) return c;
            throw new Exception("Clip not found: " + name);
        }

        [MenuItem("Soul Seeker/Steps/5 Animator")]
        public static void BuildAnimator()
        {
            string path = Root + "Animation/Husk.controller";
            // Refilled in place. Deleting it would leave prefabs that are already loaded with an empty link.
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(path);
            c.layers = new AnimatorControllerLayer[0]; c.parameters = new AnimatorControllerParameter[0];
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(path)) if (old != null && old != c) UnityEngine.Object.DestroyImmediate(old, true);
            c.AddLayer("Base Layer");
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter(new AnimatorControllerParameter { name = "ActionSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var sm = c.layers[0].stateMachine;

            var loco = c.CreateBlendTreeInController("Locomotion", out var tree);
            tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
            tree.AddChild(Anim("Sword_Idle"), 0f); tree.AddChild(Anim("Walk_Loop"), 1.1f);
            tree.AddChild(Anim("Jog_Fwd_Loop"), 2.5f); tree.AddChild(Anim("Sprint_Loop"), 4f);
            sm.defaultState = loco;

            AnimatorState State(string name, string clip, bool speed)
            {
                var s = sm.AddState(name); s.motion = Anim(clip);
                if (speed) { s.speedParameterActive = true; s.speedParameter = "ActionSpeed"; }
                return s;
            }
            void Next(AnimatorState a, AnimatorState b, float exit, float blend)
            {
                var t = a.AddTransition(b); t.hasExitTime = true; t.exitTime = exit; t.hasFixedDuration = true; t.duration = blend;
            }
            Next(State("AttackA", "Sword_Regular_A", true), State("AttackARec", "Sword_Regular_A_Rec", false), 1f, 0.02f);
            Next(State("AttackB", "Sword_Regular_B", true), State("AttackBRec", "Sword_Regular_B_Rec", false), 1f, 0.02f);
            Next(sm.states.First(s => s.state.name == "AttackARec").state, loco, 0.6f, 0.2f);
            Next(sm.states.First(s => s.state.name == "AttackBRec").state, loco, 0.6f, 0.2f);
            Next(State("AttackC", "Sword_Attack", true), loco, 0.9f, 0.2f);
            Next(State("Hit", "Hit_Chest", false), loco, 0.95f, 0.1f);
            State("Stagger", "Idle_Shield_Break", false);
            State("Block", "Sword_Block", false);
            State("Knockdown", "Hit_Knockback", false);
            State("Death", "Death01", false);
            AssetDatabase.SaveAssets();
        }
    }
}
