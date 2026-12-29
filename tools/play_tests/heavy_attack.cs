// Play Mode, 90_CombatGym, enemies alive. Holds the trigger with an enemy kept in reach. Result line starts with HEAVY.
var r = SoulSeeker.PlayerRig.Instance; if (r == null) return "no rig"; r.stats.GodMode = true;
var i = UnityEngine.Object.FindAnyObjectByType<SoulSeeker.Island>(); SoulSeeker.HuskController h = null; foreach (var e in i.Enemies) if (e.IsAlive) h = e; if (h == null) return "no enemy alive";
var dev = UnityEngine.InputSystem.InputSystem.AddDevice("XRSimulatedController", "TestRightController");
UnityEngine.InputSystem.InputSystem.SetDeviceUsage(dev, UnityEngine.InputSystem.CommonUsages.RightHand);
bool trig = false; var handPos = r.rightHand.localPosition; var handRot = r.rightHand.localRotation;
System.Action feed = () => {
    if (UnityEngine.InputSystem.LowLevel.InputState.currentUpdateType != UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic) return;
    var st = new UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRSimulatedControllerState { trigger = trig ? 1f : 0f, isTracked = true, trackingState = 3, devicePosition = handPos, deviceRotation = handRot };
    UnityEngine.InputSystem.LowLevel.InputState.Change(dev, st.WithButton(UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.ControllerButton.TriggerButton, trig));
};
UnityEngine.InputSystem.InputSystem.onAfterUpdate += feed;
float t0 = Time.time, hp0 = h.Health01 * h.Data.maxHealth; float pressed = -1f; string moves = "", last = "";
UnityEditor.EditorApplication.CallbackFunction tick = null;
tick = () => {
    float t = Application.isPlaying ? Time.time - t0 : 99f;
    if (t > 3f) { UnityEditor.EditorApplication.update -= tick; UnityEngine.InputSystem.InputSystem.onAfterUpdate -= feed; UnityEngine.InputSystem.InputSystem.RemoveDevice(dev); Debug.Log("HEAVY L" + h.Data.level + " " + hp0.ToString("0.0") + " -> " + (h.Health01 * h.Data.maxHealth).ToString("0.0") + " " + h.Current + " | pressed at " + pressed.ToString("0.00") + "s for 0.7 s | " + moves); return; }
    if (t > .3f && pressed < 0) pressed = t;
    trig = pressed >= 0 && t < pressed + .7f;
    var now = r.weapon.CurrentPhase + ":" + r.weapon.CurrentMoveName; if (now != last) { last = now; moves += t.ToString("0.00") + "s " + now + "  "; }
    if (h.IsAlive && h.Health01 * h.Data.maxHealth >= hp0) {
        var c = h.GetComponent<CharacterController>(); c.enabled = false; var f = r.rightHand.forward; f.y = 0;
        h.transform.position = new Vector3(r.rightHand.position.x, 0.08f, r.rightHand.position.z) + f.normalized * 0.95f; c.enabled = true; Physics.SyncTransforms();
    }
};
UnityEditor.EditorApplication.update += tick; return "started";
