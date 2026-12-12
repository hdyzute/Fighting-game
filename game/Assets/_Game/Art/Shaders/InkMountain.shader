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
        Tags { "RenderType"="Transparent" "Queue"="Transparent-60" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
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

                // Nếp vách đá dựng đứng và bóng khối hai mặt cột đá (mặt phải bắt ánh nắng hoàng hôn).
                float fissures = sin(IN.uv.x * 20.0 + sin(IN.posWS.y * 0.85 + IN.posWS.x * 0.4) * 1.4) * 0.5 + 0.5;
                float strata = sin(IN.posWS.y * 2.4 + fissures * 1.1) * 0.5 + 0.5;
                float sunFace = smoothstep(0.28, 0.92, IN.uv.x);
                half3 rockShade = _BaseColor.rgb * lerp(0.84, 1.12, sunFace * 0.52 + fissures * 0.30 + strata * 0.18);

                // Chân cột đá hòa tan hoàn toàn vào sương biển mây (không lộ đường cắt Z-buffer), phần thân trên nhô lên rõ nét.
                float mistFactor = smoothstep(0.0, 0.90, heightT);
                float footAlpha = smoothstep(0.0, 0.62, heightT);
                half3 col = lerp(_MistColor.rgb, rockShade, mistFactor);

                // Viền nắng mảnh ở sống đỉnh và cạnh phải vách đá bắt ánh chiều tà.
                float topRim = smoothstep(0.90, 1.0, IN.uv.y);
                float sideRim = smoothstep(0.88, 1.0, IN.uv.x) * smoothstep(0.28, 0.90, IN.uv.y);
                float rim = max(topRim * 0.34, sideRim * 0.24) * mistFactor;
                col = lerp(col, _RimColor.rgb, rim);
                return half4(col, footAlpha);
            }
            ENDHLSL
        }
    }
}
