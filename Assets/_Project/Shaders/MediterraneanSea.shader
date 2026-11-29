Shader "Outstander/MediterraneanSea"
{
    Properties
    {
        _ShallowColor ("Shallow Cove Turquoise", Color) = (0.018, 0.560, 0.640, 1)
        _MidColor ("Mid Mediterranean Cerulean", Color) = (0.028, 0.340, 0.680, 1)
        _DeepColor ("Deep Offshore Cobalt", Color) = (0.022, 0.180, 0.500, 1)
        _HorizonColor ("Atmospheric Sky Horizon", Color) = (0.160, 0.580, 0.860, 1)
        _CoastZ ("Coastline World Z", Float) = 456.0
        _CoastBlendWidth ("Coast Turquoise Blend Width", Float) = 48.0
        _HorizonStart ("Horizon Fade Start Distance", Float) = 200.0
        _HorizonEnd ("Horizon Fade End Distance", Float) = 620.0
        _FoamColor ("Wave Foam & Sparkle Color", Color) = (0.961, 0.980, 0.988, 1)
        _WaveSpeed ("Wave Animation Speed", Range(0, 3)) = 0.65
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

        CBUFFER_START(UnityPerMaterial)
            half4 _ShallowColor;
            half4 _MidColor;
            half4 _DeepColor;
            half4 _HorizonColor;
            float _CoastZ;
            float _CoastBlendWidth;
            float _HorizonStart;
            float _HorizonEnd;
            half4 _FoamColor;
            float _WaveSpeed;
        CBUFFER_END

        float _GlobalWorldDesaturation;
        float _GlobalVertigoHighlight;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float  fogFactor  : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 posWS = IN.positionWS;
                float t = _Time.y * _WaveSpeed;

                // Seamless coastal depth progression along world Z + subtle organic coastline undulation
                float coastRipple = (ValueNoise2D(posWS.xz * 0.022 + float2(t * 0.05, 0.0)) - 0.5) * 8.0;
                float coastDist = max(0.0, (posWS.z - _CoastZ) + coastRipple);
                float blendW = max(_CoastBlendWidth, 1.0);

                float midT = smoothstep(0.0, blendW, coastDist);
                float deepT = smoothstep(blendW * 0.65, blendW * 2.85, coastDist);

                half3 waterCol = lerp(_ShallowColor.rgb, _MidColor.rgb, half(midT));
                waterCol = lerp(waterCol, _DeepColor.rgb, half(deepT));

                // Painterly layered Mediterranean swells (clean graphic ribbons, never high-frequency noise)
                float2 swellUV1 = posWS.xz * float2(0.075, 0.145) + float2(t * 0.24, -t * 0.36);
                float2 swellUV2 = posWS.xz * float2(0.135, 0.210) + float2(-t * 0.19, -t * 0.28);
                float n1 = ValueNoise2D(swellUV1);
                float n2 = ValueNoise2D(swellUV2);

                float waveBand = sin(posWS.z * 0.34 - t * 1.15 + n1 * 3.2) * 0.5 + 0.5;
                float waveCross = sin(posWS.x * 0.11 + posWS.z * 0.22 - t * 0.85 + n2 * 2.8) * 0.5 + 0.5;
                float swellField = waveBand * 0.62 + waveCross * 0.38;

                // Gentle bright turquoise-azure tonal modulation on wave troughs & sunlit faces
                waterCol *= half(lerp(0.95, 1.06, smoothstep(0.25, 0.80, swellField)));

                // Distance-based horizon fade (completely eliminates any rectangular ocean edge)
                float camDistXZ = length(posWS.xz - _WorldSpaceCameraPos.xz);
                float hStart = _HorizonStart;
                float hEnd = max(_HorizonEnd, hStart + 1.0);
                float horizonT = smoothstep(hStart, hEnd, camDistXZ);
                horizonT = horizonT * horizonT * (3.0 - 2.0 * horizonT);
                float detailFade = 1.0 - horizonT * 0.94;

                // Subtle lacy white wave crests + delicate nearshore shoreline foam
                float crestMask = smoothstep(0.80, 0.94, swellField * (0.72 + n2 * 0.36));
                float shoreMask = (1.0 - smoothstep(0.0, 9.5, coastDist));
                float shoreLace = shoreMask * smoothstep(0.42, 0.78, sin(coastDist * 1.65 - t * 1.8 + n1 * 4.5) * 0.5 + 0.5);
                float foamAlpha = saturate(crestMask * 0.28 + shoreLace * 0.52) * detailFade;
                waterCol = lerp(waterCol, _FoamColor.rgb, half(foamAlpha));

                // Subtle sunlit specular sparkle & soft harbor cast-shadow reception
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = float4(GetNormalizedScreenSpaceUV(IN.positionCS), 0.0, 1.0);
                #else
                float4 shadowCoord = TransformWorldToShadowCoord(posWS);
                #endif

                Light mainLight = GetMainLight(shadowCoord);
                float shadowAtten = smoothstep(0.15, 0.65, mainLight.shadowAttenuation);
                waterCol *= half(lerp(0.84, 1.0, shadowAtten));

                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);
                float2 rippleGrad = float2(
                    (n1 - 0.5) * 0.14 + (waveCross - 0.5) * 0.08,
                    (n2 - 0.5) * 0.14 + (waveBand - 0.5) * 0.10
                );
                float3 waterN = normalize(float3(rippleGrad.x, 1.0, rippleGrad.y));
                float3 halfVec = normalize(mainLight.direction + viewDirWS);
                float ndoth = saturate(dot(waterN, halfVec));
                float glint = pow(ndoth, 96.0) * smoothstep(0.50, 0.85, n2) * shadowAtten * detailFade;
                float sheen = pow(ndoth, 22.0) * 0.12 * shadowAtten * detailFade;

                // Gentle Fresnel sky reflection for luminous Mediterranean airiness
                float fresnel = pow(1.0 - saturate(dot(waterN, viewDirWS)), 3.2) * 0.26;
                waterCol = lerp(waterCol, _HorizonColor.rgb, half(fresnel * (1.0 - horizonT * 0.5)));
                waterCol += _FoamColor.rgb * half(glint * 0.85 + sheen);

                // Seamless blend into atmospheric sky horizon
                half3 col = lerp(waterCol, _HorizonColor.rgb, half(horizonT));

                // Respect global emotional climax desaturation gracefully (sea retains slight Mediterranean luminance)
                float effDesat = saturate(_GlobalWorldDesaturation * 0.55);
                half lum = dot(col, half3(0.299h, 0.587h, 0.114h));
                half3 drained = half3(lum * 0.84h, lum * 0.90h, lum * 1.00h) * half(lerp(1.0, 0.58, _GlobalVertigoHighlight));
                col = lerp(col, drained, half(effDesat));

                // Keep vivid Mediterranean turquoise/cobalt clarity under ACES Filmic (avoid grey fog washout)
                half3 fogged = MixFog(col, IN.fogFactor);
                col = lerp(col, fogged, 0.25h);
                return half4(col, 1.0h);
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

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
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
