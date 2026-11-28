Shader "Outstander/UI/CanvasTrapezoidTearEmber"
{
    Properties
    {
        [PerRendererData] _MainTex ("Captured Old Scene", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _TearProgress ("Tear Progress", Range(0, 1)) = 0
        _BurnProgress ("Burn Progress", Range(0, 1)) = 0
        _StripCenterY ("Strip Center UV Y", Range(0.05, 0.95)) = 0.5
        _StripHalfH ("Strip Half Height UV", Range(0.02, 0.20)) = 0.055
        _FlareTop ("Trapezoid Flare Top", Range(0.05, 0.75)) = 0.36
        _FlareBot ("Trapezoid Flare Bottom", Range(0.05, 0.75)) = 0.36
        _Seed ("Organic Tear Seed", Float) = 1.0
        _PaperColor ("Raw Cotton Fiber Color", Color) = (0.972, 0.945, 0.885, 1)
        _EmberColor ("Smoldering Ember Color", Color) = (1.0, 0.44, 0.09, 1)
        _EmberHotColor ("Ember Core Color", Color) = (1.0, 0.86, 0.42, 1)
        _CharColor ("Charred Paper Color", Color) = (0.085, 0.055, 0.045, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent+50"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Name "TrapezoidTearAndEmber"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float _TearProgress;
                float _BurnProgress;
                float _StripCenterY;
                float _StripHalfH;
                float _FlareTop;
                float _FlareBot;
                float _Seed;
                half4 _PaperColor;
                half4 _EmberColor;
                half4 _EmberHotColor;
                half4 _CharColor;
            CBUFFER_END

            // -----------------------------------------------------------------
            // Compact deterministic 1D & 2D organic paper-grain & burn noise
            // -----------------------------------------------------------------
            float hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            float hash21(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float vnoise1(float x)
            {
                float i = floor(x);
                float f = frac(x);
                float u = f * f * (3.0 - 2.0 * f);
                return lerp(hash11(i), hash11(i + 1.0), u);
            }

            float vnoise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // Multi-scale fracture path (natural paper-grain micro-steps, NOT uniform sine!)
            float fbmTear1D(float x, float seed)
            {
                float s = seed * 17.31;
                float n = 0.0;
                n += (vnoise1(x * 6.5 + s) - 0.5) * 0.54;
                n += (vnoise1(x * 18.0 + s * 1.7 + 3.1) - 0.5) * 0.28;
                n += (vnoise1(x * 46.0 - s * 2.3 + 9.4) - 0.5) * 0.12;
                n += (vnoise1(x * 115.0 + s * 3.1 + 1.7) - 0.5) * 0.06;
                return n;
            }

            float fbm2D(float2 p)
            {
                float n = 0.0;
                n += vnoise2(p * 4.5) * 0.50;
                n += vnoise2(p * 11.0 + 7.3) * 0.28;
                n += vnoise2(p * 27.0 + 19.1) * 0.14;
                n += vnoise2(p * 64.0 + 3.7) * 0.08;
                return n;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                half4 sceneCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * IN.color;

                // Subtle 2D paper-fiber & burn cellular noise (aspect-corrected ~16:9)
                float2 aspectUV = float2(uv.x * 1.7778, uv.y);
                float fiberNoise = fbm2D(aspectUV * 5.2 + _Seed * 1.37);
                float fineGrain = vnoise2(aspectUV * 92.0 + _Seed * 3.11);

                // -----------------------------------------------------------------
                // 1. RIGHT-NARROW -> LEFT-WIDE IRREGULAR TRAPEZOID CRACK GEOMETRY
                //    Starts tightly hugging the chosen strip on the right (uv.x ~ 1),
                //    then flares outward (upper crack climbs up-left, lower drops down-left)
                //    all the way to the left edge (uv.x = 0).
                // -----------------------------------------------------------------
                float distFromRight = saturate(1.0 - uv.x);

                // First ~18% from right edge hugs the strip closely; then flares organically outward
                float flareFactor = pow(saturate((distFromRight - 0.12) / 0.88), 1.28);

                // Multi-scale irregular fracture deviations (larger amplitude as tear widens leftward)
                float jagAmp = lerp(0.016, 0.068, flareFactor);
                float topJag = fbmTear1D(uv.x, _Seed + 1.13) * jagAmp;
                float botJag = fbmTear1D(uv.x, _Seed + 5.79) * jagAmp;

                float topCrackY = _StripCenterY + _StripHalfH + _FlareTop * flareFactor + topJag;
                float botCrackY = _StripCenterY - _StripHalfH - _FlareBot * flareFactor + botJag;

                // Signed vertical distance into remaining old canvas:
                // > 0 means on the upper or lower remaining old-scene sheet;
                // < 0 means inside the torn trapezoid void!
                float dTop = uv.y - topCrackY;
                float dBot = botCrackY - uv.y;
                float dVertical = max(dTop, dBot);

                // -----------------------------------------------------------------
                // 2. ADVANCING TEAR FRONT (sweeps swiftly right -> left)
                // -----------------------------------------------------------------
                float ripFrontX = lerp(1.03, -0.14, _TearProgress);
                float frontJag = (vnoise1(uv.y * 28.0 + _Seed * 2.7) - 0.5) * 0.032;
                float dFront = (ripFrontX + frontJag) - uv.x;
                // dFront > 0 means to the LEFT of the active rip front (still intact old sheet!)

                // Combine vertical trapezoid gap and advancing horizontal tear front:
                // Positive = still intact old scene; Negative = torn void!
                float dTorn = max(dVertical, dFront);

                // -----------------------------------------------------------------
                // 3. SMOLDERING EMBER BURN EATING OUTWARD INTO TOP & BOTTOM REMNANTS
                // -----------------------------------------------------------------
                float burnNoise = (fiberNoise - 0.5) * 0.115 + (fineGrain - 0.5) * 0.022;
                // Maximum distance from the trapezoid edge to screen top/bottom is ~0.95
                float burnAdvance = _BurnProgress * 1.08;
                float burnErosion = max(0.0, burnAdvance + burnNoise * smoothstep(0.0, 0.12, _BurnProgress));

                // Burn only activates along edges that have already been torn open
                float edgeExposed = smoothstep(0.06, -0.02, dFront);
                float effectiveBurn = burnErosion * edgeExposed;

                // Final signed distance to remaining visible old paper sheet
                float dSheet = dTorn - effectiveBurn;

                // -----------------------------------------------------------------
                // 4. SOFT CONTACT DROP SHADOW ONTO NEW CANVAS UNDERNEATH
                //    (Gives real 3D paper-thickness lift right inside the torn opening)
                // -----------------------------------------------------------------
                if (dSheet <= 0.0)
                {
                    float shadowWidth = lerp(0.038, 0.022, _BurnProgress);
                    float shadowMask = smoothstep(-shadowWidth, 0.0, dSheet);
                    // Fade shadow away cleanly as burn finishes
                    float shadowAlpha = shadowMask * shadowMask * 0.54 * (1.0 - smoothstep(0.75, 1.0, _BurnProgress));
                    if (shadowAlpha <= 0.003) discard;
                    return half4(0.03, 0.04, 0.08, shadowAlpha);
                }

                // Subtle tactile cotton-paper patina on the detaching old sheet so even
                // within the same room, the tearing old layer reads unmistakably as physical paper
                float paperGrain = (fineGrain - 0.5) * 0.045 + (fiberNoise - 0.5) * 0.035;
                half3 oldSheetRGB = sceneCol.rgb * (0.94 + paperGrain) + half3(0.025, 0.020, 0.012);

                // -----------------------------------------------------------------
                // 5. MACRO BEVELED WHITE CELLULOSE DELAMINATION (before burn takes over)
                //    Uneven fuzzy white paper-pulp margin along freshly torn borders
                // -----------------------------------------------------------------
                float bevelWidth = (0.015 + fiberNoise * 0.026) * (1.0 - smoothstep(0.06, 0.34, _BurnProgress));
                float rawPulpMask = 1.0 - smoothstep(0.0, max(0.001, bevelWidth), dSheet);
                // Fibrous micro-tufts along the inner pulp boundary
                float pulpFiber = saturate(rawPulpMask * (0.82 + fineGrain * 0.55));
                // Slight warm bevel shading across the exposed cellulose slope
                half3 pulpCol = _PaperColor.rgb * (0.94 + 0.12 * fineGrain);
                half3 finalRGB = lerp(oldSheetRGB, pulpCol, pulpFiber);

                // -----------------------------------------------------------------
                // 6. SMOLDERING EMBER & CHARRED RIM ALONG BURNING EDGES
                // -----------------------------------------------------------------
                float burnVis = smoothstep(0.005, 0.11, _BurnProgress) * edgeExposed;
                if (burnVis > 0.001)
                {
                    // Dynamic flicker on the incandescent ember filament
                    float flicker = 0.85 + 0.42 * vnoise2(aspectUV * 24.0 + float2(_Time.y * 8.5, -_Time.y * 5.8));
                    float charWidth = 0.038 + fiberNoise * 0.024;
                    float emberWidth = 0.015 + fineGrain * 0.009;

                    // Outer toasted sepia -> deep carbonized char band
                    float scorchMask = (1.0 - smoothstep(0.0, charWidth * 1.55, dSheet)) * burnVis;
                    float charMask = (1.0 - smoothstep(0.0, charWidth, dSheet)) * burnVis;
                    half3 toastedCol = finalRGB * half3(0.42, 0.24, 0.14);
                    finalRGB = lerp(finalRGB, toastedCol, scorchMask * 0.80);
                    finalRGB = lerp(finalRGB, _CharColor.rgb, charMask * 0.96);

                    // Glowing incandescent orange-gold ember rim right on the active burning edge
                    float emberRim = (1.0 - smoothstep(0.0, emberWidth, dSheet)) * burnVis;
                    float hotCore = (1.0 - smoothstep(0.0, emberWidth * 0.48, dSheet)) * burnVis;
                    half3 emberGlow = lerp(_EmberColor.rgb, _EmberHotColor.rgb, hotCore * flicker) * (2.15 * flicker);
                    finalRGB = lerp(finalRGB, emberGlow, saturate(emberRim * 1.25));
                }

                // Crisp micro-feathered anti-aliased fibrous edge
                float edgeAA = smoothstep(0.0, 0.0022 + fineGrain * 0.0018, dSheet);
                // Fade out any final micro-specks cleanly at the very end of burn
                float endFade = 1.0 - smoothstep(0.92, 1.0, _BurnProgress);
                return half4(finalRGB, edgeAA * endFade * IN.color.a);
            }
            ENDHLSL
        }
    }
}
