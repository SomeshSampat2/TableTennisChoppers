Shader "TTH/PanoramaSky"
{
    Properties
    {
        _MainTex ("HDRI (lat-long)", 2D) = "white" {}
        _Exposure ("Exposure", Float) = 1
        _Rotation ("Rotation (deg)", Float) = 0
        _Tint ("Tint", Color) = (1,1,1,1)
        _Shoulder ("Highlight Shoulder", Float) = 0.95
        _Compress ("Highlight Compress", Float) = 1.06
        _Saturation ("Saturation", Float) = 1.1
        _HazeColor ("Horizon Haze Color", Color) = (0.8,0.85,0.9,1)
        _HazeStrength ("Horizon Haze Strength", Range(0,1)) = 0.9
        _HazeStart ("Haze Start Elevation (deg)", Float) = 8
        _HazeEnd ("Haze End Elevation (deg)", Float) = -1
        _GroundFade ("Below Horizon Fade", Range(0,1)) = 0.85
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off Fog { Mode Off }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Exposure, _Rotation, _Shoulder, _Compress, _Saturation, _HazeStrength, _HazeStart, _HazeEnd, _GroundFade;
            fixed4 _Tint, _HazeColor;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float ang = radians(_Rotation);
                float cs = cos(ang), sn = sin(ang);
                float3 r = float3(d.x * cs - d.z * sn, d.y, d.x * sn + d.z * cs);
                float2 uv;
                uv.x = atan2(r.x, r.z) / 6.28318530718 + 0.5;
                uv.y = asin(clamp(r.y, -1.0, 1.0)) / 3.14159265359 + 0.5;
                float3 raw = tex2D(_MainTex, uv).rgb * _Tint.rgb * _Exposure;
                // soft shoulder: keeps the sun disc and cloud tops bright without clipping hard
                float3 col = (1.0 - exp(-raw * _Shoulder)) * _Compress;
                // richer sky colour
                float lum = dot(col, float3(0.2126, 0.7152, 0.0722));
                col = lerp(float3(lum, lum, lum), col, _Saturation);
                // horizon haze: dissolves the distance into the scene fog colour
                float elev = degrees(asin(clamp(d.y, -1.0, 1.0)));
                float hz = saturate((_HazeStart - elev) / max(0.001, _HazeStart - _HazeEnd));
                hz = hz * hz * (3.0 - 2.0 * hz);
                col = lerp(col, _HazeColor.rgb, hz * _HazeStrength);
                // below the horizon just keep fading into haze (never normally visible)
                float below = saturate(-elev / 6.0);
                col = lerp(col, _HazeColor.rgb, below * _GroundFade);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
