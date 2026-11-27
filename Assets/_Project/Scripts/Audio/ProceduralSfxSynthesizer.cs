using System;
using UnityEngine;

namespace Outstander.Audio
{
    /// <summary>
    /// Pure static 44.1kHz PCM procedural synthesizer for Outstander V2.
    /// Generates warm, non-harsh, click-free Mediterranean ambiences, physiological layers,
    /// and tactile SFX via AudioClip.Create with seamless crossfaded loops and soft limiting.
    /// </summary>
    public static class ProceduralSfxSynthesizer
    {
        public const int SampleRate = 44100;
        private const float TwoPi = Mathf.PI * 2f;

        // =====================================================================
        // SEAMLESS LOOPING AMBIENT BEDS (STEREO, 5-6s WITH CROSSFADED WRAP)
        // =====================================================================

        public static AudioClip CreateVigilAmbience()
        {
            const float duration = 5.0f;
            const float crossfade = 0.45f;
            const int channels = 2;
            int loopFrames = Mathf.RoundToInt(duration * SampleRate);
            int totalFrames = loopFrames + Mathf.RoundToInt(crossfade * SampleRate);
            float[] raw = new float[totalFrames * channels];

            var rng = new System.Random(101);
            var airL = new OnePoleFilter();
            var airR = new OnePoleFilter();
            var resL = new BiquadFilter();
            var resR = new BiquadFilter();
            resL.SetBandPass(240f, 1.4f);
            resR.SetBandPass(255f, 1.4f);

            float flyPhase = 0f;

            for (int i = 0; i < totalFrames; i++)
            {
                float t = (float)i / SampleRate;
                float wrapT = (i % loopFrames) / (float)SampleRate;

                // Warm incandescent room hum (60Hz + 120Hz + subtle 180Hz) with slow warmth breath
                float humMod = 0.88f + 0.12f * Mathf.Sin(TwoPi * (1f / duration) * t);
                float hum = (Mathf.Sin(TwoPi * 60f * t) * 0.55f
                           + Mathf.Sin(TwoPi * 120f * t + 0.4f) * 0.28f
                           + Mathf.Sin(TwoPi * 180f * t + 1.1f) * 0.08f) * 0.055f * humMod;

                // Soft enclosed room air resonance
                float nL = NextWhite(rng);
                float nR = NextWhite(rng);
                float roomL = airL.LowPass(nL, 380f) * 0.065f + resL.Process(nL) * 0.032f;
                float roomR = airR.LowPass(nR, 360f) * 0.065f + resR.Process(nR) * 0.032f;

                // Subtle distant passing fly buzz once per loop (soft, realistic, never harsh)
                float flyDist = (wrapT - 2.65f) / 0.55f;
                float flyEnv = Mathf.Exp(-flyDist * flyDist);
                float flyFreq = 182f + 16f * Mathf.Sin(TwoPi * 1.4f * t);
                flyPhase += TwoPi * flyFreq / SampleRate;
                float flySig = (Mathf.Sin(flyPhase) * 0.65f + Mathf.Sin(flyPhase * 2f) * 0.25f + Mathf.Sin(flyPhase * 3f) * 0.1f)
                               * 0.024f * flyEnv * (0.7f + 0.3f * Mathf.Sin(TwoPi * 19f * t));
                float pan = 0.5f + 0.35f * Mathf.Sin(flyDist * 1.5f);

                raw[i * 2] = hum + roomL + flySig * (1f - pan);
                raw[i * 2 + 1] = hum * 0.96f + roomR + flySig * pan;
            }

            float[] looped = WrapSeamlessLoop(raw, loopFrames, channels, crossfade);
            SoftLimitAndNormalize(looped, 0.38f);
            return BuildClip("Amb_Vigil", looped, channels);
        }

        public static AudioClip CreateAlgiersAmbience()
        {
            const float duration = 6.0f;
            const float crossfade = 0.55f;
            const int channels = 2;
            int loopFrames = Mathf.RoundToInt(duration * SampleRate);
            int totalFrames = loopFrames + Mathf.RoundToInt(crossfade * SampleRate);
            float[] raw = new float[totalFrames * channels];

            var rng = new System.Random(202);
            var cicada1 = new BiquadFilter();
            var cicada2 = new BiquadFilter();
            var cicada3 = new BiquadFilter();
            cicada1.SetBandPass(4350f, 4.2f);
            cicada2.SetBandPass(5050f, 4.8f);
            cicada3.SetBandPass(5650f, 5.0f);

            var breezeL = new BiquadFilter();
            var breezeR = new BiquadFilter();
            breezeL.SetBandPass(340f, 0.85f);
            breezeR.SetBandPass(380f, 0.85f);

            var warmL = new OnePoleFilter();
            var warmR = new OnePoleFilter();

            for (int i = 0; i < totalFrames; i++)
            {
                float t = (float)i / SampleRate;
                float n1 = NextWhite(rng);
                float n2 = NextWhite(rng);

                // Amplitude-modulated Mediterranean cicada chorus (4.2kHz-5.8kHz, pleasant shimmer)
                float pulseA = 0.5f + 0.5f * Mathf.Sin(TwoPi * 13.5f * t);
                float swellA = 0.55f + 0.45f * Mathf.Sin(TwoPi * (2f / duration) * t);
                float pulseB = 0.5f + 0.5f * Mathf.Sin(TwoPi * 16.0f * t + 1.2f);
                float swellB = 0.50f + 0.50f * Mathf.Sin(TwoPi * (1f / duration) * t + 2.1f);

                float cL = cicada1.Process(n1) * pulseA * swellA * 0.14f
                         + cicada2.Process(n2) * pulseB * swellB * 0.09f;
                float cR = cicada2.Process(n1) * pulseB * swellB * 0.11f
                         + cicada3.Process(n2) * pulseA * swellA * 0.11f;

                // Gentle Mediterranean coastal breeze & sunlit harbor air
                float windL = 0.62f + 0.38f * Mathf.Sin(TwoPi * (1f / duration) * t + 0.3f);
                float windR = 0.62f + 0.38f * Mathf.Sin(TwoPi * (1f / duration) * t + 1.1f);
                float bL = breezeL.Process(n1) * 0.14f * windL + warmL.LowPass(n1, 190f) * 0.09f;
                float bR = breezeR.Process(n2) * 0.14f * windR + warmR.LowPass(n2, 195f) * 0.09f;

                raw[i * 2] = cL + bL;
                raw[i * 2 + 1] = cR + bR;
            }

            float[] looped = WrapSeamlessLoop(raw, loopFrames, channels, crossfade);
            SoftLimitAndNormalize(looped, 0.46f);
            return BuildClip("Amb_Algiers", looped, channels);
        }

