Shader "GamePK/InkMountain"
{
    Properties
    {
        _BaseColor ("Peak Ink Color", Color) = (0.34, 0.31, 0.46, 1)
        _MistColor ("Horizon Mist Color", Color) = (0.94, 0.76, 0.59, 1)
        _RimColor ("Sunset Ridge Glow", Color) = (0.98, 0.76, 0.56, 1)
        _MistHeight ("Mist Blend Height", Float) = 14.0
        _BaseY ("Base Y", Float) = -8.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "Unlit"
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
                half4 _BaseColor;
                half4 _MistColor;
                half4 _RimColor;
                float _MistHeight;
                float _BaseY;
            CBUFFER_END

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
                float heightT = saturate((IN.posWS.y - _BaseY) / max(0.01, _MistHeight));
                half3 col = lerp(_MistColor.rgb, _BaseColor.rgb, smoothstep(0.0, 0.85, heightT));
                // Viền sáng mảnh ở sống đỉnh núi bắt nắng chiều.
                float ridge = smoothstep(0.86, 1.0, IN.uv.y);
                col = lerp(col, _RimColor.rgb, ridge * 0.28);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
