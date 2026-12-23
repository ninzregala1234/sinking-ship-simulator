Shader "Sinking Ship/Wound"
{
    // Bent steel and broken decks inside a hole. Colours, darkness and glow come with the mesh.
    Properties
    {
        _BaseMap ("Paint", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1,1,1,1)
        _Smoothness ("Shine", Range(0,1)) = 0.3
        _Half ("1 front part, -1 back part", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half _Smoothness; half _Half;
        CBUFFER_END
        #define SHIP_HALF _Half
        #include "Damage.hlsl"
        #include "Age.hlsl"
        struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 col : COLOR; };
        struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 col : COLOR; };
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _MAIN_LIGHT_SHADOWS_CASCADE      // always on: without it a second set of shaders is made in the middle of the game when nothing in view has a shadow (stop of 1 to 3 s)
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ SHIP_DAMAGED
            V vert(A v)
            {
                V o; o.world = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.world);
                o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; o.col = v.col; return o;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.world); float3 N = normalize(i.n) * (front ? 1 : -1);
                float3 l = ShipPlace(i.world); float r1 = Rough(l * 1.3), r2 = Rough(l * 3.7 + 3);
                half3 c = i.col.rgb * (.82 + .3 * r1 + .22 * r2); c = lerp(c, c * half3(.42, .3, .24), saturate(r1 * .9 + r2 * .5) * (i.uv.y > 1.5 ? .5 : 1));      // soot and rust, uneven
                half3 glow = (i.uv.y > 1.5 ? half3(1, .60, .27) : half3(1, .22, .03)) * i.col.a * i.uv.y * saturate(.35 + r2 * 1.6);
                N = normalize(N + mul(float3(r2, r1, -r2) * .14, (float3x3)SHIP_M));
                float shine = .22; Aged(l, mul((float3x3)SHIP_M, N), c, shine, N);
                return half4(ShipLight(c * _BaseColor.rgb, N, i.world, view, shine, i.uv.x) * lerp(.55, 1, i.uv.x) + glow * _BaseColor.a, 1);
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
            #pragma multi_compile_fragment _ SHIP_DAMAGED
            float3 _LightDirection; struct S { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            S vert(A v)
            {
                float3 w = TransformObjectToWorld(v.pos.xyz); float4 p = TransformWorldToHClip(ApplyShadowBias(w, TransformObjectToWorldNormal(v.n) * 0, _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                S o; o.pos = p; o.world = w; return o;
            }
            half4 frag(S i) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ SHIP_DAMAGED
            struct S { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            S vert(A v) { S o; o.world = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.world); return o; }
            half4 frag(S i) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
