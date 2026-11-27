Shader "Outstander/VibrantGradientSky"
{
    Properties
    {
        _TopColor ("Zenith Color", Color) = (0.047, 0.40, 0.894, 1)
        _HorizonColor ("Horizon Color", Color) = (0.43, 0.84, 0.98, 1)
        _BottomColor ("Ground Bounce Color", Color) = (0.063, 0.188, 0.549, 1)
        _SunColor ("Sun Disc Color", Color) = (1.0, 0.96, 0.82, 1)
        _SunSize ("Sun Disc Size", Range(0.01, 0.25)) = 0.09
        _Exposure ("Exposure", Range(0.2, 2.5)) = 1.15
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
            float _GlobalVertigoHighlight;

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
                    ? lerp(_HorizonColor.rgb, _TopColor.rgb, half(pow(saturate(h), 0.56)))
                    : lerp(_HorizonColor.rgb, _BottomColor.rgb, half(saturate(-h * 2.8)));

                // Preserve vivid blazing sun disc & starry night points even when the sky backdrop desaturates during intense emotion
                Light mainLight = GetMainLight();
                float sunDot = dot(dir, normalize(mainLight.direction));
                float outerHalo = smoothstep(1.0 - _SunSize * 1.9, 1.0 - _SunSize * 0.45, sunDot) * 0.28;
                float innerHalo = smoothstep(1.0 - _SunSize * 0.55, 1.0 - _SunSize * 0.16, sunDot) * 0.42;
                float sunMask = smoothstep(1.0 - _SunSize * 0.15, 1.0 - _SunSize * 0.04, sunDot);
                half3 sunContribution = _SunColor.rgb * half((outerHalo + innerHalo) * (1.0 - saturate(_StarDensity * 0.6)));

                half3 starContribution = half3(0.0h, 0.0h, 0.0h);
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
                        starContribution += starTint * half(starSpot * twinkle * horizonFade * _StarDensity * 1.85);
                    }

                    float3 grid2 = dir * 88.0;
                    float3 bigCell = floor(grid2);
                    float3 local2 = frac(grid2) - 0.5;
                    float bigRnd = Hash31(bigCell + 17.3);
                    if (bigRnd > 0.993)
                    {
                        float starSpot2 = smoothstep(0.22, 0.03, length(local2));
                        float twinkle2 = 0.72 + 0.28 * cos(_Time.y * 1.9 + bigRnd * 55.0);
                        starContribution += half3(1.0h, 0.95h, 0.80h) * half(starSpot2 * twinkle2 * horizonFade * _StarDensity * 2.2);
                    }
                }

                // Desaturate and darken ONLY the sky dome during intense emotion, leaving sun/stars blazing vividly!
                sky *= half(_Exposure);
                half lum = dot(sky, half3(0.299h, 0.587h, 0.114h));
                half3 drainedSky = half3(lum * 0.76h, lum * 0.80h, lum * 0.92h) * half(lerp(1.0, 0.45, _GlobalVertigoHighlight));
                sky = lerp(sky, drainedSky, half(saturate(_GlobalWorldDesaturation)));

                sky += sunContribution * half(_Exposure * (1.0 + _GlobalVertigoHighlight * 0.45));
                sky = lerp(sky, _SunColor.rgb * half(1.55 + _GlobalVertigoHighlight * 0.65), half(sunMask));
                sky += starContribution * half(1.0 + _GlobalVertigoHighlight * 0.60);

                return half4(sky, 1.0h);
            }
            ENDHLSL
        }
    }
}
