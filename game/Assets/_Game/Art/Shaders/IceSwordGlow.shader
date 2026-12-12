Shader "GamePK/IceSwordGlow"
{
    Properties
    {
        [HDR] _BaseColor ("Blade Glow Color", Color) = (0.72, 1.48, 1.85, 1)
        [HDR] _CoreColor ("Blade Core Color", Color) = (1.35, 1.80, 2.00, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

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
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 posWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
            CBUFFER_END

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
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.posWS));
                float ndv = saturate(abs(dot(normalize(IN.normalWS), viewDir)));
                half3 col = lerp(_BaseColor.rgb, _CoreColor.rgb, smoothstep(0.2, 0.85, ndv));
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
