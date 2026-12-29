// Edit Mode. Renders Husk and Sarab in each animation to docs/screenshots/T1_animation_sheet.png.
var root = new GameObject("__sheet"); root.hideFlags = HideFlags.DontSave; root.transform.position = new Vector3(500, 0, 500);
int W = 300, H = 380;
string[] states = { "Locomotion", "AttackA", "AttackA", "AttackB", "AttackC", "Hit", "Stagger" };
float[] times = { 0.5f, 0.05f, 0.3f, 0.3f, 0.55f, 0.15f, 0.6f };
var sheet = new Texture2D(W * states.Length, H * 2, TextureFormat.RGB24, false);
var rt = new RenderTexture(W, H, 24);
var camGo = new GameObject("cam"); camGo.transform.SetParent(root.transform, false);
var cam = camGo.AddComponent<Camera>(); cam.targetTexture = rt; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.75f, .8f, .88f);
cam.fieldOfView = 40; cam.nearClipPlane = .05f; cam.farClipPlane = 30f; cam.enabled = false;
camGo.transform.position = root.transform.position + new Vector3(1.3f, 1.5f, 3.1f); camGo.transform.LookAt(root.transform.position + Vector3.up);
string[] names = { "Husk", "Sarab" }; var log = "";
for (int p = 0; p < 2; p++) {
    var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + names[p] + ".prefab");
    if (asset == null) { log += names[p] + " missing; "; continue; }
    var go = UnityEngine.Object.Instantiate(asset, root.transform); go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
    foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.forceMatrixRecalculationPerRender = true;
    var an = go.GetComponentInChildren<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    for (int i = 0; i < states.Length; i++) {
        an.Rebind(); an.PlayInFixedTime(states[i], 0, times[i]); an.Update(0.0001f); cam.Render();
        RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), i * W, (1 - p) * H); RenderTexture.active = null;
    }
    log += names[p] + " human=" + an.isHuman + " avatarValid=" + an.avatar.isValid + " hips y=" + (an.GetBoneTransform(HumanBodyBones.Hips).position.y).ToString("0.00") + " feet y=" + an.GetBoneTransform(HumanBodyBones.LeftFoot).position.y.ToString("0.00") + "; ";
    UnityEngine.Object.DestroyImmediate(go);
}
sheet.Apply(); System.IO.File.WriteAllBytes((Application.dataPath + "/../docs/screenshots/T1_animation_sheet.png"), sheet.EncodeToPNG());
cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(root); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(sheet);
return log;
