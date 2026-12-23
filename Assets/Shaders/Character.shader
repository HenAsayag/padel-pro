// Skin, hair, eyes and cloth of the players. One lighting loop, four materials types selected by keyword.
Shader "Padel/Character"
{
    Properties
    {
        [MainTexture] _BaseMap ("Colour", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        _RoughMap ("Roughness (G)", 2D) = "white" {}
        _Roughness ("Roughness", Range(0,1.5)) = .6
        _Specular ("Specular", Range(0,1)) = .35
        _Scatter ("Skin scatter", Range(0,1)) = .5
        _Detail ("Pore or weave strength", Range(0,2)) = .6
        _DetailScale ("Pore or weave scale", Float) = 900
        _HairShift ("Hair highlight shift", Float) = .08
        _Cutoff ("Cutoff", Range(0,1)) = .4
        _Tint2 ("Hair highlight colour", Color) = (.35,.24,.17,1)
        [Toggle(_PADEL_ALPHA)] _AlphaOn ("Cut out", Float) = 0
        [KeywordEnum(Skin, Hair, Eye, Cloth)] _Kind ("Kind", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; float4 _BaseMap_TexelSize; half4 _BaseColor, _Tint2; half _BumpScale, _Roughness, _Specular, _Scatter, _Detail, _HairShift, _Cutoff; float _DetailScale;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_RoughMap); SAMPLER(sampler_RoughMap);
        // cut-out hair keeps its coverage in the distance: alpha grows with the mip level
        half HairAlpha(float2 uv, half a) { float2 d = uv * _BaseMap_TexelSize.zw; float2 x = ddx(d), y = ddy(d); float mip = max(0, .5 * log2(max(dot(x, x), dot(y, y)) + 1e-8)); return a * (1 + mip * .30); }
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Cull [_Cull] AlphaToMask [_AlphaOn]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _KIND_SKIN _KIND_HAIR _KIND_EYE _KIND_CLOTH
            #pragma shader_feature_local_fragment _PADEL_ALPHA
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; half4 t : TEXCOORD3; half fog : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i)
            {
                V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; o.n = TransformObjectToWorldNormal(i.n); o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            half GGX(half nh, half a) { half a2 = a * a, d = nh * nh * (a2 - 1) + 1; return a2 / (3.1416 * d * d + 1e-5); }
            half Vis(half nl, half nv, half a) { half k = a * .5 + .02; return .25 / ((nl * (1 - k) + k) * (nv * (1 - k) + k)); }

            struct S { half3 col, n, v, tan; half rough, spec, thin; };
            half3 Shade(S s, half3 L, half3 lc, half shadow)
            {
                half nlr = dot(s.n, L), nl = saturate(nlr); half3 h = SafeNormalize(L + s.v); half nh = saturate(dot(s.n, h)), nv = saturate(dot(s.n, s.v)) + 1e-3, vh = saturate(dot(s.v, h)); half fr = Pow4(1 - vh) * (1 - vh);
            #if defined(_KIND_HAIR)
                // two shifted highlights along the strand, plus light passing through thin hair
                half sh = _HairShift + s.thin; half3 t1 = normalize(s.tan + s.n * (sh - .10)), t2 = normalize(s.tan + s.n * (sh + .13)); half a = dot(t1, h), b = dot(t2, h); half p1 = pow(saturate(sqrt(saturate(1 - a * a))), 110), p2 = pow(saturate(sqrt(saturate(1 - b * b))), 28);
                half wrap = saturate((nlr + .45) / 1.45); half3 d = s.col * lerp(nl, wrap, .65); half3 sp = (p1 * .20 * _Specular + p2 * .55 * _Tint2.rgb * _Specular) * saturate(nlr * 1.6 + .3); half3 back = s.col * pow(saturate(dot(-L, s.v)), 6) * .9;
                return (d + sp + back) * lc * lerp(.10, 1, shadow);
            #elif defined(_KIND_SKIN)
                // light bleeds further in red than in blue, both around the terminator and at shadow edges
                half3 w = _Scatter * half3(.46, .17, .09); half3 dif = saturate((nlr + w) / (1 + w)); dif *= dif * .35 + .65; half3 sd = half3(sqrt(shadow) * .5 + shadow * .5, shadow, shadow); sd = lerp(shadow.xxx, sd, _Scatter);
                half a1 = max(s.rough * s.rough, .02), a2 = max(a1 * .38, .02); half F = .028 + .972 * fr; half sp = (GGX(nh, a1) * Vis(nl, nv, a1) * .82 + GGX(nh, a2) * Vis(nl, nv, a2) * .18) * F * nl * s.spec * 2.4;
                return (s.col * dif * sd + sp * shadow) * lc;
            #elif defined(_KIND_EYE)
                half sp = GGX(nh, .012) * Vis(nl, nv, .012) * (.04 + .96 * fr) * nl; half dif = saturate((nlr + .25) / 1.25); return (s.col * dif + min(sp, 14) * _Specular) * lc * shadow;
            #else
                half a1 = max(s.rough * s.rough, .03); half sp = GGX(nh, a1) * Vis(nl, nv, a1) * (.04 + .96 * fr) * nl; half fuzz = Pow4(1 - nv) * .35 * (nl * .7 + .3); return (s.col * (nl + fuzz) + sp * _Specular) * lc * shadow;
            #endif
            }

            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half alpha = 1;
            #if defined(_PADEL_ALPHA)
                alpha = HairAlpha(i.uv, tex.a); alpha = saturate((alpha - _Cutoff) / max(fwidth(alpha), .08) + .5); clip(alpha - .04);
            #endif
                S s; s.col = tex.rgb * _BaseColor.rgb; half3 n = normalize(i.n); half3 t = normalize(i.t.xyz + 1e-5), bt = cross(n, t) * i.t.w; s.v = GetWorldSpaceNormalizeViewDir(i.ws); s.thin = 0; s.tan = bt; float dist = distance(i.ws, _WorldSpaceCameraPos); half close = saturate(1.6 - dist * .55);
                half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale); s.rough = _Roughness * SAMPLE_TEXTURE2D(_RoughMap, sampler_RoughMap, i.uv).g; s.spec = _Specular; half ao = 1;
            #if defined(_KIND_SKIN)
                if (close > 0) { float2 q = i.uv * _DetailScale; float e = .35, c0 = Noise(q) + .5 * Noise(q * 2.3), cx = Noise(q + float2(e, 0)) + .5 * Noise((q + float2(e, 0)) * 2.3), cy = Noise(q + float2(0, e)) + .5 * Noise((q + float2(0, e)) * 2.3); nt.xy += float2(c0 - cx, c0 - cy) * _Detail * close; s.rough *= 1 + (c0 - .75) * .25 * close; s.col *= 1 + (c0 - .75) * .07 * close; }
            #elif defined(_KIND_CLOTH)
                { float2 q = i.uv * _DetailScale; half f = saturate(1.3 - max(fwidth(q.x), fwidth(q.y)) * 1.1); half2 w = half2(cos(q.x * 6.2832) * (.5 + .5 * sin(q.y * 3.1416)), cos(q.y * 6.2832)); nt.xy += w * .22 * _Detail * f; s.col *= 1 - .10 * _Detail * f * (1 - abs(sin(q.x * 3.1416) * sin(q.y * 3.1416))); }
            #endif
                s.n = normalize(nt.x * t + nt.y * bt + nt.z * n);
            #if defined(_KIND_EYE)
                s.n = n;
            #endif
                if (dot(n, s.v) < 0 && !front) s.n = -s.n;
            #if defined(_KIND_HAIR)
                { float3 px = ddx(i.ws), py = ddy(i.ws); float2 uvx = ddx(i.uv), uvy = ddy(i.uv); float3 st = px * uvy.x - py * uvx.x; float l = dot(st, st); s.tan = l > 1e-20 ? st * rsqrt(l) : bt; }
                half r = Hash(floor(float2(i.uv.x * 240, 3))); s.thin = (r - .5) * .16; s.col *= .72 + .5 * r; ao = lerp(.45, 1, saturate(i.uv.y < 0 ? 1 : 1.15 - i.uv.y * .8)); s.n = normalize(lerp(s.n, n, .5));
            #endif
                InputData d = (InputData)0; d.positionWS = i.ws; d.normalWS = s.n; d.viewDirectionWS = s.v; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.positionCS = i.cs;
                AmbientOcclusionFactor so = GetScreenSpaceAmbientOcclusion(d.normalizedScreenSpaceUV);
            #if defined(_KIND_HAIR)
                so.directAmbientOcclusion = 1; so.indirectAmbientOcclusion = 1;
            #endif
                Light m = GetMainLight(d.shadowCoord, i.ws, half4(1, 1, 1, 1)); half3 c = Shade(s, m.direction, m.color * so.directAmbientOcclusion, m.shadowAttenuation);
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = d; uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint k = 0; k < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); k++) { Light l = GetAdditionalLight(k, i.ws, half4(1, 1, 1, 1)); c += Shade(s, l.direction, l.color * l.distanceAttenuation, l.shadowAttenuation); }
                #endif
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)); c += Shade(s, l.direction, l.color * l.distanceAttenuation, l.shadowAttenuation);
                LIGHT_LOOP_END
            #endif
                half nv = saturate(dot(s.n, s.v)); half3 amb = SampleSH(s.n);
            #if defined(_KIND_SKIN)
                amb = lerp(amb, SampleSH(-s.n) * half3(1, .55, .42), .10 * _Scatter);
            #endif
                c += amb * s.col * ao * so.indirectAmbientOcclusion;
                half refl = 0;
            #if defined(_KIND_EYE)
                refl = .04 + .5 * Pow4(1 - nv);
            #elif defined(_KIND_SKIN)
                refl = (.028 + .30 * Pow4(1 - nv)) * s.spec;
            #elif defined(_KIND_CLOTH)
                refl = (.02 + .10 * Pow4(1 - nv)) * s.spec;
            #endif
                if (refl > 0) c += GlossyEnvironmentReflection(reflect(-s.v, s.n), i.ws, saturate(s.rough), so.indirectAmbientOcclusion, d.normalizedScreenSpaceUV, true) * refl;
                c = MixFog(c, i.fog); return half4(c, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _PADEL_ALPHA
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.pos.xyz), n = TransformObjectToWorldNormal(i.n);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - w);
            #else
                float3 l = _LightDirection;
            #endif
                o.cs = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, n, l))); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; return o;
            }
            half4 Frag(V i) : SV_Target
            {
            #if defined(_PADEL_ALPHA)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff);
            #endif
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _PADEL_ALPHA
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half3 n : TEXCOORD1; };
            V Vert(A i) { V o; o.cs = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 Frag(V i) : SV_Target
            {
            #if defined(_PADEL_ALPHA)
                clip(HairAlpha(i.uv, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a) - _Cutoff);
            #endif
                return half4(normalize(i.n), 0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _PADEL_ALPHA
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A i) { V o; o.cs = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; return o; }
            half Frag(V i) : SV_Target
            {
            #if defined(_PADEL_ALPHA)
                clip(HairAlpha(i.uv, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a) - _Cutoff);
            #endif
                return i.cs.z;
            }
            ENDHLSL
        }
    }
}
