using System.Collections.Generic;
using UnityEngine;

namespace Outstander.Audio
{
    public enum AudioZone
    {
        Title,
        Vigil,
        Algiers,
        Beach,
        Courtroom,
        PrisonNight
    }

    /// <summary>
    /// Procedural physiological soundscape director:
    /// - Dual crossfading ambient AudioSources with dynamic AudioLowPassFilter suffocation sweep
    /// - Continuous heat/vertigo-driven tinnitus & heartbeat layers (muted cleanly on catharsis)
    /// - Dedicated 2D one-shot SFX channels for tactile feedback and musical catharsis bloom
    /// </summary>
    public class PhysiologicalAudioDirector : MonoBehaviour
    {
        public float AmbienceVolume { get; private set; } = 0.72f;
        public float SfxVolume { get; private set; } = 0.85f;

        private AudioSource _ambSourceA;
        private AudioSource _ambSourceB;
        private AudioLowPassFilter _ambLowPassA;
        private AudioLowPassFilter _ambLowPassB;
        private AudioSource _tinnitusSource;
        private AudioSource _heartbeatSource;
        private AudioSource _sfxSource;
        private AudioSource _musicalSource;

        private readonly Dictionary<AudioZone, AudioClip> _zoneClips = new Dictionary<AudioZone, AudioClip>();
        private readonly Dictionary<string, AudioClip> _footstepClips = new Dictionary<string, AudioClip>();

        private AudioClip _tinnitusClip;
        private AudioClip _heartbeatClip;
        private AudioClip _uiTickClip;
        private AudioClip _choiceHonestClip;
        private AudioClip _choiceMaskClip;
        private AudioClip _calendarFlipClip;
        private AudioClip _gavelClip;
        private AudioClip _puppetSnapClip;
        private AudioClip _cigaretteClip;
        private AudioClip _triggerClickClip;
        private AudioClip _gunshotClip;
        private AudioClip _interactChimeClip;
        private AudioClip _catharsisChordClip;
        private AudioClip _paperTearClip;
        private AudioClip _cardSelectClip;

        private bool _initialized;
        private bool _hasZoneStarted;
        private AudioZone _currentZone = AudioZone.Title;
        private bool _usingSourceA = true;
        private float _crossfadeT = 1f;
        private float _zoneGainA = 1f;
        private float _zoneGainB = 1f;
        private float _fadeStartWeightA;
        private float _fadeStartWeightB;
        private float _currentWeightA;
        private float _currentWeightB;

        private float _targetHeat;
        private float _targetVertigo;
        private bool _catharsisActive;
        private float _smoothedHeat;
        private float _smoothedVertigo;
        private float _currentCutoffHz = 18000f;

        private void Awake()
        {
            if (Application.isPlaying)
            {
                EnsureInitialized();
            }
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            EnsureInitialized();
            if (!_hasZoneStarted)
            {
                SetZoneAmbience(AudioZone.Title);
            }
        }

        private void Update()
        {
            if (!_initialized || !Application.isPlaying) return;

            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);

            // Smooth physiological parameters
            float physRate = _catharsisActive ? 5.5f : 2.8f;
            _smoothedHeat = Mathf.MoveTowards(_smoothedHeat, _catharsisActive ? 0f : _targetHeat, dt * physRate);
            _smoothedVertigo = Mathf.MoveTowards(_smoothedVertigo, _catharsisActive ? 0f : _targetVertigo, dt * physRate);

            // Dual ambient crossfade (smoothly retargets from live weights on interrupted transitions)
            if (_crossfadeT < 1f)
            {
                _crossfadeT = Mathf.MoveTowards(_crossfadeT, 1f, dt / 1.35f);
            }

            float blend = Mathf.SmoothStep(0f, 1f, _crossfadeT);
            float targetWeightA = _usingSourceA ? 1f : 0f;
            float targetWeightB = _usingSourceA ? 0f : 1f;
            _currentWeightA = Mathf.Lerp(_fadeStartWeightA, targetWeightA, blend);
            _currentWeightB = Mathf.Lerp(_fadeStartWeightB, targetWeightB, blend);

