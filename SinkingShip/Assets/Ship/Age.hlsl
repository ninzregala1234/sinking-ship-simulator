// A ship that lay on the seabed for years: rust, moss, silt and barnacles. Used by salvage only; _Age 0 costs nothing.
// The unevenness comes from one small 3D picture that Salvage.cs makes: three kinds of noise, and in alpha how far the nearest barnacle is.
#ifndef SHIP_AGE
#define SHIP_AGE
float _Age; float4 _Old;      // how old, 0 to 1. While she is restored (_Old.y is 1) everything in front of _Old.x is new
Texture3D<float4> _AgeNoise; SamplerState sampler_AgeNoise;
float4 Old(float3 p) { float3 i = floor(p), f = p - i; f = f * f * (3 - 2 * f); return _AgeNoise.Sample(sampler_AgeNoise, (i + f + .5) / 64); }
void Aged(float3 l, float3 n, inout half3 c, inout float shine, inout float3 N)
{
    if (_Age <= .001) return; float a = _Age;
    if (_Old.y > .5)
    {
        float2 w = Old(l * .5 + 21).rg; float e = l.z + (w.x - .5) * 7, new_ = smoothstep(_Old.x - 1, _Old.x + 1, e), prime = smoothstep(_Old.x + _Old.z + 1, _Old.x + _Old.z - 1, e + (w.y - .5) * 4) * new_;
        if (abs(n.y) < .8) c = lerp(c, half3(.33, .075, .04) * (.85 + .3 * w.y), prime * .94);          // red primer on the new steel, before the paint
        a *= 1 - new_; if (a <= .001) return;
    }
    float4 far = Old(l * .11 + 5), wide = Old(l * .26 + 13), mid4 = Old(l * .62 + 7), near = Old(l * 1.9 + 3), shell = _AgeNoise.Sample(sampler_AgeNoise, l * 2.6 / 16);
    float run = Old(float3(l.x * .9, l.y * .035, l.z * .9) + 11).r * .6 + Old(float3(l.x * 2.7, l.y * .08, l.z * 2.7) + 4).g * .4, big = far.r, mid = mid4.r, fine = near.r;
    half3 rust = lerp(half3(.085, .036, .020), half3(.18, .070, .030), saturate(mid * 1.6 - .2)); rust = lerp(rust, half3(.42, .155, .040), saturate(run * 2.8 - 1.25)) * (.82 + .36 * fine);
    c = lerp(c, lerp(c * .5 + half3(.045, .04, .03), rust, saturate((big * .5 + mid * .25 + run * .5 - .40) * 4 + .25)), a);
    float moss = saturate((far.g * .55 + mid * .15 + mid4.g * .3 + n.y * .20 - .53) * 6); c = lerp(c, half3(.050, .095, .022) * (.65 + .7 * fine), moss * .88 * a);
    float silt = saturate(n.y * 2 - .9) * saturate(wide.r * 2.4 - .7); c = lerp(c, half3(.21, .175, .11) * (.7 + .6 * fine), silt * .8 * a);
    float grown = saturate((wide.g * .7 + fine * .3 - .60) * 5) * saturate(mid * 3 - .9); c = lerp(c, half3(.36, .335, .27) * (.6 + .8 * saturate(.75 - shell.a)), grown * smoothstep(.60, .30, shell.a) * .85 * a);
    N = normalize(N + (near.gbr - .5) * .5 * a); shine = lerp(shine, .08, a);
}
#endif
