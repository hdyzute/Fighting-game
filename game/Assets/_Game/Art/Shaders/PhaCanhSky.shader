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
        _SunDirection ("Sun Direction", Vector) = (0.38, 0.14, 0.91, 0)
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

                // Chuyển màu hoàng hôn: chân trời vàng nhạt -> giữa cam hồng -> đỉnh xanh tím đậm.
                half3 sky;
                if (y >= 0.0)
                {
                    float lowT = smoothstep(0.0, 0.24, y);
                    float highT = smoothstep(0.18, 0.68, y);
                    sky = lerp(_HorizonColor.rgb, _MidColor.rgb, lowT);
                    sky = lerp(sky, _ZenithColor.rgb, highT);
                }
                else
                {
                    float downT = smoothstep(0.0, -0.35, y);
                    sky = lerp(_HorizonColor.rgb * 0.92, _GroundColor.rgb, downT);
                }

                // Mặt trời hoàng hôn mờ sáng, lệch về một bên gần chân trời.
                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(dir, sunDir));
                float angle = acos(clamp(sunDot, -1.0, 1.0));

                float sunDisc = 1.0 - smoothstep(_SunRadius * 0.72, _SunRadius * 1.18, angle);
                float sunHalo = pow(sunDot, 14.0) * 0.42 + pow(sunDot, 4.0) * 0.14;

                sky += _SunHaloColor.rgb * sunHalo;
                sky = lerp(sky, _SunColor.rgb, sunDisc);

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
