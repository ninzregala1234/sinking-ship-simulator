Shader "Sinking Ship/Seabed"
{
    // Sand and mud with ripples, stones and dark patches, drawn with sums.
    Properties { _Tone ("Colour", Color) = (.62, .55, .42, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _MAIN_LIGHT_SHADOWS_CASCADE      // always on: without it a second set of shaders is made in the middle of the game when nothing in view has a shadow (stop of 1 to 3 s)
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tone;
            CBUFFER_END
            #include "../Ship/Damage.hlsl"
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(float4 v : POSITION, float3 n : NORMAL) { V o; o.world = TransformObjectToWorld(v.xyz); o.pos = TransformWorldToHClip(o.world); o.n = n; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 w = i.world; float far = distance(w, _WorldSpaceCameraPos), close = saturate(1.3 - far / 130);
                float a = Lump(float3(w.xz * .035, 2)), b = Lump(float3(w.xz * .21, 7)), c = Lump(float3(w.xz * 1.1, 4));
                float wave = w.x * .9 + w.z * .35 + b * 5 + a * 9, rip = cos(wave) * .16 * close;
                float stone = smoothstep(.74, .80, Lump(float3(w.xz * .42, 13))) * smoothstep(.4, .6, a);
                float3 N = normalize(i.n + float3(rip * .9 + (c - .5) * .5 * close, 0, rip * .35 + (b - .5) * .35)); half3 col = _Tone.rgb * (.62 + .5 * a) * (.85 + .3 * b) * (.92 + .16 * c); col *= 1 - .18 * saturate(-sin(wave)) * close;
                col = lerp(col, half3(.13, .13, .12) * (.6 + c), stone);
                return half4(ShipLight(col, N, w, normalize(_WorldSpaceCameraPos - w), .05, 1), 1);
            }
            ENDHLSL
        }
    }
}