// TK/Terrain — baked albedo with per-half grading (Instinct/Adam 2026-12-25).
// The albedo itself is NOT regenerated (deferred with the terrain regen):
// light half (z < river) keeps the green tint that fixed the burnt grass;
// dark half (z > river) is desaturated to charcoal/ash grey in the shader,
// because the global tint (0.70,0.88,0.64) turned its grey cracked earth
// olive green (measured top-down mean RGB 95,108,87 — green-dominant).
// Blend is a smoothstep across the river channel so the seam hides in water.
Shader "TK/Terrain"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        // The dark half keeps ONLY luminance from _MainTex (see surf), so a repaint of the shared
        // albedo can never give the north half a colour of its own. This second sheet does, when it
        // exists; with _DarkOn 0 the shader behaves exactly as before (main, 2026-12-30 17:17 EET).
        _DarkTex ("Dark-half albedo (optional)", 2D) = "white" {}
        _DarkOn ("Use dark-half albedo", Range(0, 1)) = 0
        _Color ("Light-half tint", Color) = (0.70, 0.88, 0.64, 1)
        _DarkScale ("Dark-half luminance scale", Range(0, 2)) = 0.80
        _DarkTint ("Dark-half ash tint", Color) = (0.90, 0.94, 1.06, 1)
        _RiverHalf ("River half width (m)", Float) = 8.7
        _Glossiness ("Smoothness", Range(0, 1)) = 0.0
        _Metallic ("Metallic", Range(0, 1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex;
        sampler2D _DarkTex;
        float _DarkOn;
        fixed4 _Color;
        fixed4 _DarkTint;
        float _DarkScale;
        float _RiverHalf;
        half _Glossiness;
        half _Metallic;
        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
        };
        // gfx4 (Instinct 186122): dark half read flat cement-grey. One cheap
        // detail layer in-shader (no albedo regen): large scorch patches,
        // ash lightening, thin dark cracks. All value noise on world XZ,
        // tint stays blue-grey charcoal - never green/olive.
        float tkHash(float2 p){ p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
        float tkNoise(float2 p){
            float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
            float a = tkHash(i), b = tkHash(i + float2(1, 0));
            float c = tkHash(i + float2(0, 1)), d = tkHash(i + float2(1, 1));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex);
            float3 lightCol = tex.rgb * _Color.rgb;
            float lum = dot(tex.rgb, float3(0.299, 0.587, 0.114));
            float3 darkCol = lum * _DarkScale * _DarkTint.rgb;
            // The artist's own dark-half sheet, when the flag is on. Colour survives; the scorch,
            // ash and crack detail below still multiplies on top, so the half keeps its texture.
            if (_DarkOn > 0.5) darkCol = tex2D(_DarkTex, IN.uv_MainTex).rgb * _DarkScale;
            float2 wp = IN.worldPos.xz;
            float k = smoothstep(_RiverHalf - 3.2, _RiverHalf + 0.6, IN.worldPos.z);
            // ---- light half: the machinery the dark half already has, at GRASS scale ----
            // Kesho 2026-12-29: the light half was the baked albedo times a tint and nothing else,
            // so it read as one flat green. This is detail riding ON TOP of the albedo (a
            // multiply), so every painted path, dirt patch and edge in the bake stays exactly
            // where it is; the noise only varies how bright and how green it is. Skipped where the
            // pixel is fully dark half, which is the whole north bank - four noise samples that
            // buy nothing there.
            if (k < 0.999)
            {
                float clump = tkNoise(wp * 0.85 + 3.1) * 0.62 + tkNoise(wp * 2.30 + 11.7) * 0.38;
                float drift = tkNoise(wp * 0.115 + 21.3);   // slow tonal drift across the field
                float worn  = tkNoise(wp * 0.043 + 57.1);   // broad worn / grazed patches
                float blade = tkNoise(wp * 4.60 + 9.9);     // fine grain at grass-blade scale
                float lightDetail = lerp(0.90, 1.10, clump);
                lightDetail *= lerp(0.94, 1.06, drift);
                lightDetail *= lerp(0.88, 1.02, worn);
                lightDetail *= lerp(0.95, 1.05, blade);
                lightCol *= lightDetail;
                // a little hue drift as well, so no patch is the same green as its neighbour
                lightCol = lerp(lightCol, lightCol * float3(0.94, 1.07, 0.90),
                                smoothstep(0.55, 0.85, clump) * 0.35);
            }
            float scorch = tkNoise(wp * 0.055 + 7.3) * 0.65 + tkNoise(wp * 0.16) * 0.35;
            float ash = tkNoise(wp * 0.09 + 31.7);
            float crackN = tkNoise(wp * 0.42 + 13.1);
            float crack = smoothstep(0.035, 0.0, abs(crackN - 0.5)) ;
            // Instinct 188989: dark half read flat grey with no texture
            // next to the light half's full grass. Same charcoal identity,
            // detail at grass-like density: stronger scorch/ash/cracks
            // plus a fine grain octave so no patch is a flat fill.
            float grain = tkNoise(wp * 1.35 + 47.9) * 0.6 + tkNoise(wp * 3.1 + 3.7) * 0.4;
            float detail = lerp(0.62, 1.32, scorch);              // scorch patches
            detail *= 1.0 + smoothstep(0.55, 0.85, ash) * 0.30;  // pale ash drifts
            detail *= 1.0 - crack * 0.34;                        // dark cracks
            detail *= lerp(0.82, 1.18, grain);                   // fine ash grain
            darkCol *= detail;
            darkCol = lerp(darkCol, darkCol * float3(0.92, 0.95, 1.08),
                           smoothstep(0.6, 0.9, ash) * 0.6);     // ash cooler, still charcoal
            // gfx4b (186125): band was 8.7..13.7, so terrain z 11..13.7 on
            // the NORTH (charcoal) bank still showed green past the lip.
            // Blend now completes inside the channel (5.5..9.3, under
            // water/bank); north bank is fully charcoal, south unchanged.
            // k is computed above, before the light-half detail, which is skipped where k is 1.
            o.Albedo = lerp(lightCol, darkCol, k);
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
