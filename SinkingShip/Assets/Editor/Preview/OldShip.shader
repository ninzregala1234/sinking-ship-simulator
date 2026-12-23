Shader "Preview/Old ship"
{
    // Like Unity's normal Lit shader, but thin walls are lit correctly from both sides.
    Properties
    {
        _BaseMap ("Paint", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1,1,1,1)
        _Smoothness ("Shine", Range(0,1)) = 0.3
        _Coat ("Paint job: 0 her own, 1 hospital ship, 2 war zigzags", Range(0,2)) = 0
        _Half ("1 front part, -1 back part", Float) = 1
        _Solid ("Never damaged (other things than the ship)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half _Smoothness; half _Solid; half _Coat; half _Half;
        CBUFFER_END
        #define SHIP_HALF _Half
        #include "../../Ship/Damage.hlsl"
float _Age; float4 _Old;      // how old (0 to 1); restored in front of _Old.x when _Old.y is 1
float Shells(float3 p) { float3 i = floor(p - .5), m = 9; [loop] for (int n = 0; n < 8; n++) { float3 k = i + float3(n & 1, (n >> 1) & 1, n >> 2); float3 h = float3(Hash(k), Hash(k + 7.3), Hash(k + 13.1)); m.x = min(m.x, length(k + .25 + h * .5 - p)); } return m.x; }
void Aged(float3 l, float3 n, inout half3 c, inout float shine, inout float3 N)
{
    float a = _Age, e = l.z + Rough(l * .22) * 5; if (_Old.y > .5) { float in_ = smoothstep(_Old.x + 1, _Old.x - 1, e), prime = smoothstep(_Old.x + 17, _Old.x + 15, e + Rough(l * .5) * 2) * (1 - in_); if (abs(n.y) < .8) c = lerp(c, half3(.33, .075, .04) * (.85 + .3 * Lump(l * .8)), prime * .94); a *= in_; }
    if (a <= .001) return; float big = Lump(l * .085), mid = Lump(l * .45 + 7), fine = Lump(l * 2.1 + 3), run = Lump(float3(l.x * .9, l.y * .035, l.z * .9) + 11) * .6 + Lump(float3(l.x * 2.7, l.y * .08, l.z * 2.7) + 4) * .4;
    half3 rust = lerp(half3(.085, .036, .020), half3(.18, .070, .030), saturate(mid * 1.6 - .2)); rust = lerp(rust, half3(.42, .155, .040), saturate(run * 2.8 - 1.25)) * (.82 + .36 * fine);
    c = lerp(c, lerp(c * .5 + half3(.045, .04, .03), rust, saturate((big * .5 + mid * .25 + run * .5 - .40) * 4 + .25)), a);
    float g = saturate((Lump(l * .13 + 30) * .55 + mid * .15 + Lump(l * .8 + 5) * .3 + n.y * .20 - .53) * 6); c = lerp(c, half3(.050, .095, .022) * (.65 + .7 * fine), g * .88 * a);
    float s = saturate(n.y * 2 - .9) * saturate(Lump(l * .22 + 80) * 2.4 - .7); c = lerp(c, half3(.21, .175, .11) * (.7 + .6 * fine), s * .8 * a);
    float patch_ = saturate((Lump(l * .30 + 60) * .7 + fine * .3 - .60) * 5) * saturate(mid * 3 - .9), d = Shells(l * 2.6); c = lerp(c, half3(.36, .335, .27) * (.6 + .8 * saturate(.75 - d)), patch_ * smoothstep(.60, .30, d) * .85 * a);
    N = normalize(N + (float3(Lump(l * 1.7), Lump(l * 1.7 + 9), Lump(l * 1.7 + 19)) - .5) * .5 * a); shine = lerp(shine, .08, a);
}

        struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
        struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
        float3 Place(float3 p) { p = TransformObjectToWorld(p); return _Solid > .5 ? p : Buckle(p); }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ SHIP_DAMAGED
            V vert(A v)
            {
                V o; o.world = Place(v.pos.xyz); o.pos = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; return o;
            }
            // Other paint on the same hull. Britannic: white, a green band and red crosses. Olympic: dazzle zigzags of 1917.
            half3 Coat(half3 c, float3 l, float3 n)
            {
                bool side = abs(n.y) < .75; float dark = max(c.r, max(c.g, c.b)); bool hull = side && l.y > .5 && l.y < 13.5 && dark < .16;
                if (_Coat < 1.5)
                {
                    if (!hull) return c; half3 white = half3(.80, .79, .75); float2 q = float2(l.z, l.y - 5.6), d = max(fwidth(q), .02); float2 m = abs(float2(abs(abs(q.x) - (q.x > 0 ? 62 : 66)) < 12 ? abs(q.x) - (q.x > 0 ? 62 : 66) : 99, q.y)); float2 mid = abs(float2(q.x + 2, q.y)); if (mid.x < 12) m = mid;
                    float cross = max(saturate((3.3 - m.x) / d.x + .5) * saturate((1.1 - m.y) / d.y + .5), saturate((1.1 - m.x) / d.x + .5) * saturate((3.3 - m.y) / d.y + .5)), band = saturate((.75 - abs(q.y)) / d.y + .5) * saturate((m.x - 5.5) / d.x + .5);
                    return lerp(lerp(white, half3(.02, .20, .075), band), half3(.60, .02, .02), cross) * (.55 + min(dark * 9, .45));
                }
                if (!side || l.y < .5) return c; float s = l.x > 0 ? 1 : -1.3, up = l.y * .9, k = l.z + 9 * s; float zig = abs(frac(k / 58) - .5) * 58, a = frac((k * .6 + up * (frac(k / 116) < .5 ? 1.5 : -1.5) + zig * .5) / 31);
                half3 paint = a < .24 ? half3(.018, .02, .025) : a < .5 ? half3(.52, .55, .56) : a < .70 ? half3(.05, .13, .24) : half3(.33, .42, .46); float shade = dark < .16 ? .75 + min(dark * 6, .25) : saturate(dark * 1.25); return paint * shade;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.world); float3 N = normalize(i.n) * (front ? 1 : -1);
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                if (_Coat > .5) c = Coat(c, ShipPlace(i.world), mul((float3x3)SHIP_M, N));
                float lamp = 0; if (_Mist.x > 0 && _Solid < .5)            // the picture has dark panes in white walls: those are the windows. Portholes in the black hull are made with sums
                {
                    float3 s = ShipPlace(i.world); float bright = max(c.r, max(c.g, c.b)), e = max(fwidth(s.z), .02);
                    if (abs(mul((float3x3)SHIP_M, N).x) > .6 && abs(s.x) > 5)
                    {
                        if (s.y > 12.5 && s.y < 27 && s.z > -78 && s.z < 64) { float2 q = float2((frac(s.z / 2.4) - .5) * 2.4, (frac(s.y / 2.7) - .5) * 2.7); lamp = saturate((.30 - abs(q.x)) / e + .5) * saturate((.36 - abs(q.y)) / e + .5) * step(.3, frac(sin(floor(s.z / 2.4) * 7.7 + floor(s.y / 2.7) * 3.1) * 437.5)); }
                        else if (s.y > 3.5 && s.y < 11.6 && bright < .14) { float2 q = float2((frac(s.z / 3.4) - .5) * 3.4, (frac(s.y / 2.7) - .5) * 2.7); q.x = abs(q.x) - .62; lamp = .75 * saturate((.22 - length(q)) / e + .5) * step(.45, frac(sin(floor(s.z / 1.7) * 12.7 + floor(s.y / 2.7) * 5.3) * 437.5)); }
                    }
                }
                half3 glow = 0; float shine = lerp(_Smoothness, .62, _Storm * .6);          // wet in the rain
                #if defined(SHIP_DAMAGED)
                float3 l = ShipPlace(i.world), bend = 0; float burn = 0, heat = 0, bare = 0, near = 9; if (_Solid < .5) near = Hurt(l, burn, heat, bend, bare); clip(near - 1);
                if (burn + bare > 0)
                {
                    float r1 = Rough(l), r2 = Rough(l * 2.7 + 5);
                    half3 steel = lerp(half3(.15, .135, .125), half3(.24, .115, .06), saturate(r2 * .9 + .45));
                    if (N.y > .6 && l.y > 5) steel = lerp(half3(.016, .014, .013), half3(.075, .07, .066), saturate(r2 * 1.6 - .35));      // wood deck: charcoal with ash
                    steel = lerp(lerp(half3(.40, .385, .37), half3(.40, .17, .07), saturate(r2 * 1.1 - .1)) * (.75 + .35 * r1), steel, saturate(burn * 3.2 - .1));      // scraped without fire: bright bare metal
                    c = lerp(c * lerp(1, half3(.075, .065, .06), saturate(burn * 1.7)), steel * (1 - burn * .35), bare * .85); shine = lerp(shine, .18, burn);
                    float3 dent = bend + bend.yzx * r1 * .5 * step(.01, dot(bend, bend)) + float3(r2, r1, -r2) * .16 * burn;      // plates pushed in and crumpled
                    N = normalize(N + mul(dent, (float3x3)SHIP_M));
                    glow = half3(1, .16, .02) * heat * heat * heat * saturate(.6 + r2 * 1.4) * 1.1;
                }
                #endif
                if (_Solid < .5) Aged(ShipPlace(i.world), mul((float3x3)SHIP_M, N), c, shine, N);
                return half4(ShipLight(c, N, i.world, view, shine, 1) + glow + MistLamps(lamp, i.world), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ SHIP_DAMAGED
            float3 _LightDirection; struct S { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            S vert(A v)
            {
                float3 w = Place(v.pos.xyz); float4 p = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(v.n) * 0, _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                S o; o.pos = p; o.world = w; return o;
            }
            half4 frag(S i) : SV_Target
            {
                #if defined(SHIP_DAMAGED)
                float3 b; float x, y, z; if (_Solid < .5) clip(Hurt(ShipPlace(i.world), x, y, b, z) - 1);
                #endif
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ SHIP_DAMAGED
            struct S { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            S vert(A v) { S o; o.world = Place(v.pos.xyz); o.pos = TransformWorldToHClip(o.world); return o; }
            half4 frag(S i) : SV_Target
            {
                #if defined(SHIP_DAMAGED)
                float3 b; float x, y, z; if (_Solid < .5) clip(Hurt(ShipPlace(i.world), x, y, b, z) - 1);
                #endif
                return 0;
            }
            ENDHLSL
        }
    }
}
