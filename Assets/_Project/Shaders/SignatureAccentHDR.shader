Shader "Outstander/SignatureAccentHDR"
{
    Properties
    {
        _BaseColor ("Signature Color", Color) = (0.902, 0.0, 0.071, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.35, 0.02, 0.05, 1)
        _HDRBoost ("Base HDR Boost", Range(0.5, 4.0)) = 1.24
        _RimBoost ("Rim Flare Boost", Range(0.0, 2.0)) = 0.42
        _PulseSpeed ("Vertigo Pulse Speed", Range(0.0, 10.0)) = 2.6
        _SkewFactor ("Spatial Skew Factor", Range(0, 1)) = 0.40
        _OutlineWidth ("Outline Width", Range(0.0, 0.03)) = 0.0
        _OutlineColor ("Outline Color", Color) = (0.063, 0.188, 0.549, 1)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry+5"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadowTint;
            float _HDRBoost;
            float _RimBoost;
            float _PulseSpeed;
            float _SkewFactor;
            float _OutlineWidth;
            half4 _OutlineColor;
        CBUFFER_END

        float _GlobalVertigoHighlight;
        float4 _GlobalSpatialSkew;

        // Unified clean perspective shear (zero sine/jelly wave) matching FacetedLowPolyLit.
        // Default _SkewFactor = 0.40 locks character accents 100% to Mat_ActorCoolWhite character bodies.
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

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
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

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

                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                Light mainLight = GetMainLight();
                float ndotl = dot(flatNormal, mainLight.direction);
                float litMask = smoothstep(-0.12, 0.12, ndotl);

                float addFactor = 0.0;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.positionCS = IN.positionCS;
                    inputData.normalWS = flatNormal;
                    inputData.viewDirectionWS = half3(viewDirWS);
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);

                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                        float aNdotL = smoothstep(-0.1, 0.2, dot(flatNormal, addLight.direction));
                        addFactor = max(addFactor, aNdotL * saturate(addLight.distanceAttenuation * 1.6));
                    LIGHT_LOOP_END
                #endif

                float combinedLit = saturate(max(litMask, addFactor));
                half3 facetShade = lerp(_ShadowTint.rgb, _BaseColor.rgb, half(lerp(0.68, 1.0, combinedLit)));

                // Strictly bypasses _GlobalWorldDesaturation and surges dramatically in chroma + HDR radiance during intense emotion.
                half lum = dot(facetShade, half3(0.299h, 0.587h, 0.114h));
                half3 hyperVivid = max(half3(0.0h, 0.0h, 0.0h), lerp(half3(lum, lum, lum), facetShade, half(1.0 + _GlobalVertigoHighlight * 0.72)));

                float ndotv = saturate(dot(flatNormal, viewDirWS));
                float rimBand = smoothstep(0.56, 0.72, pow(1.0 - ndotv, 2.8));

                float pulse = 0.5 + 0.5 * sin(_Time.y * _PulseSpeed);
                float vertigoSurge = _GlobalVertigoHighlight * (1.75 + pulse * 0.35);
                float boost = _HDRBoost + vertigoSurge;

                half3 finalRgb = hyperVivid * half(boost) + _BaseColor.rgb * half(rimBand * (_RimBoost + _GlobalVertigoHighlight * 0.95));
                return half4(finalRgb, 1.0h);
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
                    return OUT;
                }

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                posWS = ApplyGlobalSkew(posWS, _SkewFactor);

                float3 normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                float camDist = length(posWS - _WorldSpaceCameraPos);
                float distScale = clamp(camDist * 0.20, 0.15, 1.2);
                posWS += normalWS * (_OutlineWidth * distScale);
                OUT.positionCS = TransformWorldToHClip(posWS);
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
                return half4(_OutlineColor.rgb, 1.0h);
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
    }
}
