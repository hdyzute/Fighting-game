Shader "GamePK/PhaCanhSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.169, 0.176, 0.361, 1)
        _MidColor ("Mid Sky Color", Color) = (0.910, 0.584, 0.420, 1)
        _HorizonColor ("Horizon Color", Color) = (0.965, 0.843, 0.627, 1)
        _GroundColor ("Below Horizon Color", Color) = (0.26, 0.21, 0.34, 1)
        _SunColor ("Sun Core Color", Color) = (1.65, 1.38, 0.96, 1)
        _SunHaloColor ("Sun Halo Color", Color) = (1.0, 0.72, 0.44, 1)
        _SunDirection ("Sun Direction", Vector) = (0.34, 0.13, 0.93, 0)
        _SunRadius ("Sun Radius", Range(0.01, 0.12)) = 0.052
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _SunColor;
                half4 _SunHaloColor;
                float4 _SunDirection;
                float _SunRadius;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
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
                float y = dir.y;

                // Chuyển 3 dải màu rõ rệt trong góc nhìn camera 30°: vàng nhạt -> cam hồng -> xanh tím đậm.
                half3 sky;
                if (y >= 0.0)
                {
                    float lowT = smoothstep(0.00, 0.105, y);
                    float highT = smoothstep(0.095, 0.235, y);
                    sky = lerp(_HorizonColor.rgb, _MidColor.rgb, lowT);
                    sky = lerp(sky, _ZenithColor.rgb, highT);
                }
                else
                {
                    float downT = smoothstep(0.0, -0.30, y);
                    sky = lerp(_HorizonColor.rgb * 0.90, _GroundColor.rgb, downT);
                }

                // Mặt trời hoàng hôn dịu sáng lệch phải, gần chân trời.
                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(dir, sunDir));
                float angle = acos(clamp(sunDot, -1.0, 1.0));

                float sunDisc = 1.0 - smoothstep(_SunRadius * 0.72, _SunRadius * 1.18, angle);
                float sunHalo = pow(sunDot, 16.0) * 0.36 + pow(sunDot, 4.5) * 0.12;

                sky += _SunHaloColor.rgb * sunHalo;
                sky = lerp(sky, _SunColor.rgb, sunDisc);

                // Dải mây cao mỏng kéo ngang vắt qua nền trời hoàng hôn.
                if (y > 0.04)
                {
                    float2 cloudUv = float2(dir.x * 3.8 + _Time.y * 0.004, y * 24.0);
                    float wisp1 = Noise2D(cloudUv * float2(1.2, 1.8));
                    float wisp2 = Noise2D(cloudUv * float2(2.7, 3.6) + float2(5.1, 2.3));
                    float band = smoothstep(0.05, 0.12, y) * smoothstep(0.28, 0.16, y);
                    float streak = smoothstep(0.54, 0.80, wisp1 * 0.65 + wisp2 * 0.35) * band;
                    half3 cloudTint = lerp(_MidColor.rgb * 1.12, _HorizonColor.rgb * 1.05, sunDot * 0.75 + 0.25);
                    sky = lerp(sky, cloudTint, streak * 0.42);
                }

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
