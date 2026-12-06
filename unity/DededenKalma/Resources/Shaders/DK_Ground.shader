// Dededen Kalma — zemin shader'ı (URP). Çimen, toprak ve taş yol dokularını dünya koordinatında tekrarlar,
// bir maske dokusuyla (R: toprak avlu, G: taş yol, B: otlak/tarla) karıştırır. Tekrar desenini kırmak için
// çimen iki farklı ölçekte örneklenip gürültüyle harmanlanır. Gölge alır, kar örtüsü destekler.
Shader "DededenKalma/Ground"
{
    Properties
    {
        _Grass ("Grass", 2D) = "white" {}
        _Dirt ("Dirt", 2D) = "white" {}
        _Stone ("Stone", 2D) = "white" {}
        _Mask ("Mask (R dirt, G stone, B pasture)", 2D) = "black" {}
        _Tile ("Tile Size (world units)", Float) = 6
        _Snow ("Snow", Range(0,1)) = 0
        _Tint ("Tint", Color) = (1,1,1,1)
        _GrassTint ("Grass Tint (season)", Color) = (0.62,1.0,0.7,1)
        _MaskRect ("Mask Rect (x0, z0, size, 0)", Vector) = (-42,-26,84,0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _Grass_ST;
            float4 _Dirt_ST;
            float4 _Stone_ST;
            float4 _Mask_ST;
            float _Tile;
            half _Snow;
            half4 _Tint;
            half4 _GrassTint;
            float4 _MaskRect;
        CBUFFER_END

        TEXTURE2D(_Grass); SAMPLER(sampler_Grass);
        TEXTURE2D(_Dirt); SAMPLER(sampler_Dirt);
        TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
        TEXTURE2D(_Mask); SAMPLER(sampler_Mask);
        half4 _DK_Ambient;
        half4 _DK_SnowColor;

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
            float a = Hash21(i), b = Hash21(i + float2(1, 0)), c = Hash21(i + float2(0, 1)), d = Hash21(i + float2(1, 1));
            float2 u = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vpi = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = vpi.positionCS;
                OUT.positionWS = vpi.positionWS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(vpi.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 w = IN.positionWS.xz;
                float2 t = w / max(0.5, _Tile);
                // Maske yalnızca çiftlik alanını kapsar; dışarısı çimen (zemin ufka kadar uzanır)
                float2 muv = (w - _MaskRect.xy) / max(1.0, _MaskRect.z);
                half inside = step(0.0, muv.x) * step(muv.x, 1.0) * step(0.0, muv.y) * step(muv.y, 1.0);
                half4 m = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, saturate(muv)) * inside;
                float n = ValueNoise(w * 0.12) * 0.6 + ValueNoise(w * 0.45) * 0.4;

                // Çimen: iki ölçek + hafif kaydırma ile tekrar desenini kır
                half3 g1 = SAMPLE_TEXTURE2D(_Grass, sampler_Grass, t).rgb;
                half3 g2 = SAMPLE_TEXTURE2D(_Grass, sampler_Grass, t * 0.37 + 0.31).rgb;
                half3 grass = lerp(g1, g2, saturate(n * 1.2 - 0.1));
                grass *= lerp(0.92, 1.06, n);
                grass *= _GrassTint.rgb;   // ChatGPT çimeni kuru; mevsime göre yeşillendirilir
                half3 pasture = grass * half3(1.02, 1.08, 0.96);
                grass = lerp(grass, pasture, m.b);

                half3 dirt = SAMPLE_TEXTURE2D(_Dirt, sampler_Dirt, t * 0.8).rgb;
                half3 stone = SAMPLE_TEXTURE2D(_Stone, sampler_Stone, t * 0.7).rgb;

                // Kenarlar gürültüyle düzensizleşsin
                half dm = saturate((m.r - 0.35 + (n - 0.5) * 0.45) * 3.0);
                half sm = saturate((m.g - 0.4 + (n - 0.5) * 0.3) * 3.5);
                half3 col = lerp(grass, dirt, dm);
                col = lerp(col, stone, sm);
                col *= _Tint.rgb;

                if (_Snow > 0.001)
                {
                    float sn = ValueNoise(w * 0.9) * 0.6 + ValueNoise(w * 3.1) * 0.4;
                    half amount = saturate((_Snow * 1.35 - sn * 0.55) * 3.0);
                    half3 snow = _DK_SnowColor.a > 0 ? _DK_SnowColor.rgb : half3(0.93, 0.95, 1.0);
                    col = lerp(col, snow * (0.85 + 0.15 * sn), amount);
                }

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 ambient = _DK_Ambient.a > 0 ? _DK_Ambient.rgb : half3(0.45, 0.47, 0.52);
                half3 lit = col * (ambient + mainLight.color * lerp(0.0, 0.62, mainLight.shadowAttenuation));
                lit = MixFog(lit, IN.fogFactor);
                return half4(lit, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex dv
            #pragma fragment df
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; };
            V dv(A i) { V o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); return o; }
            half4 df(V i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex dv
            #pragma fragment df
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; };
            V dv(A i) { V o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); return o; }
            half4 df(V i) : SV_Target { return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }

    FallBack Off
}
