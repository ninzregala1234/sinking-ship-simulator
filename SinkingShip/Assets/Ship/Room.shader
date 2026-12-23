Shader "Sinking Ship/Room"
{
    // The rooms inside the ship. Every surface draws its own pattern (panels, carpet, tiles, planks, rivets), so there are no pictures to load.
    // uv.x: the surface, the same numbers as in RoomMaker.cs. uv.y: 0 at the floor, 1 at the ceiling.
    Properties
    {
        _Glow ("Lamps: 1 on, 0 out", Range(0,1)) = 1
        _Half ("1 front part, -1 back part", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half _Glow; half _Half;
        CBUFFER_END
        #define SHIP_HALF _Half
        #include "Damage.hlsl"
        struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 col : COLOR; };
        float _RoomBase, _Lantern, _RoomFar; float Deck_(float y) { return floor((y - _RoomBase + .05) / 2.7 + 20); }
        /// At the break the decks hang down.
        float3 Sag(float3 l) { if (_Break.w < .5) return l; float d = max((l.z - _Break.x) * _Half - .8, 0), k = Deck_(l.y - .3); l.y -= _Break.y * 1.5 * exp(-d / 1.7) * saturate(.45 + .55 * sin(l.x * .43 + k * 1.7)); return l; }
        /// Each deck is torn off somewhere else.
        float Left(float3 l) { if (_Break.w < .5) return 1; float k = Deck_(l.y); return Torn(l) - (.35 + 1.1 * saturate(Tri(k * 2.4 + _Half) + .5) + .5 * Tri(l.x * 1.3 + k) + .22 * Tri(l.x * 4.1 + l.y * 3)) * _Break.y; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _MAIN_LIGHT_SHADOWS_CASCADE      // always on: without it a second set of shaders is made in the middle of the game when nothing in view has a shadow (stop of 1 to 3 s)
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float3 l : TEXCOORD3; float3 ln : TEXCOORD4; half4 col : COLOR; };
            V vert(A v) { V o; o.l = v.pos.xyz; o.ln = v.n; o.world = TransformObjectToWorld(Sag(v.pos.xyz)); o.pos = TransformWorldToHClip(o.world); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; o.col = v.col; return o; }
            float Line(float x, float every, float wide) { float d = abs(frac(x / every) - .5) * every, f = max(fwidth(x), .0008); d = every * .5 - d; return saturate((wide - d) / f + .5) * saturate(wide * 6 / f); }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float edge = Left(i.l); clip(edge); float3 view = GetWorldSpaceNormalizeViewDir(i.world), l = i.l, a = abs(i.ln); float2 p = a.y > .6 ? l.xz : a.x > a.z ? l.zy : l.xy; int kind = (int)(i.uv.x + .5); half3 c = i.col.rgb; c *= c * .35 + .75; float shine = .15, fine = saturate(1.6 - distance(i.world, _WorldSpaceCameraPos) / 14), self = 0;
                float big = Lump(l * 1.7);
                if (kind == 1) { float2 q = float2(frac(p.x / .62) * .62, frac((l.y + 40) / .9) * .9); float2 e = min(q, float2(.62, .9) - q); float d = min(e.x, e.y); float grain = Lump(float3(p.x * 34, l.y * 2.2, 3)) * .6 + Lump(float3(p.x * 90, l.y * 5, 8)) * .4; c *= lerp(1, .72 + .5 * grain, .4 + .6 * fine); c *= 1 - .45 * smoothstep(.02, 0, abs(d - .09)); c *= 1 + .25 * smoothstep(.02, 0, abs(d - .115)); shine = .45; }
                else if (kind == 2) { float2 q = p / .55; float2 cell = abs(frac(q) - .5); float dia = cell.x + cell.y; c *= .85 + .35 * smoothstep(.06, 0, abs(dia - .38)) + .5 * smoothstep(.11, .08, dia); c *= lerp(1, .75 + .5 * Hash(floor(float3(p * 160, 1))), fine * .7); shine = 0; }
                else if (kind == 3) { float2 cell = floor(p / .4); float odd = frac((cell.x + cell.y) * .5) * 2; c *= lerp(.55, 1.05, odd); c *= 1 - .5 * fine * max(Line(p.x, .4, .006), Line(p.y, .4, .006)); shine = .5; }
                else if (kind == 4) { float2 q = a.y > .6 ? p : a.x > a.z ? p.yx : p.yx; float w = .14, id = floor(q.x / w); float grain = Lump(float3(q.x * 40, q.y * 2.5 + id * 7, id)); c *= (.82 + .3 * frac(sin(id * 12.99) * 43758.5)) * lerp(1, .75 + .5 * grain, fine); c *= 1 - .55 * Line(q.x, w, .007); shine = .2; }
                else if (kind == 5) { float2 q = p / 1.7, e = abs(frac(q) - .5) * 1.7; float seam = max(smoothstep(.012, .004, .85 - e.x), smoothstep(.012, .004, .85 - e.y)); float2 r = frac(p / .17) - .5; float rivet = smoothstep(.2, .12, length(r)) * max(step(.76, e.x) * step(e.x, .84), step(.76, e.y) * step(e.y, .84)) * fine; c *= .8 + .4 * big; c = lerp(c, half3(.22, .10, .05), .5 * smoothstep(.55, .8, Lump(l * .9 + 7))); c *= 1 - .4 * seam; c *= 1 + .8 * rivet; shine = .3; }
                else if (kind == 6) self = 1; else if (kind == 7) self = .75 * saturate(1 + _Under.x * -.7); else if (kind == 8) { c *= .92 + .16 * Lump(l * float3(9, 9, 9)); shine = 0; } else if (kind == 9) shine = .8; else { c *= .94 + .1 * big; shine = .25; }
                float3 N = normalize(i.n) * (front ? 1 : -1), ln = normalize(i.ln) * (front ? 1 : -1);
                float corner = smoothstep(0, .10, i.uv.y) * .3 + .7; if (a.y < .6) corner *= smoothstep(1.02, .93, i.uv.y) * .25 + .75;
                float bulb = _Glow * (.42 + .26 * ln.y * (ln.y > 0 ? 1 : -.2) + .12 * abs(ln.x) + .16 * saturate(i.uv.y)) * corner; half3 lamp = half3(1, .80, .56) * bulb * 1.25;
                float open = _Break.w > .5 ? exp(-max(edge, 0) / 4.5) * _Break.y : 0; half3 col = c * (lamp + .028); float away = distance(i.world, _WorldSpaceCameraPos); col += c * half3(1, .80, .55) * (_Lantern * 1.1 * (saturate(dot(N, view)) * .75 + .25) / (1 + away * away * .10));      // the lantern of somebody inside
                float spec = pow(saturate(dot(N, normalize(view + mul(float3(0, 1, 0), (float3x3)SHIP_M)))), 30) * shine * .35 * _Glow; col += spec * half3(1, .8, .56); if (_Under.x > .5) col *= lerp(half3(.5, .85, .95), 1, _Glow);
                if (_Break.w > .5) { float burn = smoothstep(1.1, 0, edge + Rough(l * 1.7) * .5); c = lerp(c, half3(.06, .05, .045), burn * .8); col = lerp(col, c * .3, burn * .6); col += ShipLight(c, N, i.world, view, shine * .6, .85 * open + .06) * saturate(open * 1.15 + .04); }
                if (kind == 6) col = lerp(i.col.rgb * .35, i.col.rgb * 2.4, _Glow) * self; if (kind == 7) col = i.col.rgb * self;
                if (_RoomFar > 0) col *= saturate((_RoomFar - away) / 16);
                return half4(col, 1);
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
            struct S { float4 pos : SV_POSITION; float3 l : TEXCOORD0; };
            S vert(A v) { S o; o.l = v.pos.xyz; o.pos = TransformWorldToHClip(TransformObjectToWorld(Sag(v.pos.xyz))); return o; }
            half4 frag(S i) : SV_Target { clip(Left(i.l)); return 0; }
            ENDHLSL
        }
    }
}
