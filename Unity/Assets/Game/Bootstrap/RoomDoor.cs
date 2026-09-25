using System;
using UnityEngine;
namespace YuanQi3D.Bootstrap
{
    public sealed class RoomDoor : MonoBehaviour
    {
        [SerializeField] private Transform leftLeaf, seam;
        [SerializeField] private Renderer darkOpening;
        [SerializeField] private Transform[] leftDecorations = Array.Empty<Transform>();
        [SerializeField] private Transform[] rightDecorations = Array.Empty<Transform>();
        private Transform rightLeaf;
        private Vector3 leftClosedPosition, rightClosedPosition;
        private Material darkOpeningMaterial;
        private bool initialized;
        public bool Opening { get; private set; }
        public float Progress { get; private set; }
        public bool IsOpen => Progress >= .999f;
        public bool Ready => initialized && leftLeaf != null && rightLeaf != null;
        public void Configure(Transform leaf, Transform centerSeam, Renderer opening, Transform[] left, Transform[] right)
        { leftLeaf = leaf; seam = centerSeam; darkOpening = opening; leftDecorations = left; rightDecorations = right; }
        public void Initialize()
        {
            if (initialized) return;
            initialized = true;

            if (leftLeaf == null)
            {
                return;
            }
            rightLeaf = Instantiate(leftLeaf.gameObject, transform).transform;
            rightLeaf.name = "Right door leaf";
            Vector3 leafScale = leftLeaf.localScale;
            leftLeaf.localScale = new Vector3(leafScale.x * .5f, leafScale.y, leafScale.z);
            rightLeaf.localScale = leftLeaf.localScale;
            leftClosedPosition = leftLeaf.localPosition + Vector3.left * leafScale.x * .25f;
            rightClosedPosition = rightLeaf.localPosition + Vector3.right * leafScale.x * .25f;
            leftLeaf.localPosition = leftClosedPosition;
            rightLeaf.localPosition = rightClosedPosition;

            foreach (var part in leftDecorations) if (part != null) part.SetParent(leftLeaf, true);
            foreach (var part in rightDecorations) if (part != null) part.SetParent(rightLeaf, true);
            if (seam != null) seam.gameObject.SetActive(false);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (darkOpening != null && unlit != null)
            {
                darkOpeningMaterial = new Material(unlit);
                darkOpeningMaterial.SetColor("_BaseColor", new Color(.003f, .005f, .009f));
                darkOpening.material = darkOpeningMaterial;
            }

        }
        public bool Near(Vector3 position) => Mathf.Abs(position.x - transform.position.x) < 1.5f &&
            position.z > transform.position.z - 2f && position.z < transform.position.z + .1f;
        public bool AllowsPassage(Vector3 position) => IsOpen && Mathf.Abs(position.x - transform.position.x) < 1f;
        public bool Passed(Vector3 position) => AllowsPassage(position) && position.z > transform.position.z + .05f;
        public bool TryOpen(Vector3 position)
        {
            if (!Ready || Opening || !Near(position)) return false;
            Opening = true;
            return true;
        }
        private void Update()
        {
            if (!Ready || !Opening) return;
            Progress = Mathf.MoveTowards(Progress, 1f, Time.deltaTime / .8f);
            leftLeaf.localPosition = leftClosedPosition + Vector3.left * (1.15f * Progress);
            rightLeaf.localPosition = rightClosedPosition + Vector3.right * (1.15f * Progress);
        }
        private void OnDestroy() { if (darkOpeningMaterial != null) Destroy(darkOpeningMaterial); }
    }
}
