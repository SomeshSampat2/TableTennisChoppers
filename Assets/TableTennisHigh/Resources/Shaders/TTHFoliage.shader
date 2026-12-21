Shader "TTH/Foliage"
{
    Properties
    {
        _BaseMap ("Leaf Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.34
        _Gain ("Gain", Float) = 1.0
        _Wind ("Wind Amount", Float) = 0.06
        _WindSpeed ("Wind Speed", Float) = 1.25
        _WindHeight ("Wind Height Scale", Float) = 0.09
        _Translucency ("Back Translucency", Range(0,1)) = 0.5
        _ShadowStrength ("Shadow Strength", Range(0,1)) = 1.0
        _AmbientBoost ("Ambient Boost", Float) = 1.1
        _SunBoost ("Sun Boost", Float) = 1.0
        _GradHeight ("Height Gradient Scale", Float) = 0.0
        _GradDark ("Height Gradient Darken", Float) = 0.0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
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
                float _Cutoff;
                float _Gain;
                float _Wind;
                float _WindSpeed;
                float _WindHeight;
                float _Translucency;
                float _ShadowStrength;
                float _AmbientBoost;
                float _SunBoost;
                float _GradHeight;
                float _GradDark;
            CBUFFER_END

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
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
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                float4 color : TEXCOORD4;
                float grad : TEXCOORD5;
            };

            float3 WindOffset(float3 posOS, float3 posWS)
            {
                float t = _Time.y * _WindSpeed;
                float ph = posWS.x * 0.41 + posWS.z * 0.33 + posWS.y * 0.09;
                float sway = sin(t + ph) * 0.62 + sin(t * 1.73 + ph * 1.6 + 1.2) * 0.38;
                float sway2 = sin(t * 2.1 + ph * 1.9 + 0.4);
                float h = saturate(posOS.y * _WindHeight);
                h *= h;
                return float3(sway, 0.0, sway * 0.45 + sway2 * 0.35) * (h * _Wind);
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                ws += WindOffset(input.positionOS.xyz, ws);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.color = input.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.grad = saturate(input.positionOS.y * _GradHeight);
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
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(t.a - _Cutoff);
                // vertex colour (if authored) gives depth: dark interior -> sunlit tips
                half3 vc = lerp(half3(1.0, 1.0, 1.0), input.color.rgb, input.color.a);
                half3 alb = t.rgb * _Color.rgb * _Gain * vc;
                alb *= lerp(1.0 - _GradDark, 1.0 + _GradDark * 0.28, input.grad);
                float3 N = normalize(input.normalWS);
                float3 L = normalize(_TTHSunDir);
                half ndl = dot(N, L);
                half wrap = 0.34;
                half direct = saturate((ndl + wrap) / (1.0 + wrap));
                half back = saturate(-ndl) * _Translucency;
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half shadow = lerp(1.0, mainLight.shadowAttenuation, _ShadowStrength);
                half3 sun = _TTHSunColor.rgb * (direct * shadow + back * shadow * 0.85 + back * 0.15) * _SunBoost;
                half3 amb = TriAmbient(N) * _AmbientBoost;
                amb += _TTHAmbSky.rgb * 0.10 * saturate(N.y * 0.5 + 0.5);
                half3 col = alb * (sun + amb);
                // gentle distance cooling for far canopies
                half dist = distance(input.positionWS, _WorldSpaceCameraPos);
                col *= lerp(half3(1.0, 1.0, 1.0), half3(0.90, 0.95, 1.0), saturate((dist - 28.0) / 90.0));
                col = MixFog(col, input.fogFactor);
                return half4(col, 1.0);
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
            Cull Off
            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _Color;
                float _Cutoff;
                float _Gain;
                float _Wind;
                float _WindSpeed;
                float _WindHeight;
                float _Translucency;
                float _ShadowStrength;
                float _AmbientBoost;
                float _SunBoost;
                float _GradHeight;
                float _GradDark;
            CBUFFER_END

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            float3 _LightDirection;
            float3 _LightPosition;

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

            Varyings vertShadow(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                // same wind as the visible pass so leaf shadows sway with the canopy
                float t = _Time.y * _WindSpeed;
                float ph = ws.x * 0.41 + ws.z * 0.33 + ws.y * 0.09;
                float sway = sin(t + ph) * 0.62 + sin(t * 1.73 + ph * 1.6 + 1.2) * 0.38;
                float sway2 = sin(t * 2.1 + ph * 1.9 + 0.4);
                float h = saturate(input.positionOS.y * _WindHeight);
                h *= h;
                ws += float3(sway, 0.0, sway * 0.45 + sway2 * 0.35) * (h * _Wind);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - ws);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(ws, normalWS, lightDirectionWS));
                positionCS = ApplyShadowClamping(positionCS);
                o.positionCS = positionCS;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 fragShadow(Varyings input) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                clip(t.a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
