using UnityEngine;

namespace Outstander.Gameplay
{
    public class ActorIdleBreathing : MonoBehaviour
    {
        [SerializeField] private float frequencyHz = 0.55f;
        [SerializeField] private float amplitudeY = 0.014f;
        [SerializeField] private float swayDegrees = 1.6f;
        [SerializeField] private bool mechanicalSteppedTick;

        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot;
        private float _phaseOffset;

        private void Awake()
        {
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
            _phaseOffset = (transform.position.x * 0.37f + transform.position.z * 0.53f) % 6.28f;
        }

        public void Configure(bool mechanical)
        {
            mechanicalSteppedTick = mechanical;
        }

        private void Update()
        {
            float t = Time.time + _phaseOffset;
            if (mechanicalSteppedTick)
            {
                float q = Mathf.Floor(t * 2.2f) / 2.2f;
                float tick = Mathf.Sin(q * 3.1f) * 4.5f;
                transform.localRotation = _baseLocalRot * Quaternion.Euler(0f, tick, 0f);
                return;
            }

            float bob = Mathf.Sin(t * frequencyHz * Mathf.PI * 2f) * amplitudeY;
            float roll = Mathf.Sin(t * frequencyHz * Mathf.PI) * swayDegrees;
            transform.localPosition = _baseLocalPos + new Vector3(0f, bob, 0f);
            transform.localRotation = _baseLocalRot * Quaternion.Euler(0f, 0f, roll);
        }
    }
}