            float volA = _currentWeightA * _zoneGainA * AmbienceVolume;
            float volB = _currentWeightB * _zoneGainB * AmbienceVolume;

            if (_ambSourceA != null) _ambSourceA.volume = volA;
            if (_ambSourceB != null) _ambSourceB.volume = volB;

            // Stop faded-out ambient source once silent to keep mixing clean
            if (_crossfadeT >= 1f)
            {
                var idleSource = _usingSourceA ? _ambSourceB : _ambSourceA;
                if (idleSource != null && idleSource.isPlaying && idleSource.volume <= 0.0005f)
                {
                    idleSource.Stop();
                }
            }

            // Dynamic LowPass suffocation sweep (18000Hz -> 950Hz under heat/vertigo; snaps to 22000Hz on catharsis)
            float oppression = Mathf.Clamp01(Mathf.Max(_smoothedHeat, _smoothedVertigo));
            float targetCutoff;
            if (_catharsisActive)
            {
                targetCutoff = 22000f;
            }
            else if (_currentZone == AudioZone.Title)
            {
                targetCutoff = 13500f;
            }
            else
            {
                // Logarithmic perceptual sweep from airy 18kHz down to suffocating 950Hz
                float logMax = Mathf.Log(18000f);
                float logMin = Mathf.Log(950f);
                targetCutoff = Mathf.Exp(Mathf.Lerp(logMax, logMin, Mathf.Pow(oppression, 1.15f)));
            }

            float cutoffLerp = _catharsisActive ? 10f : 4.2f;
            _currentCutoffHz = Mathf.Lerp(_currentCutoffHz, targetCutoff, 1f - Mathf.Exp(-cutoffLerp * dt));
            if (_ambLowPassA != null) _ambLowPassA.cutoffFrequency = _currentCutoffHz;
            if (_ambLowPassB != null) _ambLowPassB.cutoffFrequency = _currentCutoffHz;

            // Tinnitus physiological layer (ramps smoothly above 0.40 heat/vertigo, muted on catharsis)
            if (_tinnitusSource != null)
            {
                float tinnitusDrive = _catharsisActive ? 0f : Mathf.InverseLerp(0.4f, 1.0f, oppression);
                float targetTinnitusVol = tinnitusDrive * tinnitusDrive * 0.24f * AmbienceVolume;
                _tinnitusSource.volume = Mathf.MoveTowards(_tinnitusSource.volume, targetTinnitusVol, dt * 0.35f);
            }

            // Heartbeat physiological layer (volume + pitch scale smoothly with vertigo & heat, muted on catharsis)
            if (_heartbeatSource != null)
            {
                float heartDrive = _catharsisActive
                    ? 0f
                    : Mathf.Clamp01(Mathf.Max(_smoothedVertigo * 0.95f, Mathf.InverseLerp(0.32f, 1.0f, _smoothedHeat) * 0.85f));
                float targetHeartVol = heartDrive * 0.56f * AmbienceVolume;
                float targetHeartPitch = Mathf.Lerp(0.88f, 1.42f, heartDrive);
                _heartbeatSource.volume = Mathf.MoveTowards(_heartbeatSource.volume, targetHeartVol, dt * 0.55f);
                _heartbeatSource.pitch = Mathf.Lerp(_heartbeatSource.pitch, targetHeartPitch, 1f - Mathf.Exp(-3.5f * dt));
            }
        }

