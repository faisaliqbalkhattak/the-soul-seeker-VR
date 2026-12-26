using System;
using UnityEngine;

namespace SoulSeeker
{
    /// Every subtitle of the opening story and how long it stays.
    [CreateAssetMenu(menuName = "Soul Seeker/Story")]
    public class StoryData : ScriptableObject
    {
        public enum Speaker { Thought, King, Morgat, Follower }

        [Serializable] public class Line { public Speaker speaker; [TextArea] public string text; public float seconds = 4f; }
        [Serializable] public class Part { public string name; public Line[] lines; }

        public Part[] parts;
        [Tooltip("Seconds of black between two scenes, for each half")] public float fade = 0.7f;
        [Tooltip("Seconds the trigger has to be held to skip the story")] public float skipHold = 1.2f;
        [Tooltip("Metres the scenery moves when the ground shakes. The floor under the player never moves")] public float shake = 0.05f;

        public float Length { get { float t = 0f; foreach (var p in parts) { t += fade * 2f; foreach (var l in p.lines) t += l.seconds; } return t; } }
    }
}
