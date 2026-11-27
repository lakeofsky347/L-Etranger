Shader "Outstander/VibrantGradientSky"
{
    Properties
    {
        _TopColor ("Zenith Color", Color) = (0.08, 0.40, 0.78, 1)
        _HorizonColor ("Horizon Color", Color) = (0.98, 0.78, 0.35, 1)
        _BottomColor ("Ground Bounce Color", Color) = (0.10, 0.17, 0.41, 1)
        _SunColor ("Sun Disc Color", Color) = (1.0, 0.92, 0.65, 1)
        _SunSize ("Sun Disc Size", Range(0.01, 0.25)) = 0.08
        _Exposure ("Exposure", Range(0.2, 2.5)) = 1.15
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS      : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half4 _SunColor;
                float _SunSize;
                float _Exposure;
            CBUFFER_END

            float _GlobalWorldDesaturation;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirWS);
                float h = dir.y;
                half3 sky = h >= 0.0
                    ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(h), 0.55))
                    : lerp(_HorizonColor.rgb, _BottomColor.rgb, saturate(-h * 3.0));

                Light mainLight = GetMainLight();
                float sunDot = dot(dir, normalize(mainLight.direction));
                float sunMask = smoothstep(1.0 - _SunSize * 0.2, 1.0 - _SunSize * 0.05, sunDot);
                sky = lerp(sky, _SunColor.rgb * 1.4h, sunMask);

                sky *= _Exposure;
                half lum = dot(sky, half3(0.299h, 0.587h, 0.114h));
                sky = lerp(sky, half3(lum * 0.85h, lum * 0.89h, lum * 0.96h), saturate(_GlobalWorldDesaturation));
                return half4(sky, 1.0h);
            }
            ENDHLSL
        }
    }
}
