using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Outstander.Visuals;

namespace Outstander.Gameplay
{
    /// <summary>
    /// Orchestrates Camusian emotional vertigo:
    /// - Normal gameplay (intensity < 0.35): ZERO world desaturation so Mediterranean scenes remain vivid & sunlit!
    /// - Intense emotional climax (intensity >= 0.40 -> 1.0): World architecture drains & darkens while character
    ///   signature accents AND key important scene accents surge in vividness, paired with Dolly-Zoom FOV compression,
    ///   Dutch-angle roll, barrel lens distortion, RGB chromatic aberration, and dramatic vignette.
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

        public void SetVertigoImmediate(float intensity01, float passiveDesat01 = 0f)
        {
            _targetIntensity = Mathf.Clamp01(intensity01);
            _currentIntensity = _targetIntensity;
            _passiveDesaturation = Mathf.Clamp01(passiveDesat01);
            ApplyValues(_currentIntensity);
        }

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
            float pulse = v > 0.05f ? Mathf.Sin(t * 2.4f) * 0.065f * v : 0f;
            float effective = Mathf.Clamp01(v + pulse);

            // Climax curve: normal scenes stay 100% crisp & vivid; intense emotional climaxes (>0.40) surge dramatically!
            float climax01 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.38f, 1.0f, effective));

            if (_lens != null)
            {
                _lens.intensity.overrideState = true;
                _lens.intensity.value = Mathf.Lerp(0f, -0.52f, climax01);
                _lens.scale.overrideState = true;
                _lens.scale.value = Mathf.Lerp(1f, 0.89f, climax01);
            }
            if (_chroma != null)
            {
                _chroma.intensity.overrideState = true;
                _chroma.intensity.value = Mathf.Lerp(0.0f, 0.82f, climax01);
            }
            if (_vignette != null)
            {
                _vignette.intensity.overrideState = true;
                _vignette.intensity.value = Mathf.Lerp(0.12f, 0.56f, climax01);
            }
            if (_bloom != null)
            {
                _bloom.intensity.overrideState = true;
                _bloom.intensity.value = Mathf.Lerp(0.32f, 0.92f, climax01);
            }
            if (playerVcam != null)
            {
                var lens = playerVcam.Lens;
                lens.FieldOfView = baseFov + Mathf.Sin(t * 1.85f) * 4.5f * climax01 - climax01 * 8.5f;
                float dutchWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.0f, effective));
                lens.Dutch = Mathf.Sin(t * 1.15f) * 4.8f * dutchWeight;
                playerVcam.Lens = lens;
            }

            Vector3 skew = new Vector3(
                Mathf.Sin(t * 1.7f) * 0.075f * climax01,
                Mathf.Cos(t * 1.3f) * 0.065f * climax01,
                0.095f * climax01);

            // Only drain world color during true emotional climax or explicit late-route numbness
            float vertigoDesat = Mathf.Lerp(0f, 0.90f, climax01);
            float worldDesat = Mathf.Max(_passiveDesaturation, vertigoDesat);
            Palette.SetGlobalVertigoState(worldDesat, skew, climax01);
        }
    }
}
