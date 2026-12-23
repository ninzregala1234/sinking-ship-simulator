// One giant wave on top of the normal sea (rogue wave, tsunami), and the wind of a typhoon. The same sums as in Waves.cs.
#ifndef SINKING_ROLL
#define SINKING_ROLL
float4 _Roll;   // way it goes (x, z), where the crest is, on
float4 _RollB;  // height, length of the front, length of the back, trough before it
float4 _RollC;  // how far the crest leans over, half its width (0: endless), foam, level of the sea ahead of it
float4 _RollD;  // middle of its width
float4 _Gale;   // way of the wind (x, z), strength 0..1
void RollShape(float2 p, out float s, out float t, out float g)
{
    float2 d = _Roll.xy; s = dot(p, d) - _Roll.z; t = dot(p, float2(-d.y, d.x)) - _RollD.x;
    s += sin(t * .011) * 14 + sin(t * .029 + 1) * 6 + sin(t * .071 + 2) * 2.2; float x = s > 0 ? s / _RollB.y : -s / _RollB.z; g = exp(-pow(max(x, 1e-4), 1.55));
}
float RollSide(float t) { return _RollC.y > 0 ? exp(-pow(max(abs(t) / _RollC.y, 1e-4), 2.4)) : 1; }
float3 RollAt(float2 p)
{
    if (_Roll.w < .5) return 0; float s, t, g; RollShape(p, s, t, g);
    float side = RollSide(t), H = _RollB.x * side * (1 + .10 * sin(t * .019 + 2) + .05 * sin(t * .063));
    float k = (s - _RollB.y * 2.7) / (_RollB.y * 1.4), y = H * g - _RollB.w * side * exp(-k * k) + _RollC.w * smoothstep(0, _RollB.y * 2.2, s);
    float c = g * g; c *= c; return float3(_Roll.x * _RollC.x * c * side, y, _Roll.y * _RollC.x * c * side);
}
#endif
