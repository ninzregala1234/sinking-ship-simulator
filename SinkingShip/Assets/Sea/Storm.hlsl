// The storm, shared by the sky, the sea and the ship, so they always match. _Storm: 0 fine weather, 1 full storm.
#ifndef SINKING_STORM
#define SINKING_STORM
float4 _GaleTone; float _Storm, _Flash; float4 _FlashDir;     // lightning now, and where it is
float3 StormSky(float3 d)
{
    float h = saturate(d.y); float3 c = lerp(float3(.27, .305, .33), float3(.085, .102, .12), saturate(pow(h, .55) * 1.25));
    c = lerp(c, c * _GaleTone.rgb, _GaleTone.w);        // the greener light of a typhoon
    float near = saturate(dot(normalize(float3(d.x, .25, d.z)), normalize(float3(_FlashDir.x, .25, _FlashDir.z)))); near *= near; near *= near;
    return c + float3(.62, .74, 1) * _Flash * (.10 + 1.1 * near * near) * (1.1 - h * .6);
}
// The fog of the main menu. _Mist: how thick (0 in play), how far you can see, thick everywhere (behind the credits), drift.
float4 _Mist;
float MistDot(float2 p) { p = frac(p * float2(.1031, .1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.y * 17.3); }
float MistLump(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(MistDot(i), MistDot(i + float2(1, 0)), f.x), lerp(MistDot(i + float2(0, 1)), MistDot(i + 1), f.x), f.y); }
float MistCloud(float2 p) { return MistLump(p) * .62 + MistLump(p * 2.7 + 9) * .38; }
float3 MistColour(float3 d)
{
    float2 p = d.xz / (abs(d.y) + .22); float n = MistCloud(p * float2(.9, .9) + _Mist.w * .35);
    return lerp(float3(.54, .605, .585), float3(.47, .535, .52), saturate(d.y * 2.2)) * (.90 + .20 * n);
}
// A thick bank on the left of the screen, where the words are.
float MistBank(float3 d)
{
    float3 v = mul((float3x3)UNITY_MATRIX_V, d); float x = v.x / max(-v.z, .05) * UNITY_MATRIX_P._m00, wide = abs(UNITY_MATRIX_P._m11 / UNITY_MATRIX_P._m00);
    return 1 - smoothstep(.10, 1.02, (x + 1) * .5 * wide);
}
float MistAt(float3 d, float far)
{
    float t = far / _Mist.y, f = 1 - exp(-t * t); return f;
}
float3 InMist(float3 c, float3 w)
{
    if (_Mist.x <= 0) return c; float3 to = w - _WorldSpaceCameraPos; float far = length(to); float3 d = to / max(far, .01);
    float f = MistAt(d, far), n = MistCloud(w.xz * float2(.011, .017) + w.y * .02 + _Mist.w * float2(1, .4)); f = saturate(f + (n - .42) * .75 * saturate(far / _Mist.y * 1.6) * (1 - f));
    f = 1 - (1 - f) * (1 - MistBank(d)); return lerp(c, MistColour(d), max(f, _Mist.z) * _Mist.x);
}
// Lit windows shine through it a little further than the steel does.
float3 MistLamps(float lamp, float3 w)
{
    if (_Mist.x <= 0) return 0; float3 to = w - _WorldSpaceCameraPos; float far = length(to); float3 d = to / max(far, .01);
    return float3(1.5, .72, .22) * lamp * _Mist.x * (1 - max(MistBank(d) * .8, _Mist.z)) * (1 - .45 * MistAt(d, far));
}
// Under water. _Under: 1 when the eye is below the sea, how thick the water is, height of the eye.
float4 _Under;
float3 WaterColour(float3 d) { float u = saturate(d.y * .5 + .5); return lerp(float3(.010, .062, .095), float3(.06, .33, .40), u * u * u) * (.62 + .38 * exp(_Under.z / 170)); }
float3 Sunk(float3 c, float3 w)
{
    float3 to = w - _WorldSpaceCameraPos; float far = length(to), f = far * _Under.y;
    c *= lerp(float3(.42, .84, .92), 1, exp(min(w.y, 0) / 26)) * (1.0 + .4 * exp(min(w.y, 0) / 170));
    return lerp(WaterColour(to / max(far, .01)), c, exp(-f * (.35 + .65 * saturate(f))));
}
#endif
