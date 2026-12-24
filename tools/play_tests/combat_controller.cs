// Play Mode, 90_CombatGym. Presses trigger and grip on a virtual right controller: combo, heavy, parry, Soul Blast.
// Results are in Logs/Editor.log as lines starting with CTRL.
var r = SoulSeeker.PlayerRig.Instance; if (r == null) return "no rig";
r.stats.GodMode = true;
var dev = UnityEngine.InputSystem.InputSystem.AddDevice("XRSimulatedController", "TestRightController");
UnityEngine.InputSystem.InputSystem.SetDeviceUsage(dev, UnityEngine.InputSystem.CommonUsages.RightHand);
bool trig = false, grip = false; var handPos = r.rightHand.localPosition; var handRot = r.rightHand.localRotation;
System.Action feed = () => {
    if (UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType != UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic) return;
    var st = new UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRSimulatedControllerState { trigger = trig ? 1f : 0f, grip = grip ? 1f : 0f, isTracked = true, trackingState = 3, devicePosition = handPos, deviceRotation = handRot };
    st = st.WithButton(UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.ControllerButton.TriggerButton, trig).WithButton(UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.ControllerButton.GripButton, grip);
    UnityEngine.InputSystem.LowLevel.InputState.Change(dev, st);
};
UnityEngine.InputSystem.InputSystem.onAfterUpdate += feed;
var i = UnityEngine.Object.FindAnyObjectByType<SoulSeeker.Island>();
SoulSeeker.HuskController E(int l) { foreach (var e in i.Enemies) if (e.Data.level == l) return e; return null; }
float Hp(SoulSeeker.HuskController h) => h.Health01 * h.Data.maxHealth;
void Keys(params UnityEngine.InputSystem.Key[] k) { trig = System.Array.IndexOf(k, UnityEngine.InputSystem.Key.T) >= 0; grip = System.Array.IndexOf(k, UnityEngine.InputSystem.Key.G) >= 0; }
void Put(SoulSeeker.HuskController h) {
    var c = h.GetComponent<CharacterController>(); c.enabled = false; var f = r.rightHand.forward; f.y = 0;
    h.transform.position = new Vector3(r.rightHand.position.x, 0.08f, r.rightHand.position.z) + f.normalized * 0.95f; c.enabled = true; Physics.SyncTransforms();
}
bool second = r.stats.Level == 99; int step = 0; float next = Time.time + 0.3f, start = Time.time, hp = 0; Vector3 pos = default; bool shot = false;
var T = UnityEngine.InputSystem.Key.T; var G = UnityEngine.InputSystem.Key.G; var RB = UnityEngine.InputSystem.Key.RightBracket;
UnityEditor.EditorApplication.CallbackFunction tick = null;
void End(string m) { Keys(); UnityEngine.InputSystem.InputSystem.onAfterUpdate -= feed; UnityEngine.InputSystem.InputSystem.RemoveDevice(dev); UnityEditor.EditorApplication.update -= tick; Debug.Log("CTRL " + m); }
tick = () => {
    if (!Application.isPlaying) { UnityEditor.EditorApplication.update -= tick; return; }
    if (Time.time - start > 38f) { End("timeout at step " + step); return; }
    if (Time.time < next) return;
    var l2 = E(2); var l1 = E(1);
    switch (step) {
        case 0: Keys(RB); next = Time.time + .15f; step++; break;
        case 1: Keys(); next = Time.time + .2f; step++; break;
        case 2: case 5: case 8: Put(l2); hp = Hp(l2); Keys(T); next = Time.time + .1f; step++; break;
        case 3: case 6: case 9: Keys(); next = Time.time + .34f; step++; break;
        case 4: case 7: case 10: Debug.Log("CTRL tap " + (step - 1) / 3 + " L2: " + hp.ToString("0.0") + " -> " + Hp(l2).ToString("0.0") + " " + l2.Current); step++; break;
        case 11: next = Time.time + 1.1f; step++; break;
        case 12: Put(l1); hp = Hp(l1); Keys(T); next = Time.time + .62f; step++; break;
        case 13: Keys(); next = Time.time + .45f; step++; break;
        case 14: Debug.Log("CTRL hold L1: " + hp.ToString("0.0") + " -> " + Hp(l1).ToString("0.0") + " " + l1.Current); i.SpawnWisp(r.rightHand.position + r.rightHand.forward * .15f); next = Time.time + .8f; step++; break;
        case 15: hp = r.stats.Soul; pos = l2.transform.position; if (l2.CanBeParried) { if (!shot) { shot = true; ScreenCapture.CaptureScreenshot((Application.dataPath + "/../docs/screenshots/T1_enemy_attack.png")); } Keys(G); next = Time.time + .12f; step++; } break;
        case 16: Keys(); Debug.Log("CTRL grip parry: L2 " + l2.Current + " soul " + hp + " -> " + r.stats.Soul + " boosted " + r.stats.Boosted); next = Time.time + 2.2f; step++; break;
        case 17: r.stats.AddSoul(100); hp = Hp(l2); pos = l2.transform.position; r.GetComponent<SoulSeeker.PlayerAbilities>().FireBlast(false); next = Time.time + .9f; step++; break;
        case 18: Debug.Log("CTRL blast (by code) L2: " + hp.ToString("0.0") + " -> " + Hp(l2).ToString("0.0") + " moved " + Vector3.Distance(pos, l2.transform.position).ToString("0.0") + " m " + l2.Current); End("done"); break;
    }
};
UnityEditor.EditorApplication.update += tick; return "started, level2 hp " + Hp(E(2));
