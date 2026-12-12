Shader "GamePK/SeaOfClouds"
{
    Properties
    {
        _HighlightColor ("Cloud Sunset Top", Color) = (0.98, 0.84, 0.67, 1)
        _ShadowColor ("Cloud Trough Dusk", Color) = (0.49, 0.42, 0.58, 1)
        _ScrollSpeed ("Scroll Speed", Vector) = (0.012, 0.004, 0, 0)
        _NoiseScale ("Noise Scale", Float) = 0.045
        _Alpha ("Opacity", Range(0, 1)) = 0.90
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
                float amp = 0.55;
                v += ValueNoise(p) * amp; p *= 2.03; amp *= 0.5;
                v += ValueNoise(p) * amp; p *= 2.01; amp *= 0.5;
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
                float2 p = IN.posWS.xz * _NoiseScale;
                float2 drift1 = _ScrollSpeed.xy * _Time.y;
                float2 drift2 = _ScrollSpeed.xy * _Time.y * 0.55 + float2(4.7, 2.3);

                float n1 = Fbm(p + drift1);
                float n2 = Fbm(p * 1.65 - drift2);
                float cloud = saturate(n1 * 0.65 + n2 * 0.45);

                half3 col = lerp(_ShadowColor.rgb, _HighlightColor.rgb, smoothstep(0.28, 0.82, cloud));

                // Mờ dần mượt vào đường chân trời phía xa và hai mép.
                float edgeFade = smoothstep(0.0, 0.14, IN.uv.y) * smoothstep(1.0, 0.72, IN.uv.y);
                float sideFade = smoothstep(0.0, 0.12, IN.uv.x) * smoothstep(1.0, 0.88, IN.uv.x);
                float density = smoothstep(0.24, 0.70, cloud);
                float alpha = _Alpha * edgeFade * sideFade * lerp(0.55, 1.0, density);

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
