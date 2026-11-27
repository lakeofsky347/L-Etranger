Shader "Outstander/FacetedLowPolyLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.93, 0.36, 0.21, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.09, 0.17, 0.41, 1)
        _CelThreshold ("Cel Threshold", Range(-0.5, 0.5)) = 0.04
        _CelSoftness ("Cel Softness", Range(0.001, 0.25)) = 0.032
        _FacetContrast ("Planar Bevel Contrast", Range(0, 0.4)) = 0.15
        _AmbientStrength ("Ambient Strength", Range(0, 1)) = 0.34
        _RimColor ("Rim Highlight Color", Color) = (1.0, 0.95, 0.82, 1)
        _RimStrength ("Rim Strength", Range(0, 1.5)) = 0.26
        _RimPower ("Rim Power", Range(1, 8)) = 3.4
        _OutlineWidth ("Outline Width", Range(0, 0.05)) = 0.0048
        _OutlineColor ("Outline Color", Color) = (0.078, 0.125, 0.282, 1)
        _SkewFactor ("Spatial Skew Factor", Range(0, 1)) = 1.0
        _DesatResistance ("Desaturation Resistance", Range(0, 1)) = 0.0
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

            half3 EvaluateAdditionalCelLight(Light addLight, float3 flatNormal, half3 baseRgb, float desatRes)
            {
                float atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                if (atten <= 0.0005)
                {
                    return half3(0.0h, 0.0h, 0.0h);
                }

                // 3-band indoor planar cel response so sculpted facets keep crisp highlights & mid-tones
                float ndotl = dot(flatNormal, addLight.direction);
                float highBand = smoothstep(0.24, 0.42, ndotl);
                float midBand = smoothstep(-0.14, 0.06, ndotl) * 0.48;
                float facetWeight = max(highBand, midBand);

                float shapedAtten = saturate(atten * 1.40 / (1.0 + atten * 0.42));

                // Keep cool grey-white actors crisp alabaster-slate even under warm saffron/amber lamps
                half3 lightCol = addLight.color;
                half luma = max(lightCol.r, max(lightCol.g, lightCol.b));
                if (luma > 0.001h)
                {
                    half3 neutralCol = half3(0.97h, 1.00h, 1.05h) * luma;
                    lightCol = lerp(lightCol, neutralCol, half(desatRes * 0.68));
                }

                return baseRgb * lightCol * half(facetWeight * shapedAtten * 0.96);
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
                // True flat faceted normal from screen-space world derivatives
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

                // Shadow coordinates (handles both cascade and screen-space shadows in URP 17.5)
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = float4(GetNormalizedScreenSpaceUV(IN.positionCS), 0.0, 1.0);
                #else
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                Light mainLight = GetMainLight(shadowCoord);
                float ndotl = dot(flatNormal, mainLight.direction);

                // Crisp 3-band Mediterranean planar cel shading:
                // Band 1: Bright sunlit plane | Band 2: Mid-plane angled facet | Band 3: Cool shadow facet
                float soft = max(_CelSoftness, 0.002);
                float highBand = smoothstep(_CelThreshold + 0.24 - soft, _CelThreshold + 0.24 + soft, ndotl) * mainLight.shadowAttenuation;
                float midBand = smoothstep(_CelThreshold - 0.14 - soft, _CelThreshold - 0.14 + soft, ndotl) * lerp(0.24, 1.0, mainLight.shadowAttenuation);

                // Soft-compress directional intensity so bright alabaster actors never clip all bands to flat white
                half mainLuma = max(mainLight.color.r, max(mainLight.color.g, mainLight.color.b));
                half3 normLightCol = mainLuma > 0.001h ? (mainLight.color / mainLuma) : half3(1.0h, 1.0h, 1.0h);
                half mainStrength = min(mainLuma, 1.0h) + max(mainLuma - 1.0h, 0.0h) * 0.20h;
                half3 celLightCol = normLightCol * mainStrength;
                half3 coolLightCol = half3(0.97h, 1.00h, 1.05h) * mainStrength;
                half3 effLightCol = lerp(celLightCol, coolLightCol, half(_DesatResistance * 0.78));

                // World surfaces stay vivid Mediterranean (rich ochre/terracotta shadow with ultramarine bounce);
                // Desaturated cool-white actors step sharply from alabaster (#D4DCE6) -> cool silver -> slate (#7989A3)
                half3 litColor = _BaseColor.rgb * effLightCol * 1.04h;
                half3 vividShadow = _BaseColor.rgb * half3(0.46h, 0.42h, 0.50h) + _ShadowTint.rgb * 0.22h;
                half3 actorShadow = lerp(_BaseColor.rgb * 0.34h, _ShadowTint.rgb, 0.64h);
                half3 shadowColor = lerp(vividShadow, actorShadow, half(_DesatResistance));
                half3 midColor = lerp(shadowColor, litColor, 0.54h);

                half3 shaded = lerp(shadowColor, midColor, half(midBand));
                shaded = lerp(shaded, litColor, half(highBand));

                // Subtle stepped directional key/fill bevel contrast so adjacent sculpted planes
                // (cheekbones, cloth pleats, lapels, fluted pilasters, moldings) always catch crisp planar light
                float3 fillDir = normalize(float3(-0.42, 0.76, -0.49));
                float fillDot = dot(flatNormal, fillDir);
                float bevelStep = (smoothstep(-0.34, -0.14, fillDot) * 0.5 + smoothstep(0.22, 0.42, fillDot) * 0.5) - 0.5;
                float bevelMod = 1.0 + bevelStep * _FacetContrast;
                shaded *= half(bevelMod);

                // URP 17.5 Additional Lights (supports BOTH Forward and Forward+ Clustered lighting!)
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
                        additionalRadiant += EvaluateAdditionalCelLight(addLight, flatNormal, _BaseColor.rgb, _DesatResistance);
                    }
                    #endif

                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                        additionalRadiant += EvaluateAdditionalCelLight(addLight, flatNormal, _BaseColor.rgb, _DesatResistance);
                    LIGHT_LOOP_END
                #endif

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    additionalRadiant += _BaseColor.rgb * IN.vertexLight * 0.65h;
                #endif

                // Soft-compress overlapping indoor point lights so walls stay luminous & saturated without flattening facets
                half addLuma = max(additionalRadiant.r, max(additionalRadiant.g, additionalRadiant.b));
                if (addLuma > 0.001h)
                {
                    half compressed = addLuma / (1.0h + addLuma * 0.62h);
                    additionalRadiant *= (compressed / addLuma);
                }
                shaded += additionalRadiant * half(lerp(0.92, 1.08, saturate(bevelStep + 0.5)));

                // Trilight Mediterranean sky / equator / ground bounce (kept cool-balanced on actors)
                half3 skyCol = half3(unity_AmbientSky.rgb);
                half3 eqCol = half3(unity_AmbientEquator.rgb);
                half3 grdCol = half3(unity_AmbientGround.rgb);
                half3 trilight = flatNormal.y >= 0.0
                    ? lerp(eqCol, skyCol, half(saturate(flatNormal.y)))
                    : lerp(eqCol, grdCol, half(saturate(-flatNormal.y)));
                half triLum = dot(trilight, half3(0.299h, 0.587h, 0.114h));
                half3 coolTrilight = half3(triLum * 0.88h, triLum * 0.96h, triLum * 1.12h);
                trilight = lerp(trilight, coolTrilight, half(_DesatResistance * 0.72));
                shaded += _BaseColor.rgb * (trilight * half(_AmbientStrength * 0.44) + half(_AmbientStrength * 0.08));

                // Crisp cel-banded rim highlight
                float ndotv = saturate(dot(flatNormal, float3(viewDirWS)));
                float rimRaw = pow(1.0 - ndotv, _RimPower);
                float rimBand = smoothstep(0.58, 0.70, rimRaw);
                float lightPresence = saturate(highBand * 0.72 + midBand * 0.35 + saturate(addLuma * 1.2) * 0.75 + 0.18);
                half3 effRimCol = lerp(_RimColor.rgb, half3(0.92h, 0.96h, 1.04h), half(_DesatResistance * 0.75));
                shaded += effRimCol * half(rimBand * _RimStrength * lightPresence);

                shaded += _EmissionColor.rgb;

                // World desaturation & dimming during emotional vertigo or Route 1 numbness
                float effDesat = saturate(_GlobalWorldDesaturation * (1.0 - _DesatResistance));
                half lum = dot(shaded, half3(0.299h, 0.587h, 0.114h));
                half3 coolGrey = half3(lum * 0.90h, lum * 0.94h, lum * 1.03h);
                shaded = lerp(shaded, coolGrey * half(lerp(1.0, 0.64, _GlobalVertigoHighlight)), half(effDesat));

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
                half4 _EmissionColor;
            CBUFFER_END

            float _GlobalWorldDesaturation;
            float4 _GlobalSpatialSkew;
            float _GlobalVertigoHighlight;

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 relPos = posWS - _WorldSpaceCameraPos;
                posWS.x += _GlobalSpatialSkew.x * relPos.y * _SkewFactor;
                posWS.z += _GlobalSpatialSkew.y * relPos.y * _SkewFactor;
                posWS.y += sin(posWS.x * 0.65 + posWS.z * 0.65) * _GlobalSpatialSkew.z * _SkewFactor;

                float3 normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                float3 camToPos = posWS - _WorldSpaceCameraPos;
                float camDist = length(camToPos);
                // Tasteful hand-inked scaling + subtle view-ray depth bias so concave pilaster flutes & thin panels never bleed
                float distScale = clamp(camDist * 0.18, 0.08, 1.05);
                float outThick = _OutlineWidth * distScale;
                float3 viewBack = camDist > 1e-4 ? (camToPos / camDist) : float3(0.0, 0.0, 1.0);
                posWS += normalWS * outThick + viewBack * (outThick * 1.25);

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
                half3 grey = half3(lum * 0.88h, lum * 0.92h, lum * 1.02h);
                col = lerp(col, grey * half(lerp(1.0, 0.68, _GlobalVertigoHighlight)), half(effDesat));
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
