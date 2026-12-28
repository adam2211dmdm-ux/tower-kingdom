// TK/Bank — river bank ribbon carrier (2026-12-25, Instinct 186529).
// The bank fix is geometry + albedo: one noise-edged ribbon mesh per bank whose
// vertex colours blend wet sand -> sand -> ground tone. Standard ignores vertex
// colours, so this is the smallest possible lambert pass that draws them, lit by
// the scene sun and fogged like the terrain. Opaque, queue Geometry.
Shader "TK/Bank"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            ZWrite On
            Blend One Zero
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color  : COLOR;
            };
            struct v2f
            {
                float4 pos   : SV_POSITION;
                fixed4 color : COLOR;
                float3 wnormal : TEXCOORD0;
                float3 wpos : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.wnormal = UnityObjectToWorldNormal(v.normal);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float hash21 (float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
            float vnoise (float2 p)
            {
                float2 ip = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(ip), b = hash21(ip + float2(1, 0));
                float c = hash21(ip + float2(0, 1)), d = hash21(ip + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // albedo speckle: vertex colours alone interpolate into a smooth
                // gradient band at close range; two noise octaves break it into
                // sand/grass grain that sits with the textured terrain
                float grain = vnoise(i.wpos.xz * 2.6) * 0.6 + vnoise(i.wpos.xz * 9.0) * 0.4;
                i.color.rgb *= 0.86 + grain * 0.28;
                float3 n = normalize(i.wnormal);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = saturate(dot(n, lightDir)) * 0.45 + 0.55;
                float3 col = i.color.rgb * _LightColor0.rgb * ndl;
                // hemisphere ambient, same spirit as the scene trilight
                col += i.color.rgb * (unity_AmbientSky.rgb * saturate(n.y * 0.5 + 0.5)
                                      + unity_AmbientGround.rgb * saturate(-n.y * 0.5 + 0.5)) * 0.6;
                fixed4 outCol = fixed4(col, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, outCol);
                return outCol;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
