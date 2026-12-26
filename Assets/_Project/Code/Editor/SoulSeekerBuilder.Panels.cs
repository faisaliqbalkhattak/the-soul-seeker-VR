using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SoulSeeker.EditorTools
{
    /// The floating panels: start and pause menu, weapon choice, ending.
    public static partial class SoulSeekerBuilder
    {
        private static TextMesh Label(Transform parent, string name, string text, Vector3 pos, float height, Color? colour = null)
        {
            var t = Child(parent, name, pos).AddComponent<TextMesh>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.GetComponent<MeshRenderer>().sharedMaterial = t.font.material;
            t.fontSize = 80; t.characterSize = height / 8f; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center;
            t.color = colour ?? Color.white; t.text = text;
            return t;
        }

        private static PanelButton MakeButton(Transform parent, string text, Vector3 pos, Vector2 size, float labelY = 0f)
        {
            var go = Child(parent, text, pos);
            var area = go.AddComponent<BoxCollider>(); area.size = new Vector3(size.x, size.y, .02f); area.isTrigger = true;
            var back = Shape(go.transform, "Back", Quad, Mat("MAT_Dark"), new Vector3(0, 0, .006f), Vector3.zero, new Vector3(size.x, size.y, 1));
            var b = go.AddComponent<PanelButton>();
            Set(b, "_area", area); Set(b, "_back", back.GetComponent<Renderer>()); Set(b, "_label", Label(go.transform, "Label", text, new Vector3(0, labelY, -.002f), .042f));
            Set(b, "_normal", new Color(.17f, .2f, .28f)); Set(b, "_hover", new Color(.15f, .5f, .75f)); Set(b, "_lockedColour", new Color(.11f, .12f, .15f));
            return b;
        }

        private static T MakePanel<T>(Transform root, string name, Vector2 size, out Transform content) where T : FloatingPanel
        {
            var go = Child(root, name); content = Child(go.transform, "Content").transform;
            Shape(content, "Back", Quad, Mat("MAT_Dark"), new Vector3(0, 0, .02f), Vector3.zero, new Vector3(size.x, size.y, 1));
            Shape(content, "Edge", Quad, Mat("MAT_Soul"), new Vector3(0, size.y / 2 + .004f, .018f), Vector3.zero, new Vector3(size.x, .008f, 1));
            var p = go.AddComponent<T>(); Set(p, "_content", content.gameObject);
            return p;
        }

        [MenuItem("Soul Seeker/Steps/7 Panels")]
        public static void BuildPanels()
        {
            var root = new GameObject("Panels");
            var progress = Asset<ProgressData>(Root + "Data/Progress.asset"); var soul = Mat("MAT_Soul").GetColor("_BaseColor");
            var wide = new Vector2(.62f, .105f);

            var menu = MakePanel<MenuPanel>(root.transform, "Menu", new Vector2(1.05f, .78f), out var c);
            var title = Label(c, "Title", "THE SOUL SEEKER", new Vector3(0, .29f, 0), .085f); var line = Label(c, "Line", "", new Vector3(0, .205f, 0), .036f, soul);
            var main = Child(c, "Main").transform; var comfort = Child(c, "Comfort").transform;
            PanelButton begin = MakeButton(main, "Begin", new Vector3(0, .09f, 0), wide), more = MakeButton(main, "Comfort", new Vector3(0, -.045f, 0), wide), quit = MakeButton(main, "Quit", new Vector3(0, -.18f, 0), wide);
            PanelButton turn = MakeButton(comfort, "Turning", new Vector3(0, .115f, 0), wide), vignette = MakeButton(comfort, "Vignette", new Vector3(0, -.005f, 0), wide),
                height = MakeButton(comfort, "Height", new Vector3(0, -.125f, 0), wide), back = MakeButton(comfort, "Back", new Vector3(0, -.27f, 0), new Vector2(.3f, .1f));
            Set(menu, "_buttons", new[] { begin, more, quit, turn, vignette, height, back });
            Set(menu, "_progress", progress); Set(menu, "_settings", Asset<ComfortSettings>(Root + "Data/Comfort.asset")); Set(menu, "_title", title); Set(menu, "_line", line);
            Set(menu, "_main", main.gameObject); Set(menu, "_comfort", comfort.gameObject);
            Set(menu, "_first", begin); Set(menu, "_second", more); Set(menu, "_third", quit); Set(menu, "_turn", turn); Set(menu, "_vignette", vignette); Set(menu, "_height", height); Set(menu, "_back", back);
            Set(menu, "_firstScene", StoryScene); Set(menu, "_waitForBegin", new Behaviour[0]);

            var weapons = MakePanel<WeaponPanel>(root.transform, "Weapons", new Vector2(1.2f, .82f), out c);
            Label(c, "Title", "Choose your weapon", new Vector3(0, .35f, 0), .055f);
            var rig = Asset<GameObject>(Root + "Prefabs/PlayerRig.prefab").transform; var cards = new List<WeaponPanel.Card>();
            foreach (var (weapon, x) in new[] { ("Katana", -.29f), ("Spear", .29f) })
            {
                var button = MakeButton(c, weapon, new Vector3(x, -.04f, 0), new Vector2(.54f, .66f), -.22f);
                var source = Deep(rig, weapon); float from = 0, to = 0;
                var model = Child(button.transform, "Model", new Vector3(0, .08f, -.12f), new Vector3(-90, 0, 0)).transform; var inner = Child(model, "Parts").transform;
                var parts = new List<Renderer>();
                foreach (var f in source.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.transform.parent != source) continue;      // the fist stays behind
                    var copy = Shape(inner, f.name, f.sharedMesh, f.GetComponent<Renderer>().sharedMaterial, f.transform.localPosition, f.transform.localEulerAngles, f.transform.localScale);
                    parts.Add(copy.GetComponent<Renderer>());
                    float reach = f.name == "Blade" ? 0 : f.transform.localScale.y;
                    from = Mathf.Min(from, f.transform.localPosition.z - reach); to = Mathf.Max(to, f.name == "Blade" ? f.sharedMesh.bounds.max.z : 0);
                }
                float size = .4f / (to - from); inner.localScale = Vector3.one * size; inner.localPosition = new Vector3(0, 0, -(from + to) / 2 * size);
                cards.Add(new WeaponPanel.Card { button = button, model = model, parts = parts.ToArray() });
            }
            Set(weapons, "_cards", cards.ToArray()); Set(weapons, "_buttons", cards.Select(k => k.button).ToArray()); Set(weapons, "_silhouette", Mat("MAT_Locked"));

            var end = MakePanel<EndPanel>(root.transform, "Ending", new Vector2(1.15f, .78f), out c);
            Label(c, "Title", "Your soul is whole", new Vector3(0, .29f, 0), .08f); Label(c, "Names", "Made by Abdul Hadi, Faisal and Hassan", new Vector3(0, -.255f, 0), .034f, soul);
            Label(c, "Credits", "Boss: Kuero by Diddy_Blud_117 on Sketchfab, CC BY 4.0, changed\nKing: \"Assassins Creed Altair\" by milo.melton on Sketchfab, CC BY 4.0, changed\nAnimations and Husk body: Quaternius, CC0", new Vector3(0, -.332f, 0), .02f);
            Label(c, "Story", "Colour came back to Asmaan that morning.\nThe Husks woke, one by one, and looked at their hands.\nI did not tell them what those hands had done.\nA king carries that alone.", new Vector3(0, .075f, 0), .034f);
            var score = Label(c, "Score", "", new Vector3(0, -.075f, 0), .046f); var again = MakeButton(c, "Return to start", new Vector3(0, -.165f, 0), wide);
            Set(end, "_buttons", new[] { again }); Set(end, "_again", again); Set(end, "_score", score); Set(end, "_progress", progress); Set(end, "_firstScene", StoryScene);
            Save(root, "Panels");
        }
    }
}
