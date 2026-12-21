Shader "TTH/Ocean"
{
    Properties
    {
        _DeepColor ("Deep Water Color", Color) = (0.01,0.09,0.20,1)
        _ShallowColor ("Shallow / Cove Color", Color) = (0.04,0.46,0.52,1)
        _ZenithColor ("Sky Reflection (Zenith)", Color) = (0.16,0.36,0.66,1)
        _HorizonColor ("Sky Reflection (Horizon)", Color) = (0.95,0.70,0.50,1)
        _FogHorizon ("Far Horizon Blend", Color) = (0.92,0.76,0.62,1)
        _SunColor ("Sun Color", Color) = (1,0.82,0.52,1)
        _FoamColor ("Foam Color", Color) = (0.97,0.95,0.90,1)
        _SunDir ("Sun Direction (toward sun)", Vector) = (0.1,0.2,0.9,0)
        _WaveScale ("Wave Scale", Float) = 1.0
        _WaveSpeed ("Wave Speed", Float) = 1.0
        _WaveAmp ("Wave Amplitude", Float) = 0.55
        _Chop ("Normal Strength", Float) = 7.0
        _GlintPower ("Glint Power", Float) = 220
        _GlintStrength ("Glint Strength", Float) = 1.0
        _SpecStrength ("Specular Strength", Float) = 1.0
        _Exposure ("Exposure", Float) = 1.0
        _ShoreZ ("Cove Waterline Z", Float) = 34
        _ShoreRange ("Cove Surf Range", Float) = 22
        _ShoreX ("Cove Centre X", Float) = 14
        _ShoreWidth ("Cove Half Width", Float) = 26
        _ShoreFoam ("Shore Surf Strength", Float) = 1.0
        _FoamAmount ("Whitecap Amount", Float) = 0.35
        _DeepShallowZ0 ("Cove Start Z", Float) = 16
        _DeepShallowZ1 ("Cove End Z", Float) = 120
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
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _DeepColor, _ShallowColor, _ZenithColor, _HorizonColor, _FogHorizon, _SunColor, _FoamColor;
                float4 _SunDir;
                float _WaveScale, _WaveSpeed, _WaveAmp, _Chop, _GlintPower, _GlintStrength, _SpecStrength, _Exposure;
                float _ShoreZ, _ShoreRange, _ShoreX, _ShoreWidth, _ShoreFoam, _FoamAmount, _DeepShallowZ0, _DeepShallowZ1;
            CBUFFER_END

            float3 _TTHSunDir;
            float4 _TTHSunColor;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fogFactor : TEXCOORD1;
            };

            float WaveSwell(float2 p, float t)
            {
                float h = 0.0;
                h += sin(dot(p, float2(0.045, 0.030)) + t * 0.55) * 0.46;
                h += sin(dot(p, float2(-0.032, 0.058)) + t * 0.80 + 1.7) * 0.30;
                h += sin(dot(p, float2(0.085, -0.070)) + t * 1.15 + 0.6) * 0.15;
                h += sin(dot(p, float2(0.190, 0.150)) + t * 1.65 + 2.2) * 0.07;
                return h;
            }

            float2 WaveGrad(float2 p, float t, float detailFade)
            {
                float2 g = float2(0.0, 0.0);
                g += float2(0.045, 0.030) * 0.46 * cos(dot(p, float2(0.045, 0.030)) + t * 0.55);
                g += float2(-0.032, 0.058) * 0.30 * cos(dot(p, float2(-0.032, 0.058)) + t * 0.80 + 1.7);
                g += float2(0.085, -0.070) * 0.15 * cos(dot(p, float2(0.085, -0.070)) + t * 1.15 + 0.6);
                g += float2(0.190, 0.150) * 0.07 * cos(dot(p, float2(0.190, 0.150)) + t * 1.65 + 2.2);
                // fine wind ripples (fade with distance to keep the horizon clean)
                float f = detailFade;
                g += float2(0.34, 0.21) * 0.032 * f * cos(dot(p, float2(0.34, 0.21)) + t * 2.3 + 0.3);
                g += float2(-0.27, 0.43) * 0.026 * f * cos(dot(p, float2(-0.27, 0.43)) + t * 2.7 + 1.9);
                g += float2(0.61, -0.49) * 0.017 * f * cos(dot(p, float2(0.61, -0.49)) + t * 3.3 + 4.1);
                g += float2(0.92, 0.81) * 0.010 * f * cos(dot(p, float2(0.92, 0.81)) + t * 4.1 + 2.6);
                g += float2(-1.35, 0.62) * 0.0055 * f * f * cos(dot(p, float2(-1.35, 0.62)) + t * 5.0 + 1.1);
                return g;
            }

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 wp = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float2 p = wp.xz * _WaveScale;
                // calmer water inside the cove, fuller swell out at sea
                float d = wp.z - _ShoreZ;
                float calm = lerp(0.45, 1.0, saturate(d / 46.0));
                wp.y += WaveSwell(p, t) * _WaveAmp * calm;
                o.positionWS = wp;
                o.positionCS = TransformWorldToHClip(wp);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 wpos = input.positionWS;
                float2 p = wpos.xz * _WaveScale;
                float t = _Time.y * _WaveSpeed;
                float3 camPos = _WorldSpaceCameraPos;
                float dist = distance(camPos, wpos);
                float3 V = normalize(camPos - wpos);
                float detailFade = saturate(1.0 - dist / 170.0);

                float2 grad = WaveGrad(p, t, detailFade);
                float3 N = normalize(float3(-grad.x * _Chop, 1.0, -grad.y * _Chop));

                float h = WaveSwell(p, t);
                float ndv = saturate(dot(N, V));
                float fres = 0.02 + 0.98 * pow(1.0 - ndv, 5.0);

                float3 L = normalize(_SunDir.xyz);
                float3 R = reflect(-V, N);
                float ry = saturate(R.y);
                float3 refl = lerp(_HorizonColor.rgb, _ZenithColor.rgb, saturate(ry * 1.35 - 0.02));
                // warm glow toward the sun's azimuth
                float2 rh = normalize(R.xz + float2(1e-4, 1e-4));
                float2 lh = normalize(L.xz + float2(1e-4, 1e-4));
                refl += _SunColor.rgb * pow(saturate(dot(rh, lh)), 4.0) * 0.22 * saturate(R.y * 3.0 + 0.4);

                // cove shallows + beach surf mask
                float cx = 1.0 - saturate(abs(wpos.x - _ShoreX) / _ShoreWidth);
                float cove = smoothstep(0.0, 0.55, cx);
                float zs = (wpos.z - _DeepShallowZ0) / max(1.0, _DeepShallowZ1 - _DeepShallowZ0);
                float zWindow = smoothstep(0.0, 0.12, zs) * (1.0 - smoothstep(0.55, 1.0, zs));
                float shallow = saturate(cove * (1.0 - smoothstep(0.25, 1.0, zs)) * 1.15);
                shallow = max(shallow, cove * zWindow * 0.35);
                float crest = saturate(h * 0.5 + 0.5);
                float3 body = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(shallow * 1.25 + 0.10 + (crest - 0.5) * 0.36));

                float3 col = lerp(body, refl, saturate(fres * 0.80));

                // sun glitter path
                float sd = saturate(dot(R, L));
                float specNarrow = pow(sd, _GlintPower);
                float specMid = pow(sd, _GlintPower * 0.22);
                float specWide = pow(sd, _GlintPower * 0.045);
                float glint = (specNarrow * 7.0 + specMid * 1.15 + specWide * 0.22) * _GlintStrength;
                // sparkle twinkle from fine ripples
                float twinkle = 0.72 + 0.28 * sin(p.x * 1.9 + p.y * 2.3 + t * 3.1) * sin(p.x * 2.7 - p.y * 1.6 + t * 2.4);
                col += _SunColor.rgb * glint * _SpecStrength * lerp(0.6, 1.0, twinkle);

                // ---- foam
                float foam = 0.0;
                // whitecap streaks riding the swell crests
                float streak = sin(p.x * 0.23 + p.y * 0.17 + t * 0.6 + sin(p.y * 0.5) * 1.6) * 0.5 + 0.5;
                float caps = smoothstep(0.62, 0.86, crest + (streak - 0.5) * 0.35) * smoothstep(0.55, 0.8, streak);
                foam += caps * _FoamAmount * saturate(dist / 24.0 + 0.25);

                // surf lines rolling into the cove
                float sz = (wpos.z - _ShoreZ) / max(1.0, _ShoreRange);
                float inCove = smoothstep(0.0, 0.42, cx) * smoothstep(-0.08, 0.06, sz) * (1.0 - smoothstep(0.86, 1.12, sz));
                float warp = sin(wpos.x * 0.21 + t * 0.9) * 0.09 + sin(wpos.x * 0.47 - t * 0.6) * 0.035;
                float lines = 0.0;
                for (int k = 0; k < 3; k++)
                {
                    float fk = frac((float)k * 0.29 + 0.04);
                    float phase = (sz + warp) * (2.4 + fk * 1.7) - t * (0.62 + fk * 0.25) + fk * 2.7;
                    float band = abs(frac(phase) - 0.5) * 2.0;
                    lines += smoothstep(0.80 - fk * 0.12, 0.99, 1.0 - band) * (1.0 - fk * 0.22);
                }
                float breakup = 0.55 + 0.45 * sin(wpos.x * 0.43 + sz * 14.0 + t * 1.1) * sin(wpos.x * 0.17 - t * 0.6 + sz * 5.0);
                float swash = smoothstep(0.20, 0.03, sz + warp * 0.6) * saturate(0.72 + 0.35 * sin(wpos.x * 0.8 + t * 1.3));
                float shoreFoam = saturate((lines * breakup * 0.9 + swash) * inCove) * _ShoreFoam;
                foam += shoreFoam;
                foam = saturate(foam);
                float3 foamCol = _FoamColor.rgb * (0.80 + 0.20 * saturate(_SunColor.g + 0.3)) * _Exposure;
                col = lerp(col, foamCol, foam * 0.95);

                // far water melts into the horizon haze
                float farF = saturate((dist - 170.0) / 560.0);
                col = lerp(col, _FogHorizon.rgb, farF * 0.55);
                col *= _Exposure;
                col = MixFog(col, input.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
