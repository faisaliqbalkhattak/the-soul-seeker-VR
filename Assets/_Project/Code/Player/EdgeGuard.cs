using UnityEngine;

namespace SoulSeeker
{
    /// Stops the player at an island's edge, whether they use the stick or really walk. Works for any island shape.
    [DefaultExecutionOrder(200)]
    public class EdgeGuard : MonoBehaviour
    {
        [SerializeField] private PlayerRig _rig;
        [SerializeField] private PlayerLeap _leap;
        [SerializeField] private CharacterController _body;
        [SerializeField] private float _margin = 0.35f;

        private Vector3 _safe;
        private bool _hasSafe;

        private void LateUpdate()
        {
            if (_leap != null && _leap.Leaping) { _hasSafe = false; return; }
            Vector3 feet = _rig.FeetPosition;
            if (!_hasSafe)
            {
                if (HasFloor(feet)) { _safe = feet; _hasSafe = true; }
                return;
            }
            Vector3 step = feet - _safe; step.y = 0f;
            if (step.sqrMagnitude < 1e-7f) return;
            if (HasFloor(feet) && HasFloor(feet + step.normalized * _margin)) { _safe = feet; return; }

            // Slide along the edge if one axis is still free, otherwise stay.
            Vector3 along = Slide(new Vector3(step.x, 0f, 0f)) ?? Slide(new Vector3(0f, 0f, step.z)) ?? Vector3.zero;
            Vector3 back = _safe + along - feet; back.y = 0f;
            if (_body != null && _body.enabled) _body.Move(back); else transform.position += back;
            _safe += along;
        }

        private Vector3? Slide(Vector3 step)
        {
            if (step.sqrMagnitude < 1e-7f) return null;
            return HasFloor(_safe + step) && HasFloor(_safe + step + step.normalized * _margin) ? step : (Vector3?)null;
        }

        private static bool HasFloor(Vector3 p) =>
            Physics.Raycast(new Vector3(p.x, p.y + 1f, p.z), Vector3.down, 2.4f, ~0, QueryTriggerInteraction.Ignore);
    }
}
