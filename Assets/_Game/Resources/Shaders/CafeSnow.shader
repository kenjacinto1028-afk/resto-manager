// Unity's normal look (Standard) plus snow on everything that faces up. Used by Views/SeasonLook.cs, only while snow lies.
// If a graphics card cannot run it, there is simply no snow on the ground.
Shader "Cafe/Snow"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _MainTex ("Picture", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0, 1)) = 0.1
        _Metallic ("Metallic", Range(0, 1)) = 0
        _EmissionColor ("Glow", Color) = (0, 0, 0, 1)
        _EmissionMap ("Glow picture", 2D) = "white" {}
        _SnowColor ("Snow", Color) = (0.87, 0.91, 0.97, 1)
        _SnowCover ("How closed the snow is", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _EmissionMap;
        fixed4 _Color, _EmissionColor, _SnowColor;
        half _Glossiness, _Metallic, _SnowCover;
        float _CafeSnow;   // 0 to 1, the same for the whole town

        struct Input { float2 uv_MainTex; float3 worldPos; float3 worldNormal; };

        float spot (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

        float patches (float2 p)   // soft blobs, 0 to 1
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3 - 2 * f);
            return lerp(lerp(spot(i), spot(i + float2(1, 0)), f.x), lerp(spot(i + float2(0, 1)), spot(i + float2(1, 1)), f.x), f.y);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float n = patches(IN.worldPos.xz * 1.1) * 0.7 + patches(IN.worldPos.xz * 3.3) * 0.3;
            float lies = saturate((_CafeSnow * _SnowCover * 1.2 - n) * 8);        // grows from spots to a closed cover
            float up = smoothstep(0.35, 0.6, IN.worldNormal.y + (n - 0.5) * 0.12); // roofs yes, walls no, with a loose edge
            float snow = lies * up;
            o.Albedo = lerp(c.rgb, _SnowColor.rgb, snow);
            o.Metallic = _Metallic * (1 - snow);
            o.Smoothness = _Glossiness;
            o.Emission = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb * (1 - snow);
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Standard"
}