        public static AudioClip CreateBeachAmbience()
        {
            const float duration = 6.0f;
            const float crossfade = 0.60f;
            const int channels = 2;
            int loopFrames = Mathf.RoundToInt(duration * SampleRate);
            int totalFrames = loopFrames + Mathf.RoundToInt(crossfade * SampleRate);
            float[] raw = new float[totalFrames * channels];

            var rng = new System.Random(303);
            var surfLowL = new OnePoleFilter();
            var surfLowR = new OnePoleFilter();
            var surfFoamL = new BiquadFilter();
            var surfFoamR = new BiquadFilter();
            surfFoamL.SetBandPass(1150f, 0.9f);
            surfFoamR.SetBandPass(1280f, 0.9f);

            var heatShimmerL = new BiquadFilter();
            var heatShimmerR = new BiquadFilter();
            heatShimmerL.SetBandPass(4850f, 4.5f);
            heatShimmerR.SetBandPass(5450f, 4.8f);

            for (int i = 0; i < totalFrames; i++)
            {
                float t = (float)i / SampleRate;
                float nL = NextWhite(rng);
                float nR = NextWhite(rng);

                // Rhythmic rolling Mediterranean surf swells (integer cycle frequencies over 6s)
                float wave1 = 0.5f + 0.5f * Mathf.Sin(TwoPi * (1f / duration) * t - 0.8f);
                float wave2 = 0.5f + 0.5f * Mathf.Sin(TwoPi * (2f / duration) * t + 0.6f);
                float swell = Mathf.Pow(wave1, 1.6f) * 0.72f + Mathf.Pow(wave2, 2.0f) * 0.28f;
                float foamEnv = Mathf.Pow(wave1, 3.0f);

                float cutoff = Mathf.Lerp(210f, 920f, swell);
                float sL = surfLowL.LowPass(nL, cutoff) * (0.20f + 0.24f * swell)
                         + surfFoamL.Process(nL) * (0.04f + 0.12f * foamEnv);
                float sR = surfLowR.LowPass(nR, cutoff * 1.04f) * (0.20f + 0.24f * swell)
                         + surfFoamR.Process(nR) * (0.04f + 0.12f * foamEnv);

                // Intense scorching 42C heat cicada shimmer + subtle low solar pressure
                float shimmerMod = 0.65f + 0.35f * Mathf.Sin(TwoPi * 15.0f * t);
                float hL = heatShimmerL.Process(nL) * 0.14f * shimmerMod;
                float hR = heatShimmerR.Process(nR) * 0.14f * shimmerMod;
                float heatHum = Mathf.Sin(TwoPi * 78f * t) * 0.025f;

                raw[i * 2] = sL + hL + heatHum;
                raw[i * 2 + 1] = sR + hR + heatHum;
            }

            float[] looped = WrapSeamlessLoop(raw, loopFrames, channels, crossfade);
            SoftLimitAndNormalize(looped, 0.52f);
            return BuildClip("Amb_Beach", looped, channels);
        }

        public static AudioClip CreateCourtroomAmbience()
        {
            const float duration = 5.0f;
            const float crossfade = 0.50f;
            const int channels = 2;
            int loopFrames = Mathf.RoundToInt(duration * SampleRate);
            int totalFrames = loopFrames + Mathf.RoundToInt(crossfade * SampleRate);
            float[] raw = new float[totalFrames * channels];

            var rng = new System.Random(404);
            var form1 = new BiquadFilter();
            var form2 = new BiquadFilter();
            var form3 = new BiquadFilter();
            var hallWood = new BiquadFilter();
            form1.SetBandPass(260f, 2.2f);
            form2.SetBandPass(540f, 2.6f);
            form3.SetBandPass(960f, 3.0f);
            hallWood.SetBandPass(155f, 1.5f);

            for (int i = 0; i < totalFrames; i++)
            {
                float t = (float)i / SampleRate;
                float nL = NextWhite(rng);
                float nR = NextWhite(rng);

                // Asynchronous hushed courtroom murmur syllables
                float m1 = 0.55f + 0.45f * Mathf.Sin(TwoPi * 2.4f * t + Mathf.Sin(TwoPi * 0.6f * t));
                float m2 = 0.55f + 0.45f * Mathf.Sin(TwoPi * 3.2f * t + 1.7f);
                float m3 = 0.50f + 0.50f * Mathf.Sin(TwoPi * 1.8f * t + 3.1f);

                float voiceA = form1.Process(nL) * m1 * 0.16f + form2.Process(nR) * m2 * 0.10f;
                float voiceB = form2.Process(nL) * m3 * 0.10f + form3.Process(nR) * m1 * 0.06f;
                float woodRes = hallWood.Process((nL + nR) * 0.5f) * 0.14f;

                raw[i * 2] = voiceA + woodRes;
                raw[i * 2 + 1] = voiceB + woodRes * 0.94f;
            }

            float[] looped = WrapSeamlessLoop(raw, loopFrames, channels, crossfade);
            SoftLimitAndNormalize(looped, 0.42f);
            return BuildClip("Amb_Courtroom", looped, channels);
        }

