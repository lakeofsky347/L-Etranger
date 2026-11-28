using UnityEngine;

namespace Outstander.Gameplay
{
    /// <summary>
    /// Gently rotates French colonial ceiling fans in the Courtroom.
    /// </summary>
    public class CeilingFanSpinner : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 52f;

        private float _speed;

        public void Configure(float rpmDegreesPerSecond)
        {
            degreesPerSecond = rpmDegreesPerSecond;
            _speed = degreesPerSecond;
        }

        private void Awake()
        {
            float jitter = Mathf.Sin(transform.position.x * 1.7f + transform.position.z * 2.3f) * 6f;
            _speed = degreesPerSecond + jitter;
        }

        private void Update()
        {
            transform.Rotate(0f, _speed * Time.deltaTime, 0f, Space.Self);
        }
    }
}
