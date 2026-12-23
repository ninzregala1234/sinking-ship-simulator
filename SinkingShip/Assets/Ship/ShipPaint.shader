Shader "Sinking Ship/Ship paint"
{
    // For the ships our own builder makes. No pictures: plates, portholes, windows, planks and rails are drawn with sums,
    // so they stay sharp on a ship of any size. The alpha of the point colour says which kind of surface it is.
    Properties { _Solid ("Never damaged (other ships)", Range(0,1)) = 0 _Half ("1 front part, -1 back part", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Solid; half _Half;
        CBUFFER_END
        #define SHIP_HALF _Half
        #include "Damage.hlsl"
        #include "Age.hlsl"
        struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
        float3 Place(float3 p) { p = TransformObjectToWorld(p); return _Solid > .5 ? p : Buckle(p); }
        // a line of half width w round every whole number, soft at its edge, fading out when it gets thinner than a dot
        float Line(float x, float w, float d) { float a = abs(frac(x + .5) - .5); return saturate((w - a) / d + .5) * saturate(w * 3 / d); }
        float In(float a, float half_, float d) { return saturate((half_ - abs(a)) / d + .5); }
        // rails: posts and four bars; true where there is nothing
        bool Gap(half kind, float2 uv, float2 d)
        {
            if (kind < 7.5 || kind > 8.5) return false; float2 e = max(d, 1e-4);
            if (uv.y > 1 - max(.04, e.y)) return false; if (e.y > .16) return true;
            float bar = abs(frac(uv.y * 3.7 + .5) - .5) / 3.7, post = abs(frac(uv.x / 1.6 + .5) - .5) * 1.6; return bar > max(.016, e.y * .45) && post > max(.03, e.x * .45);
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _MAIN_LIGHT_SHADOWS_CASCADE      // always on: without it a second set of shaders is made in the middle of the game when nothing in view has a shadow (stop of 1 to 3 s)
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ SHIP_DAMAGED
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 c : COLOR; nointerpolation half kind : TEXCOORD3; };
            V vert(A v) { V o; o.world = Place(v.pos.xyz); o.pos = TransformWorldToHClip(o.world); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; o.c = v.c; o.kind = round(v.c.a * 32); return o; }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.world), N = normalize(i.n) * (front ? 1 : -1); half3 c = i.c.rgb * i.c.rgb; half kind = i.kind; float2 uv = i.uv, d = max(fwidth(uv), 1e-4);
                if (Gap(kind, uv, d)) discard;
                float shine = .5, dirt = 0, lamp = 0; half3 glass = half3(.015, .02, .028);
                float near = saturate(1.2 - max(d.x, d.y) * 1.5);
                if (near > 0 && kind > .5 && kind < 3.5) { float n = Lump(float3(uv * float2(.35, .12), 3)) * .6 + Lump(float3(uv * float2(2.1, .3), 7)) * .4; dirt = (n - .5) * near; }
                if (kind > .5 && kind < 2.5)                                                                  // steel sides: plates, seams, some rust
                {
                    float row = floor(uv.y / 2.3), seam = max(Line(uv.y / 2.3, .012, d.y / 2.3), Line(uv.x / 9 + row * .5, .004, d.x / 9)); c *= 1 - .22 * seam; c *= 1 + dirt * .28;
                    c = lerp(c, half3(.10, .042, .02), saturate(dirt * 2.4 - .62) * .5); shine = .55;
                    if (kind > 1.5)                                                                           // portholes, two in a pair
                    {
                        float x = (frac(uv.x / 3.4) - .5) * 3.4, y = (frac(uv.y / 2.75) - .5) * 2.75; x = abs(x) - .62; float r = length(float2(x, y)), e = max(d.x, d.y), show = saturate(.62 / e - .35);
                        c = lerp(c, c * .45 + .1, saturate((.36 - r) / e + .5) * show); float hole = saturate((.27 - r) / e + .5) * show; c = lerp(c, glass, hole); lamp = hole * step(.38, frac(sin(floor(uv.x / 1.7) * 12.7 + floor(uv.y / 2.75) * 5.3) * 437.5)); shine = lerp(shine, .95, hole); c *= 1 - .10 * (1 - show);
                    }
                }
                else if (kind > 2.5 && kind < 3.5) { c *= 1 + dirt * .10; shine = .5; }                      // painted house wall
                else if (kind > 3.5 && kind < 4.5)                                                           // planks
                {
                    float row = floor(uv.x / .16 + .5); float tone = frac(sin(row * 12.99) * 43758.5); float big = saturate(1.2 - d.x / .16); c *= lerp(.94, .84 + .24 * tone, big); c *= 1 - .5 * Line(uv.x / .16 + .5, .06, d.x / .16); c *= 1 - .3 * Line(uv.y / 6 + tone, .003, d.y / 6);
                    float w = Lump(float3(uv * .25, 1)); c *= .88 + .24 * w; shine = .22;
                }
                else if (kind > 4.5 && kind < 7.5 || kind > 8.5 && kind < 9.5)                               // windows: 5 cabins, 6 big ones in a row, 7 bridge, 9 open promenade
                {
                    float2 p = kind < 5.5 ? float2(2.9, 2.7) : kind < 6.5 ? float2(1.9, 2.7) : kind < 7.5 ? float2(1.15, 2.7) : float2(3.2, 2.7), h = kind < 5.5 ? float2(.36, .48) : kind < 6.5 ? float2(.66, .78) : kind < 7.5 ? float2(.48, .55) : float2(1.48, .74), m = kind < 7.5 ? float2(0, .2) : float2(0, .33);
                    float2 q = (frac(uv / p) - .5) * p - m; float in_ = In(q.x, h.x, d.x) * In(q.y, h.y, d.y), rim = In(q.x, h.x + .07, d.x) * In(q.y, h.y + .07, d.y); float full = saturate(2.2 - d.x / p.x * 2.4), part = 4 * h.x * h.y / (p.x * p.y); in_ = lerp(part, in_, full); rim = lerp(part, rim, full);
                    lamp = in_ * (kind < 8 ? step(.25, frac(sin(floor(uv.x / p.x) * 7.7 + floor(uv.y / p.y) * 3.1) * 437.5)) : .3); if (kind < 8) { c *= 1 - .4 * rim * (1 - in_); if (kind < 6.5) in_ *= 1 - .8 * Line(q.x / h.x, .05, d.x / h.x) * full * step(5.5, kind); half3 inside = lerp(glass, half3(.30, .19, .09), .25 * frac(sin(floor(uv.x / p.x) * 7.7 + floor(uv.y / p.y) * 3.1) * 437.5)); c = lerp(c, inside, in_); shine = lerp(.5, .95, in_); }
                    else { float deep = saturate(.55 + q.y * .5); c = lerp(c, c * .16 * (1.3 - deep * .6), in_); shine = lerp(.5, .1, in_); }
                }
                else if (kind > 9.5 && kind < 10.5) { shine = .75; c *= 1 - .12 * Line(uv.y / 2.4, .008, d.y / 2.4); }            // funnel plates
                else if (kind > 10.5) shine = .85;                                                           // glass, brass, wet things
                half3 glow = 0; shine = lerp(shine, .62, _Storm * .6);
                #if defined(SHIP_DAMAGED)
                float3 l = ShipPlace(i.world), bend = 0; float burn = 0, heat = 0, bare = 0, nearHole = 9; if (_Solid < .5) nearHole = Hurt(l, burn, heat, bend, bare); clip(nearHole - 1);
                if (burn + bare > 0)
                {
                    float r1 = Rough(l), r2 = Rough(l * 2.7 + 5); half3 steel = lerp(half3(.15, .135, .125), half3(.24, .115, .06), saturate(r2 * .9 + .45));
                    if (kind > 3.5 && kind < 4.5) steel = lerp(half3(.016, .014, .013), half3(.075, .07, .066), saturate(r2 * 1.6 - .35));
                    steel = lerp(lerp(half3(.40, .385, .37), half3(.40, .17, .07), saturate(r2 * 1.1 - .1)) * (.75 + .35 * r1), steel, saturate(burn * 3.2 - .1));
                    c = lerp(c * lerp(1, half3(.075, .065, .06), saturate(burn * 1.7)), steel * (1 - burn * .35), bare * .85); shine = lerp(shine, .18, burn);
                    float3 dent = bend + bend.yzx * r1 * .5 * step(.01, dot(bend, bend)) + float3(r2, r1, -r2) * .16 * burn; N = normalize(N + mul(dent, (float3x3)SHIP_M));
                    glow = half3(1, .16, .02) * heat * heat * heat * saturate(.6 + r2 * 1.4) * 1.1;
                }
                #endif
                if (_Solid < .5) Aged(ShipPlace(i.world), mul((float3x3)SHIP_M, N), c, shine, N);
                return half4(ShipLight(c, N, i.world, view, shine, 1) + glow + (_Solid < .5 ? MistLamps(lamp, i.world) : 0), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ SHIP_DAMAGED
            float3 _LightDirection; struct S { float4 pos : SV_POSITION; float3 world : TEXCOORD0; nointerpolation half kind : TEXCOORD1; };
            S vert(A v)
            {
                float3 w = Place(v.pos.xyz); float4 p = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(v.n) * 0, _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                S o; o.pos = p; o.world = w; o.kind = round(v.c.a * 32); return o;
            }
            half4 frag(S i) : SV_Target
            {
                if (i.kind > 7.5 && i.kind < 8.5) discard;                                                    // a rail throws no shadow worth its price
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
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ SHIP_DAMAGED
            struct S { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; nointerpolation half kind : TEXCOORD2; };
            S vert(A v) { S o; o.world = Place(v.pos.xyz); o.pos = TransformWorldToHClip(o.world); o.uv = v.uv; o.kind = round(v.c.a * 32); return o; }
            half4 frag(S i) : SV_Target
            {
                if (Gap(i.kind, i.uv, fwidth(i.uv))) discard;
                #if defined(SHIP_DAMAGED)
                float3 b; float x, y, z; if (_Solid < .5) clip(Hurt(ShipPlace(i.world), x, y, b, z) - 1);
                #endif
                return 0;
            }
            ENDHLSL
        }
    }
}
