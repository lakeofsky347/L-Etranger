Shader "Outstander/SignatureAccentHDR"
{
    Properties
    {
        _BaseColor ("Signature Color", Color) = (0.902, 0.0, 0.071, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.35, 0.02, 0.05, 1)
        _HDRBoost ("Base HDR Boost", Range(0.5, 4.0)) = 1.2
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry+5"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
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
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowTint;
                float _HDRBoost;
            CBUFFER_END

            float _GlobalVertigoHighlight;
            float4 _GlobalSpatialSkew;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 relPos = posWS - _WorldSpaceCameraPos;
                posWS.x += _GlobalSpatialSkew.x * relPos.y * 0.4;
                posWS.z += _GlobalSpatialSkew.y * relPos.y * 0.4;
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dpdx = ddx(IN.positionWS);
                float3 dpdy = ddy(IN.positionWS);
                float3 crossN = cross(dpdy, dpdx);
                float lenN = length(crossN);
                float3 flatNormal = lenN > 1e-5 ? (crossN / lenN) : normalize(IN.normalWS);
                if (dot(flatNormal, normalize(IN.normalWS)) < 0.0)
                {
                    flatNormal = -flatNormal;
                }

                Light mainLight = GetMainLight();
                float ndotl = dot(flatNormal, mainLight.direction);
                float litMask = smoothstep(-0.08, 0.08, ndotl);

                half3 facetShade = lerp(_ShadowTint.rgb, _BaseColor.rgb, lerp(0.58h, 1.0h, litMask));
                // Strictly resists _GlobalWorldDesaturation and surges in HDR intensity during emotional vertigo!
                float boost = _HDRBoost + _GlobalVertigoHighlight * 1.45;
                half3 finalRgb = facetShade * boost;
                return half4(finalRgb, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
