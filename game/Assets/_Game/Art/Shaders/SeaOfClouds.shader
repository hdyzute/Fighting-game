Shader "GamePK/SeaOfClouds"
{
    Properties
    {
        _HighlightColor ("Cloud Sunset Top", Color) = (1.0, 0.91, 0.76, 1)
        _ShadowColor ("Cloud Trough Dusk", Color) = (0.50, 0.42, 0.58, 1)
        _ScrollSpeed ("Scroll Speed", Vector) = (0.016, 0.004, 0, 0)
        _NoiseScale ("Noise Scale", Float) = 0.075
        _Alpha ("Opacity", Range(0, 1)) = 0.92
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _HighlightColor;
                half4 _ShadowColor;
                float4 _ScrollSpeed;
                float _NoiseScale;
                float _Alpha;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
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

            float Fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.54;
                v += ValueNoise(p) * amp; p *= 2.03; amp *= 0.50;
                v += ValueNoise(p) * amp; p *= 2.02; amp *= 0.50;
                v += ValueNoise(p) * amp;
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.posWS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = float2(IN.posWS.x * _NoiseScale, IN.posWS.z * _NoiseScale * 1.45);
                float2 drift1 = _ScrollSpeed.xy * _Time.y;
                float2 drift2 = _ScrollSpeed.xy * _Time.y * 0.55 + float2(4.7, 2.3);

                float n1 = Fbm(p + drift1);
                float n2 = Fbm(p * 1.85 - drift2);
                float billows = saturate(n1 * 0.62 + n2 * 0.48);

                // Đỉnh mây sáng vàng ấm bắt nắng chiều, khe mây ngả tím lam.
                float highlightT = smoothstep(0.24, 0.78, billows);
                half3 col = lerp(_ShadowColor.rgb, _HighlightColor.rgb, highlightT);

                // Tạo rìa mây cuồn cuộn tự nhiên ở mép trên/dưới dải mây.
                float waveTop = 0.76 + (n1 - 0.5) * 0.24;
                float edgeFade = smoothstep(0.0, 0.16, IN.uv.y) * smoothstep(1.0, waveTop, IN.uv.y);
                float sideFade = smoothstep(0.0, 0.10, IN.uv.x) * smoothstep(1.0, 0.90, IN.uv.x);
                float density = smoothstep(0.18, 0.66, billows);
                float alpha = _Alpha * edgeFade * sideFade * lerp(0.42, 1.0, density);

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
