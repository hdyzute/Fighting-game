Shader "GamePK/StoneArenaFloor"
{
    Properties
    {
        _StoneLight ("Stone Warm Light", Color) = (0.56, 0.52, 0.49, 1)
        _StoneDark ("Stone Warm Shadow", Color) = (0.37, 0.34, 0.34, 1)
        _GroutColor ("Grout Seam Color", Color) = (0.21, 0.19, 0.21, 1)
        _RingColor ("Center Motif Color", Color) = (0.76, 0.68, 0.55, 1)
        _TileSize ("Stone Slab Size", Float) = 1.6
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _StoneLight;
                half4 _StoneDark;
                half4 _GroutColor;
                half4 _RingColor;
                float _TileSize;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 19.19);
                return frac(p.x * p.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normalWS = normalize(IN.normalWS);
                float2 p = IN.posWS.xz;

                // Lát phiến đá lớn có so le giữa các hàng.
                float row = floor(p.y / _TileSize);
                float2 grid = float2((p.x + fmod(abs(row), 2.0) * _TileSize * 0.5) / _TileSize, p.y / _TileSize);
                float2 cell = floor(grid);
                float2 uv = frac(grid);

                float variation = Hash21(cell);
                float microGrain = Hash21(floor(p * 10.0)) * 0.06;
                half3 albedo = lerp(_StoneDark.rgb, _StoneLight.rgb, 0.35 + variation * 0.55) + microGrain;

                // Khe nối đá và viền mép trên mặt sàn.
                float seamX = min(uv.x, 1.0 - uv.x);
                float seamY = min(uv.y, 1.0 - uv.y);
                float seam = 1.0 - smoothstep(0.018, 0.042, min(seamX, seamY));
                albedo = lerp(albedo, _GroutColor.rgb, seam * 0.72 * saturate(normalWS.y));

                // Hoa văn vòng tròn cổ mờ ở tâm sàn đấu (chỉ vẽ trên mặt trên).
                float distCenter = length(p);
                float outerRing = 1.0 - smoothstep(0.04, 0.11, abs(distCenter - 2.35));
                float innerRing = 1.0 - smoothstep(0.03, 0.09, abs(distCenter - 1.55));
                float angle = atan2(p.y, p.x);
                float spokes = (1.0 - smoothstep(0.02, 0.06, abs(sin(angle * 4.0)))) * step(1.55, distCenter) * step(distCenter, 2.35);
                float motif = saturate(outerRing + innerRing * 0.8 + spokes * 0.5) * saturate(normalWS.y);
                albedo = lerp(albedo, _RingColor.rgb, motif * 0.32);

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float shadow = lerp(0.52, 1.0, mainLight.shadowAttenuation);

                half3 ambient = SampleSH(normalWS) * 0.75;
                half3 lit = albedo * (ambient + mainLight.color * ndl * shadow * 0.92);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
