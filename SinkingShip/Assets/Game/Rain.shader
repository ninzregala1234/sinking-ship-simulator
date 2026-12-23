// Rain worked out on the graphics chip: thousands of streaks in a box that goes along with the camera.
Shader "Sinking Ship/Rain"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+50" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Sea/Storm.hlsl"
            #define BOX 90.0
            float4 _RainMove, _RainWay;      // how far the drops have fallen (wrapped), and how much rain; which way they fall
            struct A { float3 seed : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half a : TEXCOORD1; };
            V vert(A v)
            {
                V o; float3 eye = _WorldSpaceCameraPos, ahead = -UNITY_MATRIX_V[2].xyz, mid = eye + ahead * 38;
                float3 p = v.seed * BOX + _RainMove.xyz; p = mid + (frac((p - mid) / BOX) - .5) * BOX;
                float3 to = p - eye; float d = length(to), pick = frac(v.seed.x * 91.7 + v.seed.z * 37.3);
                float3 wide = normalize(cross(_RainWay.xyz, to)); float w = max(.008, d * .72 / _ScreenParams.y);
                p += wide * w * v.uv.x + _RainWay.xyz * (v.uv.y - .5) * (1.5 + 1.1 * pick);
                float3 edge = abs((p - mid) / BOX) * 2;
                o.a = smoothstep(4, 14, d) * smoothstep(1, .75, max(edge.x, max(edge.y, edge.z))) * lerp(.34, .17, saturate(d / 70)) * step(pick, _RainMove.w);
                o.pos = o.a > 0 ? TransformWorldToHClip(p) : float4(2, 2, 2, 1); o.uv = v.uv; return o;
            }
            half4 frag(V i) : SV_Target { return half4(half3(.70, .77, .83) * (1 + _Flash * .8), i.a * (1 - abs(i.uv.x)) * 1.4 * smoothstep(0, .35, i.uv.y) * smoothstep(1, .8, i.uv.y)); }
            ENDHLSL
        }
    }
}
