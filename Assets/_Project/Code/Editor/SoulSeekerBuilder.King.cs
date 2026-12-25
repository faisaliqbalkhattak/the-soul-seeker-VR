using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SoulSeeker.EditorTools
{
    public static partial class SoulSeekerBuilder
    {
        private const string KingArt = Root + "Art/King/";

        /// The king's body for the story scene. His model stays out of the shared repository, so this does nothing without it.
        [MenuItem("Soul Seeker/Steps/King")]
        public static void BuildKing()
        {
            if (AssetImporter.GetAtPath(KingArt + "King.fbx") == null) return;
            foreach (var file in new[] { "King.fbx", "King_Sword.fbx" })
            {
                var mi = (ModelImporter)AssetImporter.GetAtPath(KingArt + file);
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.animationType = file == "King.fbx" ? ModelImporterAnimationType.Human : ModelImporterAnimationType.None;
                if (file == "King.fbx") { mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.optimizeGameObjects = false; }
                mi.skinWeights = ModelImporterSkinWeights.Standard;       // four bones per vertex: there is only one of him
                mi.SaveAndReimport();
            }
            foreach (var path in AssetDatabase.FindAssets("t:Texture2D", new[] { KingArt.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.textureType = path.Contains("_normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.maxTextureSize = 1024; ti.SaveAndReimport();
            }
            var root = new GameObject("King");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(KingArt + "King.fbx"), root.transform);
            foreach (var s in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                s.sharedMaterials = s.sharedMaterials.Select(m => KingMaterial(m.name)).ToArray();
                s.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; s.quality = SkinQuality.Bone4; s.updateWhenOffscreen = false;
            }
            model.AddComponent<RobeFollow>();
            PrefabUtility.SaveAsPrefabAsset(root, Root + "Prefabs/King.prefab");
            Object.DestroyImmediate(root);
        }

        private static Material KingMaterial(string part)
        {
            var colour = part == "Fingers" ? new Color(.64f, .48f, .39f) : part == "Neck" ? new Color(.3f, .28f, .25f) : Color.white;
            var m = MakeMat("MAT_King_" + part, "Universal Render Pipeline/Simple Lit", colour);
            var t = Asset<Texture2D>(KingArt + $"T_King_{part}_baseColor.jpg"); var n = Asset<Texture2D>(KingArt + $"T_King_{part}_normal.png");
            m.SetTexture("_BaseMap", t); m.SetTexture("_BumpMap", n);
            if (n != null) m.EnableKeyword("_NORMALMAP");
            if (part is "Shirt" or "Pants" or "Hood") m.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);       // the inside of the robe shows when he moves
            return m;
        }
    }
}
