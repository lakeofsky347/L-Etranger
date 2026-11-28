Shader "Outstander/SoftVolumetricSunbeam"
{
    Properties
    {
        [HDR] _Color ("Beam Color", Color) = (1.0, 0.86, 0.48, 0.18)
        _Intensity ("Intensity", Range(0.0, 4.0)) = 1.0
        _EdgePower ("Edge Softness Power", Range(0.5, 6.0)) = 1.85
        _FresnelPower ("Fresnel Angle Softness", Range(0.2, 6.0)) = 1.45
        _TopFade ("Top Fade Length", Range(0.02, 0.5)) = 0.22
        _BottomFade ("Bottom Fade Length", Range(0.02, 0.6)) = 0.34
        _HorizontalFade ("Horizontal Edge Feather", Range(0.05, 0.5)) = 0.28
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "SoftVolumetricSunbeam"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Intensity;
                float _EdgePower;
                float _FresnelPower;
                float _TopFade;
                float _BottomFade;
                float _HorizontalFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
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
                OUT.positionWS = posWS;
                OUT.positionOS = IN.positionOS.xyz;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 normalWS = normalize(IN.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                float ndotv = saturate(abs(dot(normalWS, viewDirWS)));

                // Detect whether the mesh provides valid UVs (Quad sunbeams) vs UV-less procedural cones (Marionette spotlights).
                float uvGrad = fwidth(IN.uv.x) + fwidth(IN.uv.y);
                float edgeMask;
                float fresnelMask;

                if (uvGrad > 1e-5)
                {
                    float bottomFade = smoothstep(0.0, max(_BottomFade, 0.001), IN.uv.y);
                    float topFade = smoothstep(1.0, 1.0 - max(_TopFade, 0.001), IN.uv.y);
                    float vertFade = bottomFade * topFade;

                    float hFade = smoothstep(0.0, max(_HorizontalFade, 0.001), IN.uv.x)
                                * smoothstep(1.0, 1.0 - max(_HorizontalFade, 0.001), IN.uv.x);

                    edgeMask = pow(saturate(vertFade * hFade), _EdgePower);
                    // Smoothly hide thin card edge-on views while keeping diagonal beam views rich
                    fresnelMask = pow(smoothstep(0.04, 0.55, ndotv), _FresnelPower);
                }
                else
                {
                    // Fallback for UV-less procedural spotlight cones centered around local Y = 0
                    float vLocal = saturate(IN.positionOS.y * 0.20 + 0.5);
                    float bottomFade = smoothstep(0.0, max(_BottomFade, 0.001), vLocal);
                    float topFade = smoothstep(1.0, 1.0 - max(_TopFade, 0.001), vLocal);
                    edgeMask = pow(saturate(bottomFade * topFade), _EdgePower * 0.75);
                    fresnelMask = pow(ndotv, _FresnelPower);
                }

                float alpha = saturate(float(_Color.a) * edgeMask * fresnelMask * _Intensity);
                half3 rgb = _Color.rgb * half(_Intensity);
                // Fade additive glow cleanly into distance fog (black target for additive blend)
                rgb = MixFogColor(rgb, half3(0.0h, 0.0h, 0.0h), half(IN.fogFactor));
                return half4(rgb, half(alpha));
            }
            ENDHLSL
        }
    }
}
