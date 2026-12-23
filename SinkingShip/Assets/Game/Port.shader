Shader "Sinking Ship/Port"
{
    // The harbour town: stone, brick, painted boards, roofs, planks, hills and trees, all drawn with sums. Point colour alpha * 32 = kind.
    Properties { [NoScaleOffset] _Walls ("Walls", 2DArray) = "" {} [NoScaleOffset] _Kit ("Kit", 2DArray) = "" {} _Low ("How much lower the water stands (dry dock)", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D_ARRAY(_Walls); SAMPLER(sampler_Walls); TEXTURE2D_ARRAY(_Kit); SAMPLER(sampler_Kit);
        CBUFFER_START(UnityPerMaterial)
            float _Low;
        CBUFFER_END
        #include "../Ship/Damage.hlsl"
        struct A { float4 pos : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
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
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 c : COLOR; nointerpolation half kind : TEXCOORD3; };
            V vert(A v) { V o; o.world = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.world); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; o.c = v.c; o.kind = round(v.c.a * 32); return o; }
            float Line(float x, float w, float d) { float a = abs(frac(x + .5) - .5); return saturate((w - a) / d + .5) * saturate(w * 3 / d); }
            float In(float a, float h, float d) { return saturate((h - abs(a)) / d + .5); }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 toCam = _WorldSpaceCameraPos - i.world; float dist = length(toCam); float3 view = toCam / dist, w = i.world;
                float3 N = normalize(i.n) * (front ? 1 : -1); half3 c = i.c.rgb * i.c.rgb; half kind = i.kind; float2 uv = i.uv, gx = ddx(uv), gy = ddy(uv), d = max(abs(gx) + abs(gy), 1e-4); float shine = .2;
                float close_ = saturate(1.3 - dist / 420);
                if (kind > .5 && kind < 1.5)                                                                   // big stone blocks, dark and green near the water
                {
                    float row = floor(uv.y / .9), s = max(Line(uv.y / .9, .03, d.y / .9), Line(uv.x / 2.2 + row * .5, .012, d.x / 2.2)); c *= 1 - .45 * s; c *= .8 + .4 * Lump(float3(floor(uv.x / 2.2 + row * .5), row, 2)); c *= .85 + .3 * Lump(w * .35);
                    c = lerp(c, half3(.018, .026, .014), saturate((1.8 + _Low - w.y + Lump(w * .5)) * .7) * .85); shine = lerp(.2, .6, saturate(1.2 + _Low - w.y));
                }
                else if (kind > 1.5 && kind < 3.5)                                                             // houses: 2 brick, 3 painted boards
                {
                    bool brick = kind < 2.5; float2 p = brick ? float2(3.4, 3.5) : float2(2.5, 2.9), h = brick ? float2(.62, .95) : float2(.48, .68), q = (frac(uv / p) - .5) * p; q.y -= .1;
                    if (brick) c *= 1 - .3 * max(Line(uv.y / .3, .06, d.y / .3), Line(uv.x / .6, .03, d.x / .6)) * close_; else c *= 1 - .28 * Line(uv.y / .24, .08, d.y / .24) * close_; c *= .84 + .32 * Lump(w * .3);
                    float full = saturate(2.2 - d.x / p.x * 3), part = 4 * h.x * h.y / (p.x * p.y), in_ = In(q.x, h.x, d.x) * In(q.y, h.y, d.y), rim = In(q.x, h.x + .13, d.x) * In(q.y, h.y + .13, d.y); in_ = lerp(part, in_, full); rim = lerp(part * 1.4, rim, full);
                    c = lerp(c, brick ? half3(.30, .28, .24) : half3(.62, .60, .55), saturate(rim - in_)); float bars = max(Line(q.x / h.x, .07, d.x / h.x), Line(q.y / h.y * 1.5, .05, d.y / h.y)) * full; half3 glass = lerp(half3(.018, .024, .032), half3(.26, .20, .13), .35 * step(.6, frac(sin(dot(floor(uv / p), float2(12.9, 78.2))) * 43758.5)));
                    c = lerp(c, lerp(glass, half3(.5, .48, .44), bars), in_); shine = lerp(.2, .85, in_);
                }
                else if (kind > 3.5 && kind < 4.5) { float row = floor(uv.y / .34); c *= 1 - .4 * Line(uv.y / .34, .10, d.y / .34) * saturate(1.5 - dist / 300); c *= .7 + .6 * Lump(float3(floor(uv.x / .26 + row * .5) * .7, row * .7, 4)) * close_ + .3 * (1 - close_); c *= .8 + .4 * Lump(w * .22); }     // roof tiles
                else if (kind > 4.5 && kind < 5.5)                                                             // the land: grass, woods, rock, paving where it is grey
                {
                    float town = saturate(1 - (max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b))) * 18), wood = saturate((Lump(w * .006 + 3) * .6 + Lump(w * .021 + 7) * .4 - .37) * 6) * (1 - town), fine = Lump(w * float3(.16, .16, .16)), leaf = Lump(w * float3(.09, .05, .09) + 5);
                    c *= .72 + .56 * fine; half3 trees = half3(.020, .038, .014) * (.45 + 1.3 * leaf * leaf + .4 * fine); c = lerp(c, trees, wood); N = normalize(N + float3(leaf - .5, 0, fine - .5) * lerp(.25, 1.1, wood) * (1 - town));
                    float steep = saturate((.80 - normalize(i.n).y * (front ? 1 : -1)) * 5 + saturate(1 - (w.y - 2.5) * .25)) * (1 - town); half3 rock = half3(.13, .12, .105) * (.5 + .9 * Lump(w * float3(.3, .8, .3))); c = lerp(c, rock, steep); c *= lerp(1, .4, saturate(1.6 - w.y));
                }
                else if (kind > 5.5 && kind < 6.5) { float row = floor(uv.x / .3 + .5); c *= .75 + .4 * frac(sin(row * 12.99) * 43758.5) * close_ + .15 * (1 - close_); c *= 1 - .5 * Line(uv.x / .3 + .5, .05, d.x / .3); c *= .8 + .4 * Lump(w * .4); c = lerp(c, c * .35, saturate(1.4 - w.y)); }       // planks
                else if (kind > 6.5 && kind < 7.5) { float l = Lump(w * 1.1) * .6 + Lump(w * 2.9) * .4 * close_ + .2 * (1 - close_); c *= .35 + 1.25 * l; N = normalize(N + (float3(Lump(w * 1.7), Lump(w * 1.7 + 9), Lump(w * 1.7 + 19)) - .5) * 1.3); shine = .1; }          // leaves
                else if (kind > 7.5 && kind < 8.5) shine = .9;
                else if (kind > 8.5 && kind < 16.5)                                                            // photo walls: 9 brick hall, 10 with gates, 11-13 plaster houses, 14 cobbles, 15 sheet metal, 16 brick
                {
                    if (kind < 13.5) uv.y = max(uv.y, .012); half4 t = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Walls, sampler_Walls, uv, kind - 9, gx, gy);
                    if (kind < 13.5) { shine = lerp(.85, .15, saturate(t.a * 2.2)); c = kind > 10.5 ? t.rgb * lerp(1, 2 * c, saturate(t.a * 2 - 1)) : t.rgb * c; c *= .82 + .36 * Lump(w * .2); } else { if (kind > 14.5 && kind < 15.5) t.rgb = lerp(dot(t.rgb, half3(.3, .6, .1)) * half3(.95, 1, 1), t.rgb, .3) * .8; c = t.rgb * c * (.62 + .76 * Lump(w * .13)); shine = kind < 14.5 ? .3 : .25; }
                }
                else if (kind > 16.5 && kind < 29.5) { bool glass = kind > 28.5; half4 t = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Kit, sampler_Kit, uv, glass ? 1 : kind - 17, gx, gy); c = t.rgb * c * (glass ? .3 : 1); shine = glass ? .85 : .25; }      // real small things and the near wall
                else c *= .9 + .2 * Lump(w * .5);
                half3 col = ShipLight(c, N, w, view, shine, 1);
                float3 far_ = normalize(float3(-view.x, .03, -view.z)); half3 air = lerp(GlossyEnvironmentReflection(far_, .42, 1) * 1.05, StormSky(far_), _Storm);
                col = lerp(col, air, 1 - exp(-pow(dist / lerp(3000, 1100, _Storm), 1.6))); return half4(InMist(col, w), 1);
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
            float3 _LightDirection;
            float4 vert(A v) : SV_POSITION
            {
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.pos.xyz), 0, _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A v) : SV_POSITION { return TransformObjectToHClip(v.pos.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