        public static AudioClip CreatePrisonNightAmbience()
        {
            const float duration = 6.0f;
            const float crossfade = 0.60f;
            const int channels = 2;
            int loopFrames = Mathf.RoundToInt(duration * SampleRate);
            int totalFrames = loopFrames + Mathf.RoundToInt(crossfade * SampleRate);
            float[] raw = new float[totalFrames * channels];

            var rng = new System.Random(505);
            var nightAirL = new OnePoleFilter();
            var nightAirR = new OnePoleFilter();

            // Camusian "gentle indifference of the world": Am -> Fmaj7 -> Cmaj7 sustained tender cello+piano harmonics
            float[][] chords =
            {
                new[] { 110.00f, 164.81f, 220.00f, 261.63f, 329.63f }, // A minor
                new[] { 87.31f, 130.81f, 174.61f, 220.00f, 329.63f },  // F major 7
                new[] { 130.81f, 196.00f, 246.94f, 329.63f, 392.00f }  // C major 7
            };
            float[] chordStarts = { 0.0f, 2.0f, 4.0f };
            const float chordDur = 2.45f;

            for (int i = 0; i < totalFrames; i++)
            {
                float t = (float)i / SampleRate;
                float localT = (i % loopFrames) / (float)SampleRate;

                // Cool nocturnal breeze
                float nL = NextWhite(rng);
                float nR = NextWhite(rng);
                float airBreath = 0.72f + 0.28f * Mathf.Sin(TwoPi * (1f / duration) * t);
                float l = nightAirL.LowPass(nL, 320f) * 0.055f * airBreath;
                float r = nightAirR.LowPass(nR, 300f) * 0.055f * airBreath;

                for (int c = 0; c < chords.Length; c++)
                {
                    float dt = localT - chordStarts[c];
                    if (dt < 0f) dt += duration;
                    if (dt >= 0f && dt < chordDur)
                    {
                        float attack = Mathf.Clamp01(dt / 0.42f);
                        float decay = Mathf.Exp(-dt * 1.15f);
                        float tailFade = Mathf.Clamp01((chordDur - dt) / 0.35f);
                        float env = attack * attack * decay * tailFade;

                        float[] notes = chords[c];
                        for (int n = 0; n < notes.Length; n++)
                        {
                            float freq = notes[n];
                            // Cello-like warmth on lower voices, delicate piano-bell overtone on upper voices
                            float baseTone = Mathf.Sin(TwoPi * freq * t);
                            float overtone = Mathf.Sin(TwoPi * freq * 2f * t) * (n < 2 ? 0.22f : 0.12f) * Mathf.Exp(-dt * 1.6f);
                            float weight = n == 0 ? 0.055f : 0.036f;
                            float sig = (baseTone + overtone) * weight * env;
                            float pan = 0.35f + 0.30f * (n / (float)(notes.Length - 1));
                            l += sig * (1f - pan);
                            r += sig * pan;
                        }
                    }
                }

                raw[i * 2] = l;
                raw[i * 2 + 1] = r;
            }

            float[] looped = WrapSeamlessLoop(raw, loopFrames, channels, crossfade);
            SoftLimitAndNormalize(looped, 0.38f);
            return BuildClip("Amb_PrisonNight", looped, channels);
        }

        // =====================================================================
        // LOOPING PHYSIOLOGICAL LAYERS (MONO, SEAMLESS)
        // =====================================================================

        public static AudioClip CreateTinnitusLoop()
        {
            const float duration = 4.0f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];

            // Snap frequencies to integer cycles over 4.0s for mathematical 100% click-free wrap
            float f1 = Mathf.Round(3620f * duration) / duration;
            float f1Beat = Mathf.Round(3621.5f * duration) / duration;
            float f2 = Mathf.Round(5430f * duration) / duration;

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float slowMod = 0.86f + 0.14f * Mathf.Sin(TwoPi * (1f / duration) * t);
                float sig = Mathf.Sin(TwoPi * f1 * t) * 0.56f
                          + Mathf.Sin(TwoPi * f1Beat * t) * 0.22f
                          + Mathf.Sin(TwoPi * f2 * t) * 0.22f;
                data[i] = sig * 0.24f * slowMod;
            }

