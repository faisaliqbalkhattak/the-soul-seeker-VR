using UnityEditor;
using UnityEngine;

namespace SoulSeeker.EditorTools
{
    /// The last arena, put together from the team's own pieces: a small gate island and Morgat's throne island under a dark sky.
    public static partial class SoulSeekerBuilder
    {
        private static Transform Piece(Transform parent, string prefab, Vector3 pos, float yaw = 0f, float scale = 1f, Vector3 tilt = default)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>("Assets/Prefabs/" + prefab + ".prefab"), parent);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(tilt); go.transform.localScale *= scale;
            return go.transform;
        }

        private static void BuildThroneScenery()
        {
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.15f; sun.color = new Color(.86f, .82f, 1f); sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(42, -28, 0);
            var sky = MakeMat("MAT_ThroneSky", "Custom/GradientSkybox", Color.white);
            var haze = new Color(.40f, .34f, .54f);
            sky.SetColor("_TopColor", new Color(.09f, .07f, .17f)); sky.SetColor("_HorizonColor", haze); sky.SetColor("_BottomColor", new Color(.17f, .13f, .27f));
            RenderSettings.skybox = sky; RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.56f, .52f, .74f); RenderSettings.ambientEquatorColor = new Color(.42f, .38f, .56f); RenderSettings.ambientGroundColor = new Color(.24f, .2f, .34f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = haze; RenderSettings.fogStartDistance = 26; RenderSettings.fogEndDistance = 105;

            var islands = new GameObject("Islands").transform;
            var gate = Child(islands, "Island_Gate").transform; Piece(gate, "Island_Small", Vector3.zero);
            Piece(gate, "Pillar_Broken", new Vector3(-3.4f, 0, 1.6f), 20); Piece(gate, "Pillar_Intact", new Vector3(3.4f, 0, 1.4f));

            var throne = Child(islands, "Island_Throne", new Vector3(0, 2.5f, 24)).transform; Piece(throne, "Island_Large", Vector3.zero);
            Piece(throne, "CagedSpirit_Shrine", new Vector3(0, 0, 6));
            Piece(throne, "CourtyardArch", new Vector3(0, 0, -5.4f));
            foreach (float side in new[] { -1f, 1f })
            {
                Piece(throne, "Pillar_Intact", new Vector3(6.6f * side, 0, -3.5f)); Piece(throne, "Pillar_Broken", new Vector3(7.4f * side, 0, .6f), 40 * side);
                Piece(throne, "Pillar_Intact", new Vector3(6.4f * side, 0, 4.4f)); Piece(throne, "RuneMonolith", new Vector3(3.9f * side, 0, 7.2f), -25 * side);
            }
            // Railings with gaps between them, so enemies can still be thrown off.
            for (int i = 0; i < 10; i++)
            {
                float a = -140f + i * 31.1f; var d = Quaternion.Euler(0, a + 180f, 0) * Vector3.back;
                if (d.z < -.75f) continue;
                Piece(throne, "GuardRail", d * 8.5f, a + 180f);
            }

            // Pieces of the palace, rebuilt wrong: towers hang upside down in the distance.
            var rocks = new GameObject("BackgroundRocks").transform; var random = new System.Random(7);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (int i = 0; i < 9; i++) { float a = i * 40f + R(-12, 12); Piece(rocks, i % 3 == 2 ? "CourtyardArch" : "Pillar_Intact", new Vector3(0, 0, 24) + Quaternion.Euler(0, a, 0) * Vector3.forward * R(28, 50) + Vector3.up * R(12, 26), R(0, 360), R(3.2f, 5.5f), new Vector3(180, 0, R(-9, 9))); }
            for (int i = 0; i < 12; i++) { float a = i * 30f + R(-10, 10); Piece(rocks, "FloatingRock", new Vector3(0, 0, 20) + Quaternion.Euler(0, a, 0) * Vector3.forward * R(24, 48) + Vector3.up * R(-9, 9), R(0, 360), R(.9f, 2.6f)); }
            foreach (var c in rocks.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);

            var pads = new GameObject("JumpPads").transform;
            Piece(pads, "JumpPad", new Vector3(0, 0, 3.7f)); Piece(pads, "JumpPad", new Vector3(0, 2.5f, 17f));

            var spawns = new GameObject("SpawnPoints").transform;
            Child(spawns, "PlayerSpawn", new Vector3(0, .1f, -3f)); Child(spawns, "GuardianSpawn", new Vector3(0, 2.6f, 26.2f), new Vector3(0, 180, 0));
        }
    }
}
