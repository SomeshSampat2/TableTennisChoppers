Shader "TTH/Terrain"
{
    Properties
    {
        _BaseMap ("Soft Detail (Grass / Sand / Snow)", 2D) = "gray" {}
        _RockMap ("Hard Detail (Rock / Cliff)", 2D) = "gray" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Brightness ("Brightness", Float) = 1.0
        _DetailScale ("Detail Scale (per world unit)", Float) = 0.13
        _RockDetailScale ("Hard Detail Scale", Float) = 0.085
        _DetailStrength ("Detail Strength", Range(0,1)) = 0.72
        _MacroScale ("Macro Variation Scale", Float) = 0.021
        _MacroStrength ("Macro Variation Strength", Range(0,1)) = 0.20
        _ShadowStrength ("Shadow Strength", Range(0,1)) = 1.0
        _SunWrap ("Sun Wrap", Range(0,0.6)) = 0.06
        _AmbientBoost ("Ambient Boost", Float) = 1.0
        _SunBoost ("Sun Boost", Float) = 1.0
        _Saturation ("Detail Saturation", Range(0,1.5)) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _Color;
                float _Brightness;
                float _DetailScale;
                float _RockDetailScale;
                float _DetailStrength;
                float _MacroScale;
                float _MacroStrength;
                float _ShadowStrength;
                float _SunWrap;
                float _AmbientBoost;
                float _SunBoost;
                float _Saturation;
            CBUFFER_END

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_RockMap); SAMPLER(sampler_RockMap);

            float3 _TTHSunDir;
            float4 _TTHSunColor;
            float4 _TTHAmbSky;
            float4 _TTHAmbEq;
            float4 _TTHAmbGnd;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float2 region : TEXCOORD4;
                float fogFactor : TEXCOORD5;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.color = input.color;
                o.uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                o.region = input.uv2;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 TriAmbient(float3 n)
            {
                half up = saturate(n.y);
                half dn = saturate(-n.y);
                half3 a = lerp(_TTHAmbEq.rgb, _TTHAmbSky.rgb, up);
                return lerp(a, _TTHAmbGnd.rgb, dn * 0.85);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 wuv = input.uv;
                float2 duv = wuv * _DetailScale;
                // two-scale sampling hides texture repetition on wide terrain
                half3 softA = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, duv).rgb;
                half3 softB = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, duv * 0.237 + 0.37).rgb;
                half3 rockA = SAMPLE_TEXTURE2D(_RockMap, sampler_RockMap, wuv * _RockDetailScale).rgb;
                half3 rockB = SAMPLE_TEXTURE2D(_RockMap, sampler_RockMap, wuv * _RockDetailScale * 0.29 + 0.61).rgb;
                half3 soft = lerp(softA, softB, 0.35);
                half3 rock = lerp(rockA, rockB, 0.32);
                half3 tex = lerp(soft, rock, saturate(input.region.x));

                half3 lumW = half3(0.299, 0.587, 0.114);
                half dl = dot(soft, lumW);
                half dr = dot(rock, lumW);
                half detail = lerp(dl, dr, saturate(input.region.x));
                half dc = saturate((detail - 0.15) * 1.72);
                half mod = 0.34 + 1.30 * dc;
                half detailMix = lerp(1.0, mod, _DetailStrength);

                // large scale painterly variation
                float2 mp = input.positionWS.xz * _MacroScale;
                half mn = sin(mp.x * 1.7 + sin(mp.y * 1.31) * 1.4) * 0.5 + sin(mp.y * 2.3 + sin(mp.x * 0.87) * 1.2) * 0.35 + sin((mp.x + mp.y) * 4.1) * 0.15;
                half macro = 1.0 + mn * _MacroStrength;

                half3 tint = input.color.rgb * _Color.rgb;
                half3 albedo = tint * detailMix * macro * _Brightness;
                // optional subtle colour from detail texture (kept low: vertex tint stays in charge)
                half tdl = dot(tex, lumW) + 0.0001;
                half3 chroma = tex / tdl;
                albedo *= lerp(half3(1.0, 1.0, 1.0), chroma, _Saturation);

                float3 N = normalize(input.normalWS);
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half shadow = lerp(1.0, mainLight.shadowAttenuation, _ShadowStrength);
                half ndl = saturate((dot(N, normalize(_TTHSunDir)) + _SunWrap) / (1.0 + _SunWrap));
                half3 sun = _TTHSunColor.rgb * ndl * shadow * _SunBoost;
                half3 amb = TriAmbient(N) * _AmbientBoost;
                half3 col = albedo * (sun + amb);
                col = MixFog(col, input.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
