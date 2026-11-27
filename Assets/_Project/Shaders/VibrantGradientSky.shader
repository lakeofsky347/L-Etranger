Shader "Outstander/VibrantGradientSky"
{
    Properties
    {
        _TopColor ("Zenith Color", Color) = (0.08, 0.40, 0.78, 1)
        _HorizonColor ("Horizon Color", Color) = (0.98, 0.78, 0.35, 1)
        _BottomColor ("Ground Bounce Color", Color) = (0.10, 0.17, 0.41, 1)
        _SunColor ("Sun Disc Color", Color) = (1.0, 0.94, 0.72, 1)
        _SunSize ("Sun Disc Size", Range(0.01, 0.25)) = 0.08
        _Exposure ("Exposure", Range(0.2, 2.5)) = 1.18
        _StarDensity ("Star Field Intensity", Range(0.0, 2.0)) = 0.0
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
                float _StarDensity;
            CBUFFER_END

            float _GlobalWorldDesaturation;

            float Hash31(float3 p)
            {
                p = frac(p * float3(443.8975, 397.2973, 491.1871));
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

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
                    ? lerp(_HorizonColor.rgb, _TopColor.rgb, half(pow(saturate(h), 0.52)))
                    : lerp(_HorizonColor.rgb, _BottomColor.rgb, half(saturate(-h * 2.8)));

                // Crisp cel-tiered Mediterranean sun halo + blazing sun disc (or soft moon glow at night)
                Light mainLight = GetMainLight();
                float sunDot = dot(dir, normalize(mainLight.direction));
                float outerHalo = smoothstep(1.0 - _SunSize * 1.8, 1.0 - _SunSize * 0.45, sunDot) * 0.28;
                float innerHalo = smoothstep(1.0 - _SunSize * 0.55, 1.0 - _SunSize * 0.16, sunDot) * 0.42;
                float sunMask = smoothstep(1.0 - _SunSize * 0.14, 1.0 - _SunSize * 0.04, sunDot);
                sky += _SunColor.rgb * half((outerHalo + innerHalo) * (1.0 - saturate(_StarDensity * 0.6)));
                sky = lerp(sky, _SunColor.rgb * 1.45h, half(sunMask));

                // Procedural twinkling Mediterranean starry night dome when _StarDensity > 0 (fine pinpoint stars)
                if (_StarDensity > 0.01 && h > -0.05)
                {
                    float3 grid1 = dir * 165.0;
                    float3 cell = floor(grid1);
                    float3 local1 = frac(grid1) - 0.5;
                    float rnd = Hash31(cell);
                    float horizonFade = smoothstep(-0.02, 0.16, h);
                    if (rnd > 0.985)
                    {
                        float starSpot = smoothstep(0.24, 0.04, length(local1));
                        float twinkle = 0.65 + 0.35 * sin(_Time.y * (2.5 + rnd * 6.0) + rnd * 40.0);
                        half3 starTint = rnd > 0.995 ? half3(1.0h, 0.88h, 0.62h) : half3(0.84h, 0.93h, 1.0h);
                        sky += starTint * half(starSpot * twinkle * horizonFade * _StarDensity * 1.85);
                    }

                    // Secondary bright constellation pinpoints
                    float3 grid2 = dir * 88.0;
                    float3 bigCell = floor(grid2);
                    float3 local2 = frac(grid2) - 0.5;
                    float bigRnd = Hash31(bigCell + 17.3);
                    if (bigRnd > 0.993)
                    {
                        float starSpot2 = smoothstep(0.22, 0.03, length(local2));
                        float twinkle2 = 0.72 + 0.28 * cos(_Time.y * 1.9 + bigRnd * 55.0);
                        sky += half3(1.0h, 0.95h, 0.80h) * half(starSpot2 * twinkle2 * horizonFade * _StarDensity * 2.2);
                    }
                }

                sky *= half(_Exposure);
                half lum = dot(sky, half3(0.299h, 0.587h, 0.114h));
                sky = lerp(sky, half3(lum * 0.85h, lum * 0.89h, lum * 0.96h), half(saturate(_GlobalWorldDesaturation)));
                return half4(sky, 1.0h);
            }
            ENDHLSL
        }
    }
}
