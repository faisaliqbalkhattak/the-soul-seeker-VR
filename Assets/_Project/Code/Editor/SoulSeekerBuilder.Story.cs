using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SoulSeeker.EditorTools
{
    /// The opening story: its texts, its people, its five sets and the scene that also holds the start menu.
    public static partial class SoulSeekerBuilder
    {
        private const string StoryScene = "05_Story";

        private static StoryData StoryTexts()
        {
            var d = CreateOrLoad<StoryData>(Root + "Data/Story.asset");
            StoryData.Line L(StoryData.Speaker who, params string[] pages) => new StoryData.Line { speaker = who, pages = pages.Select(p => Wrap(p, 46)).ToArray() };
            StoryData.Part P(string n, params StoryData.Line[] l) => new StoryData.Part { name = n, lines = l };
            d.parts = new[]
            {
                P("War",
                    L(StoryData.Speaker.Thought, "The war had been going on for 3 long and arduous years."),
                    L(StoryData.Speaker.Thought, "We were defeated in the war, and were ambushed by the enemy.", "My father and mother were killed. I watched both of them die, while being held down."),
                    L(StoryData.Speaker.Thought, "My wife came to my aid, but she was also murdered right in front of me."),
                    L(StoryData.Speaker.Thought, "When I had lost all hope in that bloodshed, my brother broke into the throne room.", "Even in the face of despair, he persevered, fought and bled, taking out 3 enemies, before being held down.", "Then the enemy king came to me, and told me to see what happens to the people who disobey him.", "Then he began torturing my brother, and putting scars on his face. My brother screamed."),
                    L(StoryData.Speaker.Thought, "Hearing the scream, I felt a primal feeling surge inside of me.", "I grabbed my sword, my soul began to seep out of my body, filled with rage and revenge.", "I slashed my soul, ending the enemies and the war.")),
                P("Peace",
                    L(StoryData.Speaker.Thought, "That feeling, and that power, that feeling of revenge. They were not in my nature, they had no use in the times of peace,", "so I buried them with the memory of my wife, my parents and that torture.", "And focused on my responsibility, the kingdom. We built it together!"),
                    L(StoryData.Speaker.Morgat, "Brother, you must listen to me. Your power, that power, it ended the war and defeated the enemies.", "We must not conceal it. Use it, show the world, so that no one ever rises against us."),
                    L(StoryData.Speaker.King, "Brother, you must understand that we have no need of that power now.", "It defies these peaceful times, and that violence must not be brought again."),
                    L(StoryData.Speaker.Thought, "He didn't agree, and left. But I believed that he would come around to understand.")),
                P("Dungeon",
                    L(StoryData.Speaker.Follower, "My king! You must hear this. Your wife... we have found her body, she is still breathing.", "She calls for you, maybe you can finally save her."),
                    L(StoryData.Speaker.Thought, "Hearing those words, my soul screamed, and my body moved.", "The grave that I carried with me all this time, just the thought that it could all be a lie,", "that sweet thought moved my very existence."),
                    L(StoryData.Speaker.Thought, "I reached her lying body, looking at me. I reached out for her, touched her face,", "and began pouring my soul into her to give her life, to hear her words."),
                    L(StoryData.Speaker.Thought, "But she never spoke, and I couldn't stop my soul from going into her."),
                    L(StoryData.Speaker.King, "Morgat?? Brother?? What is happening?"),
                    L(StoryData.Speaker.Morgat, "My brother, know that I love you, but our views diverged.", "You got too used to this peace, just like father, and I can't let you ruin this gift.", "I did what needed to be done, you'll understand soon.")),
                P("Betrayal",
                    L(StoryData.Speaker.King, "You... You... brother, you tainted her memory, her grave, this lie.", "BROTHER, you want this power so much, I'll show you my true wrath, take it all, and DIE.", "Go to the grave from where you brought her back."),
                    L(StoryData.Speaker.Morgat, "Brother, at this rate you'll exhaust yourself, STOP.", "Damn, it's too much, the ritual won't hold all of it."),
                    L(StoryData.Speaker.Morgat, "Brother, you leave me no choice. What I am fighting for is bigger than us, brother, it is bigger than our family.", "I must divide your soul and cage those chunks, utilizing each of them separately.", "Goodbye, brother! May we meet in the afterlife."),
                    L(StoryData.Speaker.Thought, "The city, I can hear the rumbling. Looks like I unleashed the power again.", "These screams of my soul are tearing the city down."),
                    L(StoryData.Speaker.Thought, "I was never fit to be the king. Building lies around myself, and believing them.", "This is what I deserve.")),
                P("Last moment",
                    L(StoryData.Speaker.Thought, "So this is how it all goes down. What my life amounts to?"),
                    L(StoryData.Speaker.Thought, "Brother... Did you not remember the times we had? Did they not stop you from committing such actions?"),
                    L(StoryData.Speaker.Thought, "You tainted her memory, using her against me, making me hate her grave that I buried so deep."),
                    L(StoryData.Speaker.Thought, "These screams, the screams of my soul. Wait... THEY... THEY ARE NOT...", "THEY ARE THE SCREAMS OF THE PEOPLE OF THE KINGDOM.", "The ones that my father fought for, the ones my mother and wife gave their lives for,", "and the ones that my brother took the scars for."),
                    L(StoryData.Speaker.Thought, "All of that war, those deaths, those scars, and us building this kingdom,", "it was not for this moment, not for these screams. I won't allow it."),
                    L(StoryData.Speaker.Thought, "I was too self-obsessed. All of those moments and the past are nothing if they lead to this.", "I must not let it lead to this. I will fight, for the past and for the kingdom.")),
                P("Rise",
                    L(StoryData.Speaker.Thought, "My soul, some of it is coming back. I feel weak, but none of it matters, I will still fight."),
                    L(StoryData.Speaker.Thought, "For my people, for my past. You were right, all of this is bigger than us,", "so I must also do what needs to be done."),
                    L(StoryData.Speaker.Thought, "End this suffering, once and for all."))
            };
            EditorUtility.SetDirty(d); return d;
        }

        /// Breaks a text into lines of about the same length.
        private static string Wrap(string text, int most)
        {
            int rows = Mathf.CeilToInt(text.Length / (float)most); float aim = text.Length / (float)rows; var lines = new List<string> { "" };
            foreach (var word in text.Split(' '))
            {
                string now = lines[lines.Count - 1];
                if (now != "" && (now.Length + 1 + word.Length > most + 4 || lines.Count < rows && now.Length + word.Length / 2f > aim)) lines.Add(word);
                else lines[lines.Count - 1] = now == "" ? word : now + " " + word;
            }
            return string.Join("\n", lines);
        }

        // ------------------------------------------------------------ people

        private static Material StoryMat(string name, Color c) => MakeMat("MAT_Story_" + name, "Universal Render Pipeline/Simple Lit", c);

        /// A body that only acts: no weapon logic, no health.
        private static void MakeActor(string name, string modelPath, string material, bool blade, string cloth = null, float height = 1.8f, bool crown = false)
        {
            var root = new GameObject(name); var actor = root.AddComponent<StoryActor>();
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(modelPath), root.transform);
            var skins = model.GetComponentsInChildren<Renderer>(true); var b = skins[0].bounds; foreach (var s in skins) b.Encapsulate(s.bounds);
            if (modelPath != Kuero) model.transform.localScale *= height / Mathf.Max(.01f, b.size.y);
            foreach (var s in skins) { s.sharedMaterials = s.sharedMaterials.Select(m => Mat(cloth != null && m != null && m.name.StartsWith("Cloth") ? cloth : material)).ToArray(); s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var anim = model.GetComponent<Animator>(); if (anim == null) anim = model.AddComponent<Animator>();
            var rest = model.transform.localRotation;
            var across = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position; across.y = 0;
            model.transform.Rotate(0, -Vector3.SignedAngle(Vector3.forward, Vector3.Cross(across.normalized, Vector3.up), Vector3.up), 0, Space.World);
            if (blade) { var hand = anim.GetBoneTransform(HumanBodyBones.RightHand); Attach(hand, "Crystal blade", Asset<Mesh>(Root + "Art/Generated/Mesh_HuskBlade.asset"), "MAT_HuskBlade", hand.position + Vector3.right * .06f, Quaternion.LookRotation(Vector3.forward, Vector3.up), Vector3.one); }
            if (crown) { var head = anim.GetBoneTransform(HumanBodyBones.Head); Attach(head, "Crown", Asset<Mesh>(Root + "Art/Generated/Mesh_Crown.asset"), "MAT_Story_TyrantCrown", head.position + new Vector3(0, .2f, 0), Quaternion.identity, Vector3.one * 1.15f); }
            model.transform.localRotation = rest;
            Shape(root.transform, "Blob shadow", Quad, Mat("MAT_Blob"), new Vector3(0, .03f, 0), new Vector3(90, 0, 0), new Vector3(1.3f, 1.3f, 1));
            Set(actor, "_animator", anim);
            PrefabUtility.SaveAsPrefabAsset(root, Root + "Prefabs/" + name + ".prefab"); Object.DestroyImmediate(root);
        }

        /// The same cut crystal as the red enemies, in another colour.
        private static string Crystal(string name, Color colour)
        {
            var husk = Mat("MAT_Husk"); var m = MakeMat("MAT_Story_" + name, husk.shader.name, colour); m.CopyPropertiesFromMaterial(husk); m.SetColor("_BaseColor", colour);
            if (husk.HasProperty("_EmissionColor") && husk.IsKeywordEnabled("_EMISSION")) m.SetColor("_EmissionColor", colour * (husk.GetColor("_EmissionColor").maxColorComponent / Mathf.Max(.01f, colour.maxColorComponent)));
            EditorUtility.SetDirty(m); return m.name;
        }

        [MenuItem("Soul Seeker/Steps/9a Story people")]
        public static void BuildStoryPeople()
        {
            var husk = (ModelImporter)AssetImporter.GetAtPath(HuskBody);
            if (!husk.isReadable) { husk.isReadable = true; husk.SaveAndReimport(); }          // the soul slash cuts one in two while the game runs
            StoryMat("KingStandIn", new Color(.82f, .8f, .74f)); StoryMat("MorgatStandIn", new Color(.24f, .22f, .3f));
            MakeActor("Story_Soldier", HuskBody, "MAT_Husk", true); MakeActor("Story_KingStandIn", HuskBody, "MAT_Story_KingStandIn", false); MakeActor("Story_MorgatStandIn", HuskBody, "MAT_Story_MorgatStandIn", false);
            if (Asset<GameObject>(Kuero) != null) MakeActor("Story_Morgat", Kuero, "MAT_Kuero", false);
            MakeActor("Story_Beloved", WomanBody, Crystal("Beloved", new Color(1f, .5f, .7f)), false, Crystal("BelovedDress", new Color(.95f, .16f, .47f)), 1.72f);
            MakeActor("Story_Mother", WomanBody, Crystal("Mother", new Color(.62f, .84f, .62f)), false, Crystal("MotherDress", new Color(.12f, .55f, .33f)), 1.68f);
            Crystal("TyrantCrown", new Color(1f, .72f, .2f)); MakeActor("Story_EnemyKing", HuskBody, Crystal("Tyrant", new Color(.42f, .03f, .09f)), true, null, 2.05f, true);
            MakeActor("Story_Father", HuskBody, Crystal("Father", new Color(.93f, .64f, .16f)), false); MakeActor("Story_Follower", HuskBody, Crystal("Follower", new Color(.36f, .16f, .55f)), false);
        }

        // ------------------------------------------------------------ sets

        private class SetPlan { public string name; public Vector3 view; public Color top, horizon, bottom, floor, ambient, sun; public float fogStart, fogEnd, power, floorSize = 60f; public Vector3 sunAngle; }

        private static StoryDirector.Stage MakeStage(SetPlan p, Vector3 at, out Transform scenery)
        {
            var root = new GameObject("Set " + p.name).transform; root.position = at;
            var view = Child(root, "View", p.view).transform; scenery = Child(root, "Scenery").transform;
            var sky = MakeMat("MAT_StorySky_" + p.name, "Custom/GradientSkybox", Color.white); sky.SetColor("_TopColor", p.top); sky.SetColor("_HorizonColor", p.horizon); sky.SetColor("_BottomColor", p.bottom);
            if (p.floorSize > 0f) Shape(root, "Floor", Cylinder, StoryMat("Floor_" + p.name, p.floor), new Vector3(0, -.05f, 0), Vector3.zero, new Vector3(p.floorSize, .05f, p.floorSize));
            return new StoryDirector.Stage
            {
                root = root.gameObject, view = view, scenery = scenery, sky = sky, fog = p.horizon, fogStart = p.fogStart, fogEnd = p.fogEnd, sun = p.sun, sunPower = p.power, sunAngle = p.sunAngle,
                ambientSky = p.ambient * 1.15f, ambientEquator = p.ambient * .85f, ambientGround = p.ambient * .55f
            };
        }

        private static Mesh House() => new Parts().Box(new Vector3(0, 1.3f, 0), new Vector3(3f, 2.6f, 3.4f)).Box(new Vector3(0, 2.6f, 0), new Vector3(2.35f, 2.35f, 3.7f), new Vector3(0, 0, 45)).Save("Mesh_House");

        private static void Flame(Transform parent, Vector3 at, float width, float height, string mat) => Shape(parent, "Flame", Tube(), Mat(mat), at, Vector3.zero, new Vector3(width, height, width));

        /// The throne room: whole in the days of peace, broken and burning in the war.
        private static void Hall(Transform s, bool ruined)
        {
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                {
                    Piece(s, ruined && i == (side > 0 ? 1 : 2) ? "Pillar_Broken" : "Pillar_Intact", new Vector3(4.4f * side, 0, 1f + i * 3.6f), 0, 1.15f);
                    if (i < 3) { Shape(s, "Banner", Cube, StoryMat(i % 2 == 0 ? "BannerRed" : "BannerBlue", i % 2 == 0 ? new Color(.62f, .1f, .12f) : new Color(.16f, .3f, .55f)), new Vector3(4.6f * side, 2.05f, 2.8f + i * 3.6f), Vector3.zero, new Vector3(.04f, 2.2f, 1.1f)); }
                }
            Shape(s, "Carpet", Cube, StoryMat("Carpet", new Color(.5f, .09f, .11f)), new Vector3(0, .006f, 7f), Vector3.zero, new Vector3(2f, .012f, 15f));
            Shape(s, "Step", Cube, StoryMat("ThroneStone", new Color(.9f, .87f, .8f)), new Vector3(0, .12f, 12.4f), Vector3.zero, new Vector3(6f, .24f, 3f));
            foreach (float side in new[] { -1f, 1f }) Shape(s, "Throne", new Parts().Box(new Vector3(0, .28f, 0), new Vector3(.95f, .56f, .85f)).Box(new Vector3(0, 1.1f, .36f), new Vector3(.95f, 1.7f, .16f)).Box(new Vector3(-.42f, .68f, 0), new Vector3(.12f, .25f, .8f)).Box(new Vector3(.42f, .68f, 0), new Vector3(.12f, .25f, .8f)).Save("Mesh_Throne"), Mat("MAT_Story_ThroneStone"), new Vector3(1.05f * side, .24f, 12.6f), Vector3.zero, Vector3.one);
            Piece(s, "CourtyardArch", new Vector3(0, 0, 15.5f), 0, 1.4f);
        }

        private static StoryDirector.Stage[] MakeStages(StoryDirector director)
        {
            MakeMat("MAT_Story_Fire", "SoulSeeker/Glow", new Color(1f, .42f, .12f, .7f)); MakeMat("MAT_Story_Torch", "SoulSeeker/Glow", new Color(1f, .62f, .28f, .9f));
            var stone = StoryMat("DungeonStone", new Color(.3f, .29f, .36f)); var random = new System.Random(12); float R(float a, float b) => a + (float)random.NextDouble() * (b - a);

            var war = MakeStage(new SetPlan { name = "War", view = new Vector3(.4f, 0, -2.3f), top = new Color(.16f, .05f, .07f), horizon = new Color(.52f, .2f, .13f), bottom = new Color(.2f, .08f, .08f), floor = new Color(.36f, .24f, .2f), ambient = new Color(.5f, .38f, .36f), sun = new Color(1f, .66f, .45f), power = 1.15f, sunAngle = new Vector3(32, 28, 0), fogStart = 7, fogEnd = 38 }, new Vector3(0, 0, 0), out var s);
            Hall(s, true);
            foreach (var (n, x, z, yaw) in new[] { ("AshenTree_Twisted", -9f, 8.5f, 50f), ("AshenTree_Twisted", 10.5f, 9f, 210f), ("Pillar_Broken", -8f, 4f, 20f), ("Pillar_Broken", 8.5f, 13f, 130f) }) Piece(s, n, new Vector3(x, 0, z), yaw, 1.1f);
            for (int i = 0; i < 14; i++) Flame(s, new Vector3(R(5.6f, 12f) * (i % 2 == 0 ? 1 : -1), 0, R(4f, 20f)), R(.3f, .7f), R(1.4f, 3.4f), "MAT_Story_Fire");

            var palace = MakeStage(new SetPlan { name = "Palace", view = new Vector3(0, 0, -2.2f), top = new Color(.35f, .58f, .86f), horizon = new Color(.98f, .9f, .76f), bottom = new Color(.8f, .78f, .74f), floor = new Color(.84f, .8f, .72f), ambient = new Color(.62f, .62f, .66f), sun = new Color(1f, .95f, .84f), power = 1.1f, sunAngle = new Vector3(46, 32, 0), fogStart = 20, fogEnd = 90 }, new Vector3(300, 0, 0), out s);
            Hall(s, false);

            var dungeon = MakeStage(new SetPlan { name = "Dungeon", view = new Vector3(0, 0, -2.9f), top = new Color(.02f, .02f, .045f), horizon = new Color(.05f, .045f, .09f), bottom = new Color(.02f, .02f, .04f), floor = new Color(.25f, .24f, .3f), ambient = new Color(.46f, .43f, .56f), sun = new Color(.76f, .78f, 1f), power = .75f, sunAngle = new Vector3(62, -18, 0), fogStart = 7, fogEnd = 26, floorSize = 30 }, new Vector3(600, 0, 0), out s);
            Shape(s, "Back wall", Cube, stone, new Vector3(0, 2.6f, 7.2f), Vector3.zero, new Vector3(19f, 5.2f, .6f)); Shape(s, "Right wall", Cube, stone, new Vector3(6.6f, 2.6f, 1f), Vector3.zero, new Vector3(.6f, 5.2f, 13f));
            foreach (float z in new[] { -2.2f, 5.9f }) Shape(s, "Left wall", Cube, stone, new Vector3(-6f, 2.6f, z), Vector3.zero, new Vector3(.6f, 5.2f, z < 0 ? 5.6f : 5.2f));
            Shape(s, "Lintel", Cube, stone, new Vector3(-6f, 4f, 1.95f), Vector3.zero, new Vector3(.6f, 2.4f, 2.8f)); Shape(s, "Ceiling", Cube, stone, new Vector3(0, 5.4f, 2f), Vector3.zero, new Vector3(20f, .4f, 16f));
            foreach (float x in new[] { -3.6f, 0f, 3.6f })
            {
                Shape(s, "Column", Cylinder, stone, new Vector3(x, 2.6f, 6.4f), Vector3.zero, new Vector3(.75f, 2.6f, .75f));
                foreach (float o in new[] { 1.8f }) if (x < 3f) { Shape(s, "Bracket", Cube, Mat("MAT_Grip"), new Vector3(x + o, 1.75f, 6.75f), Vector3.zero, new Vector3(.09f, .5f, .2f)); Flame(s, new Vector3(x + o, 1.95f, 6.65f), .13f, .7f, "MAT_Story_Torch"); }
            }
            var sign = Shape(dungeon.root.transform, "Ritual sign", Quad, SignMat(), new Vector3(0, .012f, 1.45f), new Vector3(90, 0, 0), new Vector3(3.9f, 3.9f, 1)); Set(director, "_sign", sign.GetComponent<Renderer>());
            Set(director, "_anchor", Child(dungeon.root.transform, "Anchor", new Vector3(0, .05f, 1.45f)).transform);
            var orb = Shape(dungeon.root.transform, "Soul orb", Sphere, Mat("MAT_SoulSphere"), new Vector3(.1f, 2.6f, 2.8f), Vector3.zero, Vector3.one); Shape(orb.transform, "Core", Sphere, Mat("MAT_Soul"), Vector3.zero, Vector3.zero, Vector3.one * .45f); Set(director, "_orb", orb.transform);
            Set(director, "_cages", new[] { -2.6f, 0f, 2.6f }.Select(x => Piece(dungeon.root.transform, "CagedSpirit", new Vector3(x, x == 0 ? .9f : .6f, 4.6f))).ToArray());

            var city = MakeStage(new SetPlan { name = "City", view = new Vector3(0, 0, -2.4f), top = new Color(.12f, .1f, .24f), horizon = new Color(.55f, .46f, .62f), bottom = new Color(.24f, .2f, .34f), floor = new Color(.46f, .44f, .5f), ambient = new Color(.42f, .4f, .52f), sun = new Color(1f, .84f, .74f), power = .7f, sunAngle = new Vector3(38, 34, 0), fogStart = 22, fogEnd = 95, floorSize = 0 }, new Vector3(900, 0, 0), out s);
            var ground = Child(city.root.transform, "Ground").transform; Shape(ground, "Earth", Cylinder, StoryMat("Earth", new Color(.44f, .42f, .46f)), new Vector3(0, -.12f, 0), Vector3.zero, new Vector3(220, .05f, 220)); Set(director, "_ground", ground);
            Piece(city.root.transform, "Island_Medium", Vector3.zero);
            var rising = new List<StoryDirector.Rising>(); var wall = StoryMat("HouseWall", new Color(.78f, .74f, .68f));
            foreach (var (x, z, up, delay, size) in new[] { (-4.6f, 11.2f, 1.9f, .2f, 1), (8f, 16f, 6.5f, .7f, 1), (.8f, 25f, 9f, 0f, 2), (-19f, 24f, 11f, 1.2f, 1), (18f, 28f, 14f, .5f, 2), (-10f, 38f, 17f, .9f, 2), (12f, 44f, 20f, 1.5f, 1), (-28f, 40f, 15f, .3f, 1), (30f, 18f, 9f, 1.1f, 1) })
            {
                var piece = Child(s, "City piece", new Vector3(x, 0, z)).transform; Piece(piece, size == 2 ? "Island_Large" : "Island_Medium", Vector3.zero, R(0, 360));
                int homes = rising.Count == 0 ? 0 : size + 1; float turn = R(0, 360);
                for (int i = 0; i < homes; i++) Shape(piece, "House", House(), wall, Quaternion.Euler(0, turn + i * 360f / homes, 0) * Vector3.forward * (1.9f + size * .9f), new Vector3(0, R(0, 360), 0), Vector3.one * R(.75f, 1.05f));
                if (rising.Count == 0) { Piece(piece, "CourtyardArch", new Vector3(0, 0, 2.2f), -25); }
                else if (rising.Count % 2 == 0) Piece(piece, "Pillar_Intact", Vector3.zero, 0, 1.2f);
                rising.Add(new StoryDirector.Rising { piece = piece, by = new Vector3(R(-2, 2), up, R(0, 4)), delay = delay, tilt = rising.Count == 0 ? 0 : R(-7, 7) });
            }
            for (int i = 0; i < 14; i++) { var rock = Child(s, "Rock", Quaternion.Euler(0, R(-75, 75), 0) * Vector3.forward * R(8, 34) + Vector3.down * 2.6f).transform; Piece(rock, "FloatingRock", Vector3.zero, R(0, 360), R(.4f, 1.1f)); rising.Add(new StoryDirector.Rising { piece = rock, by = Vector3.up * R(5, 17), delay = R(0, 2.5f), tilt = R(-30, 30) }); }
            Set(director, "_rising", rising.ToArray());

            var mind = MakeStage(new SetPlan { name = "Mind", view = new Vector3(0, 0, -1.7f), top = new Color(.01f, .012f, .03f), horizon = new Color(.05f, .07f, .14f), bottom = new Color(.01f, .015f, .03f), floor = new Color(.1f, .12f, .19f), ambient = new Color(.6f, .64f, .8f), sun = new Color(.75f, .85f, 1f), power = 1.2f, sunAngle = new Vector3(58, 20, 0), fogStart = 4, fogEnd = 17, floorSize = 40 }, new Vector3(1200, 0, 0), out s);
            foreach (var st in new[] { war, palace, dungeon, city, mind }) foreach (var c in st.root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            return new[] { war, palace, dungeon, city, mind };
        }

        private static Material SignMat()
        {
            var m = MakeMat("MAT_Story_Sign", "Universal Render Pipeline/Particles/Unlit", new Color(.35f, .78f, 1f, 1f)); m.SetTexture("_BaseMap", Asset<Texture2D>(Root + "Art/Generated/T_RitualSign.png")); return Glowing(m);
        }

        private static Material Glowing(Material m)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); return m;
        }

        /// A crescent lying across +Z: the wave that leaves the sword.
        private static Mesh Crescent()
        {
            var v = new List<Vector3>(); var t = new List<int>(); const int n = 20;
            for (int i = 0; i <= n; i++) { float k = i / (float)n * 2f - 1f, a = k * 1.15f, w = .34f * (1f - k * k); v.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a) - .8f)); v.Add(new Vector3(Mathf.Sin(a) * (1f - w), 0, Mathf.Cos(a) * (1f - w * 1.3f) - .8f)); if (i < n) { int j = i * 2; t.AddRange(new[] { j, j + 2, j + 1, j + 1, j + 2, j + 3 }); } }
            return SaveMesh("Mesh_SoulSlash", v, t);
        }

        // ------------------------------------------------------------ the scene

        [MenuItem("Soul Seeker/Steps/9b Story scene")]
        public static void BuildStory()
        {
            var texts = StoryTexts(); string path = Root + "Scenes/" + StoryScene + ".unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Directional Light").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.None;
            RenderSettings.sun = sun; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            var story = new GameObject("Story").AddComponent<StoryDirector>(); var stages = MakeStages(story); var palace = stages[1];
            var fx = Place(Root + "Prefabs/CombatFx.prefab", Vector3.zero);

            var player = Place(Root + "Prefabs/PlayerRig.prefab", palace.view.position); var rig = player.GetComponent<PlayerRig>();
            // The player only watches: no weapon, no gauntlets, no walking. The pointer stays for the menu.
            foreach (var b in new Behaviour[] { rig.weapon, rig.weapons, rig.abilities, rig.blast, player.GetComponent<EdgeGuard>(), player.GetComponent<GuardHand>(), player.GetComponent<BoostGlow>(), player.GetComponent<Footsteps>(), player.GetComponent<LifeTimer>(), player.GetComponent<DebugKeys>() }) b.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            foreach (var n in new[] { "Locomotion", "Wrist HUD" }) Deep(player.transform, n).gameObject.SetActive(false);
            foreach (var hand in new[] { rig.leftHand, rig.rightHand })
            {
                hand.Find("Hand").gameObject.SetActive(false);
                hand.GetComponent<UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets.ControllerInputActionManager>().enabled = false;     // it would switch the toolkit's own ray on
            }

            var panels = Place(Root + "Prefabs/Panels.prefab", Vector3.zero);
            Set(panels.GetComponentInChildren<MenuPanel>(true), "_waitForBegin", new Behaviour[] { story });

            var words = new GameObject("Subtitles").AddComponent<StorySubtitles>(); var panel = Child(words.transform, "Panel").transform;
            var back = Shape(panel, "Back", Quad, Mat("MAT_Dark"), new Vector3(0, 0, .01f), Vector3.zero, new Vector3(1.36f, .27f, 1));
            Set(words, "_panel", panel); Set(words, "_back", back); Set(words, "_speaker", Label(panel, "Speaker", "", new Vector3(0, .16f, 0), .036f)); Set(words, "_text", Label(panel, "Text", "", Vector3.zero, .046f));
            Set(words, "_skip", Label(panel, "Skip", "Hold the trigger to skip", new Vector3(0, -.165f, 0), .024f, new Color(.8f, .85f, .92f)));
            var bar = Child(panel, "Skip bar", new Vector3(-.2f, -.19f, 0)); Shape(bar.transform, "Bar", Quad, Mat("MAT_Soul"), new Vector3(.2f, 0, 0), Vector3.zero, new Vector3(.4f, .008f, 1)); Set(words, "_skipBar", bar.transform);
            Set(words, "_thought", new Color(.72f, .9f, 1f)); Set(words, "_king", new Color(.35f, .78f, 1f)); Set(words, "_morgat", new Color(1f, .42f, .36f)); Set(words, "_follower", new Color(.78f, .6f, 1f));

            var souls = Child(story.transform, "Souls").AddComponent<SoulFlow>(); Set(souls, "_system", Particles(souls.transform, "Pieces", 1f, 0f));
            var slash = Shape(story.transform, "Soul slash", Crescent(), Glowing(MakeMat("MAT_Story_Slash", "Universal Render Pipeline/Particles/Unlit", new Color(.3f, .75f, 1f, 1f))), Vector3.zero, Vector3.zero, Vector3.one);
            var glow = Child(story.transform, "Glow").AddComponent<Light>(); glow.type = LightType.Point; glow.range = 9f; glow.shadows = LightShadows.None; glow.enabled = false;
            var ghost = MakeMat("MAT_Story_Ghost", "SoulSeeker/SoulSphere", new Color(.45f, .78f, 1f, .6f));

            AudioSource Source(string n, string clip, float volume) { var a = Child(story.transform, n).AddComponent<AudioSource>(); a.playOnAwake = clip != null; a.loop = clip != null; a.volume = volume; if (clip != null) a.clip = Clip(clip); return a; }
            Set(story, "_song", Source("Song", "Music_Story", .34f)); Set(story, "_drums", Source("Drums", "Music_Fight", 0)); Set(story, "_rumble", Source("Rumble", "Rumble", 0)); Set(story, "_voice", Source("Sounds", null, .55f));
            foreach (var (field, clip) in new[] { ("_blast", "Blast"), ("_shatter", "Shatter"), ("_swing", "Swing"), ("_heartbeat", "Heartbeat"), ("_charge", "SoulCharge"), ("_voices", "Voices"), ("_clear", "Clear"), ("_wisp", "Wisp"), ("_step", "Step"), ("_hurt", "Hurt") }) Set(story, field, Clip(clip));

            StoryActor Actor(string n) { var p = Asset<GameObject>(Root + "Prefabs/" + n + ".prefab"); return p != null ? p.GetComponent<StoryActor>() : null; }
            Set(story, "_king", Actor("King")); Set(story, "_kingStandIn", Actor("Story_KingStandIn")); Set(story, "_morgat", Actor("Story_Morgat")); Set(story, "_morgatStandIn", Actor("Story_MorgatStandIn")); Set(story, "_soldier", Actor("Story_Soldier"));
            foreach (var who in new[] { "Beloved", "Mother", "Father", "Follower" }) Set(story, "_" + who.ToLowerInvariant(), Actor("Story_" + who));
            Set(story, "_enemyKing", Actor("Story_EnemyKing"));
            Set(story, "_ghost", ghost); Set(story, "_souls", souls); Set(story, "_slash", slash.transform); Set(story, "_glow", glow); Set(story, "_sun", sun); Set(story, "_stages", stages);
            Set(story, "_data", texts); Set(story, "_nextScene", "10_Level1"); Set(story, "_rig", rig); Set(story, "_fader", player.GetComponent<ScreenFader>()); Set(story, "_subtitles", words);

            var clips = new[] { Ual1, Ual2 }.SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).GroupBy(c => c.name).ToDictionary(g => g.Key, g => g.First());
            var used = new[] { "Idle_Loop", "Idle_Talking_Loop", "Idle_FoldArms_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Sword_Idle", "Sword_Attack", "Sword_Block", "Sword_Regular_Combo", "Hit_Chest", "Fixing_Kneeling", "Crouch_Idle_Loop", "Death01", "LayToIdle", "PickUp_Table", "Spell_Simple_Idle_Loop", "Spell_Simple_Shoot", "Idle_Shield_Loop" };
            Set(story, "_motions", used.Select(n => new StoryDirector.Motion { name = n, clip = clips[n] }).ToArray());
            foreach (var st in stages) st.root.SetActive(st == palace);
            RenderSettings.skybox = palace.sky; RenderSettings.fogColor = palace.fog;
            var sim = Place(Simulator, Vector3.zero); sim.tag = "EditorOnly";
            EditorSceneManager.SaveScene(scene, path);
            var list = EditorBuildSettings.scenes.Where(k => k.path != path).ToList(); list.Insert(0, new EditorBuildSettingsScene(path, true)); EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets(); Debug.Log($"Soul Seeker: story built, {texts.Length:0} seconds");
        }
    }
}
