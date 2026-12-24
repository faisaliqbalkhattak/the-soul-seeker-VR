using UnityEngine;

namespace SoulSeeker
{
    public class FaceCamera : MonoBehaviour
    {
        private void LateUpdate()
        {
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            Vector3 d = transform.position - rig.head.position; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
