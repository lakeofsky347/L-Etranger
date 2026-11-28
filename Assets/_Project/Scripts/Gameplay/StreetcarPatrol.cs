using UnityEngine;

namespace Outstander.Gameplay
{
    /// <summary>
    /// Glides the 1940s Algiers streetcar gently along its local Z rail and smoothly brakes
    /// whenever the player approaches within ~5m so it never collides abruptly with the player.
    /// </summary>
    public class StreetcarPatrol : MonoBehaviour
    {
        [SerializeField] private float minLocalZ = -3.0f;
        [SerializeField] private float maxLocalZ = 6.5f;
        [SerializeField] private float cruiseSpeed = 1.55f;
        [SerializeField] private float brakeDistance = 5.2f;

        private float _direction = -1f;
        private float _currentSpeed;
        private Transform _playerTransform;

        public void Configure(float minZ, float maxZ, float speed = 1.55f, float stopDist = 5.2f)
        {
            minLocalZ = minZ;
            maxLocalZ = maxZ;
            cruiseSpeed = speed;
            brakeDistance = stopDist;
        }

        private void Update()
        {
            if (_playerTransform == null)
            {
                var fps = FindAnyObjectByType<MeursaultFirstPersonController>();
                if (fps != null) _playerTransform = fps.transform;
                else if (Camera.main != null) _playerTransform = Camera.main.transform;
            }

            float targetSpeed = cruiseSpeed;
            if (_playerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, _playerTransform.position);
                if (dist < brakeDistance)
                {
                    targetSpeed = 0f;
                }
                else if (dist < brakeDistance + 3.0f)
                {
                    targetSpeed = cruiseSpeed * Mathf.InverseLerp(brakeDistance, brakeDistance + 3.0f, dist);
                }
            }

            Vector3 lp = transform.localPosition;
            float distToEnd = _direction > 0f ? (maxLocalZ - lp.z) : (lp.z - minLocalZ);
            if (distToEnd < 1.6f)
            {
                targetSpeed *= Mathf.Clamp01(distToEnd / 1.6f);
            }

            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, Time.deltaTime * 2.2f);
            lp.z += _direction * _currentSpeed * Time.deltaTime;

            if (lp.z >= maxLocalZ)
            {
                lp.z = maxLocalZ;
                _direction = -1f;
                _currentSpeed = 0f;
            }
            else if (lp.z <= minLocalZ)
            {
                lp.z = minLocalZ;
                _direction = 1f;
                _currentSpeed = 0f;
            }

            transform.localPosition = lp;
        }
    }
}
