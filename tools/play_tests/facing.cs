// Edit Mode. Prints which way each enemy faces in every animation. 0 is forward; the sword stance is about 25.
var log = "";
foreach (var n in new[] { "Husk", "Sarab" }) {
    var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + n + ".prefab");
    var go = UnityEngine.Object.Instantiate(asset); go.hideFlags = HideFlags.DontSave; go.transform.SetPositionAndRotation(new Vector3(500, 0, 500), Quaternion.identity);
    var an = go.GetComponentInChildren<Animator>(); an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    string F() {
        Vector3 r = an.GetBoneTransform(HumanBodyBones.RightUpperLeg).position - an.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position; r.y = 0;
        var f = Vector3.Cross(r.normalized, Vector3.up); var foot = an.GetBoneTransform(HumanBodyBones.LeftToes) != null ? an.GetBoneTransform(HumanBodyBones.LeftToes).position - an.GetBoneTransform(HumanBodyBones.LeftFoot).position : Vector3.zero;
        return "yaw " + Vector3.SignedAngle(Vector3.forward, f, Vector3.up).ToString("0") + " toesZ " + foot.z.ToString("0.00");
    }
    log += n + " model rot " + an.transform.localEulerAngles + " bind: " + F();
    foreach (var s in new[] { "Locomotion", "AttackA", "AttackB", "AttackC", "Hit", "Stagger" }) { an.Rebind(); an.PlayInFixedTime(s, 0, 0.02f); an.Update(0.0001f); log += " | " + s + " " + F(); }
    log += "\n"; UnityEngine.Object.DestroyImmediate(go);
}
var imp = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath("Assets/_Project/Art/Quaternius/UAL1.fbx");
foreach (var c in imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations) if (c.name.EndsWith("Sword_Idle") || c.name.EndsWith("Sword_Attack")) log += c.name + " lockRot=" + c.lockRootRotation + " keepOri=" + c.keepOriginalOrientation + " offset=" + c.rotationOffset + " lockXZ=" + c.lockRootPositionXZ + " lockY=" + c.lockRootHeightY + "\n";
return log;
