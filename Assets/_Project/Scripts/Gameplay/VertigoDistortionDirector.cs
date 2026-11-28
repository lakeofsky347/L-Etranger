using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Outstander.Visuals;

namespace Outstander.Gameplay
{
    /// <summary>
    /// Orchestrates restrained Camusian emotional vertigo:
    /// - Normal gameplay (intensity < 0.38): ZERO world desaturation or distortion so Mediterranean scenes remain crisp & vivid.
    /// - Emotional climax (intensity >= 0.38 -> 1.0): Subtle dolly-zoom FOV compression, restrained barrel pressure
    ///   without black edges, deep ultramarine vignette with slow heartbeat pulse, subtle cool/desaturated ColorAdjustments,
    ///   elevated bloom for HDR signature accents, gentle slow Dutch roll (<= 1.4 deg), and clean perspective shear (zero jelly wave).
    /// </summary>
    public class VertigoDistortionDirector : MonoBehaviour
    {
        private static readonly Color CoolVertigoFilter = new Color(0.90f, 0.95f, 1.0f, 1f);

        [SerializeField] private Volume globalVolume;
        [SerializeField] private CinemachineCamera playerVcam;
        [SerializeField] private float baseFov = 60f;

        private LensDistortion _lens;
        private ChromaticAberration _chroma;
        private Vignette _vignette;
        private Bloom _bloom;
        private ColorAdjustments _colorAdjustments;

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
                prof.TryGet(out _colorAdjustments);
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
            if (_lens == null && _vignette == null && _colorAdjustments == null && globalVolume != null)
            {
                BindVolumeProfile();
            }

            float clamped = Mathf.Clamp01(v);
            float t = Time.time;

            // Smooth oppression ramp: normal Mediterranean scenes remain 100% crisp & vivid; climaxes (>0.38) tighten steadily.
            float climax01 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.38f, 1.0f, clamped));

            if (_lens != null)
            {
                _lens.intensity.overrideState = true;
                _lens.intensity.value = Mathf.Lerp(0f, -0.14f, climax01);
                _lens.scale.overrideState = true;
                _lens.scale.value = Mathf.Lerp(1.0f, 0.97f, climax01);
            }
            if (_chroma != null)
            {
                _chroma.intensity.overrideState = true;
                _chroma.intensity.value = Mathf.Lerp(0f, 0.22f, climax01);
            }
            if (_vignette != null)
            {
                float heartbeat = climax01 > 0.01f ? Mathf.Sin(t * 1.6f) * 0.03f * climax01 : 0f;
                _vignette.intensity.overrideState = true;
                _vignette.intensity.value = Mathf.Clamp(Mathf.Lerp(0.16f, 0.42f, climax01) + heartbeat, 0f, 1f);
            }
            if (_bloom != null)
            {
                _bloom.intensity.overrideState = true;
                _bloom.intensity.value = Mathf.Lerp(0.28f, 0.68f, climax01);
            }
            if (_colorAdjustments != null)
            {
                _colorAdjustments.contrast.overrideState = true;
                _colorAdjustments.contrast.value = Mathf.Lerp(8f, 15f, climax01);
                _colorAdjustments.saturation.overrideState = true;
                _colorAdjustments.saturation.value = Mathf.Lerp(6f, -16f, climax01);
                _colorAdjustments.postExposure.overrideState = true;
                _colorAdjustments.postExposure.value = Mathf.Lerp(0f, -0.10f, climax01);
                _colorAdjustments.colorFilter.overrideState = true;
                _colorAdjustments.colorFilter.value = Color.Lerp(Color.white, CoolVertigoFilter, climax01);
            }
            if (playerVcam != null)
            {
                var lens = playerVcam.Lens;
                lens.FieldOfView = Mathf.Lerp(baseFov, baseFov - 6.5f, climax01);
                float dutchWeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.0f, clamped));
                lens.Dutch = Mathf.Sin(t * 0.65f) * 1.4f * dutchWeight;
                playerVcam.Lens = lens;
            }

            // Clean architectural perspective shear only; z is ALWAYS 0 (zero jelly wave).
            Vector3 skew = new Vector3(
                Mathf.Sin(t * 0.85f) * 0.028f * climax01,
                Mathf.Cos(t * 0.65f) * 0.022f * climax01,
                0f);

            // Selective world color drain during climax or late-route numbness while HDR accents remain vivid.
            float vertigoDesat = Mathf.Lerp(0f, 0.88f, climax01);
            float worldDesat = Mathf.Max(_passiveDesaturation, vertigoDesat);
            Palette.SetGlobalVertigoState(worldDesat, skew, climax01);
        }
    }
}
