Shader "Sinking Ship/People"
{
    // Moves the arms and legs of a whole crowd on the graphics chip. Crowd.cs writes 8 dots a person in _Folk.
    Properties { _First ("First person", Float) = 0 _Kind ("Kind", Float) = 0 _Hip ("Hips", Float) = 0.93 _Look ("Look", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D_FLOAT(_Folk); TEXTURE2D_FLOAT(_Moves); TEXTURE2D(_Look); SAMPLER(sampler_Look);
        CBUFFER_START(UnityPerMaterial)
            float _First, _Kind, _Hip;
        CBUFFER_END
        #include "../Ship/Damage.hlsl"
        struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; float4 bone : TEXCOORD2; float4 weight : TEXCOORD3; };       // k: colour, body part, person
        float4 Dot(int x, int row) { return LOAD_TEXTURE2D_LOD(_Folk, int2(x, row), 0); }
        // turns round the x axis; what hangs down swings forward
        void Swing(inout float3 p, inout float3 n, float a) { float s, c; sincos(a, s, c); p = float3(p.x, p.y * c + p.z * s, p.z * c - p.y * s); n = float3(n.x, n.y * c + n.z * s, n.z * c - n.y * s); }
        void Bones(A v, int row, out float3 p, out float3 n)
        {
            float4 x = 0, y = 0, z = 0; int4 b = (int4)(v.bone * 255 + .5) * 3 + (int)(_Kind * 66 + .5);
            for (int i = 0; i < 4; i++) if (v.weight[i] > .02) { x += v.weight[i] * LOAD_TEXTURE2D_LOD(_Moves, int2(b[i], row), 0); y += v.weight[i] * LOAD_TEXTURE2D_LOD(_Moves, int2(b[i] + 1, row), 0); z += v.weight[i] * LOAD_TEXTURE2D_LOD(_Moves, int2(b[i] + 2, row), 0); }
            float4 q = float4(v.pos.xyz, 1); p = float3(dot(x, q), dot(y, q), dot(z, q)); n = float3(dot(x.xyz, v.n), dot(y.xyz, v.n), dot(z.xyz, v.n));
        }

        void Pose(A v, out float3 p, out float3 n, out float4 tint, out float3 plain)
        {
            int3 k = (int3)(v.k.xyz * 255 + .5); int row = (int)(_First + .5) + k.z, hue = k.x, part = k.y; p = v.pos.xyz; n = v.n;
            float4 a = Dot(0, row), b = Dot(1, row), c = Dot(2, row), coat = Dot(4, row), low = Dot(5, row), hat = Dot(6, row), hair = Dot(7, row); float hip = _Hip;
            bool hide = part == 5 ? coat.w < .5 : (part == 1 || part == 2) && abs(c.w - part) > .5;                    // no lifebelt, or the other hat
            if (hue != 9) { Bones(v, (int)(c.x + .5), p, n); if (c.z > .01) { float3 p2, n2; Bones(v, (int)(c.y + .5), p2, n2); p = lerp(p, p2, c.z); n = lerp(n, n2, c.z); } } else hip = .93;
            if (hide) p = float3(0, hip, 0);
            p.y -= hip; Swing(p, n, -b.x); float s1, c1; sincos(b.y, s1, c1); p.xy = float2(p.x * c1 - p.y * s1, p.y * c1 + p.x * s1); n.xy = float2(n.x * c1 - n.y * s1, n.y * c1 + n.x * s1); p.y += hip + b.w;
            float s2, c2; sincos(a.w, s2, c2); p = float3(p.x * c2 + p.z * s2, p.y, p.z * c2 - p.x * s2) * b.z + a.xyz; n = float3(n.x * c2 + n.z * s2, n.y, n.z * c2 - n.x * s2);
            plain = hue == 0 ? lerp(float3(1, 1, 1), float3(.42, .29, .21), low.w) : hue == 4 ? float3(.2, .18, .17) : float3(1, 1, 1);
            tint = float4(hue == 1 ? coat.rgb : hue == 2 ? low.rgb : hue == 3 ? hat.rgb : hue == 5 ? hair.rgb : hue == 7 ? float3(.80, .74, .60) : float3(.62, .42, .12), hue == 7 || hue == 9 ? 1 : 0);
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _MAIN_LIGHT_SHADOWS_CASCADE      // always on: without it a second set of shaders is made in the middle of the game when nothing in view has a shadow (stop of 1 to 3 s)
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 n : TEXCOORD1; half4 c : TEXCOORD2; half3 plain : TEXCOORD3; float2 uv : TEXCOORD4; };
            V vert(A v) { V o; float4 c; float3 pl; Pose(v, o.world, o.n, c, pl); o.c = c; o.plain = pl; o.uv = v.uv; o.pos = TransformWorldToHClip(o.world); return o; }
            half4 frag(V i) : SV_Target { half4 t = SAMPLE_TEXTURE2D(_Look, sampler_Look, i.uv); half3 c = i.c.w > .5 ? i.c.rgb : lerp(t.rgb * i.plain, t.rgb * 4.67 * i.c.rgb, t.a); float3 n = dot(i.n, i.n) > 1e-4 ? normalize(i.n) : float3(0, 1, 0); return half4(min(ShipLight(c, n, i.world, GetWorldSpaceNormalizeViewDir(i.world), .25, 1), 6), 1); }          // far bodies are so simple that directions can cancel out
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float3 _LightDirection;
            float4 vert(A v) : SV_POSITION
            {
                float3 w, n, pl; float4 c; Pose(v, w, n, c, pl); float4 p = TransformWorldToHClip(ApplyShadowBias(w, n * 0, _LightDirection));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A v) : SV_POSITION { float3 w, n, pl; float4 c; Pose(v, w, n, c, pl); return TransformWorldToHClip(w); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
