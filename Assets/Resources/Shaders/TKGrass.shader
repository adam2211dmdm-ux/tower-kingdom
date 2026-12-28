// TK/Grass — the instanced grass tufts.
// The build asks for Shader.Find("TowerKingdom/GrassWind") at GameBootstrap.BuildForest and falls
// back to a flat unlit colour when it is missing, which is what drew the tufts as pale dashes:
// unshaded, unlit, and with no instancing variant so Graphics.DrawMeshInstanced could not place
// them. This is that shader. It is lit by the sun plus the trilight ambient the scene already
// sets, and it sways from a per-world-position phase so neighbouring tufts never move in step.
Shader "TowerKingdom/GrassWind"
{
    Properties
    {
        _Color        ("Colour",        Color) = (0.30, 0.55, 0.25, 1)
        _WindStrength ("Wind strength", Range(0, 1)) = 0.32
        _WindSpeed    ("Wind speed",    Range(0, 4)) = 1.10
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color;
            float _WindStrength, _WindSpeed;

            struct appdata
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float  lit : TEXCOORD0;
                float  wz  : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                // the blade is 0.85 tall with its base at y 0, so height 0 stays planted
                float h = saturate(v.vertex.y / 0.85);
                float phase = _Time.y * _WindSpeed + wp.x * 0.35 + wp.z * 0.27;
                wp.x += sin(phase) * _WindStrength * h;
                wp.z += cos(phase * 0.83) * _WindStrength * h * 0.6;
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                o.wz = wp.z;
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = saturate(dot(float3(0, 1, 0), L));
                // sun on top of a fixed ambient floor: grass is never black, never flat white
                o.lit = 0.45 + 0.65 * ndl;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                // gfx3: dark half (z > river) tufts are dead ash, not green.
                // gfx4b (186125): band moved into the channel (5.5..9.3, as
                // TK/Terrain) so north-bank tufts are fully ash, not half-green.
                float lum = dot(_Color.rgb, float3(0.299, 0.587, 0.114));
                float3 dead = lum * 0.42 * float3(0.92, 0.96, 1.10);
                float k = smoothstep(5.5, 9.3, i.wz);
                return fixed4(lerp(_Color.rgb, dead, k) * i.lit, 1);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Color"
}
