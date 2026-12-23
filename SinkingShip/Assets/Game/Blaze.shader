Shader "Sinking Ship/Blaze"
{
    // Fire, smoke and spray in one: hot puffs glow, cool to soot and thin out in ragged shreds. Lit by the sun like a round cloud.
    Properties
    {
        _MainTex ("Clouds, 4 kinds", 2D) = "white" {}
        _Hot ("Heat at the start", Range(0, 1.5)) = 0
        _Cool ("Cools over its life", Float) = 1.4
        _Bright ("Fire brightness", Float) = 5
        _Shred ("Shreds away", Range(0, 1)) = .55
        _Flat ("Even light (spray)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "../Sea/Storm.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial) float _Hot, _Cool, _Bright, _Shred, _Flat; CBUFFER_END
            struct A { float4 pos : POSITION; half4 col : COLOR; float4 uv : TEXCOORD0; };      // uv, age 0 to 1, chance
            struct V { float4 pos : SV_POSITION; half4 col : COLOR; float4 uv : TEXCOORD0; float3 eye : TEXCOORD1; };
            V vert(A v) { V o; float3 w = TransformObjectToWorld(v.pos.xyz); o.eye = TransformWorldToView(w); o.pos = TransformWViewToHClip(o.eye); o.col = v.col; o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy); float age = i.uv.z;
                float2 p = (frac(i.uv.xy * 2) - .5) * 2, n = p * .75 + (t.gb - .5) * 1.7;
                // the puff may be turned, so find which way is up on the screen
                float2 x = ddx(i.uv.xy) * sign(ddx(i.eye.x)), y = ddy(i.uv.xy) * sign(ddy(i.eye.y));
                float3 N = float3(dot(n, x) / max(length(x), 1e-6), dot(n, y) / max(length(y), 1e-6), 0); N.z = sqrt(saturate(1 - dot(N.xy, N.xy)) + .05); N = normalize(N);
                float sun = saturate(dot(N, normalize(mul((float3x3)UNITY_MATRIX_V, _MainLightPosition.xyz))) * .6 + .4); sun = lerp(sun * sun * 1.15, .75, _Flat);
                half3 col = i.col.rgb * (_MainLightColor.rgb * sun * (.55 + .45 * t.r) + lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, N.y * .5 + .5) * .9);
                float heat = saturate(_Hot * (1.05 - age * _Cool) * (.45 + t.r * .95) - (1 - t.a) * (.25 + age * .7));
                half3 fire = lerp(half3(.9, .07, .01), half3(1, .36, .04), smoothstep(.1, .5, heat)); fire = lerp(fire, half3(1, .8, .42), smoothstep(.5, 1, heat));
                col = lerp(col, fire * _Bright * (.12 + heat * heat), smoothstep(.02, .3, heat));
                col = lerp(col, dot(col, half3(.25, .6, .15)) * half3(1.22, 1.40, 1.42), saturate(_GaleTone.w * _Flat * 1.6));      // spray in the grey light of a typhoon
                float cut = age * _Shred, a = smoothstep(cut, cut + .75, t.r); a = a * a * (1.6 - .6 * a) * i.col.a;
                if (_Under.x > .5) { a *= exp(-length(i.eye) * _Under.y * .8) * .75; col *= half3(.30, .50, .54); }
                if (_Mist.x > 0) { float3 way = normalize(mul(transpose((float3x3)UNITY_MATRIX_V), i.eye)); col = lerp(col, MistColour(way), max(MistAt(way, length(i.eye)), MistBank(way)) * _Mist.x); }
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
