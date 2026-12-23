// Scenery built in code: vertex colour, optional ground pattern, emission from the colour's alpha.
Shader "Padel/Prop"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) _Pattern ("0 plain 1 planks 2 tiles 3 sand 4 concrete", Float) = 0 _Gloss ("Gloss", Range(0,1)) = .2 _Glow ("Emission", Float) = 4 _Sway ("Wind", Float) = 0 [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Color; float _Pattern, _Gloss, _Glow, _Sway;
        CBUFFER_END
        float3 Wind(float3 w, float k) { float t = _Time.y; w.x += sin(t * 1.3 + w.z * .35 + w.y * .2) * _Sway * k; w.z += cos(t * 1.1 + w.x * .3) * _Sway * k * .6; w.y += sin(t * 2.1 + w.x) * _Sway * k * .25; return w; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; }; struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; half fog : TEXCOORD2; };
            V Vert(A i) { V o; o.ws = Wind(TransformObjectToWorld(i.p.xyz), i.uv.y); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.fog = ComputeFogFactor(o.cs.z); return o; }
            float H(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + 1), f.x), f.y); }
            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.ws); if (!front) n = -n; half3 col = i.c.rgb * _Color.rgb; half gloss = _Gloss; float2 p = i.ws.xz; half up = step(.7, n.y);
                if (_Pattern > 3.5) { float m = N(p * .5) * .5 + N(p * 2.1) * .3 + N(p * 9) * .2; col *= .82 + .36 * m; gloss *= .4 + m; }
                else if (_Pattern > 2.5) { float m = N(p * .35) * .5 + N(p * 1.7) * .3 + N(p * 40) * .25; col *= .82 + .34 * m; n = normalize(n + float3(N(p * 5) - .5, 0, N(p * 5 + 9) - .5) * .35); }
                else if (_Pattern > 1.5) { float2 q = p / 1.2, f = frac(q), w = fwidth(q); float2 e = smoothstep(.012, .012 + w, f) * (1 - smoothstep(.988 - w, .988, f)); col *= lerp(1, (.86 + .22 * H(floor(q))) * lerp(.55, 1, e.x * e.y), up) * (.9 + .2 * N(p * 1.3)); }
                else if (_Pattern > .5) { float2 q = float2(p.x / .14, p.y / 2.4 + H(float2(floor(p.x / .14), 3)) * 7), f = frac(q), w = fwidth(q); float e = smoothstep(.05, .05 + w.x, f.x) * smoothstep(.01, .01 + w.y, f.y); col *= lerp(1, (.75 + .4 * H(floor(q))) * (.88 + .24 * N(float2(p.x * 60, p.y * 2.5))) * lerp(.4, 1, lerp(e, .9, saturate(w.x * 1.5))), up); }
                float2 suv = GetNormalizedScreenSpaceUV(i.cs); AmbientOcclusionFactor so = GetScreenSpaceAmbientOcclusion(suv); half shin = exp2(3 + gloss * 7); half3 c = 0; Light m = GetMainLight(TransformWorldToShadowCoord(i.ws));
                #define LIT(l, at) { half3 lc = l.color * (at); c += col * lc * saturate(dot(n, l.direction)); half3 h = SafeNormalize(l.direction + v); c += lc * gloss * gloss * pow(saturate(dot(n, h)), shin) * (shin + 8) * .02 * saturate(dot(n, l.direction)); }
                LIT(m, m.shadowAttenuation * so.directAmbientOcclusion)
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalizedScreenSpaceUV = suv; uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint k = 0; k < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); k++) { Light l = GetAdditionalLight(k, i.ws, half4(1, 1, 1, 1)); LIT(l, l.distanceAttenuation) }
                #endif
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)); LIT(l, l.distanceAttenuation)
                LIGHT_LOOP_END
            #endif
                c += SampleSH(n) * col * so.indirectAmbientOcclusion; half f = (.03 + .5 * Pow4(1 - saturate(dot(n, v)))) * gloss; if (gloss > .05) c += GlossyEnvironmentReflection(reflect(-v, n), i.ws, 1 - gloss * .85, 1, suv, true) * f;
                c = MixFog(c, i.fog); c += i.c.rgb * (1 - i.c.a) * _Glow; return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            float4 Vert(A i) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(Wind(TransformObjectToWorld(i.p.xyz), i.uv.y), TransformObjectToWorldNormal(i.n), _LightDirection))); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" } Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; };
            V Vert(A i) { V o; o.cs = TransformWorldToHClip(Wind(TransformObjectToWorld(i.p.xyz), i.uv.y)); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 Frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            float4 Vert(A i) : SV_POSITION { return TransformWorldToHClip(Wind(TransformObjectToWorld(i.p.xyz), i.uv.y)); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
