Shader "Outstander/FacetedLowPolyLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.93, 0.36, 0.21, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.09, 0.17, 0.41, 1)
        _CelThreshold ("Cel Threshold", Range(-0.5, 0.5)) = 0.05
        _CelSoftness ("Cel Softness", Range(0.001, 0.25)) = 0.03
        _AmbientStrength ("Ambient Strength", Range(0, 1)) = 0.32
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
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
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
                float  fogFactor  : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowTint;
                float _CelThreshold;
                float _CelSoftness;
                float _AmbientStrength;
                float _SkewFactor;
                float _DesatResistance;
                half4 _EmissionColor;
            CBUFFER_END

            float _GlobalWorldDesaturation;
            float4 _GlobalSpatialSkew;
            float _GlobalVertigoHighlight;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 relPos = posWS - _WorldSpaceCameraPos;
                posWS.x += _GlobalSpatialSkew.x * relPos.y * _SkewFactor;
                posWS.z += _GlobalSpatialSkew.y * relPos.y * _SkewFactor;
                posWS.y += sin(posWS.x * 0.65 + posWS.z * 0.65) * _GlobalSpatialSkew.z * _SkewFactor;

                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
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

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndotl = dot(flatNormal, mainLight.direction);
                float rawLit = smoothstep(_CelThreshold - _CelSoftness, _CelThreshold + _CelSoftness, ndotl);
                float litMask = saturate(rawLit * mainLight.shadowAttenuation);

                // Crisp two-tone Mediterranean palette: vivid lit facet vs cool ultramarine/slate shadow facet
                half3 litColor = _BaseColor.rgb * mainLight.color;
                half3 shadowColor = lerp(_BaseColor.rgb * 0.48h, _ShadowTint.rgb, 0.72h);
                half3 shaded = lerp(shadowColor, litColor, litMask);

                // Subtle sky bounce on upward facets
                float upMask = saturate(flatNormal.y * 0.5 + 0.5);
                shaded += _BaseColor.rgb * (_AmbientStrength * 0.28 * upMask);
                shaded += _EmissionColor.rgb;

                // World desaturation & dimming during emotional vertigo or Route 1 numbness
                float effDesat = saturate(_GlobalWorldDesaturation * (1.0 - _DesatResistance));
                half lum = dot(shaded, half3(0.299h, 0.587h, 0.114h));
                half3 coolGrey = half3(lum * 0.90h, lum * 0.94h, lum * 1.02h);
                shaded = lerp(shaded, coolGrey * lerp(1.0h, 0.62h, _GlobalVertigoHighlight), effDesat);

                shaded = MixFog(shaded, IN.fogFactor);
                return half4(shaded, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
