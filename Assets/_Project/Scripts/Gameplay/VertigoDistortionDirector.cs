using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Outstander.Visuals;

namespace Outstander.Gameplay
{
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
            _currentIntensity = Mathf.Lerp(_currentIntensity, _targetIntensity, Time.deltaTime * 3.5f);
            ApplyValues(_currentIntensity);
        }

        private void ApplyValues(float v)
        {
            if (_lens == null && globalVolume != null) BindVolumeProfile();

            float pulse = v > 0.01f ? Mathf.Sin(Time.time * 2.4f) * 0.08f * v : 0f;
            float effective = Mathf.Clamp01(v + pulse);

            if (_lens != null)
            {
                _lens.intensity.overrideState = true;
                _lens.intensity.value = Mathf.Lerp(0f, -0.46f, effective);
                _lens.scale.overrideState = true;
                _lens.scale.value = Mathf.Lerp(1f, 0.90f, effective);
            }
            if (_chroma != null)
            {
                _chroma.intensity.overrideState = true;
                _chroma.intensity.value = Mathf.Lerp(0.02f, 0.68f, effective);
            }
            if (_vignette != null)
            {
                _vignette.intensity.overrideState = true;
                _vignette.intensity.value = Mathf.Lerp(0.20f, 0.48f, effective);
            }
            if (_bloom != null)
            {
                _bloom.intensity.overrideState = true;
                _bloom.intensity.value = Mathf.Lerp(0.35f, 0.72f, effective);
            }
            if (playerVcam != null)
            {
                var lens = playerVcam.Lens;
                lens.FieldOfView = baseFov + Mathf.Sin(Time.time * 1.9f) * 5.5f * effective - effective * 6.5f;
                playerVcam.Lens = lens;
            }

            Vector3 skew = new Vector3(
                Mathf.Sin(Time.time * 1.7f) * 0.06f * effective,
                Mathf.Cos(Time.time * 1.3f) * 0.05f * effective,
                0.08f * effective);

            float vertigoDesat = Mathf.SmoothStep(0f, 0.72f, Mathf.InverseLerp(0.45f, 1.0f, effective));
            float worldDesat = Mathf.Max(_passiveDesaturation, vertigoDesat);
            Palette.SetGlobalVertigoState(worldDesat, skew, effective);
        }
    }
}
