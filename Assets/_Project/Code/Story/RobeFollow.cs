using UnityEngine;

namespace SoulSeeker
{
    /// Swings the king's robe with his legs and keeps the cloth and the scabbard off the floor.
    /// The animation library knows nothing about a robe, so its bones are placed here after the animation.
    [DefaultExecutionOrder(200)]
    public class RobeFollow : MonoBehaviour
    {
        [SerializeField, Tooltip("How much a panel follows a leg that moves away from it")] private float _drag = 0.2f;
        [SerializeField, Tooltip("Seconds the cloth needs to catch up")] private float _lag = 0.07f;
        [SerializeField, Tooltip("Metres kept between the cloth and the floor")] private float _clearance = 0.04f;
        [SerializeField] private float _scabbardLength = 0.8f;

        private class Panel
        {
            public Transform top, low, end, thigh, calf;
            public Quaternion topRest, lowRest, endRest, thighRest, calfRest;
            public bool front;
            public float length, side, upper, lower, sideNow, upperSpeed, lowerSpeed, sideSpeed;
        }

        private Transform _pelvis, _scabbard;
        private Quaternion _pelvisRest, _scabbardRest;
        private Panel[] _panels;

        private void Awake() => Capture();
        private void LateUpdate() => Apply(Time.deltaTime);

        /// Remembers the T-pose, so it has to run before the first animated frame.
        public void Capture()
        {
            _pelvis = Bone("pelvis"); _scabbard = Bone("scabbard");
            _pelvisRest = Local(_pelvis); _scabbardRest = Local(_scabbard);
            _panels = new Panel[4]; int n = 0;
            foreach (string s in new[] { "l", "r" })
                foreach (string f in new[] { "f", "b" })
                {
                    var p = new Panel { top = Bone($"robe_{f}{s}_01"), low = Bone($"robe_{f}{s}_02"), end = Bone($"robe_{f}{s}_03"), thigh = Bone("thigh_" + s), calf = Bone("calf_" + s), front = f == "f" };
                    p.topRest = Local(p.top); p.lowRest = Local(p.low); p.endRest = Local(p.end); p.thighRest = Local(p.thigh); p.calfRest = Local(p.calf);
                    p.length = Vector3.Dot(p.low.position - transform.position, transform.up) - 0.17f;      // the hem hangs 17 cm above the floor
                    _panels[n++] = p;
                }
        }

        public void Apply(float dt)
        {
            Quaternion body = transform.rotation * Local(_pelvis) * Quaternion.Inverse(_pelvisRest);        // how the hips turned since the T-pose
            bool upright = Vector3.Dot(body * Vector3.up, Vector3.up) > 0.6f;
            foreach (var p in _panels)
            {
                Vector3 thigh = Hang(body, p.thigh, p.thighRest), calf = Hang(body, p.calf, p.calfRest);
                float thighPitch = Pitch(thigh), calfPitch = Pitch(calf), side = Mathf.Asin(Mathf.Clamp(thigh.x, -1f, 1f)) * Mathf.Rad2Deg;
                float away = p.front ? Mathf.Max(thighPitch, thighPitch * _drag) : Mathf.Min(thighPitch, thighPitch * _drag);
                float lower = p.front ? Mathf.Max(calfPitch, Mathf.Min(away, 25f) * 0.5f) : Mathf.Min(calfPitch, away * 0.5f);
                if (!upright && p.front) { away = thighPitch; lower = calfPitch; }      // lying down, the cloth rests on the legs
                p.upper = Smooth(p.upper, away, ref p.upperSpeed, dt); p.sideNow = Smooth(p.sideNow, side, ref p.sideSpeed, dt);
                p.top.rotation = body * Turn(p.upper, p.sideNow) * p.topRest;
                if (upright) lower = OffFloor(p.low.position, p.length, lower);
                p.lower = Smooth(p.lower, lower, ref p.lowerSpeed, dt);
                p.low.rotation = body * Turn(p.lower, p.sideNow * 0.5f) * p.lowRest;
                p.end.rotation = body * Turn(p.lower, p.sideNow * 0.5f) * p.endRest;
            }
            float tilt = upright ? OffFloor(_scabbard.position, _scabbardLength, -13f) + 13f : 0f;            // it already leans back 13 degrees
            _scabbard.rotation = body * Turn(tilt, 0f) * _scabbardRest;
        }

        /// Folds something that hangs from a point backwards until its end clears the floor.
        private float OffFloor(Vector3 from, float length, float pitch)
        {
            float room = Vector3.Dot(from - transform.position, transform.up) - _clearance;
            if (room >= length * Mathf.Cos(pitch * Mathf.Deg2Rad)) return pitch;
            float fold = Mathf.Acos(Mathf.Clamp(room / length, 0f, 1f)) * Mathf.Rad2Deg;
            return pitch > 30f ? fold : -fold;
        }

        private Quaternion Local(Transform t) => Quaternion.Inverse(transform.rotation) * t.rotation;
        private Vector3 Hang(Quaternion body, Transform bone, Quaternion rest) => Quaternion.Inverse(body) * (bone.rotation * Quaternion.Inverse(rest)) * Vector3.down;
        private static float Pitch(Vector3 d) => Mathf.Atan2(d.z, -d.y) * Mathf.Rad2Deg;
        private static Quaternion Turn(float pitch, float side) => Quaternion.AngleAxis(-pitch, Vector3.right) * Quaternion.AngleAxis(side, Vector3.forward);
        private float Smooth(float now, float to, ref float speed, float dt) => dt <= 0f ? to : Mathf.SmoothDampAngle(now, to, ref speed, _lag, Mathf.Infinity, dt);

        private Transform Bone(string name)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            throw new System.Exception("The king has no bone " + name);
        }
    }
}
