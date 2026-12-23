Shader "Sinking Ship/Indoor water"
{
    // The sea inside the ship: dark, moving, with the light of the lamps on it. You see the floor through it where you look down.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _WaveTime, _Lantern, _RoomFar;
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.world = TransformObjectToWorld(v.xyz); o.pos = TransformWorldToHClip(o.world); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 to = _WorldSpaceCameraPos - i.world; float far = length(to); float3 view = to / far; float2 p = i.world.xz; float t = _WaveTime, calm = 1 / (1 + far * .12);
                float2 r = float2(sin(p.x * 2.1 + t * 1.7 + sin(p.y * 1.3 + t)) + .6 * sin(p.x * 5.3 - p.y * 3.1 + t * 2.9), sin(p.y * 2.4 - t * 1.5 + sin(p.x * 1.7 - t * .8)) + .6 * sin(p.y * 4.7 + p.x * 3.7 - t * 2.6)) * .075 * calm;
                float3 N = normalize(float3(r.x, 1, r.y)), R = reflect(-view, N); float fr = .04 + .96 * pow(1 - saturate(dot(N, view)), 4), lamps = 1 - _Lantern;
                half3 above = lerp(half3(.10, .085, .065), half3(.62, .50, .34), smoothstep(.15, .95, R.y + r.x * 2)) * (.12 + .88 * lamps) + half3(1, .8, .5) * _Lantern * .5 * pow(saturate(dot(N, view)), 40);
                half3 body = half3(.012, .055, .058) * (.25 + .75 * lamps + _Lantern * .8 / (1 + far * far * .1)); half3 col = lerp(body, above, fr); float foam = smoothstep(1.25, 1.6, sin(p.x * 3.3 + t) + sin(p.y * 2.9 - t * 1.3) * .8); col += foam * .035 * lamps;
                if (_RoomFar > 0) col *= saturate((_RoomFar - far) / 16);
                return half4(col, lerp(.74, .97, saturate(fr * 2 + far * .04)));
            }
            ENDHLSL
        }
    }
}
