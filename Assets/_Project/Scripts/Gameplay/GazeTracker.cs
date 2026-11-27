using UnityEngine;
using Outstander.Core;

namespace Outstander.Gameplay
{
    public class GazeTracker : MonoBehaviour
    {
        [SerializeField] private Transform rayOrigin;
        public string CurrentTargetId { get; private set; }
        public string CurrentTargetLabel { get; private set; }

        private HiddenNarrativeEngine _engine;

        public void Initialize(Transform origin, HiddenNarrativeEngine engine)
        {
            rayOrigin = origin;
            _engine = engine;
        }

        private void Update()
        {
            if (rayOrigin == null) return;
            CurrentTargetId = null;
            CurrentTargetLabel = null;

            if (Physics.Raycast(rayOrigin.position, rayOrigin.forward, out RaycastHit hit, 28f))
            {
                var target = hit.collider.GetComponentInParent<GazeTarget>();
                if (target != null)
                {
                    CurrentTargetId = target.targetId;
                    CurrentTargetLabel = target.displayLabel;
                    _engine?.AddGazeTime(target.targetId, Time.deltaTime);
                }
            }
        }
    }
}
