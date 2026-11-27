using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Outstander.Gameplay
{
    /// <summary>
    /// First-person raycaster detecting WorldInteractable targets and dispatching [E] interactions.
    /// </summary>
    public class WorldInteractor : MonoBehaviour
    {
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float maxDistance = 4.5f;
        [SerializeField] private float sphereFallbackRadius = 0.14f;

        private bool _interactionEnabled = true;

        public WorldInteractable CurrentTarget { get; private set; }
        public bool InteractionEnabled
        {
            get => _interactionEnabled;
            set => SetEnabled(value);
        }

        public event Action<WorldInteractable> OnInteracted;

        public void Initialize(Transform pivot, float maxDist = 4.5f)
        {
            cameraPivot = pivot;
            maxDistance = Mathf.Max(0.5f, maxDist);
        }

        public void SetEnabled(bool enabled)
        {
            _interactionEnabled = enabled;
            if (!enabled)
            {
                SetCurrentTarget(null);
            }
        }

        private void OnDisable()
        {
            SetCurrentTarget(null);
        }

        private void Update()
        {
            if (!_interactionEnabled || cameraPivot == null)
            {
                SetCurrentTarget(null);
                return;
            }

            WorldInteractable detected = DetectInteractable();
            SetCurrentTarget(detected);

            if (CurrentTarget == null) return;

            var kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                OnInteracted?.Invoke(CurrentTarget);
            }
        }

        private WorldInteractable DetectInteractable()
        {
            Vector3 origin = cameraPivot.position;
            Vector3 dir = cameraPivot.forward;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, maxDistance, ~0, QueryTriggerInteraction.Collide))
            {
                var found = ExtractInteractable(hit.collider);
                if (found != null) return found;
            }

            if (sphereFallbackRadius > 0.001f &&
                Physics.SphereCast(origin, sphereFallbackRadius, dir, out RaycastHit sphereHit, maxDistance, ~0, QueryTriggerInteraction.Collide))
            {
                return ExtractInteractable(sphereHit.collider);
            }

            return null;
        }

        private static WorldInteractable ExtractInteractable(Collider col)
        {
            if (col == null) return null;
            var interactable = col.GetComponentInParent<WorldInteractable>();
            if (interactable == null || !interactable.isActiveAndEnabled) return null;
            return interactable;
        }

        private void SetCurrentTarget(WorldInteractable next)
        {
            if (CurrentTarget == next) return;
            if (CurrentTarget != null)
            {
                CurrentTarget.SetFocused(false);
            }
            CurrentTarget = next;
            if (CurrentTarget != null)
            {
                CurrentTarget.SetFocused(true);
            }
        }
    }
}
