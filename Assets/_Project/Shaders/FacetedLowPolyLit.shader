Shader "Outstander/FacetedLowPolyLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [Toggle(_USE_BASEMAP)] _UseBaseMap ("Use Base Map", Float) = 0.0
        [MainColor] _BaseColor ("Base Color", Color) = (0.93, 0.36, 0.21, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.22
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 1.0
        _ShadowTint ("Shadow Tint", Color) = (0.063, 0.188, 0.549, 1)
        _CelThreshold ("Cel Threshold", Range(-0.5, 0.5)) = 0.04
        _CelSoftness ("Cel Softness", Range(0.001, 0.25)) = 0.085
        _FlatFacetWeight ("Flat Facet Weight", Range(0, 1)) = 0.0
        _MicroSpec ("Subtle Specular Sheen", Range(0, 1)) = 0.12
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
            "UniversalMaterialType" = "Lit"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _Smoothness;
            float _Metallic;
            float _OcclusionStrength;
            half4 _ShadowTint;
            float _CelThreshold;
            float _CelSoftness;
            float _FlatFacetWeight;
            float _MicroSpec;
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

        // Unified clean perspective shear (zero sine/jelly wave) shared by ForwardLit, Outline, ShadowCaster, DepthOnly, and DepthNormals.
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

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma shader_feature_local _USE_BASEMAP

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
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

                // Clean architectural/sculptural normal: default _FlatFacetWeight=0 uses smooth/angle-split vertex normals.
                float3 vertexN = normalize(IN.normalWS);
                float3 dpdx = ddx(IN.positionWS);
                float3 dpdy = ddy(IN.positionWS);
                float3 crossN = cross(dpdy, dpdx);
                float lenN = length(crossN);
                float3 flatNormal = lenN > 1e-5 ? (crossN / lenN) : vertexN;
                if (dot(flatNormal, vertexN) < 0.0)
                {
                    flatNormal = -flatNormal;
                }
                float3 surfN = NormalizeNormalPerPixel(lerp(vertexN, flatNormal, saturate(_FlatFacetWeight)));

                half3 albedo = _BaseColor.rgb;
                #if defined(_USE_BASEMAP)
                albedo *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                #endif

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.positionCS = IN.positionCS;
                inputData.normalWS = surfN;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                inputData.shadowCoord = float4(GetNormalizedScreenSpaceUV(IN.positionCS), 0.0, 1.0);
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #else
                inputData.shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
                #endif
                inputData.fogCoord = InitializeInputDataFog(float4(IN.positionWS, 1.0), IN.fogFactor);
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                inputData.vertexLighting = IN.vertexLight;
                #else
                inputData.vertexLighting = half3(0.0h, 0.0h, 0.0h);
                #endif
                inputData.bakedGI = SAMPLE_GI(IN.staticLightmapUV, IN.vertexSH, half3(inputData.normalWS));
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                inputData.shadowMask = SAMPLE_SHADOWMASK(IN.staticLightmapUV);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = half(saturate(_Metallic));
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = half(saturate(_Smoothness));
                surfaceData.normalTS = half3(0.0h, 0.0h, 1.0h);
                surfaceData.occlusion = 1.0h;
                surfaceData.emission = _EmissionColor.rgb;
                surfaceData.alpha = 1.0h;

                // True URP 17.5 physically-based lighting: directional sun, baked directional lightmaps,
                // multi-bounce GI, box-projected Reflection Probes, Fresnel specular, Forward+ lights, and SSAO.
                half4 pbrCol = UniversalFragmentPBR(inputData, surfaceData);

                // Dynamic Emotional Climax Selective Desaturation & Chromatic Pop
                float effDesat = saturate(_GlobalWorldDesaturation * (1.0 - _DesatResistance));
                half lum = dot(pbrCol.rgb, half3(0.299h, 0.587h, 0.114h));
                half3 drainedSlate = half3(lum * 0.84h, lum * 0.88h, lum * 0.98h);
                half vertigoDim = half(lerp(1.0, 0.42, _GlobalVertigoHighlight));
                pbrCol.rgb = lerp(pbrCol.rgb, drainedSlate * vertigoDim, half(effDesat));

                if (_VertigoPopBoost > 0.001 && _GlobalVertigoHighlight > 0.001)
                {
                    float pop = _VertigoPopBoost * _GlobalVertigoHighlight;
                    half popLum = dot(pbrCol.rgb, half3(0.299h, 0.587h, 0.114h));
                    half3 satBoosted = max(half3(0.0h, 0.0h, 0.0h), lerp(half3(popLum, popLum, popLum), pbrCol.rgb, half(1.0 + pop * 0.65)));
                    pbrCol.rgb = satBoosted * half(1.0 + pop * 0.32);
                }

                pbrCol.rgb = MixFog(pbrCol.rgb, inputData.fogCoord);
                return half4(pbrCol.rgb, 1.0h);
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
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                posWS = ApplyGlobalSkew(posWS, _SkewFactor);
                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            void DepthNormalsFragment(
                Varyings input,
                out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 vertexN = normalize(input.normalWS);
                float3 dpdx = ddx(input.positionWS);
                float3 dpdy = ddy(input.positionWS);
                float3 crossN = cross(dpdy, dpdx);
                float lenN = length(crossN);
                float3 flatNormal = lenN > 1e-5 ? (crossN / lenN) : vertexN;
                if (dot(flatNormal, vertexN) < 0.0)
                {
                    flatNormal = -flatNormal;
                }
                float3 surfN = lerp(vertexN, flatNormal, saturate(_FlatFacetWeight));

                #if defined(_GBUFFER_NORMALS_OCT)
                    float3 normalWS = normalize(surfN);
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                    outNormalWS = half4(packedNormalWS, 0.0h);
                #else
                    outNormalWS = half4(NormalizeNormalPerPixel(surfN), 0.0h);
                #endif

                #ifdef _WRITE_RENDERING_LAYERS
                    outRenderingLayers = EncodeMeshRenderingLayer();
                #endif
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
