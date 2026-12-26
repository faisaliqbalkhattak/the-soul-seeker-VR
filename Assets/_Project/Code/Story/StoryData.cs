using System;
using UnityEngine;

namespace SoulSeeker
{
    /// Every subtitle of the opening story. Long lines are told in pages, and a page stays as long as it takes to read.
    [CreateAssetMenu(menuName = "Soul Seeker/Story")]
    public class StoryData : ScriptableObject
    {
        public enum Speaker { Thought, King, Morgat, Follower }

        [Serializable] public class Line { public Speaker speaker; [TextArea] public string[] pages; }
        [Serializable] public class Part { public string name; public Line[] lines; }

        public Part[] parts;
        [Tooltip("Reading speed in letters per second, and extra time for every page")] public float lettersPerSecond = 17f;
        public float pagePause = 0.7f, shortestPage = 2.4f;
        [Tooltip("Seconds of black between two scenes, for each half")] public float fade = 0.7f;
        [Tooltip("Seconds the trigger has to be held to skip the story")] public float skipHold = 1.2f;
        [Tooltip("Metres the scenery moves when the ground shakes. The floor under the player never moves")] public float shake = 0.05f;

        public float Seconds(string page) => Mathf.Max(shortestPage, pagePause + page.Length / lettersPerSecond);
        /// Seconds from the start of a line until one of its pages begins. A page past the last one gives the whole line.
        public float Before(Line line, int page) { float t = 0f; for (int i = 0; i < page && i < line.pages.Length; i++) t += Seconds(line.pages[i]); return t; }
        public float Length { get { float t = 0f; foreach (var p in parts) { t += fade * 2f; foreach (var l in p.lines) t += Before(l, l.pages.Length); } return t; } }
    }
}
