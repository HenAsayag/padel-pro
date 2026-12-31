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
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Precise.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; }; struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; half fog : TEXCOORD2; half3 sh : TEXCOORD3; };
            V Vert(A i) { V o; o.ws = Wind(TransformObjectToWorld(i.p.xyz), i.uv.y); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.fog = ComputeFogFactor(o.cs.z); o.sh = SampleSH(o.n); return o; }
            float H(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + 1), f.x), f.y); }
            half4 _PadelRim, _PadelRimCol;
            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.ws); if (!front) n = -n; half3 col = i.c.rgb * _Color.rgb; half gloss = _Gloss; float2 p = i.ws.xz; half up = step(.7, n.y), foot = i.ws.y < -.3 ? 1 : lerp(1, lerp(.50, 1, smoothstep(-.05, .85, i.ws.y)), 1 - abs(n.y));      // no light gets into the corner between a thing and the floor
            #if defined(SHADER_API_MOBILE) || defined(SHADER_API_GLES3)
                if (_Pattern > 3.5) { float m = N(p * .5) * .5 + N(p * 2.1) * .3 + N(p * 9) * .2; col *= .82 + .36 * m; gloss *= .4 + m; }
                else if (_Pattern > 2.5) { float m = N(p * .35) * .5 + N(p * 1.7) * .3 + N(p * 40) * .25; col *= .82 + .34 * m; n = normalize(n + float3(N(p * 5) - .5, 0, N(p * 5 + 9) - .5) * .35); }
                else if (_Pattern > 1.5) { float2 q = p / 1.2, f = frac(q), w = fwidth(q); float2 e = smoothstep(.012, .012 + w, f) * (1 - smoothstep(.988 - w, .988, f)); col *= lerp(1, (.86 + .22 * H(floor(q))) * lerp(.55, 1, e.x * e.y), up) * (.9 + .2 * N(p * 1.3)); }
                else if (_Pattern > .5) { float2 q = float2(p.x / .14, p.y / 2.4 + H(float2(floor(p.x / .14), 3)) * 7), f = frac(q), w = fwidth(q); float e = smoothstep(.05, .05 + w.x, f.x) * smoothstep(.01, .01 + w.y, f.y); col *= lerp(1, (.75 + .4 * H(floor(q))) * (.88 + .24 * N(float2(p.x * 60, p.y * 2.5))) * lerp(.4, 1, lerp(e, .9, saturate(w.x * 1.5))), up); }
            #else
                {   // computers: every pattern also has height, so the light shows boards, joints, plaster and ripples
                    float3 an = abs(n); float2 q0 = an.y > .7 ? i.ws.xz : an.x > an.z ? i.ws.zy : i.ws.xy; float3 T = an.y > .7 ? float3(1, 0, 0) : an.x > an.z ? float3(0, 0, 1) : float3(1, 0, 0), B = an.y > .7 ? float3(0, 0, 1) : float3(0, 1, 0); float px = max(length(ddx(q0)), length(ddy(q0))) + 1e-5; float2 sl = 0;
                    if (_Pattern > 4.5)
                    {   // hall floor: poured resin, slightly clouded, with a painted frame around the court
                        float m = N(q0 * .35) * .6 + N(q0 * 1.9) * .4; col *= .90 + .20 * m; gloss *= .80 + .26 * N(q0 * .8 + 7); float2 a = abs(p); float d = max(a.x - 5, a.y - 10), aa = px * 1.3; half l1 = 1 - smoothstep(.05, .05 + aa, abs(d - 1.3)), l2 = 1 - smoothstep(.015, .015 + aa, abs(d - 1.48)); col = lerp(col, half3(.55, .66, .05), l1 * .85); col = lerp(col, half3(.06, .30, .62), l2 * .8); sl = float2(N(q0 * 2.3) - .5, N(q0 * 2.3 + 5) - .5) * .012;
                    }
                    else if (_Pattern > 3.5)
                    {
                        float m = N(q0 * .5) * .45 + N(q0 * 2.1) * .3 + N(q0 * 9) * .25, near = saturate(1.4 - px * 60); col *= .80 + .40 * m; gloss *= .4 + m; float e = .012, h = N(q0 * 42) + .5 * N(q0 * 97); sl = float2(h - N((q0 + float2(e, 0)) * 42) - .5 * N((q0 + float2(e, 0)) * 97), h - N((q0 + float2(0, e)) * 42) - .5 * N((q0 + float2(0, e)) * 97)) * .30 * near; float pit = smoothstep(.80, .92, N(q0 * 31 + 5)) * near; col *= 1 - pit * .45;
                    }
                    else if (_Pattern > 2.5)
                    {   // sand: wind ripples, footprints, coarse grains
                        float m = N(p * .35) * .5 + N(p * 1.7) * .3 + N(p * 40) * .25 * saturate(1.5 - px * 20); col *= .82 + .34 * m; float2 w = p + float2(N(p * .8), N(p * .8 + 5)) * 1.3; float fade = saturate(1.5 - px * 14); float ph = w.x * 21 + w.y * 9; sl = float2(cos(ph), cos(ph) * .43) * .14 * fade * N(p * .5 + 2); col *= 1 + sin(ph) * .05 * fade;
                        float2 c = floor(p * 1.5), o = p * 1.5 - c - .3 - .4 * float2(H(c), H(c + 7)); float a = H(c + 3) * 6.28; o = float2(o.x * cos(a) + o.y * sin(a), o.y * cos(a) - o.x * sin(a)) * float2(4.6, 9.5); float l = length(o), foot = step(.45, H(c + 11)) * smoothstep(1.15, .7, l); sl += o / (l + .1) * foot * smoothstep(.2, .9, l) * .5 * fade; col *= 1 - foot * .16 * fade; float gr = H(floor(p * 900)); col *= 1 + (gr - .5) * .35 * saturate(1.5 - px * 1100); sl += (float2(N(p * 5), N(p * 5 + 9)) - .5) * .35;
                    }
                    else if (_Pattern > 1.5) { float2 q = p / 1.2, f = frac(q), w = fwidth(q); float2 e = smoothstep(.012, .012 + w, f) * (1 - smoothstep(.988 - w, .988, f)); col *= lerp(1, (.86 + .22 * H(floor(q))) * lerp(.55, 1, e.x * e.y), up) * (.9 + .2 * N(p * 1.3)); }
                    else if (_Pattern > .5 && up > .5)
                    {   // boards 14 cm wide: rounded edges, grain, knots, screws, worn varnish
                        float2 q = float2(p.x / .14, p.y / 2.4 + H(float2(floor(p.x / .14), 3)) * 7), f = frac(q), id = floor(q); float w = px / .14, far = saturate(w * 1.5 - .3); float rnd = H(id), rn2 = H(id + 31);
                        float2 g = float2(p.x * 34 + rnd * 90, p.y * 1.6 + rn2 * 50); float bend = N(g * float2(.12, 1)) * 5; float ring = N(float2(g.x + bend, g.y)) * .6 + N(float2(g.x * 3.1 + bend, g.y * 2)) * .4, fine = N(float2(p.x * 420, p.y * 9 + rnd * 70)); float detail = saturate(1.4 - px * 90);
                        float2 kn = float2(f.x - .3 - .4 * rnd, (f.y - rn2) * 17); float kd = length(kn * float2(5, 3.4)), knot = step(.62, H(id + 5)) * smoothstep(1, .25, kd); half3 dark = half3(.62, .52, .45), pale = half3(1.18, 1.08, .98);
                        col *= lerp(dark, pale, saturate(ring * .75 + rnd * .55 - .10)) * lerp(1, .86 + .28 * fine, detail); col *= 1 - knot * .5; float edge = min(f.x, 1 - f.x), gap = smoothstep(.020, .045 + w, edge) * smoothstep(.0012, .003 + px / 2.4, min(f.y, 1 - f.y)); col *= lerp(lerp(.16, 1, gap), .90, far);
                        float round = smoothstep(.13, .02, edge) * (1 - far); sl.x = (f.x < .5 ? -1 : 1) * round * .55 + (N(float2((p.x + .002) * 420, p.y * 9 + rnd * 70)) - fine) * -.35 * detail; sl += (float2(rnd, rn2) - .5) * .035;
                        float2 sc = float2(min(abs(f.x - .22), abs(f.x - .78)) * .14, min(abs(f.y - .012), abs(f.y - .988)) * 2.4); float screw = smoothstep(.0062, .0045, length(sc)) * detail; col = lerp(col, half3(.30, .29, .27), screw); gloss = gloss * (.55 + .8 * ring) * lerp(1, .75 + .6 * N(p * .7), .8) * gap + screw * .5;
                    }
                    n = normalize(n + T * sl.x + B * sl.y);
                }
            #endif
            #if defined(SHADER_API_MOBILE) || defined(SHADER_API_GLES3)
                Light ml = GetMainLight(TransformWorldToShadowCoord(i.ws)); half at = ml.shadowAttenuation * saturate(dot(n, ml.direction)), sn = exp2(3 + gloss * 7); half3 cc = col * (ml.color * at * lerp(1, foot, .5) + (_PadelRimCol.rgb * saturate(dot(n, _PadelRim.xyz)) + i.sh) * foot) + ml.color * (at * gloss * gloss * pow(saturate(dot(n, SafeNormalize(ml.direction + v))), sn) * (sn + 8) * .02);
                cc += i.sh * ((.03 + .5 * Pow4(1 - saturate(dot(n, v)))) * gloss); return half4(MixFog(cc, i.fog) + i.c.rgb * (1 - i.c.a) * _Glow, 1);
            #else
                float2 suv = GetNormalizedScreenSpaceUV(i.cs); AmbientOcclusionFactor so = GetScreenSpaceAmbientOcclusion(suv); half shin = exp2(3 + gloss * 7); half3 c = 0; Light m = GetMainLight(TransformWorldToShadowCoord(i.ws));
                #define LIT(l, at) { half3 lc = l.color * (at); c += col * lc * saturate(dot(n, l.direction)); half3 h = SafeNormalize(l.direction + v); c += lc * gloss * gloss * pow(saturate(dot(n, h)), shin) * (shin + 8) * .02 * saturate(dot(n, l.direction)); }
                LIT(m, m.shadowAttenuation * so.directAmbientOcclusion * lerp(1, foot, .35))
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalizedScreenSpaceUV = suv; uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint k = 0; k < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); k++) { Light l = GetAdditionalLight(k, i.ws, half4(1, 1, 1, 1)); LIT(l, l.distanceAttenuation) }
                #endif
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)); LIT(l, l.distanceAttenuation)
                LIGHT_LOOP_END
            #endif
                c += SampleSH(n) * col * so.indirectAmbientOcclusion * lerp(1, foot, .7); half f = (.03 + .5 * Pow4(1 - saturate(dot(n, v)))) * gloss; if (gloss > .05) c += GlossyEnvironmentReflection(reflect(-v, n), i.ws, 1 - gloss * .85, 1, suv, true) * f;
                c = MixFog(c, i.fog); c += i.c.rgb * (1 - i.c.a) * _Glow; return half4(c, 1);
            #endif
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
            #include "Precise.hlsl"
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
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } ColorMask RG Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Motion.hlsl"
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
