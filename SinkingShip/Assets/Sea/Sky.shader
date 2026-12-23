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
                if (_Mist.x > 0) c = lerp(c, MistColour(d), _Mist.x);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
