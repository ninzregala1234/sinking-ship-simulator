Shader "Sinking Ship/Dock water"
{
    // The water that rises in the dry dock. Small ripples, the sky on it, green and murky below.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float _WaveTime;
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            V vert(float4 v : POSITION) { V o; o.world = TransformObjectToWorld(v.xyz); o.pos = TransformWorldToHClip(o.world); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 to = _WorldSpaceCameraPos - i.world; float far = length(to); float3 view = to / far; float2 p = i.world.xz * .55; float t = _WaveTime * 1.6, calm = 1 / (1 + far * .012);
                float2 r = float2(sin(p.x * 2.1 + t * 1.7 + sin(p.y * 1.3 + t)) + .6 * sin(p.x * 5.3 - p.y * 3.1 + t * 2.9), sin(p.y * 2.4 - t * 1.5 + sin(p.x * 1.7 - t * .8)) + .6 * sin(p.y * 4.7 + p.x * 3.7 - t * 2.6)) * .07 * calm;
                float3 N = normalize(float3(r.x, 1, r.y)); float fr = .03 + .97 * pow(1 - saturate(dot(N, view)), 5); Light sun = GetMainLight();
                half3 sky = GlossyEnvironmentReflection(reflect(-view, N), .15, 1), body = half3(.010, .055, .062) * (.4 + sun.color * saturate(sun.direction.y)); half3 col = lerp(body, sky, fr) + sun.color * pow(saturate(dot(N, normalize(view + sun.direction))), 260) * .8;
               
                return half4(col, lerp(.80, 1, saturate(fr * 2)));
            }
            ENDHLSL
        }
    }
}