        public void SetZoneAmbience(AudioZone zone)
        {
            EnsureInitialized();
            if (_hasZoneStarted && zone == _currentZone)
            {
                var curSrc = _usingSourceA ? _ambSourceA : _ambSourceB;
                if (curSrc != null && curSrc.isPlaying) return;
            }

            bool firstStart = !_hasZoneStarted;
            _currentZone = zone;
            _hasZoneStarted = true;

            if (!_zoneClips.TryGetValue(zone, out AudioClip nextClip) || nextClip == null)
            {
                return;
            }

            float zoneGain = GetZoneBaseGain(zone);
            // Pick whichever channel is quieter so an interrupted crossfade never cuts off the louder bed
            _usingSourceA = firstStart || _currentWeightA <= _currentWeightB;
            AudioSource target = _usingSourceA ? _ambSourceA : _ambSourceB;
            if (_usingSourceA)
            {
                _zoneGainA = zoneGain;
                _currentWeightA = firstStart ? 1f : 0f;
            }
            else
            {
                _zoneGainB = zoneGain;
                _currentWeightB = firstStart ? 1f : 0f;
            }

            _fadeStartWeightA = _currentWeightA;
            _fadeStartWeightB = _currentWeightB;

            if (target != null)
            {
                target.clip = nextClip;
                target.loop = true;
                target.volume = firstStart ? zoneGain * AmbienceVolume : 0f;
                target.Play();
            }

            _crossfadeT = firstStart ? 1f : 0f;
        }

        public void SetPhysiologicalState(float heat01, float vertigo01, bool catharsisActive = false)
        {
            EnsureInitialized();
            _targetHeat = Mathf.Clamp01(heat01);
            _targetVertigo = Mathf.Clamp01(vertigo01);
            _catharsisActive = catharsisActive;
            if (catharsisActive)
            {
                _currentCutoffHz = 22000f;
                if (_ambLowPassA != null) _ambLowPassA.cutoffFrequency = 22000f;
                if (_ambLowPassB != null) _ambLowPassB.cutoffFrequency = 22000f;
            }
        }

        public void SetVolumes(float ambience01, float sfx01)
        {
            AmbienceVolume = Mathf.Clamp01(ambience01);
            SfxVolume = Mathf.Clamp01(sfx01);
        }

        public void PlayUiTick()
        {
            PlayOneShotVaried(_uiTickClip, 0.55f, 0.97f, 1.03f);
        }

        public void PlayChoiceConfirm(bool hypocritical)
        {
            PlayOneShotVaried(hypocritical ? _choiceMaskClip : _choiceHonestClip, 0.78f, 0.98f, 1.02f);
        }

        public void PlayCalendarFlip()
        {
            PlayOneShotVaried(_calendarFlipClip, 0.80f, 0.96f, 1.04f);
        }

        public void PlayFootstep(string surface = "wood")
        {
            EnsureInitialized();
            string key = NormalizeSurface(surface);
            if (!_footstepClips.TryGetValue(key, out AudioClip clip) || clip == null)
            {
                clip = ProceduralSfxSynthesizer.CreateFootstep(key);
                _footstepClips[key] = clip;
            }
            PlayOneShotVaried(clip, 0.62f, 0.94f, 1.06f);
        }

        public void PlayGavelStrike()
        {
            PlayOneShotVaried(_gavelClip, 0.92f, 0.97f, 1.03f);
        }

        public void PlayPuppetSnap()
        {
            PlayOneShotVaried(_puppetSnapClip, 0.84f, 0.96f, 1.04f);
        }

        public void PlayCigaretteDraw()
        {
            PlayOneShotVaried(_cigaretteClip, 0.72f, 0.96f, 1.04f);
        }

        public void PlayTriggerClick()
        {
            PlayOneShotVaried(_triggerClickClip, 0.88f, 0.98f, 1.02f);
        }

        public void PlayGunshotEcho()
        {
            EnsureInitialized();
            if (_musicalSource != null && _gunshotClip != null)
            {
                _musicalSource.pitch = 1f;
                _musicalSource.PlayOneShot(_gunshotClip, 0.96f * SfxVolume);
            }
        }

        public void PlayInteractChime()
        {
            PlayOneShotVaried(_interactChimeClip, 0.72f, 0.97f, 1.03f);
        }

        public void PlayPaperTear()
        {
            PlayOneShotVaried(_paperTearClip, 0.90f, 0.96f, 1.04f);
        }

        public void PlayCardSelect()
        {
            PlayOneShotVaried(_cardSelectClip, 0.82f, 0.97f, 1.04f);
        }