            return BuildClip("Phys_Tinnitus", data, 1);
        }

        public static AudioClip CreateHeartbeatLoop()
        {
            const float duration = 1.05f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];
            var lp = new OnePoleFilter();

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float sig = 0f;

                // "Lub" at 0.06s: deep warm pitch-swept sub-bass (~62Hz -> 44Hz)
                float tLub = t - 0.06f;
                if (tLub >= 0f && tLub < 0.24f)
                {
                    float env = Mathf.Clamp01(tLub / 0.014f) * Mathf.Exp(-tLub * 16.5f);
                    float phase = TwoPi * (44f * tLub + 18f * (1f - Mathf.Exp(-tLub * 14f)) / 14f);
                    sig += (Mathf.Sin(phase) * 0.85f + Mathf.Sin(phase * 2f) * 0.25f) * env;
                }

                // "Dub" at 0.32s: tighter secondary thump (~54Hz -> 39Hz)
                float tDub = t - 0.32f;
                if (tDub >= 0f && tDub < 0.20f)
                {
                    float env = Mathf.Clamp01(tDub / 0.012f) * Mathf.Exp(-tDub * 21.0f);
                    float phase = TwoPi * (39f * tDub + 15f * (1f - Mathf.Exp(-tDub * 16f)) / 16f);
                    sig += (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2f) * 0.20f) * env * 0.78f;
                }

                data[i] = lp.LowPass(sig, 180f);
            }

            ApplyEdgeFade(data, 1, 0.008f, 0.015f);
            SoftLimitAndNormalize(data, 0.82f);
            return BuildClip("Phys_Heartbeat", data, 1);
        }

        // =====================================================================
        // ONE-SHOT TACTILE SFX
        // =====================================================================

        public static AudioClip CreateUiTick()
        {
            const float duration = 0.055f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];
            var rng = new System.Random(601);
            var bp = new BiquadFilter();
            bp.SetBandPass(2350f, 2.2f);

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 95f);
                float click = Mathf.Sin(TwoPi * 1950f * t) * 0.45f
                            + Mathf.Sin(TwoPi * 3400f * t) * 0.25f
                            + bp.Process(NextWhite(rng)) * 0.55f;
                data[i] = click * env;
            }

            ApplyEdgeFade(data, 1, 0.0015f, 0.008f);
            SoftLimitAndNormalize(data, 0.52f);
            return BuildClip("Sfx_UiTick", data, 1);
        }

        public static AudioClip CreateChoiceConfirm(bool hypocritical)
        {
            float duration = hypocritical ? 0.40f : 0.32f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];
            var rng = new System.Random(hypocritical ? 602 : 603);
            var bp = new BiquadFilter();
            bp.SetBandPass(hypocritical ? 1850f : 900f, 2.0f);

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                if (!hypocritical)
                {
                    // Warm wooden resonance for honest Camusian choice
                    float env = Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 11.5f);
                    float knockEnv = Mathf.Exp(-t * 65f);
                    float body = Mathf.Sin(TwoPi * 329.63f * t) * 0.65f
                               + Mathf.Sin(TwoPi * 659.25f * t) * 0.24f * Mathf.Exp(-t * 6f)
                               + Mathf.Sin(TwoPi * 493.88f * t) * 0.16f * Mathf.Exp(-t * 8f);
                    float knock = bp.Process(NextWhite(rng)) * 0.25f * knockEnv;
                    data[i] = (body + knock) * env;
                }
                else
                {
                    // Hollow metallic detuned rasp for hypocritical Mask choice
                    float env = Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t * 8.2f);
                    float raspEnv = Mathf.Exp(-t * 28f);
                    float metal = Mathf.Sin(TwoPi * 277.18f * t) * 0.42f
                                + Mathf.Sin(TwoPi * 293.66f * t) * 0.36f
                                + Mathf.Sin(TwoPi * 742.0f * t) * 0.22f * Mathf.Exp(-t * 5f)
                                + Mathf.Sin(TwoPi * 1215.0f * t) * 0.14f * Mathf.Exp(-t * 9f);
                    float rasp = bp.Process(NextWhite(rng)) * 0.32f * raspEnv;
                    data[i] = (metal + rasp) * env;
                }
            }

            ApplyEdgeFade(data, 1, 0.003f, 0.025f);
            SoftLimitAndNormalize(data, hypocritical ? 0.56f : 0.60f);
            return BuildClip(hypocritical ? "Sfx_ChoiceMask" : "Sfx_ChoiceHonest", data, 1);
        }

        public static AudioClip CreateCalendarFlip()
        {
            const float duration = 0.34f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];
            var rng = new System.Random(604);
            var paperBp = new BiquadFilter();
            var thudLp = new OnePoleFilter();

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float n = NextWhite(rng);

                // Page flip whoosh (0.00s -> 0.16s)
                float sig = 0f;
                if (t < 0.17f)
                {
                    float u = t / 0.17f;
                    float freq = Mathf.Lerp(950f, 3100f, u);
                    if ((i & 31) == 0) paperBp.SetBandPass(freq, 1.4f);
                    float pEnv = Mathf.Sin(u * Mathf.PI);
                    sig += paperBp.Process(n) * pEnv * 0.55f;
                }

                // Ink stamp / ledger settle thud at 0.13s
                float td = t - 0.13f;
                if (td >= 0f)
                {
                    float tEnv = Mathf.Clamp01(td / 0.004f) * Mathf.Exp(-td * 22f);
                    float thudPhase = TwoPi * (68f * td + 52f * (1f - Mathf.Exp(-td * 28f)) / 28f);
                    sig += thudLp.LowPass(Mathf.Sin(thudPhase), 260f) * tEnv * 0.72f;
                }

                data[i] = sig;
            }

            ApplyEdgeFade(data, 1, 0.004f, 0.025f);
            SoftLimitAndNormalize(data, 0.65f);
            return BuildClip("Sfx_CalendarFlip", data, 1);
        }

        public static AudioClip CreateFootstep(string surface)
        {
            string key = string.IsNullOrWhiteSpace(surface) ? "wood" : surface.Trim().ToLowerInvariant();
            const float duration = 0.21f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];
            var rng = new System.Random(605 + key.GetHashCode());

            if (key.Contains("sand") || key.Contains("beach"))
            {
                var grainBp = new BiquadFilter();
                grainBp.SetBandPass(2550f, 1.1f);
                var heelLp = new OnePoleFilter();

                for (int i = 0; i < frames; i++)
                {
                    float t = (float)i / SampleRate;
                    float n = NextWhite(rng);
                    float c1 = Mathf.Exp(-Mathf.Pow((t - 0.030f) / 0.026f, 2f));
                    float c2 = Mathf.Exp(-Mathf.Pow((t - 0.075f) / 0.032f, 2f)) * 0.75f;
                    float c3 = Mathf.Exp(-Mathf.Pow((t - 0.120f) / 0.035f, 2f)) * 0.45f;
                    float crunch = grainBp.Process(n) * (c1 + c2 + c3) * 0.58f;
                    float heel = heelLp.LowPass(Mathf.Sin(TwoPi * 92f * t) * Mathf.Exp(-t * 32f), 190f) * 0.35f;
                    data[i] = crunch + heel;
                }
            }
            else if (key.Contains("tar") || key.Contains("asphalt") || key.Contains("road"))
            {
                var stickyBp = new BiquadFilter();
                stickyBp.SetBandPass(1650f, 2.0f);
                var thudLp = new OnePoleFilter();

                for (int i = 0; i < frames; i++)
                {
                    float t = (float)i / SampleRate;
                    float n = NextWhite(rng);
                    float thudEnv = Mathf.Clamp01(t / 0.005f) * Mathf.Exp(-t * 26f);
                    float thud = thudLp.LowPass(Mathf.Sin(TwoPi * (52f * t + 42f * (1f - Mathf.Exp(-t * 24f)) / 24f)), 210f) * thudEnv * 0.85f;
                    // Subtle sticky hot tar peel at 0.085s
                    float peelEnv = Mathf.Exp(-Mathf.Pow((t - 0.095f) / 0.022f, 2f));
                    float peel = stickyBp.Process(n) * peelEnv * 0.28f;
                    data[i] = thud + peel;
                }
            }
            else if (key.Contains("stone") || key.Contains("prison") || key.Contains("tile"))
            {
                var tapBp = new BiquadFilter();
                tapBp.SetBandPass(1150f, 1.8f);

                for (int i = 0; i < frames; i++)
                {
                    float t = (float)i / SampleRate;
                    float env = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 42f);
                    float sig = (Mathf.Sin(TwoPi * 520f * t) * 0.35f
                               + Mathf.Sin(TwoPi * 1240f * t) * 0.22f
                               + tapBp.Process(NextWhite(rng)) * 0.55f) * env;
                    data[i] = sig;
                }
            }
            else
            {
                // Hollow wooden floor tap (default)
                var woodBp = new BiquadFilter();
                woodBp.SetBandPass(760f, 1.7f);

                for (int i = 0; i < frames; i++)
                {
                    float t = (float)i / SampleRate;
                    float env = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t * 28f);
                    float sig = (Mathf.Sin(TwoPi * 168f * t) * 0.62f
                               + Mathf.Sin(TwoPi * 342f * t) * 0.30f * Mathf.Exp(-t * 14f)
                               + woodBp.Process(NextWhite(rng)) * 0.32f * Mathf.Exp(-t * 45f)) * env;
                    data[i] = sig;
                }
            }

            ApplyEdgeFade(data, 1, 0.002f, 0.018f);
            SoftLimitAndNormalize(data, 0.52f);
            return BuildClip($"Sfx_Footstep_{key}", data, 1);
        }

        public static AudioClip CreateGavelStrike()
        {
            const float duration = 0.78f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];
            var rng = new System.Random(606);
            var strikeBp = new BiquadFilter();
            var hallBp = new BiquadFilter();
            strikeBp.SetBandPass(1350f, 1.6f);
            hallBp.SetBandPass(620f, 0.9f);

            float[] reflections = { 0.055f, 0.115f, 0.185f, 0.275f };
            float[] reflGains = { 0.30f, 0.20f, 0.13f, 0.08f };

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float n = NextWhite(rng);

                // Sharp resonant courtroom wood block strike
                float hitEnv = Mathf.Clamp01(t / 0.0015f) * Mathf.Exp(-t * 20f);
                float crackEnv = Mathf.Exp(-t * 85f);
                float wood = (Mathf.Sin(TwoPi * 215f * t) * 0.65f
                            + Mathf.Sin(TwoPi * 485f * t) * 0.42f * Mathf.Exp(-t * 10f)
                            + Mathf.Sin(TwoPi * 930f * t) * 0.24f * Mathf.Exp(-t * 18f)) * hitEnv;
                float crack = strikeBp.Process(n) * 0.65f * crackEnv;

                // Dry courtroom wooden hall tail
                float hallEnv = Mathf.Clamp01((t - 0.01f) / 0.025f) * Mathf.Exp(-t * 5.8f);
                float hall = hallBp.Process(n) * 0.24f * hallEnv;
                for (int r = 0; r < reflections.Length; r++)
                {
                    float rt = t - reflections[r];
                    if (rt >= 0f && rt < 0.12f)
                    {
                        float rEnv = Mathf.Exp(-rt * 28f);
                        hall += (Mathf.Sin(TwoPi * 215f * rt) * 0.45f + Mathf.Sin(TwoPi * 485f * rt) * 0.25f) * rEnv * reflGains[r];
                    }
                }

                data[i] = wood + crack + hall;
            }

            ApplyEdgeFade(data, 1, 0.0015f, 0.05f);
            SoftLimitAndNormalize(data, 0.80f);
            return BuildClip("Sfx_GavelStrike", data, 1);
        }

        public static AudioClip CreatePuppetSnap()
        {
            const float duration = 0.44f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];
            var rng = new System.Random(607);
            var woodBp = new BiquadFilter();
            woodBp.SetBandPass(860f, 2.2f);

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float n = NextWhite(rng);

                // Taut silver wire twang with brief pitch tension snap
                float wireEnv = Mathf.Clamp01(t / 0.002f) * Mathf.Exp(-t * 9.5f);
                float pitchBend = 1f + 0.06f * Mathf.Exp(-t * 40f);
                float f0 = 587.33f * pitchBend;
                float wire = (Mathf.Sin(TwoPi * f0 * t) * 0.55f
                            + Mathf.Sin(TwoPi * f0 * 2.01f * t) * 0.30f * Mathf.Exp(-t * 6f)
                            + Mathf.Sin(TwoPi * f0 * 3.03f * t) * 0.16f * Mathf.Exp(-t * 11f)) * wireEnv;

                // Crisp wooden cross-paddle clack at 0.022s
                float tc = t - 0.022f;
                float clack = 0f;
                if (tc >= 0f)
                {
                    float cEnv = Mathf.Clamp01(tc / 0.0015f) * Mathf.Exp(-tc * 45f);
                    clack = (Mathf.Sin(TwoPi * 390f * tc) * 0.45f
                           + Mathf.Sin(TwoPi * 835f * tc) * 0.35f
                           + woodBp.Process(n) * 0.55f) * cEnv * 0.85f;
                }

                data[i] = wire + clack;
            }

            ApplyEdgeFade(data, 1, 0.0015f, 0.03f);
            SoftLimitAndNormalize(data, 0.72f);
            return BuildClip("Sfx_PuppetSnap", data, 1);
        }

        public static AudioClip CreateCigaretteDraw()
        {
            const float duration = 0.68f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];
            var rng = new System.Random(608);
            var breathBp = new BiquadFilter();
            var crackleHp = new BiquadFilter();
            crackleHp.SetBandPass(4100f, 1.8f);

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float u = t / duration;
                float n = NextWhite(rng);

                if ((i & 63) == 0)
                {
                    breathBp.SetBandPass(Mathf.Lerp(920f, 2250f, u), 1.3f);
                }

                // Soft airy inhale envelope
                float breathEnv = Mathf.Sin(u * Mathf.PI) * Mathf.Clamp01(t / 0.08f);
                float inhale = breathBp.Process(n) * breathEnv * 0.42f;

                // Sparse warm ember tobacco crackles
                float pop = (rng.NextDouble() > 0.9965) ? NextWhite(rng) * 1.4f : 0f;
                float crackle = crackleHp.Process(pop) * breathEnv * 0.48f;

                data[i] = inhale + crackle;
            }

            ApplyEdgeFade(data, 1, 0.025f, 0.06f);
            SoftLimitAndNormalize(data, 0.48f);
            return BuildClip("Sfx_CigaretteDraw", data, 1);
        }

        public static AudioClip CreateTriggerClick()
        {
            const float duration = 0.16f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];
            var rng = new System.Random(609);
            var steelBp = new BiquadFilter();
            steelBp.SetBandPass(2650f, 2.4f);

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float n = NextWhite(rng);
                float sig = 0f;

                // Initial metallic sear resistance click at 0.008s
                float t1 = t - 0.008f;
                if (t1 >= 0f && t1 < 0.045f)
                {
                    float e1 = Mathf.Exp(-t1 * 115f);
                    sig += (Mathf.Sin(TwoPi * 1780f * t1) * 0.45f + steelBp.Process(n) * 0.50f) * e1 * 0.55f;
                }

                // Heavy dry mechanical cylinder/hammer release clack at 0.052s
                float t2 = t - 0.052f;
                if (t2 >= 0f)
                {
                    float e2 = Mathf.Clamp01(t2 / 0.0012f) * Mathf.Exp(-t2 * 52f);
                    float metal = Mathf.Sin(TwoPi * 1120f * t2) * 0.42f
                                + Mathf.Sin(TwoPi * 2890f * t2) * 0.30f * Mathf.Exp(-t2 * 20f)
                                + Mathf.Sin(TwoPi * 4320f * t2) * 0.18f * Mathf.Exp(-t2 * 30f)
                                + steelBp.Process(n) * 0.48f;
                    sig += metal * e2;
                }

                data[i] = sig;
            }

            ApplyEdgeFade(data, 1, 0.0015f, 0.015f);
            SoftLimitAndNormalize(data, 0.72f);
            return BuildClip("Sfx_TriggerClick", data, 1);
        }

        public static AudioClip CreateGunshotEcho()
        {
            const float duration = 2.65f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];
            var rng = new System.Random(610);
            var crackBp = new BiquadFilter();
            var tailLp = new OnePoleFilter();
            crackBp.SetBandPass(1450f, 0.7f);

            float[] echoTimes = { 0.28f, 0.74f, 1.32f };
            float[] echoGains = { 0.40f, 0.24f, 0.13f };
            float[] echoCutoffs = { 1100f, 720f, 440f };
            var echoFilters = new[] { new OnePoleFilter(), new OnePoleFilter(), new OnePoleFilter() };

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float n = NextWhite(rng);

                // Punchy Mediterranean beach gunshot crack (controlled, never harsh)
                float crackEnv = Mathf.Clamp01(t / 0.0015f) * Mathf.Exp(-t * 16f);
                float bodyEnv = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t * 11f);
                float punchPhase = TwoPi * (52f * t + 140f * (1f - Mathf.Exp(-t * 28f)) / 28f);
                float blast = (crackBp.Process(n) * 0.95f * crackEnv
                             + Mathf.Sin(punchPhase) * 0.75f * bodyEnv);

                // Long rolling sunlit coastal echo across sand & cliff walls
                float tailEnv = Mathf.Clamp01((t - 0.015f) / 0.05f) * Mathf.Exp(-t * 1.95f);
                float tailCutoff = Mathf.Lerp(1600f, 260f, Mathf.Clamp01(t / 2.2f));
                float echo = tailLp.LowPass(n, tailCutoff) * tailEnv * 0.42f;

                for (int e = 0; e < echoTimes.Length; e++)
                {
                    float te = t - echoTimes[e];
                    if (te >= 0f && te < 0.75f)
                    {
                        float eEnv = Mathf.Clamp01(te / 0.025f) * Mathf.Exp(-te * 4.8f);
                        echo += echoFilters[e].LowPass(n, echoCutoffs[e]) * eEnv * echoGains[e];
                    }
                }

                data[i] = (float)Math.Tanh((blast + echo) * 1.35f);
            }

            ApplyEdgeFade(data, 1, 0.0015f, 0.12f);
            SoftLimitAndNormalize(data, 0.84f);
            return BuildClip("Sfx_GunshotEcho", data, 1);
        }

        public static AudioClip CreateInteractChime()
        {
            const float duration = 0.28f;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames];

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t * 13.5f);
                float ping = Mathf.Sin(TwoPi * 1046.50f * t) * 0.58f
                           + Mathf.Sin(TwoPi * 1567.98f * t) * 0.30f * Mathf.Exp(-t * 5f)
                           + Mathf.Sin(TwoPi * 2637.02f * t) * 0.12f * Mathf.Exp(-t * 12f);
                data[i] = ping * env;
            }

            ApplyEdgeFade(data, 1, 0.002f, 0.025f);
            SoftLimitAndNormalize(data, 0.48f);
            return BuildClip("Sfx_InteractChime", data, 1);
        }

        public static AudioClip CreateCatharsisChord()
        {
            const float duration = 3.2f;
            const int channels = 2;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames * channels];

            // Luminous Cmaj9 open-fifth cello + piano harmonic bloom
            float[] freqs = { 65.41f, 98.00f, 130.81f, 196.00f, 293.66f, 329.63f, 493.88f, 587.33f };
            float[] delays = { 0.00f, 0.02f, 0.04f, 0.06f, 0.085f, 0.105f, 0.13f, 0.155f };
            float[] gains = { 0.30f, 0.26f, 0.28f, 0.24f, 0.20f, 0.22f, 0.16f, 0.14f };
            float[] pans = { 0.50f, 0.44f, 0.56f, 0.36f, 0.64f, 0.30f, 0.70f, 0.50f };

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float l = 0f;
                float r = 0f;

                for (int n = 0; n < freqs.Length; n++)
                {
                    float dt = t - delays[n];
                    if (dt < 0f) continue;

                    float attack = Mathf.Clamp01(dt / (n < 3 ? 0.18f : 0.045f));
                    float decay = Mathf.Exp(-dt * (n < 3 ? 0.72f : 0.98f));
                    float env = attack * attack * decay;

                    float f = freqs[n];
                    float tone = Mathf.Sin(TwoPi * f * dt)
                               + Mathf.Sin(TwoPi * f * 2f * dt) * 0.26f * Mathf.Exp(-dt * 1.4f)
                               + Mathf.Sin(TwoPi * f * 3f * dt) * 0.09f * Mathf.Exp(-dt * 2.5f);
                    float sig = tone * gains[n] * env;
                    l += sig * (1f - pans[n]);
                    r += sig * pans[n];
                }

                data[i * 2] = l;
                data[i * 2 + 1] = r;
            }

            ApplyEdgeFade(data, channels, 0.012f, 0.35f);
            SoftLimitAndNormalize(data, 0.80f);
            return BuildClip("Sfx_CatharsisChord", data, channels);
        }

        /// <summary>
        /// Authentic multi-stage handmade cotton-paper rip (~0.44s stereo):
        /// brief tension pinch -> sweeping jagged fibrous tear with micro-fiber crackles -> crisp final snap & flutter tail.
        /// </summary>
        public static AudioClip CreatePaperTear()
        {
            const float duration = 0.44f;
            const int channels = 2;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames * channels];

            var rng = new System.Random(611);
            var tearBandL = new BiquadFilter();
            var tearBandR = new BiquadFilter();
            var fiberHighL = new BiquadFilter();
            var fiberHighR = new BiquadFilter();
            var bodyBand = new BiquadFilter();
            bodyBand.SetBandPass(540f, 1.3f);

            // Deterministic jagged fiber snap pulses along the rip seam
            float[] snapTimes = { 0.018f, 0.052f, 0.088f, 0.125f, 0.168f, 0.206f, 0.244f, 0.285f, 0.322f, 0.358f };
            float[] snapGains = { 0.58f, 0.72f, 0.88f, 0.76f, 0.94f, 0.82f, 1.00f, 0.86f, 0.92f, 0.65f };

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float u = Mathf.Clamp01(t / duration);
                float nL = NextWhite(rng);
                float nR = NextWhite(rng);

                // Sweep bandpass filters upward as the tear accelerates through the cotton grain
                if ((i & 31) == 0)
                {
                    float ripProg = Mathf.Clamp01((t - 0.03f) / 0.34f);
                    float fMid = Mathf.Lerp(1350f, 3850f, ripProg);
                    float fHi = Mathf.Lerp(2600f, 5600f, ripProg);
                    tearBandL.SetBandPass(fMid, 1.55f);
                    tearBandR.SetBandPass(fMid * 1.06f, 1.55f);
                    fiberHighL.SetBandPass(fHi, 1.9f);
                    fiberHighR.SetBandPass(fHi * 0.95f, 1.9f);
                }

                // Stage 1: initial crisp tension pinch & start notch (0.00s - 0.05s)
                float pinchEnv = Mathf.Exp(-Mathf.Pow((t - 0.016f) / 0.014f, 2f));

                // Stage 2: sustained ragged tearing envelope (0.03s - 0.37s) with organic saw-tooth flutter
                float ripWindow = Mathf.Clamp01((t - 0.024f) / 0.032f) * Mathf.Clamp01((0.39f - t) / 0.055f);
                float raggedMod = 0.62f
                    + 0.24f * Mathf.Sin(TwoPi * 31f * t)
                    + 0.14f * Mathf.Sin(TwoPi * 67f * t + 1.1f);

                // Micro-fiber snaps bursting along the seam
                float snapBurst = 0f;
                for (int s = 0; s < snapTimes.Length; s++)
                {
                    float dt = t - snapTimes[s];
                    if (dt >= 0f && dt < 0.026f)
                    {
                        snapBurst += Mathf.Exp(-dt * 145f) * snapGains[s];
                    }
                }

                // Stage 3: quick final release flick & air flutter tail (0.34s - 0.44s)
                float tailEnv = Mathf.Exp(-Mathf.Pow((t - 0.365f) / 0.042f, 2f));

                float midL = tearBandL.Process(nL);
                float midR = tearBandR.Process(nR);
                float hiL = fiberHighL.Process(nL);
                float hiR = fiberHighR.Process(nR);
                float body = bodyBand.Process((nL + nR) * 0.5f);

                // Stereo widening as the two paper halves pull apart left & right
                float spread = Mathf.Lerp(0.15f, 0.82f, u);
                float envTotal = ripWindow * raggedMod + pinchEnv * 0.48f + snapBurst * 0.52f;

                float sigL = (midL * 0.64f + hiL * 0.46f) * envTotal + body * (pinchEnv * 0.34f + ripWindow * 0.22f) + midL * tailEnv * 0.28f;
                float sigR = (midR * 0.64f + hiR * 0.46f) * envTotal + body * (pinchEnv * 0.34f + ripWindow * 0.22f) + midR * tailEnv * 0.28f;

                float mono = (sigL + sigR) * 0.5f;
                data[i * 2] = Mathf.Lerp(mono, sigL, spread);
                data[i * 2 + 1] = Mathf.Lerp(mono, sigR, spread);
            }

            ApplyEdgeFade(data, channels, 0.002f, 0.028f);
            SoftLimitAndNormalize(data, 0.78f);
            return BuildClip("Sfx_PaperTear", data, channels);
        }

        /// <summary>
        /// Tactile thick cotton cardstock snap & soft velvet slide (~0.17s stereo)
        /// for physical calling-card selection before gliding into bottom subtitles.
        /// </summary>
        public static AudioClip CreateCardSelect()
        {
            const float duration = 0.17f;
            const int channels = 2;
            int frames = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[frames * channels];

            var rng = new System.Random(612);
            var snapBp = new BiquadFilter();
            snapBp.SetBandPass(2250f, 1.85f);
            var slideBpL = new BiquadFilter();
            var slideBpR = new BiquadFilter();
            var bodyLp = new OnePoleFilter();

            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float nL = NextWhite(rng);
                float nR = NextWhite(rng);

                if ((i & 31) == 0)
                {
                    float u = Mathf.Clamp01((t - 0.02f) / 0.14f);
                    float f = Mathf.Lerp(1080f, 2480f, u);
                    slideBpL.SetBandPass(f, 1.35f);
                    slideBpR.SetBandPass(f * 1.07f, 1.35f);
                }

                // Crisp thick cardstock edge flick (0.00s - 0.042s)
                float snapEnv = Mathf.Clamp01(t / 0.0018f) * Mathf.Exp(-t * 68f);
                float cardBody = bodyLp.LowPass(
                    Mathf.Sin(TwoPi * 310f * t) * 0.52f + Mathf.Sin(TwoPi * 590f * t) * 0.24f,
                    720f) * snapEnv;
                float crispEdge = snapBp.Process((nL + nR) * 0.5f) * Mathf.Exp(-t * 95f) * 0.62f;

                // Soft silky paper glide off the stack (0.022s - 0.165s)
                float ts = t - 0.022f;
                float glideL = 0f;
                float glideR = 0f;
                if (ts >= 0f && ts < 0.142f)
                {
                    float su = ts / 0.142f;
                    float glideEnv = Mathf.Sin(su * Mathf.PI) * Mathf.Exp(-ts * 9.5f);
                    glideL = slideBpL.Process(nL) * glideEnv * 0.44f;
                    glideR = slideBpR.Process(nR) * glideEnv * 0.44f;
                }

                data[i * 2] = cardBody * 0.72f + crispEdge + glideL;
                data[i * 2 + 1] = cardBody * 0.70f + crispEdge * 0.96f + glideR;
            }

            ApplyEdgeFade(data, channels, 0.0015f, 0.018f);
            SoftLimitAndNormalize(data, 0.68f);
            return BuildClip("Sfx_CardSelect", data, channels);
        }

        // =====================================================================
        // DSP UTILITIES
        // =====================================================================

        private static float NextWhite(System.Random rng)
        {
            return (float)(rng.NextDouble() * 2.0 - 1.0);
        }

        private static float[] WrapSeamlessLoop(float[] raw, int loopFrames, int channels, float crossfadeSec)
        {
            int fadeFrames = Mathf.Min(Mathf.RoundToInt(crossfadeSec * SampleRate), raw.Length / channels - loopFrames);
            float[] result = new float[loopFrames * channels];
            Array.Copy(raw, 0, result, 0, result.Length);

            if (fadeFrames > 0)
            {
                for (int i = 0; i < fadeFrames; i++)
                {
                    float u = i / (float)fadeFrames;
                    float fadeIn = Mathf.Sin(u * Mathf.PI * 0.5f);
                    float fadeOut = Mathf.Cos(u * Mathf.PI * 0.5f);
                    int tailFrame = loopFrames + i;
                    for (int ch = 0; ch < channels; ch++)
                    {
                        float headSample = result[i * channels + ch];
                        float tailSample = raw[tailFrame * channels + ch];
                        result[i * channels + ch] = headSample * fadeIn + tailSample * fadeOut;
                    }
                }
            }
            return result;
        }

        private static void ApplyEdgeFade(float[] data, int channels, float fadeInSec, float fadeOutSec)
        {
            int frames = data.Length / channels;
            int inFrames = Mathf.Min(frames / 2, Mathf.RoundToInt(fadeInSec * SampleRate));
            int outFrames = Mathf.Min(frames / 2, Mathf.RoundToInt(fadeOutSec * SampleRate));

            for (int i = 0; i < inFrames; i++)
            {
                float g = i / (float)Mathf.Max(1, inFrames);
                for (int ch = 0; ch < channels; ch++)
                {
                    data[i * channels + ch] *= g;
                }
            }

            for (int i = 0; i < outFrames; i++)
            {
                float g = 1f - i / (float)Mathf.Max(1, outFrames);
                int frame = frames - outFrames + i;
                for (int ch = 0; ch < channels; ch++)
                {
                    data[frame * channels + ch] *= g;
                }
            }
        }

        private static void SoftLimitAndNormalize(float[] data, float targetPeak)
        {
            float maxAbs = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float v = Mathf.Abs(data[i]);
                if (v > maxAbs) maxAbs = v;
            }
            if (maxAbs < 1e-6f) return;

            float scale = targetPeak / maxAbs;
            for (int i = 0; i < data.Length; i++)
            {
                float x = data[i] * scale;
                // Gentle soft knee clip guard
                if (Mathf.Abs(x) > 0.92f)
                {
                    x = (float)Math.Tanh(x);
                }
                data[i] = Mathf.Clamp(x, -0.96f, 0.96f);
            }
        }

        private static AudioClip BuildClip(string clipName, float[] samples, int channels)
        {
            int frames = samples.Length / channels;
            AudioClip clip = AudioClip.Create(clipName, frames, channels, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private struct OnePoleFilter
        {
            private float _z1;

            public float LowPass(float input, float cutoffHz)
            {
                float clamped = Mathf.Clamp(cutoffHz, 20f, SampleRate * 0.45f);
                float a = Mathf.Exp(-TwoPi * clamped / SampleRate);
                _z1 = (1f - a) * input + a * _z1;
                return _z1;
            }
        }

        private struct BiquadFilter
        {
            private float _b0, _b1, _b2, _a1, _a2;
            private float _x1, _x2, _y1, _y2;

            public void SetBandPass(float centerHz, float q)
            {
                float fc = Mathf.Clamp(centerHz, 40f, SampleRate * 0.44f);
                float safeQ = Mathf.Max(0.25f, q);
                float w0 = TwoPi * fc / SampleRate;
                float cosW = Mathf.Cos(w0);
                float sinW = Mathf.Sin(w0);
                float alpha = sinW / (2f * safeQ);
                float a0 = 1f + alpha;

                _b0 = (alpha) / a0;
                _b1 = 0f;
                _b2 = (-alpha) / a0;
                _a1 = (-2f * cosW) / a0;
                _a2 = (1f - alpha) / a0;
            }

            public float Process(float x)
            {
                float y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1;
                _x1 = x;
                _y2 = _y1;
                _y1 = y;
                return y;
            }
        }
    }
}
