// Short sanded padel turf: fine fibres near the camera, an even carpet further away, rolled lanes that change with the view.
Shader "Padel/Turf"
{
    Properties
    {
        baseColorTexture ("Colour", 2D) = "white" {}
        normalTexture ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Fibre ("Fibre contrast", Range(0,1)) = .8
        _Sand ("Sand", Range(0,1)) = .35
        _Lane ("Rolled lanes", Range(0,.3)) = .055
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 baseColorTexture_ST; half4 _Color; half _Fibre, _Sand, _Lane;
        CBUFFER_END
        TEXTURE2D(baseColorTexture); SAMPLER(sampler_baseColorTexture); TEXTURE2D(normalTexture); SAMPLER(sampler_normalTexture);
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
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
            struct A { float4 pos : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; half fog : TEXCOORD2; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.fog = ComputeFogFactor(o.cs.z); return o; }
            float Hash(float2 p) { float3 q = frac(p.xyx * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            // one curled blade per cell, each with its own direction and height; returns height and tilt
            half3 Blades(float2 p)
            {
                float2 c = floor(p); half3 best = half3(.12, 0, 0);
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 g = c + float2(x, y); float a = Hash(g) * 6.2832, h = .45 + .55 * Hash(g + 17.3); float2 o = float2(Hash(g + 3.1), Hash(g + 7.7)), d = p - g - o, dir = float2(cos(a), sin(a)); float along = dot(d, dir), across = dot(d, float2(-dir.y, dir.x)) + along * along * .5;
                    half m = saturate(1 - abs(across) * 5.5) * saturate(1.25 - abs(along) * 1.5) * h; if (m > best.x) best = half3(m, float2(-dir.y, dir.x) * sign(across));
                }
                return best;
            }
            // light that glides over the carpet: broad, strongest against the light, stronger on sand
            half3 Sheen(half3 L, half3 lc, half sh, half3 n, half3 v, half gloss) { half3 h = SafeNormalize(L + v); half nh = saturate(dot(n, h)), a2 = .20, d = nh * nh * (a2 - 1) + 1, vh = saturate(dot(v, h)); return lc * sh * (a2 / (3.1416 * d * d)) * (.04 + .96 * Pow4(1 - vh) * (1 - vh)) * saturate(dot(n, L)) * gloss; }
            half3 Lit(half3 L, half3 lc, half sh, half3 n, half3 v, half3 col, half h)
            {
                half nl = saturate(dot(n, L)), wrap = saturate((dot(n, L) + .25) / 1.25); half3 hv = SafeNormalize(L + v); half sp = pow(saturate(dot(n, hv)), 26) * h * .10; half through = pow(saturate(dot(-L, v)), 4) * h * .16;
                return (col * (lerp(nl, wrap, .4) + through) + sp) * lc * sh;
            }
            #if defined(SHADER_API_MOBILE) || defined(SHADER_API_GLES3)
            half4 _PadelRim, _PadelRimCol;
            half4 Frag(V i) : SV_Target
            {
                float2 p = i.ws.xz; half3 v = GetWorldSpaceNormalizeViewDir(i.ws), n = normalize(i.n); half3 mean = SAMPLE_TEXTURE2D_LOD(baseColorTexture, sampler_baseColorTexture, float2(.5, .5), 12).rgb, soft = SAMPLE_TEXTURE2D(baseColorTexture, sampler_baseColorTexture, p * .83).rgb, wide = SAMPLE_TEXTURE2D(baseColorTexture, sampler_baseColorTexture, float2(p.y, -p.x) * .137 + .37).rgb;
                half3 col = mean * lerp(1, soft / max(mean, .01), .45) * lerp(1, wide / max(mean, .01), .30); half wear = saturate(1 - abs(abs(p.y) - 6.6) * .55) * .5 + saturate(1 - length(float2(p.x, abs(p.y) - 2.6)) * .4) * .35; col = lerp(col, half3(.62, .56, .46) * (.5 + .5 * dot(mean, half3(.3, .5, .2)) / .25), saturate(_Sand * (.35 + wear)) * .30);
                half lane = smoothstep(-.03, .03, sin(p.x * 1.5708)) * 2 - 1; col *= 1 + lane * _Lane * (.35 + v.z * -.9); Light m = GetMainLight(TransformWorldToShadowCoord(i.ws)); half sh = m.shadowAttenuation; half rim = Pow4(1 - saturate(dot(n, v)));
                {   // the white lines are painted here too: far away the real ones are thinner than a pixel and would break into dashes
                    float2 w = max(fwidth(p), 1e-4), a = abs(p), half_ = max(.025, w * .62); half across = saturate((half_.y - abs(a.y - 6.95)) / w.y + .5), along = saturate((half_.x - a.x) / w.x + .5) * step(a.y, 7.15); col = lerp(col, half3(.86, .87, .86), max(across, along) * .92);
                }
                half edge = saturate(min((5.0 - abs(p.x)) * 1.5, (10.0 - abs(p.y)) * 1.5)); col *= lerp(.66, 1, edge * (2 - edge)); half3 c = Lit(m.direction, m.color, sh, n, v, col, .5) + Sheen(m.direction, m.color, sh, n, v, .45 + _Sand * .5) + col * (_PadelRimCol.rgb * saturate(dot(n, _PadelRim.xyz)) + SampleSH(n) * (1 + rim * .30)); return half4(MixFog(c, i.fog), 1);
            }
            #else
            half4 Frag(V i) : SV_Target
            {
                float2 p = i.ws.xz; half3 v = GetWorldSpaceNormalizeViewDir(i.ws); half3 N = normalize(i.n); float px = max(length(ddx(p)), length(ddy(p)));
                half3 mean = SAMPLE_TEXTURE2D_LOD(baseColorTexture, sampler_baseColorTexture, float2(.5, .5), 12).rgb, soft = SAMPLE_TEXTURE2D(baseColorTexture, sampler_baseColorTexture, p * .83).rgb, fine = SAMPLE_TEXTURE2D(baseColorTexture, sampler_baseColorTexture, float2(p.y, -p.x) * 2.9 + .37).rgb;
                half3 col = mean * lerp(1, soft / max(mean, .01), .26) * lerp(1, fine / max(mean, .01), .42);
                // blades about 6 mm wide, shown only while a pixel can still hold them
                half near = saturate(1.35 - px * 210); half height = .5; half3 n = N;
                if (near > 0) { half3 b = Blades(p * 95), b2 = Blades(p * 61 + 31.7); if (b2.x > b.x) b = b2; height = lerp(.5, b.x, near); n = normalize(N + half3(b.y, 0, b.z) * .55 * near * _Fibre); col *= lerp(1, .52 + b.x * .92, near * _Fibre); }
                // sand between the fibres, more of it where people run
                float wear = saturate(1 - abs(abs(p.y) - 6.6) * .55) * .5 + saturate(1 - length(float2(p.x, abs(p.y) - 2.6)) * .4) * .35; half grains = Noise(p * 340) * saturate(1.2 - px * 260) + .5 * (1 - saturate(1.2 - px * 260)); half sand = _Sand * saturate(.35 + wear + (Noise(p * .9) - .5) * .7) * lerp(1, 1.3 - height, near) * grains;
                col = lerp(col, half3(.62, .56, .46) * (.5 + .5 * dot(mean, half3(.3, .5, .2)) / .25), saturate(sand) * .52);
            #if !defined(SHADER_API_MOBILE) && !defined(SHADER_API_GLES3)
                {   // swept sand in long arcs, scuffs from shoes, darker trodden places in front of the net and at the glass
                    float2 q = p + float2(Noise(p * .55) - .5, Noise(p * .55 + 7) - .5) * 1.6; half sweep = Noise(float2(q.x * 1.1 + q.y * .35, q.y * 5.5)) * .6 + Noise(float2(q.x * 2.7, q.y * 14)) * .4; half drift = smoothstep(.50, .86, sweep) * (.35 + .65 * Noise(p * .45 + 19)); drift += saturate(1 - (5 - abs(p.x)) * 3.2) * .55 * Noise(p * 3) + saturate(1 - (10 - abs(p.y)) * 3.2) * .6 * Noise(p * 3 + 4);
                    float2 c = floor(p * 1.15), o = p * 1.15 - c - float2(Hash(c + 2), Hash(c + 5)); float an = Hash(c + 8) * 6.2832; o = float2(o.x * cos(an) + o.y * sin(an), o.y * cos(an) - o.x * sin(an)); half scuff = step(.45 - wear * .35, Hash(c + 13)) * smoothstep(1, .2, length(o * float2(2.6, 15 + 14 * Hash(c)))) * Noise(p * 60);
                    sand += _Sand * (drift * 1.15 + scuff * .9) * lerp(1, .55 + grains, saturate(1.2 - px * 260)); col *= 1 - wear * .10 + (Noise(p * .8 + 3) - .5) * .12;
                    half dir = Noise(p * float2(7, 26)) - .5; n = normalize(n + half3(dir * .22, 0, (Noise(p * float2(26, 7) + 3) - .5) * .22) * saturate(1.5 - px * 22)); col *= 1 + dir * .16 * saturate(1.5 - px * 22);
                }
            #endif
                // tufts: keeps the carpet alive at playing distance
                half tuft = (Noise(p * 13) - .5) * .10 * saturate(1.4 - px * 14) + (Noise(p * 37 + 5) - .5) * .13 * saturate(1.3 - px * 34); col *= 1 + tuft;
                // rolled lanes, 2 m wide
                half lane = smoothstep(-.03, .03, sin(p.x * 1.5708)) * 2 - 1; col *= 1 + lane * _Lane * (.35 + v.z * -.9) + (Noise(p * .35) - .5) * .07;
                InputData d = (InputData)0; d.positionWS = i.ws; d.normalWS = n; d.viewDirectionWS = v; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs); d.shadowCoord = TransformWorldToShadowCoord(i.ws); d.positionCS = i.cs;
                AmbientOcclusionFactor so = GetScreenSpaceAmbientOcclusion(d.normalizedScreenSpaceUV); half cavity = lerp(1, .62 + .5 * height, near);
                Light m = GetMainLight(d.shadowCoord, i.ws, half4(1, 1, 1, 1)); half3 c = Lit(m.direction, m.color * so.directAmbientOcclusion, m.shadowAttenuation, n, v, col, height) + Sheen(m.direction, m.color, m.shadowAttenuation, n, v, .45 + sand);
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = d; uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint k = 0; k < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); k++) { Light l = GetAdditionalLight(k, i.ws, half4(1, 1, 1, 1)); c += Lit(l.direction, l.color * l.distanceAttenuation, l.shadowAttenuation, n, v, col, height) + Sheen(l.direction, l.color * l.distanceAttenuation, l.shadowAttenuation, n, v, .45 + sand); }
                #endif
                LIGHT_LOOP_BEGIN(count)
                    Light l = GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)); c += Lit(l.direction, l.color * l.distanceAttenuation, l.shadowAttenuation, n, v, col, height) + Sheen(l.direction, l.color * l.distanceAttenuation, l.shadowAttenuation, n, v, .45 + sand);
                LIGHT_LOOP_END
            #endif
                half rim = pow(1 - saturate(dot(N, v)), 4); c += SampleSH(n) * col * (cavity * so.indirectAmbientOcclusion + rim * .30);
            #if !defined(SHADER_API_MOBILE) && !defined(SHADER_API_GLES3)
                c += GlossyEnvironmentReflection(reflect(-v, normalize(N + n)), i.ws, .72, so.indirectAmbientOcclusion, d.normalizedScreenSpaceUV, true) * (.02 + .30 * rim) * (.6 + sand);
            #endif
                c = MixFog(c, i.fog); return half4(c, 1);
            }
            #endif
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float4 pos : POSITION; float3 n : NORMAL; }; struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; };
            V Vert(A i) { V o; o.cs = TransformObjectToHClip(i.pos.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 Frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half Frag(float4 cs : SV_POSITION) : SV_Target { return cs.z; }
            ENDHLSL
        }
    }
}
