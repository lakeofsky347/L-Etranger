Shader "Outstander/FacetedLowPolyLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [Toggle(_USE_BASEMAP)] _UseBaseMap ("Use Base Map", Float) = 0.0
        [MainColor] _BaseColor ("Base Color", Color) = (0.93, 0.36, 0.21, 1)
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
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)

        [HideInInspector][NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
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

        // Unified clean perspective shear (zero sine/jelly wave) shared by ForwardLit, Outline, ShadowCaster, and DepthOnly.
        float3 ApplyGlobalSkew(float3 posWS, float skewFactor)
        {
            float3 relPos = posWS - _WorldSpaceCameraPos;
            posWS.x += _GlobalSpatialSkew.x * relPos.y * skewFactor;
            posWS.z += _GlobalSpatialSkew.y * relPos.y * skewFactor;
            return posWS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma shader_feature_local _USE_BASEMAP

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON

            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS       : POSITION;
                float3 normalOS         : NORMAL;
                float2 uv               : TEXCOORD0;
                float2 staticLightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float  fogFactor   : TEXCOORD2;
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 3);
                #if defined(_USE_BASEMAP)
                float2 uv          : TEXCOORD4;
                #endif
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                half3  vertexLight : TEXCOORD5;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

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
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                posWS = ApplyGlobalSkew(posWS, _SkewFactor);

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);

                OUTPUT_LIGHTMAP_UV(IN.staticLightmapUV, unity_LightmapST, OUT.staticLightmapUV);
                OUTPUT_SH(half3(normalize(OUT.normalWS)), OUT.vertexSH);

                #if defined(_USE_BASEMAP)
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                #endif

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                OUT.vertexLight = VertexLighting(posWS, half3(normalize(OUT.normalWS)));
                #endif

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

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

                half3 albedo = _BaseColor.rgb;
                #if defined(_USE_BASEMAP)
                albedo *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                #endif

                half3 viewDirWS = half3(GetWorldSpaceNormalizeViewDir(IN.positionWS));

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = float4(GetNormalizedScreenSpaceUV(IN.positionCS), 0.0, 1.0);
                #else
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #endif

                half4 shadowMask = SAMPLE_SHADOWMASK(IN.staticLightmapUV);
                Light mainLight = GetMainLight(shadowCoord, IN.positionWS, shadowMask);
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

                // High-saturation sunlit plane vs iconic Deep Ultramarine Blue (#10308C) hard cast shadow
                half3 litColor = albedo * effLightCol * 1.08h;
                half3 castShadowCol = lerp(albedo * half3(0.16h, 0.22h, 0.52h), _ShadowTint.rgb, 0.74h);
                half3 planeShadowCol = lerp(albedo * half3(0.54h, 0.44h, 0.58h), _ShadowTint.rgb, 0.42h);
                half3 vividShadow = lerp(castShadowCol, planeShadowCol, half(shadowAtten));
                half3 actorShadow = lerp(albedo * 0.36h, _ShadowTint.rgb, 0.68h);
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
                        Light addLight = GetAdditionalLight(dirIdx, IN.positionWS, shadowMask);
                        additionalRadiant += EvaluateAdditionalCelLight(addLight, flatNormal, albedo, isActorBody);
                    }
                    #endif

                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, shadowMask);
                        additionalRadiant += EvaluateAdditionalCelLight(addLight, flatNormal, albedo, isActorBody);
                    LIGHT_LOOP_END
                #endif

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    additionalRadiant += albedo * IN.vertexLight * 0.65h;
                #endif

                half addLuma = max(additionalRadiant.r, max(additionalRadiant.g, additionalRadiant.b));
                if (addLuma > 0.001h)
                {
                    half compressed = addLuma / (1.0h + addLuma * 0.55h);
                    additionalRadiant *= (compressed / addLuma);
                }
                shaded += additionalRadiant * half(lerp(0.92, 1.08, saturate(bevelStep + 0.5)));

                // Baked GI (Lightmapped static architecture) or Light Probes / Trilight Ambient SH (dynamic actors & unbaked scenes)
                half3 bakedGI = SAMPLE_GI(IN.staticLightmapUV, IN.vertexSH, half3(flatNormal));
                half giLum = dot(bakedGI, half3(0.299h, 0.587h, 0.114h));
                half3 coolGI = half3(giLum * 0.86h, giLum * 0.96h, giLum * 1.14h);
                half3 tunedGI = lerp(bakedGI, coolGI, half(isActorBody * 0.78));
                // Softly compress bright baked bounce so bold Fauvist chroma and ultramarine shadows never wash out
                half3 softGI = tunedGI / (1.0h + tunedGI * 0.35h);
                float shadowBounceGate = lerp(0.45, 1.0, shadowAtten);

                #if defined(LIGHTMAP_ON)
                    // Subtle baked crevice/corner occlusion from lightmap luminance (replaces muddy SSAO cleanly)
                    half bakedAO = half(lerp(0.76, 1.06, saturate(float(giLum) * 1.65)));
                    shaded *= lerp(1.0h, bakedAO, half(1.0 - highBand * 0.45));
                    shaded += albedo * (softGI * half(_AmbientStrength * 0.56 * shadowBounceGate) + half(_AmbientStrength * 0.04));
                #else
                    half3 skyCol = half3(unity_AmbientSky.rgb);
                    half3 eqCol = half3(unity_AmbientEquator.rgb);
                    half3 grdCol = half3(unity_AmbientGround.rgb);
                    half3 trilight = flatNormal.y >= 0.0
                        ? lerp(eqCol, skyCol, half(saturate(flatNormal.y)))
                        : lerp(eqCol, grdCol, half(saturate(-flatNormal.y)));
                    half triLum = dot(trilight, half3(0.299h, 0.587h, 0.114h));
                    half3 coolTrilight = half3(triLum * 0.86h, triLum * 0.96h, triLum * 1.14h);
                    trilight = lerp(trilight, coolTrilight, half(isActorBody * 0.78));
                    half3 envBounce = lerp(trilight, softGI, 0.65h);
                    shaded += albedo * (envBounce * half(_AmbientStrength * 0.38 * shadowBounceGate) + half(_AmbientStrength * 0.05));
                #endif

                // Crisp cel-banded rim highlight
                float ndotv = saturate(dot(flatNormal, float3(viewDirWS)));
                float rimRaw = pow(1.0 - ndotv, _RimPower);
                float rimBand = smoothstep(0.60, 0.72, rimRaw);
                float lightPresence = saturate(highBand * 0.75 + midBand * 0.35 + saturate(addLuma * 1.2) * 0.75 + 0.12);
                half3 effRimCol = lerp(_RimColor.rgb, half3(0.92h, 0.97h, 1.05h), half(isActorBody * 0.78));
                shaded += effRimCol * half(rimBand * _RimStrength * lightPresence);

                shaded += _EmissionColor.rgb;

                // Dynamic Emotional Climax Selective Desaturation & Chromatic Pop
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
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float  fogFactor  : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                if (_OutlineWidth <= 0.0001)
                {
                    OUT.positionCS = float4(0.0, 0.0, 0.0, 0.0);
                    OUT.fogFactor = 0.0;
                    return OUT;
                }

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                posWS = ApplyGlobalSkew(posWS, _SkewFactor);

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
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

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

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                posWS = ApplyGlobalSkew(posWS, _SkewFactor);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - posWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(posCS);
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                posWS = ApplyGlobalSkew(posWS, _SkewFactor);
                output.positionCS = TransformWorldToHClip(posWS);
                return output;
            }

            half DepthOnlyFragment(Varyings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }

            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex UniversalVertexMeta
            #pragma fragment FacetedMetaFragment
            #pragma shader_feature_local _USE_BASEMAP
            #pragma shader_feature EDITOR_VISUALIZATION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UniversalMetaPass.hlsl"

            half4 FacetedMetaFragment(Varyings input) : SV_Target
            {
                half3 albedo = _BaseColor.rgb;
                #if defined(_USE_BASEMAP)
                albedo *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                #endif

                MetaInput metaInput = (MetaInput)0;
                metaInput.Albedo = albedo;
                metaInput.Emission = _EmissionColor.rgb;
                return UniversalFragmentMeta(input, metaInput);
            }
            ENDHLSL
        }
    }
}
