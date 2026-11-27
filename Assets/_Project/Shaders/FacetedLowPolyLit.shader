Shader "Outstander/FacetedLowPolyLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.93, 0.36, 0.21, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.09, 0.17, 0.41, 1)
        _CelThreshold ("Cel Threshold", Range(-0.5, 0.5)) = 0.04
        _CelSoftness ("Cel Softness", Range(0.001, 0.25)) = 0.04
        _AmbientStrength ("Ambient Strength", Range(0, 1)) = 0.42
        _RimColor ("Rim Highlight Color", Color) = (1.0, 0.95, 0.82, 1)
        _RimStrength ("Rim Strength", Range(0, 1.5)) = 0.30
        _RimPower ("Rim Power", Range(1, 8)) = 3.2
        _OutlineWidth ("Outline Width", Range(0, 0.05)) = 0.007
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

            half3 EvaluateAdditionalCelLight(Light addLight, float3 flatNormal, half3 baseRgb)
            {
                float atten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                if (atten <= 0.0005)
                {
                    return half3(0.0h, 0.0h, 0.0h);
                }

                float ndotl = dot(flatNormal, addLight.direction);
                float celBand = smoothstep(-0.08, 0.14, ndotl);
                float midBand = smoothstep(-0.45, -0.05, ndotl) * 0.36;
                float wrapFill = saturate(ndotl * 0.5 + 0.5) * 0.28;
                float facetWeight = saturate(max(celBand, midBand) + wrapFill);

                // Boosted smooth falloff so indoor PointLights make saffron/coral walls & actors luminous
                float shapedAtten = saturate(atten * 1.45 / (1.0 + atten * 0.35));
                return baseRgb * addLight.color * half(facetWeight * shapedAtten * 1.15);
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
                float rawLit = smoothstep(_CelThreshold - _CelSoftness, _CelThreshold + _CelSoftness, ndotl);
                float midFacet = smoothstep(_CelThreshold - 0.38, _CelThreshold - 0.14, ndotl) * 0.28;
                float litMask = saturate(max(rawLit * mainLight.shadowAttenuation, midFacet * lerp(0.55, 1.0, mainLight.shadowAttenuation)));

                // Luminous Mediterranean two-tone palette: bright sunlit plane vs crisp cool-ultramarine tinted shadow (never muddy!)
                half3 litColor = _BaseColor.rgb * mainLight.color;
                half3 coolShadowBase = _BaseColor.rgb * 0.56h + _ShadowTint.rgb * 0.34h;
                half3 shadowColor = lerp(_BaseColor.rgb * 0.60h, coolShadowBase, 0.72h);
                half3 shaded = lerp(shadowColor, litColor, half(litMask));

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
                        additionalRadiant += EvaluateAdditionalCelLight(addLight, flatNormal, _BaseColor.rgb);
                    }
                    #endif

                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                        additionalRadiant += EvaluateAdditionalCelLight(addLight, flatNormal, _BaseColor.rgb);
                    LIGHT_LOOP_END
                #endif

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    additionalRadiant += _BaseColor.rgb * IN.vertexLight * 0.85h;
                #endif

                // Soft-compress overlapping indoor point lights so walls stay richly saturated instead of clipping white
                half addLuma = max(additionalRadiant.r, max(additionalRadiant.g, additionalRadiant.b));
                if (addLuma > 0.001h)
                {
                    half compressed = addLuma / (1.0h + addLuma * 0.42h);
                    additionalRadiant *= (compressed / addLuma);
                }
                shaded += additionalRadiant;

                // Trilight Mediterranean sky / equator / ground bounce
                half3 skyCol = half3(unity_AmbientSky.rgb);
                half3 eqCol = half3(unity_AmbientEquator.rgb);
                half3 grdCol = half3(unity_AmbientGround.rgb);
                half3 trilight = flatNormal.y >= 0.0
                    ? lerp(eqCol, skyCol, half(saturate(flatNormal.y)))
                    : lerp(eqCol, grdCol, half(saturate(-flatNormal.y)));
                shaded += _BaseColor.rgb * (trilight * half(_AmbientStrength * 0.58) + half(_AmbientStrength * 0.14));

                // Crisp cel-banded rim highlight
                float ndotv = saturate(dot(flatNormal, float3(viewDirWS)));
                float rimRaw = pow(1.0 - ndotv, _RimPower);
                float rimBand = smoothstep(0.56, 0.68, rimRaw);
                float lightPresence = saturate(litMask * 0.75 + saturate(addLuma * 1.4) * 0.85 + 0.22);
                shaded += _RimColor.rgb * half(rimBand * _RimStrength * lightPresence);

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
                float camDist = length(posWS - _WorldSpaceCameraPos);
                // Keep outlines ultra-fine on close FP hands and crisp on architectural/character silhouettes
                float distScale = clamp(camDist * 0.28, 0.25, 2.2);
                posWS += normalWS * (_OutlineWidth * distScale);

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
