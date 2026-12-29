using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SoulSeeker
{
    /// A person in the story. Plays clips straight from the animation library, without a controller, and walks where he is told.
    public class StoryActor : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField, Tooltip("Only the king: the sword in his hand and the one in the scabbard")] private Transform _sword;
        [SerializeField] private GameObject _sheathed;
        [SerializeField] private float _turnSpeed = 420f;

        private PlayableGraph _graph;
        private AnimationMixerPlayable _mixer;
        private AnimationClipPlayable _now, _before;
        private float _fade, _fadeTime, _stopAt;
        private Quaternion _grip;
        private Transform _hand;
        private bool _planted;

        public Vector3 Chest => Bone(HumanBodyBones.Chest).position;
        public Transform Bone(HumanBodyBones bone) => _animator.GetBoneTransform(bone);

        private void Awake()
        {
            _graph = PlayableGraph.Create(name);
            _mixer = AnimationMixerPlayable.Create(_graph, 2);
            AnimationPlayableOutput.Create(_graph, "Body", _animator).SetSourcePlayable(_mixer);
            _animator.applyRootMotion = false; _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _hand = Bone(HumanBodyBones.RightHand);
            if (_sword != null) { _grip = _sword.localRotation; Draw(false); }
            _graph.Play();
        }

        private void OnDestroy() { if (_graph.IsValid()) _graph.Destroy(); }
        private void OnEnable() { if (_graph.IsValid()) _graph.Play(); }

        /// Starts a clip and blends over from the last one. Clips that do not loop hold their last frame, or stop at a moment given.
        public void Play(AnimationClip clip, float fade = 0.25f, float speed = 1f, float from = 0f, float stopAt = float.MaxValue)
        {
            _stopAt = stopAt;
            if (_before.IsValid()) { _graph.Disconnect(_mixer, 1); _before.Destroy(); }
            if (_now.IsValid()) { _graph.Disconnect(_mixer, 0); _before = _now; _graph.Connect(_before, 0, _mixer, 1); }
            _now = AnimationClipPlayable.Create(_graph, clip);
            _now.SetApplyFootIK(false); _now.SetTime(from); _now.SetSpeed(speed);
            _graph.Connect(_now, 0, _mixer, 0);
            _fadeTime = _before.IsValid() ? fade : 0f; _fade = 0f;
            Blend();
        }

        private void Blend()
        {
            float k = _fadeTime <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, _fade / _fadeTime);
            _mixer.SetInputWeight(0, k); _mixer.SetInputWeight(1, _before.IsValid() ? 1f - k : 0f);
        }

        private void Update() { if (_now.IsValid()) { _fade += Time.deltaTime; Blend(); if (_now.GetTime() >= _stopAt) _now.SetSpeed(0); } }

        private void LateUpdate()
        {
            if (!_planted) return;
            _sword.rotation = Quaternion.LookRotation(transform.right, Vector3.down);     // blade straight into the ground, under his hand
        }

        /// Takes the sword out of the scabbard, or puts it back.
        public void Draw(bool drawn, bool planted = false)
        {
            if (_sword == null) return;
            _planted = drawn && planted;
            _sword.gameObject.SetActive(drawn); _sword.localRotation = _grip;
            if (_sheathed != null) _sheathed.SetActive(!drawn);
        }

        public void At(Vector3 local, float yaw) { StopAllCoroutines(); transform.localPosition = local; transform.localRotation = Quaternion.Euler(0f, yaw, 0f); }
        public void Turn(float yaw) => StartCoroutine(Turning(yaw));
        public void Go(Vector3 local, float seconds) => StartCoroutine(Going(local, seconds));

        private IEnumerator Turning(float yaw)
        {
            var goal = Quaternion.Euler(0f, yaw, 0f);
            while (Quaternion.Angle(transform.localRotation, goal) > 0.5f) { transform.localRotation = Quaternion.RotateTowards(transform.localRotation, goal, _turnSpeed * Time.deltaTime); yield return null; }
        }

        private IEnumerator Going(Vector3 to, float seconds)
        {
            Vector3 from = transform.localPosition;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { transform.localPosition = Vector3.Lerp(from, to, t); yield return null; }
            transform.localPosition = to;
        }

        /// Shows him in another material, such as a ghostly memory.
        public void Wear(Material material)
        {
            transform.Find("Blob shadow").gameObject.SetActive(false);
            foreach (var r in GetComponentsInChildren<Renderer>(true)) { var m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) m[i] = material; r.sharedMaterials = m; }
        }

        /// Cuts the body along a plane into two crystal pieces and hides the original. Element 0 is the upper piece.
        public Transform[] Cut(Vector3 point, Vector3 normal)
        {
            var halves = new Transform[2];
            var skin = GetComponentInChildren<SkinnedMeshRenderer>();
            var baked = new Mesh(); skin.BakeMesh(baked, true);
            var v = baked.vertices; var n = baked.normals; var tris = baked.triangles; var place = skin.transform.localToWorldMatrix;
            for (int side = 0; side < 2; side++)
            {
                var pv = new List<Vector3>(); var pn = new List<Vector3>(); var pt = new List<int>(); Vector3 centre = Vector3.zero;
                for (int i = 0; i < tris.Length; i += 3)
                {
                    Vector3 a = place.MultiplyPoint3x4(v[tris[i]]), b = place.MultiplyPoint3x4(v[tris[i + 1]]), c = place.MultiplyPoint3x4(v[tris[i + 2]]);
                    if (Vector3.Dot((a + b + c) / 3f - point, normal) > 0f != (side == 0)) continue;
                    pv.Add(a); pv.Add(b); pv.Add(c); centre += a + b + c;
                    for (int k = 0; k < 3; k++) { pn.Add(place.MultiplyVector(n[tris[i + k]]).normalized); pt.Add(pt.Count); }
                }
                centre /= Mathf.Max(1, pv.Count);
                for (int i = 0; i < pv.Count; i++) pv[i] -= centre;
                var mesh = new Mesh(); mesh.SetVertices(pv); mesh.SetNormals(pn); mesh.SetTriangles(pt, 0);
                var go = new GameObject(side == 0 ? "Upper half" : "Lower half"); go.transform.SetParent(transform.parent); go.transform.position = centre;
                go.AddComponent<MeshFilter>().mesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = skin.sharedMaterial;
                halves[side] = go.transform;
            }
            Destroy(baked); gameObject.SetActive(false);
            return halves;
        }
    }
}
