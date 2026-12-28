// TK/Water — the river and sea surface.
// Opaque, single pass, no grab pass: nothing is read back from the framebuffer, so it costs
// one draw and a handful of ALU per pixel, which an Android phone can afford.
// Motion comes from _Time driving two scrolling sine-noise layers; there are no textures to
// load and no CPU work per frame. The highlight is a Blinn-Phong specular against the scene's
// main directional light, and the fresnel rim darkens the water where you look straight down
// into it and lifts the colour at grazing angles, which is what makes water read as deep.
Shader "TK/Water"
{
    Properties
    {
        _DeepColor    ("Deep colour",    Color) = (0.045, 0.230, 0.360, 1)
        _ShallowColor ("Shallow colour", Color) = (0.090, 0.390, 0.490, 1)
        _HighlightColor    ("Highlight",      Color) = (1.000, 0.980, 0.900, 1)
        _SpecPower    ("Highlight size", Range(8, 256)) = 42
        _SpecStrength ("Highlight strength", Range(0, 3)) = 0.85
        _WaveScale    ("Wave scale",     Range(0.05, 4)) = 0.55
        _WaveSpeed    ("Wave speed",     Range(0, 3)) = 0.35
        _FlowSpeed    ("Flow speed",     Range(0, 3)) = 0.22
        _WaveHeight   ("Wave strength",  Range(0, 1)) = 0.35
        _FresnelPower ("Fresnel power",  Range(0.5, 8)) = 3.2
    }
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
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _DeepColor, _ShallowColor, _HighlightColor;
            float _SpecPower, _SpecStrength, _WaveScale, _WaveSpeed, _FlowSpeed, _WaveHeight, _FresnelPower;

            struct appdata { float4 vertex : POSITION; };
            struct v2f
            {
                float4 pos  : SV_POSITION;
                float3 wpos : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos  = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // gfx2 (Instinct 2026-12-25): pure crossed sines made a regular
            // diagonal dot grid in the specular. Value-noise fbm with domain
            // warp breaks the periodicity; sines remain only as a faint swell.
            float hash21 (float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
            float vnoise (float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i), b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1)), d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }
            float surfaceHeight (float2 p, float t)
            {
                float2 q = p * _WaveScale;
                float2 warp = float2(
                    vnoise(q * 0.35 + float2(t * _FlowSpeed, 0.0)),
                    vnoise(q * 0.35 + float2(5.2, -t * _FlowSpeed * 0.7)));
                float2 w = q + (warp - 0.5) * 2.4;
                float n = vnoise(w * 1.6 + float2(t * _WaveSpeed * 0.6, t * _FlowSpeed)) * 0.55
                        + vnoise(w * 3.7 - float2(t * _FlowSpeed * 1.3, 0.0)) * 0.30
                        + vnoise(w * 8.1 + float2(0.0, t * _WaveSpeed)) * 0.15;
                float swell = sin(dot(p, normalize(float2(0.85, 0.53))) * _WaveScale * 6.2831
                                  + t * _WaveSpeed * 6.2831) * 0.12;
                return (n - 0.5) * 1.7 + swell;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;
                float2 p = i.wpos.xz;

                // perturb the up normal by the slope of the surface, finite differences
                float e = 0.35;
                float h  = surfaceHeight(p, t);
                float hx = surfaceHeight(p + float2(e, 0), t);
                float hz = surfaceHeight(p + float2(0, e), t);
                float3 n = normalize(float3(-(hx - h) / e * _WaveHeight, 1.0, -(hz - h) / e * _WaveHeight));

                float3 viewDir = normalize(_WorldSpaceCameraPos - i.wpos);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);

                // fresnel: deep when looking straight down, brighter at a grazing angle
                float fres = pow(1.0 - saturate(dot(n, viewDir)), _FresnelPower);
                // 2026-12-25 (Instinct 186529): river read far darker than the sea at the
                // mouth. Same material both surfaces; the split was fresnel (sea seen at
                // grazing, river looked down into). Lighter deep/shallow + a shallow base
                // mix so down-look water sits in the same colour family as grazing water.
                float3 body = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(0.28 + fres * 0.60 + h * 0.06));

                // lit by the scene's sun so the water belongs to the same world as the land
                float ndl = saturate(dot(n, lightDir)) * 0.35 + 0.65;
                float3 col = body * _LightColor0.rgb * ndl;

                // moving highlight: Blinn-Phong against the sun, steered by the same waves
                float3 halfV = normalize(lightDir + viewDir);
                float spec = pow(saturate(dot(n, halfV)), _SpecPower) * _SpecStrength;
                col += _HighlightColor.rgb * spec;

                // a thin bright band on the crest of each wave, so movement reads at a distance
                col += body * saturate(h) * 0.12;

                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
