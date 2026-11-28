using UnityEngine;

namespace Outstander.Gameplay
{
    /// <summary>
    /// Starts a Humanoid character Animator immediately in its canonical pose state on Frame 0
    /// (preventing any A-Pose/T-Pose flash) with subtle phase staggering across gallery & jury actors.
    /// </summary>
    public class ActorPoseInitializer : MonoBehaviour
    {
        [SerializeField] private string initialStateName = "Idle_Stand";
        [SerializeField] private float phaseOffset = -1f;
        [SerializeField] private float playbackSpeed = 1f;

        public string InitialStateName => initialStateName;

        private Animator _animator;

        public void Configure(string stateName, float normalizedPhase = -1f, float speed = 1f)
        {
            initialStateName = stateName;
            phaseOffset = normalizedPhase;
            playbackSpeed = speed;
        }

        private void OnEnable()
        {
            ApplyInitialState();
        }

        private void Start()
        {
            ApplyInitialState();
        }

        private void ApplyInitialState()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>(true);
            }
            if (_animator == null || _animator.runtimeAnimatorController == null || string.IsNullOrEmpty(initialStateName))
            {
                return;
            }

            _animator.applyRootMotion = false;
            _animator.speed = playbackSpeed;

            int stateHash = Animator.StringToHash(initialStateName);
            if (!_animator.HasState(0, stateHash))
            {
                stateHash = Animator.StringToHash("Idle_Stand");
                if (!_animator.HasState(0, stateHash))
                {
                    return;
                }
            }

            float phase = phaseOffset >= 0f
                ? Mathf.Repeat(phaseOffset, 1f)
                : Mathf.Repeat(Mathf.Abs(transform.position.x * 0.17f + transform.position.z * 0.29f), 1f);

            _animator.Play(stateHash, 0, phase);
            _animator.Update(0f);
        }

        public void PlayState(string stateName, float crossFadeDuration = 0.25f)
        {
            if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            int stateHash = Animator.StringToHash(stateName);
            if (!_animator.HasState(0, stateHash)) return;
            _animator.CrossFadeInFixedTime(stateHash, crossFadeDuration, 0);
        }
    }
}
