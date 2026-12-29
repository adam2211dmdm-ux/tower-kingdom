// TK/Dust — the ground dust sprite (Kesho, 2026-12-29: dust under hooves while galloping, under
// feet while walking, and a puff where a hit lands).
//
// Why its own shader: the existing quads in the game are Unlit/Color, which is opaque, so a dust
// card drawn with it is a hard-edged square. The alternative, a built-in particles shader, is not
// guaranteed to survive shader stripping in a player build. This is four lines of unlit blend with
// fog, so a puff fades into the distance like everything else instead of staying crisp while the
// ground behind it greys out.
Shader "TK/Dust"
{
    Properties
    {
        _MainTex ("Soft disc", 2D) = "white" {}
        _Color ("Tint", Color) = (0.78, 0.74, 0.64, 0.55)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    FallBack Off
}
