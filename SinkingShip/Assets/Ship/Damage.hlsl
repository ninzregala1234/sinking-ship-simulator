// Shared by the ship and the inside of its holes: where the steel is gone, burnt or bent, and the light.
#ifndef SHIP_DAMAGE
#define SHIP_DAMAGE
#include "../Sea/Storm.hlsl"
float4x4 _ShipFromWorld, _SternFromWorld;      // she may lie in two halves
#ifndef SHIP_HALF
#define SHIP_HALF 1
#endif
#define SHIP_M (SHIP_HALF < 0 ? _SternFromWorld : _ShipFromWorld)
float _Indoors; float4 _RoomPlan; Texture2D<float> _RoomWide;      // somebody is inside: the ship's own model must not stick into the rooms. Plan: where bays are counted from, floor of deck 0, bay, storey
bool InRoom(float3 l) { int2 c = int2(floor((l.z - _RoomPlan.x) / _RoomPlan.z) + 160, floor((l.y + .02 - _RoomPlan.y) / _RoomPlan.w) + 16); return c.x >= 0 && c.x < 320 && c.y >= 0 && c.y < 32 && abs(l.x) < _RoomWide.Load(int3(c, 0)); }
float3 ShipPlace(float3 w) { return mul(SHIP_M, float4(w, 1)).xyz; }
float4 _Break;           // where she breaks, how ragged (0 to 1), how far down the crack has come, 1 = cracked
float4 _Crush;           // the end that hit the seabed first: where, how far the damage reaches, how bad
#define HOLES 12
float4 _TearPos[HOLES];      // place on the ship, size (0 = no hole)
float4 _TearDir[HOLES];  // kind, seed, side of the ship, heat left (seam: how much is cut so far)
float4 _Glows[4];        // light from fire and explosions: place in the world, strength

float Tri(float x) { return asin(clamp(sin(x), -1, 1)) * .6366; }
// Ragged outline of a hole. The same sums are in Wound.cs, so the bent plates fit the hole.
float Edge(float a, float s) { return 1 + .13 * sin(3 * a + s) + .10 * sin(5 * a + s * 2.3) + .11 * Tri(8 * a + s * 3.1) + .08 * Tri(13 * a + s * 5.7); }

