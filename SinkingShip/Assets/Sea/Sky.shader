Shader "Sinking Ship/Sky"
{
    // The sky picture, and over it heavy storm clouds that roll in.
    Properties { [NoScaleOffset] _Tex ("Sky", Cube) = "grey" {} [NoScaleOffset] _Noise ("Cloud noise", 2D) = "grey" {} _Exposure ("Brightness", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            #include "Storm.hlsl"
            float4 _Eye, _EyeSun;       // the eye of a typhoon: how far open, where she is in it; where the sun is
            TEXTURECUBE(_Tex); SAMPLER(sampler_Tex); TEXTURE2D(_Noise); SAMPLER(sampler_Noise); float4 _Tex_HDR; float _Exposure;
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.pos = TransformObjectToHClip(v.xyz); o.dir = v.xyz; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir); float3 c = 0; if (_Under.x > .5) return half4(WaterColour(d), 1);
                if (_Storm < .999) c = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(_Tex, sampler_Tex, d, 0), _Tex_HDR) * _Exposure;
                if (_Storm > .001)
                {
                    float2 p = d.xz / (max(d.y, 0) + .16), t = _Time.y * float2(.004, .0065);
                    float a = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p * .055 + t, 0).r, b = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p * .16 + t * 2.2 + a * .12, 0).r, e = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p * .47 - t * 1.5 + b * .1, 0).r;
                    float n = a * .5 + b * .33 + e * .17, body = smoothstep(.28, .74, n), edge = smoothstep(.02, .16, d.y);
                    float3 s = StormSky(d); s *= lerp(1, .38 + 1.35 * body, edge); s += float3(.5, .62, .9) * _Flash * edge * body * body * .35;
                    c = lerp(c, s, smoothstep(0, 1, _Storm));
                }
                if (_Eye.x > .001)                                   // blue sky above, and all round a wall of cloud
                {
                    float2 o = _Eye.yz; float a2 = max(dot(d.xz, d.xz), 1e-4), b2 = dot(o, d.xz), y = 0, T = 0, R = 1;
                    for (int n0 = 0; n0 < 3; n0++) { T = (-b2 + sqrt(max(0, b2 * b2 - a2 * (dot(o, o) - R * R)))) / a2; y = T * d.y * 2.2; R = 1 + saturate(y) * .55; }
                    float2 hit = o + d.xz * T; float an = atan2(hit.y, hit.x) / 6.2831853, mv = _Time.y * .0015;
                    float n1 = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(an * 6 + y * .35 + mv, y * 1.1), 0).r, n2 = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(an * 19 + y * .9 + mv * 2, y * 3.4 + n1 * .15), 0).r, n3 = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, float2(an * 57 + y * 2 + mv * 4, y * 10 + n2 * .2), 0).r;
                    float puff = n1 * .5 + n2 * .32 + n3 * .18, topE = .50 + (n1 - .5) * .42 + (n2 - .5) * .20 + (n3 - .5) * .08, wall = smoothstep(topE + .035, topE - .035, y);
                    float lit = saturate(.55 - .5 * dot(normalize(hit), _EyeSun.xy)), hgt = saturate(y / max(topE, .05));
                    float3 cl = lerp(float3(.17, .205, .235), float3(1.05, .98, .90), saturate((lit * .85 + .12) * (hgt * .9 + .1) * (.35 + 1.25 * smoothstep(.3, .7, puff)))); cl = lerp(float3(.30, .34, .37), cl, smoothstep(0, .20, hgt)); cl += .35 * lit * smoothstep(.12, 0, topE - y);
                    c = lerp(c, lerp(c * 1.05, cl, wall), _Eye.x);
                }
                if (_Mist.x > 0) c = lerp(c, MistColour(d), _Mist.x);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