        public void TriggerCatharsisChord()
        {
            EnsureInitialized();
            _catharsisActive = true;
            _currentCutoffHz = 22000f;
            if (_ambLowPassA != null) _ambLowPassA.cutoffFrequency = 22000f;
            if (_ambLowPassB != null) _ambLowPassB.cutoffFrequency = 22000f;

            if (_musicalSource != null && _catharsisChordClip != null)
            {
                _musicalSource.pitch = 1f;
                _musicalSource.PlayOneShot(_catharsisChordClip, 0.95f * SfxVolume);
            }
        }

        private void PlayOneShotVaried(AudioClip clip, float gain, float pitchMin, float pitchMax)
        {
            EnsureInitialized();
            if (_sfxSource == null || clip == null) return;
            _sfxSource.pitch = Random.Range(pitchMin, pitchMax);
            _sfxSource.PlayOneShot(clip, gain * SfxVolume);
        }

        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            CleanupRigChildren();

            _ambSourceA = CreateChildAudioSource("AmbienceSource_A", loop: true, withLowPass: true, out _ambLowPassA);
            _ambSourceB = CreateChildAudioSource("AmbienceSource_B", loop: true, withLowPass: true, out _ambLowPassB);
            _tinnitusSource = CreateChildAudioSource("Phys_TinnitusSource", loop: true, withLowPass: false, out _);
            _heartbeatSource = CreateChildAudioSource("Phys_HeartbeatSource", loop: true, withLowPass: false, out _);
            _sfxSource = CreateChildAudioSource("Sfx_OneShotSource", loop: false, withLowPass: false, out _);
            _musicalSource = CreateChildAudioSource("Sfx_MusicalSource", loop: false, withLowPass: false, out _);

            // Synthesize and cache all procedural AudioClips once
            AudioClip algiersClip = ProceduralSfxSynthesizer.CreateAlgiersAmbience();
            _zoneClips[AudioZone.Title] = algiersClip;
            _zoneClips[AudioZone.Vigil] = ProceduralSfxSynthesizer.CreateVigilAmbience();
            _zoneClips[AudioZone.Algiers] = algiersClip;
            _zoneClips[AudioZone.Beach] = ProceduralSfxSynthesizer.CreateBeachAmbience();
            _zoneClips[AudioZone.Courtroom] = ProceduralSfxSynthesizer.CreateCourtroomAmbience();
            _zoneClips[AudioZone.PrisonNight] = ProceduralSfxSynthesizer.CreatePrisonNightAmbience();

            _tinnitusClip = ProceduralSfxSynthesizer.CreateTinnitusLoop();
            _heartbeatClip = ProceduralSfxSynthesizer.CreateHeartbeatLoop();
            _uiTickClip = ProceduralSfxSynthesizer.CreateUiTick();
            _choiceHonestClip = ProceduralSfxSynthesizer.CreateChoiceConfirm(false);
            _choiceMaskClip = ProceduralSfxSynthesizer.CreateChoiceConfirm(true);
            _calendarFlipClip = ProceduralSfxSynthesizer.CreateCalendarFlip();
            _gavelClip = ProceduralSfxSynthesizer.CreateGavelStrike();
            _puppetSnapClip = ProceduralSfxSynthesizer.CreatePuppetSnap();
            _cigaretteClip = ProceduralSfxSynthesizer.CreateCigaretteDraw();
            _triggerClickClip = ProceduralSfxSynthesizer.CreateTriggerClick();
            _gunshotClip = ProceduralSfxSynthesizer.CreateGunshotEcho();
            _interactChimeClip = ProceduralSfxSynthesizer.CreateInteractChime();
            _catharsisChordClip = ProceduralSfxSynthesizer.CreateCatharsisChord();
            _paperTearClip = ProceduralSfxSynthesizer.CreatePaperTear();
            _cardSelectClip = ProceduralSfxSynthesizer.CreateCardSelect();

