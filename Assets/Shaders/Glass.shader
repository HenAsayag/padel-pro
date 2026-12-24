// Court glass: clear in the middle, mirror-like at a flat angle, with a green body, dust, wipe marks and faint ball prints.
Shader "Padel/Glass"
{
    Properties { _Tint ("Body colour", Color) = (.030,.062,.056,1) _Body ("Body", Range(0,1)) = .07 _Dirt ("Dust", Range(0,1)) = .34 _Mirror ("Reflection", Range(0,3)) = 1.15 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Precise.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint; half _Body, _Dirt, _Mirror;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; }; struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half fog : TEXCOORD2; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.fog = ComputeFogFactor(o.cs.z); return o; }
            float H(float2 p) { float3 q = frac(p.xyx * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + 1), f.x), f.y); }
            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.ws); float2 p = float2(abs(n.x) > .5 ? i.ws.z : i.ws.x, i.ws.y); float2 suv = GetNormalizedScreenSpaceUV(i.cs);
                // tempered glass is never perfectly flat
                float3 up = float3(0, 1, 0), side = normalize(cross(up, n) + 1e-4); float2 bow = float2(N(p * .9 + 3) - .5, N(p * .7 + 11) - .5) * .012; float3 nb = normalize(n + side * bow.x + up * bow.y); half nv = saturate(dot(nb, v)), f = min(_Mirror * (.075 + .925 * Pow4(1 - nv) * (1 - nv)), .55);
                // dust: more near the floor, wiped in arcs; prints where balls hit
                float px = max(length(ddx(p)), length(ddy(p))); half wipe = N(float2(length(p - float2(floor(p.x / 2) * 2 + 1, -.6)) * 9, 3)) * .5 + .5; half dust = (.25 + .75 * exp(-p.y * 1.7)) * (.45 + .55 * N(p * 2.3)) * wipe + .25 * N(p * 160) * saturate(1.3 - px * 120);
                float2 c = floor(p * 1.4), o = p * 1.4 - c - .5 - (float2(H(c), H(c + 9.7)) - .5) * .55; half mark = step(.62, H(c + 4.1)) * smoothstep(.052, .036, length(o)) * (.4 + .6 * N(p * 70)) * saturate(1.6 - p.y * .4) * .55; dust = saturate(dust * .55 + mark) * _Dirt;
                half3 lit = SampleSH(n) * .5 + SampleSH(-n) * .5; half3 spec = 0; Light m = GetMainLight(TransformWorldToShadowCoord(i.ws));
                #define ONE(l, at) { half3 lc = l.color * (at); lit += min(lc, 2.2) * (.16 * abs(dot(n, l.direction)) + .22 * pow(saturate(dot(-l.direction, v)), 8)); half nh = saturate(dot(nb, SafeNormalize(l.direction + v))); spec += lc * f * (pow(nh, 1800) * 40 + pow(nh, 90) * .5 * dust); }
                ONE(m, m.shadowAttenuation)
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalizedScreenSpaceUV = suv; uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint k = 0; k < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); k++) { Light l = GetAdditionalLight(k, i.ws, half4(1, 1, 1, 1)); ONE(l, l.distanceAttenuation) }
                #endif
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)); ONE(l, l.distanceAttenuation)
                LIGHT_LOOP_END
            #endif
                half3 env = GlossyEnvironmentReflection(reflect(-v, nb), i.ws, .06, 1, suv, true); half a = saturate(f + dust * .16 + _Body / max(nv, .25) * .5); half3 col = env * f + min(spec, 12) + lit * (dust * .16 * half3(.92, .95, 1) + _Tint.rgb * _Body * 2);
                col = lerp(unity_FogColor.rgb * a, col, saturate(ComputeFogIntensity(i.fog))); return half4(col, a);
            }
            ENDHLSL
        }
    }
}
