Shader "GamePK/StoneArenaFloor"
{
    Properties
    {
        _StoneLight ("Stone Warm Light", Color) = (0.58, 0.54, 0.49, 1)
        _StoneDark ("Stone Warm Shadow", Color) = (0.41, 0.38, 0.36, 1)
        _GroutColor ("Grout Seam Color", Color) = (0.28, 0.25, 0.25, 1)
        _RingColor ("Bagua Motif Color", Color) = (0.80, 0.72, 0.58, 1)
        _TileSize ("Stone Slab Size", Float) = 1.65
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

            // Vẽ 8 quẻ Bát Quái (3 hào liền/đứt) xếp đều quanh vòng tròn trung tâm.
            float SampleBaguaMotif(float2 p)
            {
                float r = length(p);
                float outerOct = 1.0 - smoothstep(0.025, 0.065, abs(r - 2.38));
                float midRing = 1.0 - smoothstep(0.020, 0.055, abs(r - 1.44));
                float innerRing = 1.0 - smoothstep(0.018, 0.048, abs(r - 0.84));

                // Đường cong Thái Cực mờ trong vòng tròn nhỏ tâm đài.
                float taiChiMask = smoothstep(0.84, 0.78, r);
                float sCurve = 1.0 - smoothstep(0.025, 0.065, abs(p.x - sin(p.y * 3.74) * 0.24));
                float taiChi = sCurve * taiChiMask * 0.55;

                // 8 khu vực góc cho 8 quẻ, mỗi quẻ gồm 3 hào đồng tâm.
                float angle = atan2(p.y, p.x);
                if (angle < 0.0) angle += 6.2831853;
                float sectorWidth = 6.2831853 / 8.0;
                int sectorIdx = (int)floor(angle / sectorWidth);
                float localAngle = (angle - (sectorIdx + 0.5) * sectorWidth) / sectorWidth;
                float angMask = 1.0 - smoothstep(0.24, 0.29, abs(localAngle));

                float bar0 = 1.0 - smoothstep(0.030, 0.052, abs(r - 1.64));
                float bar1 = 1.0 - smoothstep(0.030, 0.052, abs(r - 1.88));
                float bar2 = 1.0 - smoothstep(0.030, 0.052, abs(r - 2.12));

                // Mã nhị phân 3 bit của 8 quẻ: bit=1 là hào liền (Dương), bit=0 là hào đứt (Âm).
                float gapMask = smoothstep(0.045, 0.075, abs(localAngle));
                float solid0 = ((sectorIdx & 1) != 0) ? 1.0 : gapMask;
                float solid1 = ((sectorIdx & 2) != 0) ? 1.0 : gapMask;
                float solid2 = ((sectorIdx & 4) != 0) ? 1.0 : gapMask;
                float trigrams = (bar0 * solid0 + bar1 * solid1 + bar2 * solid2) * angMask;

                return saturate(outerOct * 0.85 + midRing * 0.75 + innerRing * 0.60 + taiChi + trigrams * 0.85);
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

                // Lát phiến đá lớn nhỏ không đều theo hàng so le, khe nối mảnh và tự nhiên.
                float rowHeight = _TileSize * 0.82;
                float row = floor(p.y / rowHeight);
                float rowWidth = _TileSize * lerp(0.85, 1.38, Hash21(float2(row, 13.7)));
                float rowOffset = Hash21(float2(row, 5.3)) * rowWidth;
                float2 grid = float2((p.x + rowOffset) / rowWidth, p.y / rowHeight);
                float2 cell = floor(grid);
                float2 uv = frac(grid);

                float slabTone = Hash21(cell);
                float weather = ValueNoise(p * 1.35) * 0.14 + ValueNoise(p * 4.8) * 0.06;
                half3 albedo = lerp(_StoneDark.rgb, _StoneLight.rgb, 0.30 + slabTone * 0.56) + weather - 0.07;

                // Khe nối mảnh và dịu, không cắt cứng như gạch lát hiện đại.
                float seamX = min(uv.x, 1.0 - uv.x) * (rowWidth / _TileSize);
                float seamY = min(uv.y, 1.0 - uv.y);
                float seam = 1.0 - smoothstep(0.008, 0.022, min(seamX, seamY));
                albedo = lerp(albedo, _GroutColor.rgb, seam * 0.45 * saturate(normalWS.y));

                // Hoa văn Bát Quái khắc chìm nhẹ tại tâm đài.
                float bagua = SampleBaguaMotif(p) * saturate(normalWS.y);
                albedo = lerp(albedo, _RingColor.rgb, bagua * 0.28);

                float4 shadowCoord = TransformWorldToShadowCoord(IN.posWS);
                Light mainLight = GetMainLight(shadowCoord);
                float ndl = saturate(dot(normalWS, mainLight.direction));
                float shadow = lerp(0.54, 1.0, mainLight.shadowAttenuation);

                half3 ambient = SampleSH(normalWS) * 0.78;
                half3 lit = albedo * (ambient + mainLight.color * ndl * shadow * 0.90);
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
