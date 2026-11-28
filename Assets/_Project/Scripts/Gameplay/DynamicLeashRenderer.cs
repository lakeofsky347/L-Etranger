using UnityEngine;

namespace Outstander.Gameplay
{
    /// <summary>
    /// Renders a dynamic canary-yellow leather leash (LineRenderer) connecting Salamano's RightHand bone
    /// to Char_SalamanoDog's collar bone with gentle catenary sag. Automatically hides whenever the dog is inactive.
    /// </summary>
    public class DynamicLeashRenderer : MonoBehaviour
    {
        [SerializeField] private Transform handAnchor;
        [SerializeField] private Transform dogCollarAnchor;
        [SerializeField] private GameObject dogRoot;
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private float sagAmount = 0.045f;

        private const int SegmentCount = 7;

        public void Configure(Transform hand, Transform collar, GameObject dog, Material leashMaterial)
        {
            handAnchor = hand;
            dogCollarAnchor = collar;
            dogRoot = dog;

            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
                if (lineRenderer == null)
                {
                    lineRenderer = gameObject.AddComponent<LineRenderer>();
                }
            }

            lineRenderer.useWorldSpace = true;
            lineRenderer.positionCount = SegmentCount;
            lineRenderer.startWidth = 0.015f;
            lineRenderer.endWidth = 0.012f;
            lineRenderer.numCapVertices = 2;
            lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lineRenderer.receiveShadows = false;
            if (leashMaterial != null)
            {
                lineRenderer.sharedMaterial = leashMaterial;
            }

            UpdateLeashNow();
        }

        private void OnEnable()
        {
            UpdateLeashNow();
        }

        private void LateUpdate()
        {
            UpdateLeashNow();
        }

        public void UpdateLeashNow()
        {
            if (lineRenderer == null) return;

            bool shouldShow =
                gameObject.activeInHierarchy &&
                dogRoot != null &&
                dogRoot.activeInHierarchy &&
                handAnchor != null &&
                dogCollarAnchor != null;

            lineRenderer.enabled = shouldShow;
            if (!shouldShow) return;

            Vector3 p0 = handAnchor.position;
            Vector3 p1 = dogCollarAnchor.position;
            if (lineRenderer.positionCount != SegmentCount)
            {
                lineRenderer.positionCount = SegmentCount;
            }

            for (int i = 0; i < SegmentCount; i++)
            {
                float t = i / (float)(SegmentCount - 1);
                Vector3 pt = Vector3.Lerp(p0, p1, t);
                float catenary = 4f * t * (1f - t);
                pt.y -= catenary * sagAmount;
                lineRenderer.SetPosition(i, pt);
            }
        }
    }
}
