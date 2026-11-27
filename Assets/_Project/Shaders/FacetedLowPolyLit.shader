Shader "Outstander/FacetedLowPolyLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.93, 0.36, 0.21, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.063, 0.188, 0.549, 1)
        _CelThreshold ("Cel Threshold", Range(-0.5, 0.5)) = 0.04
        _CelSoftness ("Cel Softness", Range(0.001, 0.25)) = 0.025
        _FacetContrast ("Planar Bevel Contrast", Range(0, 0.4)) = 0.16
        _AmbientStrength ("Ambient Strength", Range(0, 1)) = 0.28
        _RimColor ("Rim Highlight Color", Color) = (1.0, 0.95, 0.82, 1)
        _RimStrength ("Rim Strength", Range(0, 1.5)) = 0.22
        _RimPower ("Rim Power", Range(1, 8)) = 3.6
        _OutlineWidth ("Outline Width", Range(0, 0.05)) = 0.0
        _OutlineColor ("Outline Color", Color) = (0.063, 0.188, 0.549, 1)
        _SkewFactor ("Spatial Skew Factor", Range(0, 1)) = 1.0
        _DesatResistance ("Desaturation Resistance", Range(0, 1)) = 0.0
        _VertigoPopBoost ("Vertigo Color Pop Boost", Range(0, 2.0)) = 0.0
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float  fogFactor   : TEXCOORD2;
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                half3  vertexLight : TEXCOORD3;
                #endif
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowTint;
                float _CelThreshold;
                float _CelSoftness;
                float _FacetContrast;
                float _AmbientStrength;
                half4 _RimColor;
                float _RimStrength;
                float _RimPower;
                float _OutlineWidth;
                half4 _OutlineColor;
                float _SkewFactor;
                float _DesatResistance;
                float _VertigoPopBoost;
                half4 _EmissionColor;
            CBUFFER_END

            float _GlobalWorldDesaturation;
            float4 _GlobalSpatialSkew;
            float _GlobalVertigoHighlight;

            float3 ApplyGlobalSkew(float3 posWS)
            {
                float3 relPos = posWS - _WorldSpaceCameraPos;
                posWS.x += _GlobalSpatialSkew.x * relPos.y * _SkewFactor;
                posWS.z += _GlobalSpatialSkew.y * relPos.y * _SkewFactor;
                posWS.y += sin(posWS.x * 0.65 + posWS.z * 0.65) * _GlobalSpatialSkew.z * _SkewFactor;
                return posWS;
            }

            half3 EvaluateAdditionalCelLight(Light addLight, float3 flatNormal, half3 baseRgb, float actorCoolFactor)
            {
                float atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                if (atten <= 0.0005)
                {
                    return half3(0.0h, 0.0h, 0.0h);
                }

                float ndotl = dot(flatNormal, addLight.direction);
                float highBand = smoothstep(0.22, 0.38, ndotl);
                float midBand = smoothstep(-0.16, 0.05, ndotl) * 0.50;
                float facetWeight = max(highBand, midBand);

                float shapedAtten = saturate(atten * 1.38 / (1.0 + atten * 0.44));

                half3 lightCol = addLight.color;
                half luma = max(lightCol.r, max(lightCol.g, lightCol.b));
                if (luma > 0.001h)
                {
                    half3 neutralCol = half3(0.96h, 1.00h, 1.06h) * luma;
                    lightCol = lerp(lightCol, neutralCol, half(actorCoolFactor * 0.72));
                }

                return baseRgb * lightCol * half(facetWeight * shapedAtten * 0.94);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                posWS = ApplyGlobalSkew(posWS);

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                OUT.vertexLight = VertexLighting(posWS, half3(normalize(OUT.normalWS)));
                #endif

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // True flat faceted normal from screen-space world derivatives (Monument Valley / KRZ crisp planes)
                float3 dpdx = ddx(IN.positionWS);
                float3 dpdy = ddy(IN.positionWS);
                float3 crossN = cross(dpdy, dpdx);
                float lenN = length(crossN);
                float3 smoothN = normalize(IN.normalWS);
                float3 flatNormal = lenN > 1e-5 ? (crossN / lenN) : smoothN;
                if (dot(flatNormal, smoothN) < 0.0)
                {
                    flatNormal = -flatNormal;
                }

                half3 viewDirWS = half3(GetWorldSpaceNormalizeViewDir(IN.positionWS));

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = float4(GetNormalizedScreenSpaceUV(IN.positionCS), 0.0, 1.0);
                #else
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                Light mainLight = GetMainLight(shadowCoord);
                float ndotl = dot(flatNormal, mainLight.direction);
                float shadowAtten = smoothstep(0.18, 0.58, mainLight.shadowAttenuation);

                // Crisp 3-band sunlit planar cel shading
                float soft = max(_CelSoftness, 0.002);
                float highBand = smoothstep(_CelThreshold + 0.22 - soft, _CelThreshold + 0.22 + soft, ndotl) * shadowAtten;
                float midBand = smoothstep(_CelThreshold - 0.14 - soft, _CelThreshold - 0.14 + soft, ndotl) * lerp(0.12, 1.0, shadowAtten);

                // Distinguish cool grey-white sculptural actors from vibrant world materials
                float isActorBody = saturate(_DesatResistance * (1.0 - saturate(_VertigoPopBoost * 4.0)));

                half mainLuma = max(mainLight.color.r, max(mainLight.color.g, mainLight.color.b));
                half3 normLightCol = mainLuma > 0.001h ? (mainLight.color / mainLuma) : half3(1.0h, 1.0h, 1.0h);
                half mainStrength = min(mainLuma, 1.05h) + max(mainLuma - 1.05h, 0.0h) * 0.22h;
                half3 celLightCol = normLightCol * mainStrength;
                half3 coolLightCol = half3(0.96h, 1.00h, 1.06h) * mainStrength;
                half3 effLightCol = lerp(celLightCol, coolLightCol, half(isActorBody * 0.80));

                // High-saturation sunlit plane vs iconic Deep Ultramarine Blue (#10308C) hard cast shadow!
                half3 litColor = _BaseColor.rgb * effLightCol * 1.08h;
                half3 castShadowCol = lerp(_BaseColor.rgb * half3(0.16h, 0.22h, 0.52h), _ShadowTint.rgb, 0.74h);
                half3 planeShadowCol = lerp(_BaseColor.rgb * half3(0.54h, 0.44h, 0.58h), _ShadowTint.rgb, 0.42h);
                half3 vividShadow = lerp(castShadowCol, planeShadowCol, half(shadowAtten));
                half3 actorShadow = lerp(_BaseColor.rgb * 0.36h, _ShadowTint.rgb, 0.68h);
                half3 shadowColor = lerp(vividShadow, actorShadow, half(isActorBody));
                half3 midColor = lerp(shadowColor, litColor, 0.56h);

                half3 shaded = lerp(shadowColor, midColor, half(midBand));
                shaded = lerp(shaded, litColor, half(highBand));

                // Clean stepped bevel contrast so adjacent faceted planes always separate crisply
                float3 fillDir = normalize(float3(-0.42, 0.76, -0.49));
                float fillDot = dot(flatNormal, fillDir);
                float bevelStep = (smoothstep(-0.34, -0.14, fillDot) * 0.5 + smoothstep(0.22, 0.42, fillDot) * 0.5) - 0.5;
                float bevelMod = 1.0 + bevelStep * _FacetContrast;
                shaded *= half(bevelMod);

                // URP 17.5 Additional Lights (Forward + Forward+ Clustered)
                half3 additionalRadiant = half3(0.0h, 0.0h, 0.0h);
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.positionCS = IN.positionCS;
                    inputData.normalWS = flatNormal;
                    inputData.viewDirectionWS = viewDirWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);

                    uint pixelLightCount = GetAdditionalLightsCount();

                    #if USE_CLUSTER_LIGHT_LOOP
                    [loop] for (uint dirIdx = 0u; dirIdx < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIdx++)
                    {
                        Light addLight = GetAdditionalLight(dirIdx, IN.positionWS, half4(1, 1, 1, 1));
                        additionalRadiant += EvaluateAdditionalCelLight(addLight, flatNormal, _BaseColor.rgb, isActorBody);
                    }
                    #endif

                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                        additionalRadiant += EvaluateAdditionalCelLight(addLight, flatNormal, _BaseColor.rgb, isActorBody);
                    LIGHT_LOOP_END
                #endif

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    additionalRadiant += _BaseColor.rgb * IN.vertexLight * 0.65h;
                #endif

                half addLuma = max(additionalRadiant.r, max(additionalRadiant.g, additionalRadiant.b));
                if (addLuma > 0.001h)
                {
                    half compressed = addLuma / (1.0h + addLuma * 0.55h);
                    additionalRadiant *= (compressed / addLuma);
                }
                shaded += additionalRadiant * half(lerp(0.92, 1.08, saturate(bevelStep + 0.5)));

                // Trilight Mediterranean bounce — restrained inside deep cast shadows so ultramarine shadows stay crisp & punchy
                half3 skyCol = half3(unity_AmbientSky.rgb);
                half3 eqCol = half3(unity_AmbientEquator.rgb);
                half3 grdCol = half3(unity_AmbientGround.rgb);
                half3 trilight = flatNormal.y >= 0.0
                    ? lerp(eqCol, skyCol, half(saturate(flatNormal.y)))
                    : lerp(eqCol, grdCol, half(saturate(-flatNormal.y)));
                half triLum = dot(trilight, half3(0.299h, 0.587h, 0.114h));
                half3 coolTrilight = half3(triLum * 0.86h, triLum * 0.96h, triLum * 1.14h);
                trilight = lerp(trilight, coolTrilight, half(isActorBody * 0.78));
                float shadowBounceGate = lerp(0.45, 1.0, shadowAtten);
                shaded += _BaseColor.rgb * (trilight * half(_AmbientStrength * 0.36 * shadowBounceGate) + half(_AmbientStrength * 0.05));

                // Crisp cel-banded rim highlight
                float ndotv = saturate(dot(flatNormal, float3(viewDirWS)));
                float rimRaw = pow(1.0 - ndotv, _RimPower);
                float rimBand = smoothstep(0.60, 0.72, rimRaw);
                float lightPresence = saturate(highBand * 0.75 + midBand * 0.35 + saturate(addLuma * 1.2) * 0.75 + 0.12);
                half3 effRimCol = lerp(_RimColor.rgb, half3(0.92h, 0.97h, 1.05h), half(isActorBody * 0.78));
                shaded += effRimCol * half(rimBand * _RimStrength * lightPresence);

                shaded += _EmissionColor.rgb;

                // Dynamic Emotional Climax Selective Desaturation & Chromatic Pop:
                // - Normal scenes (_GlobalWorldDesaturation == 0): 100% rich vibrant Mediterranean color.
                // - Intense emotion (_GlobalWorldDesaturation > 0): ordinary world architecture fades & darkens
                //   into stark desaturated slate, while key scene accents (_VertigoPopBoost > 0) surge in vivid chroma!
                float effDesat = saturate(_GlobalWorldDesaturation * (1.0 - _DesatResistance));
                half lum = dot(shaded, half3(0.299h, 0.587h, 0.114h));
                half3 drainedSlate = half3(lum * 0.84h, lum * 0.88h, lum * 0.98h);
                half vertigoDim = half(lerp(1.0, 0.42, _GlobalVertigoHighlight));
                shaded = lerp(shaded, drainedSlate * vertigoDim, half(effDesat));

                if (_VertigoPopBoost > 0.001 && _GlobalVertigoHighlight > 0.001)
                {
                    float pop = _VertigoPopBoost * _GlobalVertigoHighlight;
                    half popLum = dot(shaded, half3(0.299h, 0.587h, 0.114h));
                    half3 satBoosted = max(half3(0.0h, 0.0h, 0.0h), lerp(half3(popLum, popLum, popLum), shaded, half(1.0 + pop * 0.65)));
                    shaded = satBoosted * half(1.0 + pop * 0.32);
                }

                shaded = MixFog(shaded, IN.fogFactor);
                return half4(shaded, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float  fogFactor  : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowTint;
                float _CelThreshold;
                float _CelSoftness;
                float _FacetContrast;
                float _AmbientStrength;
                half4 _RimColor;
                float _RimStrength;
                float _RimPower;
                float _OutlineWidth;
                half4 _OutlineColor;
                float _SkewFactor;
                float _DesatResistance;
                float _VertigoPopBoost;
                half4 _EmissionColor;
            CBUFFER_END

            float _GlobalWorldDesaturation;
            float4 _GlobalSpatialSkew;
            float _GlobalVertigoHighlight;

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT;
                if (_OutlineWidth <= 0.0001)
                {
                    OUT.positionCS = float4(0.0, 0.0, 0.0, 0.0);
                    OUT.fogFactor = 0.0;
                    return OUT;
                }

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 relPos = posWS - _WorldSpaceCameraPos;
                posWS.x += _GlobalSpatialSkew.x * relPos.y * _SkewFactor;
                posWS.z += _GlobalSpatialSkew.y * relPos.y * _SkewFactor;
                posWS.y += sin(posWS.x * 0.65 + posWS.z * 0.65) * _GlobalSpatialSkew.z * _SkewFactor;

                float3 normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                float3 camToPos = posWS - _WorldSpaceCameraPos;
                float camDist = length(camToPos);
                float distScale = clamp(camDist * 0.16, 0.06, 0.85);
                float outThick = _OutlineWidth * distScale;
                float3 viewBack = camDist > 1e-4 ? (camToPos / camDist) : float3(0.0, 0.0, 1.0);
                posWS += normalWS * outThick + viewBack * (outThick * 1.2);

                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 fragOutline(Varyings IN) : SV_Target
            {
                if (_OutlineWidth <= 0.0001)
                {
                    discard;
                }

                half3 col = _OutlineColor.rgb;
                float effDesat = saturate(_GlobalWorldDesaturation * (1.0 - _DesatResistance));
                half lum = dot(col, half3(0.299h, 0.587h, 0.114h));
                half3 grey = half3(lum * 0.84h, lum * 0.88h, lum * 0.98h);
                col = lerp(col, grey * half(lerp(1.0, 0.50, _GlobalVertigoHighlight)), half(effDesat));
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