float Hash(float3 p) { p = frac(p * .3183099 + float3(.71, .113, .419)); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float Lump(float3 x)
{
    float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}
/// Uneven, -1 to 1: big stains with small ones in them.
float Rough(float3 p) { p += 40; return (Lump(p) * .55 + Lump(p * 2.3 + 11) * .28 + Lump(p * 5.1 + 23) * .17) * 2 - 1; }

#define SEAM 24.0        // half the length of a seam cut by ice
#define GASH 17.0        // height of the cut made by another ship's bow
// The seam: where its middle is (x) and half how high it stands open (y). Same sums in Wound.cs.
float2 Seam(float u, float R, float s)
{
    float t = u / SEAM, ends = saturate((1 - t * t) * 3);
    return float2(.55 * sin(u * .21 + s) + .25 * Tri(u * .53 + s * 2), R * max(.05, ends * (.50 + .40 * sin(u * .31 + s * 1.7) + .2 * Tri(u * 1.9 + s) + .1 * Tri(u * 4.3))));
}
// The cut of a bow: half how wide it is at a height above its foot (0 to 1) and how deep in.
float Gash(float fy, float into, float R) { return R * (.05 + .95 * pow(abs(fy), .8)) * (1 - max(into, 0) / (7.5 * (.35 + .65 * fy))); }

/// Metres of steel left before the broken edge. Each half has its own ragged edge.
float Torn(float3 l)
{
    float h = SHIP_HALF < 0 ? -1 : 1, s = h * 2.3;
    float jag = 1.45 + .75 * Tri(l.y * .83 + l.x * .31 + s) + .45 * Tri(l.y * 2.3 - l.x * .9 + s) + .28 * Tri(l.y * 6.1 + l.x * 2.2) + .5 * Tri(l.x * .57 + s * 2);
    return (l.z - _Break.x) * h - max(jag, .04) * _Break.y * saturate((l.y - _Break.z) / 4);
}
/// The sides buckle where she ran into the seabed. Only the sides: the bow stays straight.
float3 Buckle(float3 w)
{
    if (_Crush.z <= 0) return w; float3 l = ShipPlace(w); float d = saturate(1 - abs(l.z - _Crush.x) / _Crush.y) * saturate((13 - l.y) / 9); if (d <= 0) return w;
    float fold = sin(l.z * 1.15 + 1.4 * sin(l.y * .55)) * .6 + sin(l.z * 2.7 + l.y * .9) * .4;
    return w + mul(float3(l.x * d * _Crush.z * (.13 + .19 * fold), 0, 0), (float3x3)SHIP_M);
}
// near: 1 at the torn edge, above 1 outside it. bend: how the plate leans, in ship space. bare: paint scraped off.
// kinds: 0 blown in, 1 deck, 2 blown out, 3 seam cut by ice, 4 cut by a bow, 5 only burnt
float Hurt(float3 l, out float burn, out float heat, out float3 bend, out float bare)
{
    float near = 9; burn = 0; heat = 0; bend = 0; bare = 0; if (_Indoors > .5 && InRoom(l)) return 0;
    if (_Break.w > 0)
    {
        float e = Torn(l), h = SHIP_HALF < 0 ? -1 : 1; near = 1 + e / 1.5;
        if (e < 9 && l.y > _Break.z) { float rag = Rough(l * .8) * 1.4; bare = smoothstep(1.5, .35, e + rag * .5); burn = .55 * smoothstep(7, .5, e + rag * 2); bend = float3(sign(l.x) * -.5, -.25, h * .5) * smoothstep(4.5, 0, e) * (1 + Tri(l.y * 1.7 + l.x)); }
    }
    if (_Crush.z > 0)
    {
        float d = saturate(1 - abs(l.z - _Crush.x) / _Crush.y) * saturate((13 - l.y) / 9) * _Crush.z;
        if (d > .02) { bend.z += (cos(l.z * 1.15 + 1.4 * sin(l.y * .55)) * .7 + cos(l.z * 2.7 + l.y * .9) * .6) * d * 1.3; bare = max(bare, smoothstep(.35, .9, d + Rough(l * .6) * .5) * .8); }
    }
    for (int h = 0; h < HOLES; h++)
    {
        float R = _TearPos[h].w; if (R <= 0) continue;
        float3 p = l - _TearPos[h].xyz; float4 D = _TearDir[h]; float kind = D.x;
        if (kind > 2.5 && kind < 3.5)
        {
            if (abs(p.z) > SEAM + 2 || abs(p.y) > 9 || l.x * D.z < abs(_TearPos[h].x) - 7) continue;
            float2 m = Seam(p.z, R, D.y); float up = p.y - m.x, not_yet = (SEAM - 2 * SEAM * D.w) - p.z; if (not_yet > 1) continue;
            float e = max(1 + (abs(up) - m.y) / R, 1 + not_yet); near = min(near, e);
            float streak = Lump(float3(l.y * 5.5, l.z * .16, 3)) * .6 + Lump(float3(l.y * 13, l.z * .3, 9)) * .4;       // long scratches along the side
            bare = max(bare, smoothstep(3.3, 1.9, e + (streak - .52) * 3) * smoothstep(SEAM + 1, SEAM - 9, abs(p.z) + (streak - .5) * 9)); burn = max(burn, .5 * smoothstep(1.35, 1, e)); bend += float3(0, -sign(up), 0) * smoothstep(1.7, 1, e) * .8; continue;
        }
        if (kind > 3.5 && kind < 4.5)
        {
            if (abs(p.z) > R * 3 || p.y > 5 || p.y < -GASH - 3) continue;
            float into = abs(_TearPos[h].x) - l.x * D.z, fy = saturate((p.y + GASH) / GASH), jag = .5 * Tri(p.y * 1.3 + D.y) + .3 * Tri(p.y * 3.1 + D.y * 2), wide = Gash(fy, into, R); if (into > 9) continue;
            float e = 1 + (abs(p.z) - wide - jag * .4) / 2.4; if (wide <= 0) e = 9; e = max(e, 1 + (p.y - 1.6 + jag) * .8); e = max(e, 1 - (p.y + GASH)); near = min(near, e);
            float rag2 = Rough(l * .9); bare = max(bare, smoothstep(2.0, 1.1, e + rag2 * .7)); burn = max(burn, .18 * smoothstep(2, 1, e)); bend += float3(0, 0, -clamp(p.z / max(wide, 1), -1, 1)) * smoothstep(2.4, 1, e) * smoothstep(2.5, .3, p.y) * 1.1; continue;
        }
        if (dot(p, p) > R * R * 12) continue;
        if (kind > 4.5) { if (abs(p.y) > 4) continue; float e = length(p.xz) / (R * Edge(atan2(p.x, p.z), D.y)) + Rough(l * .7) * .8; burn = max(burn, smoothstep(1.7, .8, e)); bare = max(bare, .8 * smoothstep(.9, .5, e)); continue; }
        bool deck = kind > .5 && kind < 1.5; float2 q; float3 toward;
        if (deck) { q = float2(p.z / 1.12, p.x); toward = float3(-q.y, 0, -q.x); if (p.y < -3.4) q *= 1 + (-3.4 - p.y) * .5; q /= 1 + .05 * clamp(p.y, 0, 7) ; if (p.y > 7.5) q += 99; }
        else { q = float2(p.z / 1.3, p.y); toward = float3(0, -q.y, -q.x) * (kind > 1.5 ? -1 : 1); if (l.x * D.z < abs(_TearPos[h].x) - 6) q += 99; }
        float r = length(q), e1 = r / (R * Edge(atan2(q.y, q.x), D.y));
        near = min(near, e1);
        float rag = e1 < 3.4 ? Rough(l * .7) * .9 : 0;
        burn = max(burn, smoothstep(deck ? 3.0 : 2.2, deck ? 1.5 : 1.15, e1 + rag)); heat = max(heat, D.w * smoothstep(1.10, 1.0, e1 + rag * .06)); bare = max(bare, smoothstep(1.42, 1.12, e1 + rag * .24));
        bend += toward / max(r, .1) * smoothstep(1.75, 1.0, e1) * (deck ? .35 : .75);
    }
    return near;
}
half3 FireLight(float3 w, float3 N)
{
    half3 c = 0;
    for (int i = 0; i < 4; i++) { float3 d = _Glows[i].xyz - w; float s = dot(d, d); c += _Glows[i].w / (s + 60) * saturate(dot(N, d) / sqrt(s + .01) * .7 + .3); }
    return c * half3(1, .42, .12) * .7;
}

half3 ShipLight(half3 c, float3 N, float3 w, float3 view, float shine, float open)
{
    if (_Under.x > .5) shine *= .25;
    Light sun = GetMainLight(TransformWorldToShadowCoord(w));
    float lit = lerp(1, sun.shadowAttenuation, 1 - GetMainLightShadowFade(w)) * saturate(dot(N, sun.direction));
    half3 ambient = lerp(unity_AmbientEquator.rgb, N.y > 0 ? unity_AmbientSky.rgb : unity_AmbientGround.rgb, abs(N.y)) * open;
    half3 col = c * (ambient + sun.color * lit);
    float3 H = normalize(sun.direction + view); float g = exp2(2 + 9 * shine), fr = pow(1 - saturate(dot(N, view)), 5);
    col += sun.color * lit * pow(saturate(dot(N, H)), g) * g * .012 * shine;
    half3 sky = GlossyEnvironmentReflection(reflect(-view, N), 1 - shine, 1);
    col += sky * (0.03 + 0.35 * fr) * shine * open;
    if (_Flash > .01) col += c * half3(.62, .74, 1) * _Flash * 1.9 * open * saturate(dot(N, normalize(float3(_FlashDir.x, .7, _FlashDir.z))) * .6 + .4);      // lightning
    #if defined(SHIP_DAMAGED)
    col += c * FireLight(w, N);
    #endif
    return _Under.x > .5 ? Sunk(col, w) : InMist(col, w);
}
#endif
