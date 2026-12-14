Shader "GamePK/CelCharacter"
{
    Properties
    {
        _BaseColor ("Lit Color", Color) = (0.95, 0.96, 0.99, 1)
        _ShadowColor ("Shadow Color", Color) = (0.52, 0.58, 0.72, 1)
        _AccentColor ("Accent Trim Color", Color) = (0.36, 0.78, 0.98, 1)
        _RimColor ("Cool Rim Light", Color) = (0.62, 0.88, 1.0, 1)
        _OutlineColor ("Outline Color", Color) = (0.06, 0.06, 0.09, 1)
        _OutlineWidth ("Outline Width", Range(0.0, 0.02)) = 0.0055
        _ShadowThreshold ("Cel Threshold", Range(-0.5, 0.5)) = 0.08
        _AccentAmount ("Accent Blend", Range(0.0, 0.6)) = 0.22
        [HDR] _FlashColor ("Flash Color", Color) = (1.35, 1.25, 1.15, 1)
        _FlashAmount ("Flash Amount", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        // Pass 1: Tô màu phẳng 2 mức sáng tối (cel-shaded) + đèn viền lạnh.
        Pass
        {
            Name "CelForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back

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
                float3 posOS : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half4 _AccentColor;
                half4 _RimColor;
                half4 _OutlineColor;
                float _OutlineWidth;
                float _ShadowThreshold;
                float _AccentAmount;
                half4 _FlashColor;
                half _FlashAmount;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posOS = IN.positionOS.xyz;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normalWS = normalize(IN.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.posWS));

                Light mainLight = GetMainLight();
                float ndl = dot(normalWS, mainLight.direction);
                float celBand = smoothstep(_ShadowThreshold - 0.03, _ShadowThreshold + 0.03, ndl);

                // Tạo điểm nhấn màu phụ nhẹ theo chiều cao thân trên/vai để phân biệt rõ P1/P2.
                float accentBand = smoothstep(0.95, 1.35, IN.posWS.y) * 0.75 + smoothstep(0.25, 0.55, abs(normalWS.y)) * 0.25;
                half3 litBase = lerp(_BaseColor.rgb, _AccentColor.rgb, saturate(accentBand) * _AccentAmount);
                half3 shadedBase = lerp(_ShadowColor.rgb, _AccentColor.rgb * 0.55, saturate(accentBand) * _AccentAmount);

                half3 col = lerp(shadedBase, litBase, celBand);

                // Viền sáng từ phía sau/rìa để nổi bật khỏi nền mây sáng.
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDir)), 2.6);
                float backMask = saturate(dot(normalWS, normalize(float3(-0.25, 0.35, 0.90))) * 0.5 + 0.70);
                col += _RimColor.rgb * smoothstep(0.20, 0.52, fresnel * backMask) * 0.72;

                // Nháy sáng cộng hưởng theo mảng sáng-tối (cel-shading) để giữ rõ màu nhân vật, bóng cel và viền đen.
                float flashAmt = saturate(_FlashAmount);
                half3 flashBoost = col * (1.0 + flashAmt * 0.45) + _FlashColor.rgb * (flashAmt * lerp(0.24, 0.44, celBand));
                col = lerp(col, flashBoost, step(0.001, flashAmt));

                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // Pass 2: Viền đen mảnh bao quanh (inverted hull).
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front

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
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half4 _AccentColor;
                half4 _RimColor;
                half4 _OutlineColor;
                float _OutlineWidth;
                float _ShadowThreshold;
                float _AccentAmount;
                half4 _FlashColor;
                half _FlashAmount;
            CBUFFER_END
            float _PixelOutlineScale;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                float scale = max(1.0, _PixelOutlineScale);
                posWS += normalWS * (_OutlineWidth * scale);
                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                return half4(_OutlineColor.rgb, 1.0);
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
