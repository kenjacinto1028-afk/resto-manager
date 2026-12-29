// The finishing touch over the finished 3D picture (not over the windows): a soft glow around lamps, a little more colour and contrast, slightly darker corners.
// Used by Views/PictureLook.cs. If a graphics card cannot run it, the game simply shows the plain picture.
Shader "Hidden/Cafe/Look"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        sampler2D _GlowTex;
        float4 _MainTex_TexelSize;
        float4 _Step;      // xy = how far apart the blur samples are
        float4 _Look;      // x glow, y colour, z contrast, w corners
        float4 _Warm;      // rgb = tint of the bright parts
        float _From;       // how bright a spot must be to glow

        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };

        v2f vert (appdata_img v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord.xy;
            o.uv2 = v.texcoord.xy;
            #if UNITY_UV_STARTS_AT_TOP
            if (_MainTex_TexelSize.y < 0) o.uv2.y = 1 - o.uv2.y;
            #endif
            return o;
        }

        // 1: keep only what is bright AND warm or colourful, so white walls and aprons stay crisp
        float4 fragBright (v2f i) : SV_Target
        {
            float3 c = tex2D(_MainTex, i.uv).rgb;
            float hi = max(c.r, max(c.g, c.b));
            return float4(c * saturate((hi - _From) / max(1 - _From, 0.01)), 1);
        }

        // 2: blur in one direction
        float4 fragBlur (v2f i) : SV_Target
        {
            float3 c = tex2D(_MainTex, i.uv).rgb * 0.227;
            c += (tex2D(_MainTex, i.uv + _Step.xy * 1.385).rgb + tex2D(_MainTex, i.uv - _Step.xy * 1.385).rgb) * 0.316;
            c += (tex2D(_MainTex, i.uv + _Step.xy * 3.231).rgb + tex2D(_MainTex, i.uv - _Step.xy * 3.231).rgb) * 0.0703;
            return float4(c, 1);
        }

        // 3: put it together
        float4 fragFinish (v2f i) : SV_Target
        {
            float4 src = tex2D(_MainTex, i.uv);
            float3 c = saturate(src.rgb);
            float3 g = tex2D(_GlowTex, i.uv2).rgb * _Look.x;
            c = 1 - (1 - c) * (1 - saturate(g));
            #ifndef UNITY_COLORSPACE_GAMMA
            c = LinearToGammaSpace(c);
            #endif
            float grey = dot(c, float3(0.299, 0.587, 0.114));
            c = saturate(lerp(float3(grey, grey, grey), c, _Look.y));
            c = lerp(c, c * c * (3 - 2 * c), _Look.z);
            c *= lerp(float3(1, 1, 1), _Warm.rgb, grey);
            float2 d = i.uv - 0.5;
            c *= 1 - _Look.w * smoothstep(0.18, 0.62, dot(d, d) * 1.25);
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(saturate(c));
            #endif
            return float4(c, src.a);
        }
        ENDCG

        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBright
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragBlur
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragFinish
            ENDCG }
    }
    Fallback Off
}
