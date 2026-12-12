Shader "GamePK/InkMountain"
{
    Properties
    {
        _BaseColor ("Peak Ink Color", Color) = (0.24, 0.25, 0.41, 1)
        _MistColor ("Horizon Mist Color", Color) = (0.96, 0.82, 0.64, 1)
        _RimColor ("Sunset Ridge Glow", Color) = (1.0, 0.80, 0.56, 1)
        _MistHeight ("Mist Blend Height", Float) = 12.0
        _BaseY ("Base Y", Float) = -5.0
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

                // Vết vách đá dựng đứng kiểu thủy mặc Hoàng Sơn / Trương Gia Giới.
                float cliffRibs = sin(IN.posWS.x * 1.15 + sin(IN.posWS.x * 0.27) * 2.4) * 0.5 + 0.5;
                float strata = sin(IN.posWS.y * 1.9 + cliffRibs * 1.4) * 0.5 + 0.5;
                half3 rockShade = _BaseColor.rgb * lerp(0.84, 1.14, cliffRibs * 0.72 + strata * 0.28);

                half3 col = lerp(_MistColor.rgb, rockShade, smoothstep(0.04, 0.78, heightT));

                // Viền sáng mảnh ở sống đỉnh núi bắt nắng hoàng hôn.
                float ridge = smoothstep(0.88, 1.0, IN.uv.y);
                col = lerp(col, _RimColor.rgb, ridge * 0.34);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
