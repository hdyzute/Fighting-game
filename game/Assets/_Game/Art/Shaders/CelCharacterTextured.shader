Shader "GamePK/CelCharacterTextured"
{
    Properties
    {
        _BaseMap ("Base Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadeMap ("Shade Texture", 2D) = "white" {}
        _ShadeColor ("Shade Color", Color) = (0.72, 0.76, 0.86, 1)
        _UseShadeMap ("Use Shade Map", Float) = 0.0
        _RimColor ("Cool Rim Light", Color) = (0.62, 0.88, 1.0, 1)
        _RimStrength ("Rim Strength", Range(0.0, 1.0)) = 0.35
        _OutlineColor ("Outline Color", Color) = (0.06, 0.06, 0.09, 1)
        _OutlineWidth ("Outline Width", Range(0.0, 0.02)) = 0.0035
        _ShadowThreshold ("Cel Threshold", Range(-0.5, 0.5)) = 0.04
        _AlphaClip ("Alpha Clip", Float) = 0.0
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 2.0
        [HDR] _FlashColor ("Flash Color", Color) = (1.35, 1.25, 1.15, 1)
        _FlashAmount ("Flash Amount", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        // Pass 1: Tô màu cel 2 mức sáng tối giữ texture gốc + cắt alpha + nháy sáng.
        Pass
        {
            Name "CelTexturedForward"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]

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
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 posWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float _PixelOutlineScale;
            TEXTURE2D(_ShadeMap);
            SAMPLER(sampler_ShadeMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadeColor;
                float _UseShadeMap;
                half4 _RimColor;
                float _RimStrength;
                half4 _OutlineColor;
                float _OutlineWidth;
                float _ShadowThreshold;
                float _AlphaClip;
                float _Cutoff;
                float _Cull;
                half4 _FlashColor;
                half _FlashAmount;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.posWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 baseTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half alpha = baseTex.a * _BaseColor.a;
                if (_AlphaClip > 0.5)
                {
                    clip(alpha - _Cutoff);
                }

                float3 normalWS = normalize(IN.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.posWS));

                Light mainLight = GetMainLight();
                float ndl = dot(normalWS, mainLight.direction);
                float celBand = smoothstep(_ShadowThreshold - 0.04, _ShadowThreshold + 0.04, ndl);

                half3 litColor = baseTex.rgb * _BaseColor.rgb;
                half3 shadeTex = _UseShadeMap > 0.5
                    ? SAMPLE_TEXTURE2D(_ShadeMap, sampler_ShadeMap, IN.uv).rgb
                    : baseTex.rgb;
                half3 shadedColor = shadeTex * _ShadeColor.rgb;

                half3 col = lerp(shadedColor, litColor, celBand);

                // Đèn viền lạnh từ phía sau/rìa để tách rõ nhân vật khỏi nền mây sáng.
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDir)), 2.5);
                float backMask = saturate(dot(normalWS, normalize(float3(-0.25, 0.35, 0.90))) * 0.5 + 0.72);
                col += _RimColor.rgb * smoothstep(0.18, 0.48, fresnel * backMask) * _RimStrength;

                // Nháy sáng cộng hưởng theo mảng sáng-tối (dùng chung công thức với CelCharacter).
                float flashAmt = saturate(_FlashAmount);
                half3 flashBoost = col * (1.0 + flashAmt * 0.45) + _FlashColor.rgb * (flashAmt * lerp(0.24, 0.44, celBand));
                col = lerp(col, flashBoost, step(0.001, flashAmt));

                return half4(col, 1.0);
            }
            ENDHLSL
        }

        // Pass 2: Viền đen mảnh bao quanh (inverted hull), bỏ qua khi _OutlineWidth <= 0.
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
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float _PixelOutlineScale;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadeColor;
                float _UseShadeMap;
                half4 _RimColor;
                float _RimStrength;
                half4 _OutlineColor;
                float _OutlineWidth;
                float _ShadowThreshold;
                float _AlphaClip;
                float _Cutoff;
                float _Cull;
                half4 _FlashColor;
                half _FlashAmount;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                if (_OutlineWidth <= 0.00001)
                {
                    OUT.positionCS = float4(0.0, 0.0, -2.0, 1.0);
                    return OUT;
                }

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(IN.normalOS));
                float scale = max(1.0, _PixelOutlineScale);
                posWS += normalWS * (_OutlineWidth * scale);
                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                if (_OutlineWidth <= 0.00001)
                {
                    discard;
                }

                if (_AlphaClip > 0.5)
                {
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                    clip(alpha - _Cutoff);
                }

                return half4(_OutlineColor.rgb, 1.0);
            }
            ENDHLSL
        }

        // Pass 3: Đổ bóng, có cắt alpha cho tóc/lông mi.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float _PixelOutlineScale;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadeColor;
                float _UseShadeMap;
                half4 _RimColor;
                float _RimStrength;
                half4 _OutlineColor;
                float _OutlineWidth;
                float _ShadowThreshold;
                float _AlphaClip;
                float _Cutoff;
                float _Cull;
                half4 _FlashColor;
                half _FlashAmount;
            CBUFFER_END

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                return OUT;
            }

            half4 ShadowFrag(Varyings IN) : SV_Target
            {
                if (_AlphaClip > 0.5)
                {
                    half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).a * _BaseColor.a;
                    clip(alpha - _Cutoff);
                }

                return 0;
            }
            ENDHLSL
        }
    }
}
