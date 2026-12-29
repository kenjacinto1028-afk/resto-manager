// A soft round pool of lamp light lying on the ground (step 12.1). It only ever makes brighter, is not lit itself and costs next to nothing,
// so every lamp, shop window and car can have one. Used by Views/LightPool.cs. If a graphics card cannot run it, the pools are left out.
Shader "Cafe/Glow"
{
    Properties { _Color ("Light", Color) = (0, 0, 0, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcColor
            ZWrite Off
            Cull Off
            Offset -1, -1

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Color;

            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; UNITY_FOG_COORDS(1) };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.at = v.texcoord.xy * 2 - 1;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float d = saturate(1 - length(i.at));
                fixed4 c = fixed4(_Color.rgb * (d * d * (3 - 2 * d)), 1);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, fixed4(0, 0, 0, 1));
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
