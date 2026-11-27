using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Outstander.Visuals;

namespace Outstander.Gameplay
{
    /// <summary>
    /// Orchestrates Camusian emotional vertigo: Dolly-Zoom FOV compression, Dutch-angle roll,
    /// URP lens distortion / chromatic aberration / bloom surge, and global shader spatial skew &
    /// selective desaturation so vivid HDR character signature accents blaze while the world warps.
    /// </summary>
    public class VertigoDistortionDirector : MonoBehaviour
    {
        [SerializeField] private Volume globalVolume;
        [SerializeField] private CinemachineCamera playerVcam;
        [SerializeField] private float baseFov = 60f;

        private LensDistortion _lens;
        private ChromaticAberration _chroma;
        private Vignette _vignette;
        private Bloom _bloom;

        private float _targetIntensity;
        private float _currentIntensity;
        private float _passiveDesaturation;

        private void Awake()
        {
            BindVolumeProfile();
        }

        public void Initialize(Volume volume, CinemachineCamera vcam, float fov = 60f)
        {
            globalVolume = volume;
            playerVcam = vcam;
            baseFov = fov;
            BindVolumeProfile();
        }

        private void BindVolumeProfile()
        {
            if (globalVolume == null) return;
            var prof = Application.isPlaying ? globalVolume.profile : globalVolume.sharedProfile;
            if (prof != null)
            {
                prof.TryGet(out _lens);
                prof.TryGet(out _chroma);
                prof.TryGet(out _vignette);
                prof.TryGet(out _bloom);
            }
        }

        public void SetBaseFov(float fov) => baseFov = fov;
        public void SetVertigoTarget(float intensity01) => _targetIntensity = Mathf.Clamp01(intensity01);
        public void SetPassiveDesaturation(float desat01) => _passiveDesaturation = Mathf.Clamp01(desat01);

        public void ResetImmediate()
        {
            _targetIntensity = 0f;
            _currentIntensity = 0f;
            _passiveDesaturation = 0f;
            ApplyValues(0f);
        }

        private void Update()
        {
            _currentIntensity = Mathf.Lerp(_currentIntensity, _targetIntensity, Time.deltaTime * 3.2f);
            ApplyValues(_currentIntensity);
        }

        private void ApplyValues(float v)
        {
            if (_lens == null && globalVolume != null) BindVolumeProfile();

            float t = Time.time;
            float pulse = v > 0.01f ? Mathf.Sin(t * 2.4f) * 0.075f * v : 0f;
            float effective = Mathf.Clamp01(v + pulse);

            if (_lens != null)
            {
                _lens.intensity.overrideState = true;
                _lens.intensity.value = Mathf.Lerp(0f, -0.44f, effective);
                _lens.scale.overrideState = true;
                _lens.scale.value = Mathf.Lerp(1f, 0.91f, effective);
            }
            if (_chroma != null)
            {
                _chroma.intensity.overrideState = true;
                _chroma.intensity.value = Mathf.Lerp(0.02f, 0.70f, effective);
            }
            if (_vignette != null)
            {
                _vignette.intensity.overrideState = true;
                _vignette.intensity.value = Mathf.Lerp(0.18f, 0.46f, effective);
            }
            if (_bloom != null)
            {
                _bloom.intensity.overrideState = true;
                _bloom.intensity.value = Mathf.Lerp(0.35f, 0.78f, effective);
            }
            if (playerVcam != null)
            {
                var lens = playerVcam.Lens;
                // Dolly-Zoom FOV compression + subtle breathing pulse
                lens.FieldOfView = baseFov + Mathf.Sin(t * 1.85f) * 5.0f * effective - effective * 7.2f;
                // Subtle unsettling Dutch-angle roll during peak vertigo
                float dutchWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 1.0f, effective));
                lens.Dutch = Mathf.Sin(t * 1.15f) * 4.2f * dutchWeight;
                playerVcam.Lens = lens;
            }

            Vector3 skew = new Vector3(
                Mathf.Sin(t * 1.7f) * 0.065f * effective,
                Mathf.Cos(t * 1.3f) * 0.055f * effective,
                0.085f * effective);

            float vertigoDesat = Mathf.SmoothStep(0f, 0.76f, Mathf.InverseLerp(0.42f, 1.0f, effective));
            float worldDesat = Mathf.Max(_passiveDesaturation, vertigoDesat);
            Palette.SetGlobalVertigoState(worldDesat, skew, effective);
        }
    }
}