            _footstepClips["wood"] = ProceduralSfxSynthesizer.CreateFootstep("wood");
            _footstepClips["sand"] = ProceduralSfxSynthesizer.CreateFootstep("sand");
            _footstepClips["tar"] = ProceduralSfxSynthesizer.CreateFootstep("tar");
            _footstepClips["stone"] = ProceduralSfxSynthesizer.CreateFootstep("stone");

            if (_tinnitusSource != null)
            {
                _tinnitusSource.clip = _tinnitusClip;
                _tinnitusSource.volume = 0f;
                if (Application.isPlaying) _tinnitusSource.Play();
            }

            if (_heartbeatSource != null)
            {
                _heartbeatSource.clip = _heartbeatClip;
                _heartbeatSource.volume = 0f;
                if (Application.isPlaying) _heartbeatSource.Play();
            }
        }

        private AudioSource CreateChildAudioSource(string childName, bool loop, bool withLowPass, out AudioLowPassFilter lowPass)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.loop = loop;
            src.volume = 0f;
            src.dopplerLevel = 0f;

            if (withLowPass)
            {
                lowPass = go.AddComponent<AudioLowPassFilter>();
                lowPass.cutoffFrequency = 18000f;
                lowPass.lowpassResonanceQ = 1.0f;
            }
            else
            {
                lowPass = null;
            }

            return src;
        }

        private void CleanupRigChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (child.name.StartsWith("AmbienceSource_") || child.name.StartsWith("Phys_") || child.name.StartsWith("Sfx_"))
                {
                    SafeDestroy(child);
                }
            }
        }

        private static float GetZoneBaseGain(AudioZone zone)
        {
            switch (zone)
            {
                case AudioZone.Title: return 0.56f;
                case AudioZone.Vigil: return 0.78f;
                case AudioZone.Algiers: return 0.82f;
                case AudioZone.Beach: return 0.92f;
                case AudioZone.Courtroom: return 0.80f;
                case AudioZone.PrisonNight: return 0.85f;
                default: return 0.78f;
            }
        }

        private static string NormalizeSurface(string surface)
        {
            if (string.IsNullOrWhiteSpace(surface)) return "wood";
            string s = surface.Trim().ToLowerInvariant();
            if (s.Contains("sand") || s.Contains("beach")) return "sand";
            if (s.Contains("tar") || s.Contains("asphalt") || s.Contains("road")) return "tar";
            if (s.Contains("stone") || s.Contains("prison") || s.Contains("tile")) return "stone";
            return "wood";
        }

        private void OnDestroy()
        {
            var destroyed = new HashSet<AudioClip>();
            foreach (var kv in _zoneClips)
            {
                if (kv.Value != null && destroyed.Add(kv.Value)) SafeDestroy(kv.Value);
            }
            _zoneClips.Clear();

            foreach (var kv in _footstepClips)
            {
                if (kv.Value != null && destroyed.Add(kv.Value)) SafeDestroy(kv.Value);
            }
            _footstepClips.Clear();

            DestroyClip(_tinnitusClip, destroyed);
            DestroyClip(_heartbeatClip, destroyed);
            DestroyClip(_uiTickClip, destroyed);
            DestroyClip(_choiceHonestClip, destroyed);
            DestroyClip(_choiceMaskClip, destroyed);
            DestroyClip(_calendarFlipClip, destroyed);
            DestroyClip(_gavelClip, destroyed);
            DestroyClip(_puppetSnapClip, destroyed);
            DestroyClip(_cigaretteClip, destroyed);
            DestroyClip(_triggerClickClip, destroyed);
            DestroyClip(_gunshotClip, destroyed);
            DestroyClip(_interactChimeClip, destroyed);
            DestroyClip(_catharsisChordClip, destroyed);
            DestroyClip(_paperTearClip, destroyed);
            DestroyClip(_cardSelectClip, destroyed);
        }

        private static void DestroyClip(AudioClip clip, HashSet<AudioClip> destroyed)
        {
            if (clip != null && destroyed.Add(clip))
            {
                SafeDestroy(clip);
            }
        }

        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
