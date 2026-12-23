Shader "Sinking Ship/Ice"
{
    // Iceberg: snow on top, blue deep in the cracks, wet and green-blue at the water.
    Properties { [NoScaleOffset] _Noise ("Noise", 2D) = "grey" {} _Size ("Noise size", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Assets/Sea/Storm.hlsl"
        TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
        CBUFFER_START(UnityPerMaterial) float _Size; CBUFFER_END
        struct A { float4 pos : POSITION; float3 n : NORMAL; };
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
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 n : TEXCOORD1; float3 l : TEXCOORD2; float3 ln : TEXCOORD3; };
            V vert(A v) { V o; o.world = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.world); o.n = TransformObjectToWorldNormal(v.n); o.l = v.pos.xyz; o.ln = v.n; return o; }
            float Tri3(float3 p, float3 w) { return SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p.zy).r * w.x + SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p.xz).r * w.y + SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p.xy).r * w.z; }
            half4 frag(V i) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.world), N = normalize(i.n), w = abs(normalize(i.ln)); w = w * w * w; w /= w.x + w.y + w.z; float3 p = i.l * _Size;
                float big = Tri3(p * .013, w), mid = Tri3(p * .05 + 3.1, w), fine = Tri3(p * float3(.21, .5, .21), w);
                float3 flat_ = normalize(cross(ddy(i.world), ddx(i.world))); flat_ *= dot(flat_, N) < 0 ? -1 : 1; float near = saturate(1.4 - distance(i.world, _WorldSpaceCameraPos) / 500);
                N = normalize(lerp(N, flat_, .55) + float3(mid - .5, (fine - .5) * .6, big - .5) * .5 * near);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world)); float shade = lerp(1, sun.shadowAttenuation, 1 - GetMainLightShadowFade(i.world));
                float vein = smoothstep(.035, .0, abs(mid - .5 + (fine - .5) * .08)) * smoothstep(.48, .62, big), band = smoothstep(.075, .0, abs(frac(p.y * .021 + p.z * .008 + big * .22) - .5)) * smoothstep(.40, .55, mid);
                float snow = smoothstep(.55, .86, N.y + (mid - .5) * .7), under = saturate(-N.y * 1.3 + .15), blue = saturate(vein * .75 + band * .6 + under * .5);
                half3 c = lerp(half3(.66, .74, .79), half3(.80, .85, .87), saturate(big * 1.2 - .1 + (fine - .5) * .6)); c = lerp(c, half3(.26, .50, .64), blue * .8); c = lerp(c, half3(.92, .94, .95), snow);
                c *= lerp(half3(1, 1, 1), half3(.93, .90, .85), smoothstep(.62, .8, big) * .6);                     // a little old dirt
                float wet = smoothstep(3.6, .6, i.world.y + (mid - .5) * 3); c = lerp(c, half3(.22, .40, .47), wet * .75);
                float d = dot(N, sun.direction), wrap = saturate(d * .6 + .4); half3 amb = lerp(unity_AmbientEquator.rgb, N.y > 0 ? unity_AmbientSky.rgb : unity_AmbientGround.rgb, abs(N.y));
                half3 col = c * (amb * .92 + sun.color * saturate(d) * shade * .72) + half3(.03, .10, .14) * sun.color * wrap * (1 - snow) * .22; float crack = blue;      // light soaking through
                float3 H = normalize(sun.direction + view); float shine = lerp(.35, .85, max(wet, crack * .6)) * (1 - snow * .7), gl = lerp(30, 160, shine);
                col += sun.color * pow(saturate(dot(N, H)), gl) * gl * .010 * shade * shine;
                col += GlossyEnvironmentReflection(reflect(-view, N), .35, 1) * (.03 + .4 * pow(1 - saturate(dot(N, view)), 4)) * shine;
                float3 far_ = normalize(float3(-view.x, .03, -view.z)); half3 air = lerp(GlossyEnvironmentReflection(far_, .42, 1) * 1.05, StormSky(far_), _Storm); col = lerp(col, air, 1 - exp(-pow(distance(i.world, _WorldSpaceCameraPos) / lerp(3000, 1100, _Storm), 1.6)));      // far ice fades into the air
                return half4(col, 1);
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
            float3 _LightDirection;
            float4 vert(A v) : SV_POSITION
            {
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.pos.xyz), TransformObjectToWorldNormal(v.n), _LightDirection));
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
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A v) : SV_POSITION { return TransformObjectToHClip(v.pos.xyz); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
