Shader "TowerKingdom/GrassWind"
{
    Properties { _Color ("Color", Color) = (0.25,0.65,0.25,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float shade : TEXCOORD0; };
            float4 _Color;
            v2f vert (appdata v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float4 world = mul(unity_ObjectToWorld, v.vertex);
                float sway = sin(_Time.y*2.1 + world.x*0.55 + world.z*0.4) * 0.14;
                float h = saturate(v.vertex.y);
                world.x += sway * h;
                world.z += sway * 0.6 * h;
                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, world);
                o.shade = 0.55 + h*0.6;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target { return float4(_Color.rgb*i.shade,1); }
            ENDCG
        }
    }
}
