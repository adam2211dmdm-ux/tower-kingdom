Shader "Hidden/TKPost"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                // cheap glow: blurred bright neighbours
                fixed3 glow = 0;
                float2 o = _MainTex_TexelSize.xy * 3.0;
                glow += tex2D(_MainTex, i.uv + float2(o.x,0)).rgb;
                glow += tex2D(_MainTex, i.uv - float2(o.x,0)).rgb;
                glow += tex2D(_MainTex, i.uv + float2(0,o.y)).rgb;
                glow += tex2D(_MainTex, i.uv - float2(0,o.y)).rgb;
                glow *= 0.25;
                float bright = max(glow.r, max(glow.g, glow.b));
                c.rgb += glow * smoothstep(0.55, 1.0, bright) * 0.45;
                // saturation + contrast (War Legends rich colours)
                float lum = dot(c.rgb, float3(0.299,0.587,0.114));
                c.rgb = lerp(float3(lum,lum,lum), c.rgb, 1.28);
                c.rgb = (c.rgb - 0.5) * 1.08 + 0.5;
                c.rgb *= float3(1.03, 1.0, 0.98);
                // vignette
                float2 d = i.uv - 0.5;
                c.rgb *= 1.0 - dot(d,d) * 0.55;
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
