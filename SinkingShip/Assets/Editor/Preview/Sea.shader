Shader "Preview/Ocean"
{
    Properties
    {
        [NoScaleOffset] _Ripples ("Ripples (normal map)", 2D) = "bump" {}
        [NoScaleOffset] _FoamTex ("Foam", 2D) = "black" {}
        [NoScaleOffset] _Sky ("Sky", Cube) = "" {}
        _SkyLight ("Sky brightness", Float) = 1
        _Deep ("Deep colour", Color) = (0.022, 0.105, 0.150, 1)
        _Glow ("Light through crests", Color) = (0.02, 0.17, 0.17, 1)
        _Ripple ("Ripple strength", Range(0, 2)) = 0.42
        _Haze ("Haze distance", Float) = 3800
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #include "../../Sea/Storm.hlsl"
            #include "../../Sea/Roll.hlsl"
            float4 _Eye;
            TEXTURE2D(_Ripples); SAMPLER(sampler_Ripples);
            TEXTURE2D(_FoamTex); SAMPLER(sampler_FoamTex);
            TEXTURECUBE(_Sky); SAMPLER(sampler_Sky);
            CBUFFER_START(UnityPerMaterial)
                float4 _Sky_HDR; half4 _Deep, _Glow; float _SkyLight, _Ripple, _Haze;
            CBUFFER_END
            float4 _WaveA[8]; float4 _WaveB[8]; float _WaveTime;
            float4x4 _ShipFromWorld, _SternFromWorld; float4 _Break; float4 _Wake[3]; float4 _WakePower[3]; float4 _Boil[8]; float4 _ShipPlace; float _ShipWash, _ShipBend; float4 _ShipShape;   // half length, half width, foam on/off

            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 rest : TEXCOORD1; };

            // short waves fade out far away, where they would only flicker
            float Fade(float k, float dist) { return saturate(2.2 - dist * k * 0.012); }

            V vert(float4 v : POSITION)
            {
                V o; float3 p = TransformObjectToWorld(v.xyz); o.rest = p.xz;
                float dist = distance(p, _WorldSpaceCameraPos); float3 d = 0;
                for (int i = 0; i < 8; i++)
                {
                    float f = _WaveA[i].z * dot(_WaveA[i].xy, p.xz) - _WaveA[i].w * _WaveTime, s, c; sincos(f, s, c);
                    float t = Fade(_WaveA[i].z, dist);
                    d.xz += _WaveA[i].xy * (_WaveB[i].y * c * t); d.y += _WaveB[i].x * s * t;
                }
                d += RollAt(p.xz); o.world = p + d; o.pos = TransformWorldToHClip(o.world); return o;
            }

            float3 Sky(float3 dir, float blur)
            {
                #if defined(SHADER_API_GLES3)
                blur = max(0, blur - 1);      // the web version has a sky picture of half the size
                #endif
                float3 fine = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_Sky, sampler_Sky, dir, blur), _Sky_HDR) * _SkyLight, c = lerp(fine, StormSky(dir), _Storm);
                if (_Eye.x > .001) c = lerp(c, lerp(lerp(float3(.30, .34, .37), float3(.52, .58, .62), saturate(dir.y * 3)), c, smoothstep(.10, .45, dir.y)), _Eye.x);      // the wall of cloud round the eye
                return c;
            }

            // white water along her side; cut is where a broken half ends
            float Slap(float3 l, float half_, float fm, float fs)
            {
                float z = abs(l.z) / _ShipShape.x, w = _ShipShape.y * pow(saturate(1 - z * z * z), .62);
                float gap = z < 1 ? abs(l.x) - w : length(float2(l.x, abs(l.z) - _ShipShape.x)); if (_Break.w > .5) gap = max(gap, (_Break.x - l.z) * half_);
                return (smoothstep(5.5, 0, gap + fm * 5.0) * (.35 + fs)) * smoothstep(-12.5, -10.5, l.y) * smoothstep(20, 11, l.y);   // only where the hull really cuts the water
            }

            half4 frag(V i) : SV_Target
            { if (i.world.x > -19 && i.world.x < 33 && i.world.z > -152 && i.world.z < 162) discard;
                float3 toCam = _WorldSpaceCameraPos - i.world; float dist = length(toCam); float3 view = toCam / dist;
                // shape of the big waves
                float2 slope = 0; float pinch = 0;
                for (int n = 0; n < 8; n++)
                {
                    float k = _WaveA[n].z, f = k * dot(_WaveA[n].xy, i.rest) - _WaveA[n].w * _WaveTime, s, c; sincos(f, s, c);
                    float t = Fade(k, dist * 0.6);
                    slope += _WaveA[n].xy * (k * _WaveB[n].x * c * t); pinch += k * _WaveB[n].y * s * t;
                }
                if (_Roll.w > .5) { float2 e = float2(.6, 0); float3 r0 = RollAt(i.rest), rx = RollAt(i.rest + e) - r0, rz = RollAt(i.rest + e.yx) - r0; rx.x += .6; rz.z += .6; float3 nn = cross(rz, rx); slope -= nn.xz / max(nn.y, .12); }
                // small ripples, three layers moving different ways
                float2 q = i.rest; float t = _WaveTime;
                float2 r1 = UnpackNormal(SAMPLE_TEXTURE2D_BIAS(_Ripples, sampler_Ripples, q / 23.0 + t * float2(.021, .034), 1.0)).xy;
                float2 r2 = UnpackNormal(SAMPLE_TEXTURE2D_BIAS(_Ripples, sampler_Ripples, float2(q.y, -q.x) / 9.0 + t * float2(-.055, .041), 1.6)).xy;
                float2 r3 = UnpackNormal(SAMPLE_TEXTURE2D_BIAS(_Ripples, sampler_Ripples, q / 97.0 + t * float2(.009, -.006), .5)).xy;
                float calm = 1.0 / (1.0 + dist * 0.006);
                float2 rip = (r1 * .55 * lerp(.35, 1, calm) + r2 * .5 * calm + r3 * .55) * _Ripple;
                float3 N = normalize(float3(-slope.x - rip.x, 1, -slope.y - rip.y));
                float nv = dot(N, view); N = normalize(N + view * (0.5 * (nv + sqrt(nv * nv + 0.03)) - nv));   // ripples never face away; smooth, so no hard edges

                if (_Under.x > .5)                                                // the surface seen from below: bright, with moving light
                { float lit = saturate(.5 + (rip.x + rip.y) * 2.2 + (slope.x + slope.y) * .8); return half4(Sunk(float3(.10, .40, .46) * (.55 + 1.5 * lit * lit), i.world), 1); }
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float shade = lerp(1, sun.shadowAttenuation, 1 - GetMainLightShadowFade(i.world));
                // how much it mirrors follows a smoother surface, so ripples do not turn into speckles
                float3 soft = normalize(float3(-slope.x - rip.x * .35, 1, -slope.y - rip.y * .35));
                float sv = dot(soft, view), ndv = saturate(0.5 * (sv + sqrt(sv * sv + 0.03)));
                float mirror = 0.02 + 0.98 * pow(1 - ndv, 5);
                mirror *= lerp(1, 0.72, saturate(dist / 2500));          // rough far water mirrors less
                float3 R = reflect(-view, N); R.y = 0.5 * (R.y + sqrt(R.y * R.y + 0.02));   // soft floor, no hard edge
                float3 col = Sky(R, 7);

                float3 up = Sky(float3(0, 1, 0), 6);
                float crest = saturate(pinch * 1.8 + 0.4);
                float through = pow(saturate(dot(view, -normalize(sun.direction + N * .6))) , 3) * 1.5 + 0.35;
                float3 body = _Deep.rgb * (up * 1.5 + sun.color * .25 * shade) + _Glow.rgb * crest * through * sun.color * .33 * lerp(.45, 1, shade);
                col = lerp(body, col * lerp(.72, 1, shade), mirror);

                // sun glitter
                float3 H = normalize(sun.direction + view); float gloss = lerp(420, 110, saturate(dist / 1500));
                col += sun.color * pow(saturate(dot(N, H)), gloss) * gloss * .02 * shade * (0.05 + mirror);

                // foam: on sharp crests and where water slaps the hull
                float fm = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, q / 31.0 + t * .008).r;
                float fs = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, q / 11.0 - t * .013).r;
                float foam = smoothstep(.40 - .10 * _Storm, .75 - .12 * _Storm, pinch + fm * .38) * fs * (1.1 + .5 * _Storm);
                float3 l = mul(_ShipFromWorld, float4(i.world, 1)).xyz;
                float slap = Slap(l, 1, fm, fs); if (_Break.w > .5) slap = max(slap, Slap(mul(_SternFromWorld, float4(i.world, 1)).xyz, -1, fm, fs));
                foam = max(foam, _ShipShape.z * slap);
                if (_ShipWash > .01)                                             // the wake of the sailing ship
                {
                    float2 off0 = q - _ShipPlace.xy; float ahead = dot(off0, _ShipPlace.zw), beside = dot(off0, float2(_ShipPlace.w, -_ShipPlace.z));
                    if (ahead < 0 && abs(_ShipBend) > 1e-4) { float R = 1 / _ShipBend, sg = sign(R), far = length(float2(beside - R, ahead)); ahead = min(0, atan2(ahead * sg, (R - beside) * sg) * R); beside = R - sg * far; }      // she came along a curve
                    beside = abs(beside);
                    float past = -(ahead + _ShipShape.x - 8), run = _ShipShape.x - ahead, trail = 0;
                    if (past > 0) { float wide0 = _ShipShape.y * .64 + past * .045; trail = smoothstep(wide0, wide0 * .25, beside + fm * 7) * exp(-past / 330) * smoothstep(0, 8, past); }
                    if (run > 0) { float arm = abs(beside - 3 - run * .24); trail = max(trail, smoothstep(2.5 + run * .035, 0, arm + fm * 3) * exp(-run / 150) * smoothstep(0, 10, run) * .9); }
                    foam = max(foam, trail * _ShipWash * (.42 + fs));
                }
                for (int w1 = 0; w1 < 3; w1++) if (_WakePower[w1].x > 0)         // torpedo trails
                {
                    float2 ab = _Wake[w1].zw - _Wake[w1].xy; float lon = max(length(ab), .01), at = clamp(dot(q - _Wake[w1].xy, ab) / lon, 0, lon);
                    float behind = lon - at, off = length(q - _Wake[w1].xy - ab / lon * at), wide = 1.6 + min(behind * .025, 4);
                    foam = max(foam, _WakePower[w1].x * exp(-behind / 170) * smoothstep(wide, wide * .35, off + fm * 1.2) * (.55 + fs));
                }
                for (int w2 = 0; w2 < 8; w2++) if (_Boil[w2].w > 0)              // white water after a splash
                    foam = max(foam, _Boil[w2].w * smoothstep(1, .25, length(q - _Boil[w2].xy) / _Boil[w2].z + fm * .35) * (.3 + fs));
                if (_Gale.z > .001)                                              // a typhoon: long white streaks along the wind, and torn crests
                {
                    float2 gq = float2(dot(q, float2(-_Gale.y, _Gale.x)), dot(q, _Gale.xy)); float st = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(gq.x / 26, gq.y / 210 - t * .03)).r, st2 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(gq.x / 9 + .3, gq.y / 85 - t * .06)).r;
                    foam = max(foam, _Gale.z * (smoothstep(.34, .72, st) * .55 * (.4 + st2) + smoothstep(.22, .62, pinch + fm * .3) * (.15 + fs * (.5 + fm))));
                }
                if (_Roll.w > .5)                                                // the giant wave: white top, streaks down its face, light through it
                {
                    float rs, rt, rg; RollShape(i.rest, rs, rt, rg); float rside = RollSide(rt);
                    float run = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(rt / 23, rs / 74 + t * .05)).r, run2 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, float2(rt / 8, rs / 31 + t * .11)).r;
                    float top = smoothstep(.66, .95, rg + (fm - .4) * .45) * (.55 + fs), face = rs > 0 ? smoothstep(.06, .8, rg) * smoothstep(.38, .72, run * .62 + run2 * .38) : smoothstep(.5, .9, rg) * run;
                    float foot = _RollC.z > 1 ? exp(-pow(abs((rs - _RollB.y * 1.9) / (_RollB.y * .75)), 2)) * (.45 + fm + fs) : 0;
                    foam = max(foam, rside * max(foot * (_RollC.z - 1), min(1, _RollC.z) * max(top, face * .8)));
                    float tall = saturate(_RollB.x / 30); col += (_Glow.rgb * rg * rg * rside * up * 1.6 * (1 - mirror) + float3(.0, .035, .032) * rg * rside) * tall;
                }
                foam = saturate(foam) * saturate(1.3 - dist / 2200);
                col = lerp(col, (up * .55 + sun.color * .30 * shade * saturate(sun.direction.y + .2)) * .85, foam);

                // haze into the sky at the horizon
                float3 hazeCol = Sky(normalize(float3(-view.x, lerp(.015, .003, _Storm), -view.z)), 3);
                col = lerp(col, hazeCol, 1 - exp(-pow(dist / lerp(_Haze, lerp(1300, 820, saturate(_Gale.z)), _Storm), 2)));
                return half4(InMist(col, i.world), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../Sea/Roll.hlsl"
            float4 _WaveA[8]; float4 _WaveB[8]; float _WaveTime;
            float4 vert(float4 v : POSITION) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(v.xyz), d = 0; float dist = distance(p, _WorldSpaceCameraPos);
                for (int i = 0; i < 8; i++)
                {
                    float f = _WaveA[i].z * dot(_WaveA[i].xy, p.xz) - _WaveA[i].w * _WaveTime, s, c; sincos(f, s, c);
                    float t = saturate(2.2 - dist * _WaveA[i].z * 0.012);
                    d.xz += _WaveA[i].xy * (_WaveB[i].y * c * t); d.y += _WaveB[i].x * s * t;
                }
                return TransformWorldToHClip(p + d + RollAt(p.xz));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
