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
        _Strand ("Mesh tangents follow the hair", Float) = 0
        _PaintMap ("Hair shadow: scalp, jaw, chin, moustache", 2D) = "black" {}
        _PaintColor ("Hair shadow colour", Color) = (.05,.04,.03,1)
        _PaintAmount ("Hair shadow amounts", Vector) = (0,0,0,0)
        [Toggle(_PADEL_ALPHA)] _AlphaOn ("Cut out", Float) = 0
        [KeywordEnum(Skin, Hair, Eye, Cloth)] _Kind ("Kind", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        // phones (also in their browser) round "half" to 16 bits and hash differently: no pore noise there, wider highlights, no runaway pixels
        #if defined(SHADER_API_MOBILE) || defined(SHADER_API_GLES3) || defined(SHADER_API_VULKAN)
        #define PADEL_PHONE 1
        #endif
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; float4 _BaseMap_TexelSize; half4 _BaseColor, _Tint2, _PaintColor, _PaintAmount; half _BumpScale, _Roughness, _Specular, _Scatter, _Detail, _HairShift, _Cutoff; float _DetailScale, _Strand;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_RoughMap); SAMPLER(sampler_RoughMap); TEXTURE2D(_PaintMap);
        // cropped hair and stubble on the skin of the player that people put together themselves
        half Painted(float2 uv) { half4 p = SAMPLE_TEXTURE2D(_PaintMap, sampler_BaseMap, uv) * _PaintAmount; return saturate(max(max(p.x, p.y), max(p.z, p.w))); }
        float4 _PadelFrame;   // x: frames are blended over time, y: moves the grain every frame
        float Grain1(float2 p) { p = frac(p * float2(.1031, .1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.1); }
        float Grain(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Grain1(i), Grain1(i + float2(1, 0)), f.x), lerp(Grain1(i + float2(0, 1)), Grain1(i + 1), f.x), f.y); }
        // cut-out hair keeps its coverage in the distance: alpha grows with the mip level
        half HairAlpha(float2 uv, half a) { float2 d = uv * _BaseMap_TexelSize.zw; float2 x = ddx(d), y = ddy(d); float mip = max(0, .5 * log2(max(dot(x, x), dot(y, y)) + 1e-8));
            if (_PadelFrame.x < .5) return a * (1 + mip * .30);
            // blended frames can show thin hair: roots start one by one, strips break into locks at the sides and the tips (8 strips side by side, root at y 1)
            float s = uv.x * 8, x01 = frac(s), t = saturate(1 - uv.y); float n1 = Grain(float2(s * 7, t * 2.2 + floor(s) * 9)), n2 = Grain(float2(s * 17 + 40, t * 1.3)); float e = abs(x01 * 2 - 1);
            return a * (1 + mip * .16) * saturate(t * 9 + n2 * 1.5 - .45) * saturate(1.55 - e * e * .75 - t * t * .45 + (n1 - .5) * 1.5 + (n2 - .5) * .7); }
        // blended over time, grain turns into soft strands; otherwise a plain cut
        void CutHair(half a, float2 px)
        {
            if (_PadelFrame.x > .5) clip(saturate((a - _Cutoff * .40) / (1 - _Cutoff * .40) * 1.25) - frac(52.9829189 * frac(dot(px + _PadelFrame.y, float2(.06711056, .00583715)))) - .002); else clip(a - _Cutoff);
        }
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
            #pragma shader_feature_local_fragment _PAINT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Precise.hlsl"

            struct A { float4 pos : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float4 t : TEXCOORD3; half fog : TEXCOORD4; half3 amb : TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i)
            {
                V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; o.n = TransformObjectToWorldNormal(i.n); o.t = float4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale()); o.fog = ComputeFogFactor(o.cs.z); o.amb = SampleSH(o.n); return o;
            }
            #if defined(PADEL_PHONE) || defined(SHADER_API_METAL)
            float Hash(float2 p) { uint2 q = (uint2)(int2)p; uint h = (q.x * 1597334677u) ^ (q.y * 3812015801u); h = (h ^ (h >> 15)) * 2246822519u; h ^= h >> 13; return (h & 0xFFFFu) / 65535.0; }   // whole numbers: the same on every chip
            #else
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            #endif
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            float GGX(float nh, float a) { float a2 = a * a, d = nh * nh * (a2 - 1) + 1; return a2 / (3.1416 * d * d + 1e-5); }
            float Vis(float nl, float nv, float a) { float k = a * .5 + .02; return .25 / ((nl * (1 - k) + k) * (nv * (1 - k) + k)); }

            struct S { half3 col; float3 n, v, tan, g; float rough; half spec, thin; };
            // irregular pits with fine lines between them: xy slope, z pit, w line
            float4 Pores(float2 p)
            {
                float2 c = floor(p), f = p - c, dir = 0; float a = 8, b = 8;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 g = float2(x, y), d = g + float2(Hash(c + g), Hash(c + g + 17)) * .8 + .1 - f; float l = dot(d, d); if (l < a) { b = a; a = l; dir = d; } else if (l < b) b = l; }
                float r = sqrt(a), pit = 1 - smoothstep(.05, .42, r), crease = 1 - smoothstep(.02, .16, sqrt(b) - r); return float4(dir / (r + 1e-3) * (4 * pit * (1 - pit) - 1.1 * crease * (1 - pit)), pit, crease);
            }
            half3 Shade(S s, float3 L, half3 lc, half shadow)
            {
                float nlr = dot(s.n, L), nl = saturate(nlr); float3 h = SafeNormalize(L + s.v); float nh = saturate(dot(s.n, h)), nv = saturate(dot(s.n, s.v)) + 1e-3, vh = saturate(dot(s.v, h)); float fr = Pow4(1 - vh) * (1 - vh);
            #if defined(_KIND_HAIR)
                // two shifted highlights along the strand, plus light passing through thin hair
                half sh = _HairShift + s.thin; float3 t1 = normalize(s.tan + s.n * (sh - .10)), t2 = normalize(s.tan + s.n * (sh + .13)); float a = dot(t1, h), b = dot(t2, h); float p1 = pow(saturate(sqrt(saturate(1 - a * a))), 110), p2 = pow(saturate(sqrt(saturate(1 - b * b))), 28);
                half wrap = saturate((nlr + .45) / 1.45); half3 d = s.col * lerp(nl, wrap, .65); half3 sp = (p1 * .20 * _Specular + p2 * .55 * _Tint2.rgb * _Specular) * saturate(nlr * 1.6 + .3); half3 back = s.col * pow(saturate(dot(-L, s.v)), 6) * .9;
                return (d + sp + back) * lc * lerp(.10, 1, shadow);
            #elif defined(_KIND_SKIN)
                // light bleeds further in red than in blue, both around the terminator and at shadow edges
                half3 w = _Scatter * half3(.46, .17, .09); 
                #if defined(PADEL_PHONE)
                half3 dif = saturate((nlr + w) / (1 + w));
                #else
                half3 dif = saturate((lerp(nlr, dot(s.g, L), half3(.72, .42, .22)) + w) / (1 + w));   // small bumps are softened by the light inside the skin, most in red
                #endif
                dif *= dif * .35 + .65; half3 sd = half3(sqrt(shadow) * .5 + shadow * .5, shadow, shadow); sd = lerp(shadow.xxx, sd, _Scatter);
                float a1 = max(s.rough * s.rough, .02), a2 = max(a1 * .38, .02); float F = .028 + .972 * fr; float sp = (GGX(nh, a1) * Vis(nl, nv, a1) * .82 + GGX(nh, a2) * Vis(nl, nv, a2) * .18) * F * nl * s.spec * 2.4;
                half down = Pow4(1 - nv) * .16 * saturate(nlr * .6 + .4); return (s.col * (dif * sd + down * shadow) + sp * shadow) * lc;
            #elif defined(_KIND_EYE)
                float sp = GGX(nh, .016) * Vis(nl, nv, .016) * (.04 + .96 * fr) * nl; half dif = saturate((dot(s.g, L) + .30) / 1.30); return (s.col * dif + min(sp, 14) * _Specular) * lc * shadow;
            #else
                float a1 = max(s.rough * s.rough, .03); float sp = GGX(nh, a1) * Vis(nl, nv, a1) * (.04 + .96 * fr) * nl; half fuzz = Pow4(1 - nv) * .45 * (nl * .7 + .3), soft = saturate((nlr + .12) / 1.12); return (s.col * (soft + fuzz) + sp * _Specular) * lc * shadow;
            #endif
            }

            #if defined(PADEL_PHONE)
            half4 _PadelRim, _PadelRimCol;
            // the lean look: one light with one shadow, the second light and the sky without shadows, three textures at most
            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half alpha = 1; half3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.ws); half ao = 1;
            #if defined(_PADEL_ALPHA)
                alpha = HairAlpha(i.uv, tex.a); alpha = saturate((alpha - _Cutoff) / max(fwidth(alpha), .08) + .5); clip(alpha - .04);
            #endif
                half3 col = tex.rgb * _BaseColor.rgb, t = normalize(i.t.xyz + 1e-4), bt = cross(n, t) * i.t.w;
            #if defined(_PAINT)
                col = lerp(col, _PaintColor.rgb, Painted(i.uv));
            #endif
                if (!front && dot(n, v) < 0) n = -n;
            #if defined(_KIND_SKIN) || defined(_KIND_CLOTH)
                half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale); half3 nn = normalize(nt.x * t + nt.y * bt + nt.z * n); ao = lerp(.62, 1, saturate((nt.z - .72) * 4.2));      // folds of skin and cloth hold less light
            #else
                half3 nn = n;
            #endif
                Light m = GetMainLight(TransformWorldToShadowCoord(i.ws)); half sh = m.shadowAttenuation; half3 h = SafeNormalize(m.direction + v); half nlr = dot(nn, m.direction), nl = saturate(nlr), nh = saturate(dot(nn, h)), fr = Pow4(1 - saturate(dot(nn, v))); half3 c;
            #if defined(_KIND_SKIN)
                half3 w = _Scatter * half3(.46, .17, .09), dif = saturate((lerp(nlr, dot(n, m.direction), .35) + w) / (1 + w)); dif *= dif * .35 + .65; half3 sd = half3(sh * .5 + sqrt(sh) * .5, sh, sh); half oil = saturate(1.25 - SAMPLE_TEXTURE2D(_RoughMap, sampler_BaseMap, i.uv).g * _Roughness); half pw = lerp(12, 46, oil);
                c = col * dif * sd * lerp(1, ao, .5) + (pow(nh, pw) * (pw + 8) * .0034 * (.45 + oil) + fr * .06) * nl * sh * _Specular * 2.4; half rl = saturate(dot(nn, _PadelRim.xyz)); c += _PadelRimCol.rgb * pow(saturate(dot(nn, SafeNormalize(_PadelRim.xyz + v))), pw) * (pw + 8) * .0030 * rl * _Specular;
            #elif defined(_KIND_HAIR)
                half r = Hash(floor(float2(i.uv.x * 240, 3))); col *= .72 + .5 * r; half a = dot(normalize(bt + n * ((r - .5) * .16 + .2)), h), p = pow(saturate(sqrt(saturate(1 - a * a))), 26); ao = lerp(.45, 1, saturate(i.uv.y < 0 ? 1 : 1.15 - i.uv.y * .8));
                c = (col * lerp(nl, saturate((nlr + .45) / 1.45), .65) + p * .5 * _Specular * _Tint2.rgb * saturate(nlr * 1.6 + .3)) * lerp(.10, 1, sh);
            #elif defined(_KIND_EYE)
                half lid = lerp(.52, 1, saturate(.94 - n.y * 1.15)); col *= lid * 1.12; sh = lerp(.60, 1, sh); half3 up = normalize(v + half3(.22, .55, 0)); c = (col * saturate((nlr + .55) / 1.55) + min(pow(nh, 300) * 5, 4) * _Specular) * sh; c += pow(saturate(dot(n, up)), 420) * .75 * (i.amb + .35);      // the upper lid shades the eye, the sky leaves a small light in it
            #else
                c = (col * (saturate((nlr + .12) / 1.12) + fr * .45 * (nl * .7 + .3)) + pow(nh, 10) * .05 * nl * _Specular) * sh;
            #endif
                c = c * m.color + col * _PadelRimCol.rgb * saturate(dot(nn, _PadelRim.xyz)) + i.amb * (col * ao + fr * .10); c = min(max(c, 0), 8); return half4(MixFog(c, i.fog), alpha);
            }
            #else
            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half alpha = 1;
            #if defined(_PADEL_ALPHA)
                alpha = HairAlpha(i.uv, tex.a); if (_PadelFrame.x > .5) { CutHair(alpha, i.cs.xy); alpha = 1; } else { alpha = saturate((alpha - _Cutoff) / max(fwidth(alpha), .08) + .5); clip(alpha - .04); }
            #endif
                S s; s.col = tex.rgb * _BaseColor.rgb; float3 n = normalize(i.n); float3 t = normalize(i.t.xyz + 1e-5), bt = cross(n, t) * i.t.w; s.v = GetWorldSpaceNormalizeViewDir(i.ws); s.thin = 0; s.tan = bt; float dist = distance(i.ws, _WorldSpaceCameraPos); half close = saturate(1.6 - dist * .55);
                float3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale); s.rough = _Roughness * SAMPLE_TEXTURE2D(_RoughMap, sampler_RoughMap, i.uv).g; s.spec = _Specular; half ao = 1;
            #if defined(_PAINT)
                { half k = Painted(i.uv); s.col = lerp(s.col, _PaintColor.rgb, k); s.rough = lerp(s.rough, .95, k); }
            #endif
            #if defined(_KIND_SKIN) && !defined(PADEL_PHONE)
                {
                    float2 q = i.uv * _DetailScale; half see = saturate(1.6 - max(length(ddx(q)), length(ddy(q))) * 1.5);
                    float patch = Noise(i.uv * 23) * .6 + Noise(i.uv * 61 + 7) * .4; s.col *= lerp(half3(1.035, .955, .935), half3(.975, 1.02, 1.03), patch); s.rough *= .90 + .20 * patch;   // blood and oil are never spread evenly
                    if (see > 0) { float4 a = Pores(q), b = Pores(q * 2.7 + 11); float mark = Noise(q * .21); half k = see * _Detail * (.55 + .9 * mark); nt.xy += (a.xy * .60 + b.xy * .32) * k; s.col *= 1 - half3(.10, .15, .17) * (a.z * .9 + a.w * .35 + b.z * .3) * k * 1.5; s.rough *= 1 + (a.z * .55 - .06) * k; ao *= 1 - a.z * .25 * k; }
                }
            #elif defined(_KIND_CLOTH)
                #if defined(PADEL_PHONE)
                { float2 q = i.uv * _DetailScale; half f = saturate(1.3 - max(fwidth(q.x), fwidth(q.y)) * 1.1); half2 w = half2(cos(q.x * 6.2832) * (.5 + .5 * sin(q.y * 3.1416)), cos(q.y * 6.2832)); nt.xy += w * .22 * _Detail * f; s.col *= 1 - .10 * _Detail * f * (1 - abs(sin(q.x * 3.1416) * sin(q.y * 3.1416))); }
                #else
                {   // small holes in rows, every second row shifted, on top of the folds
                    float2 q = i.uv * _DetailScale; q.x += step(.5, frac(q.y * .5)) * .5; half f = saturate(1.5 - max(length(ddx(q)), length(ddy(q))) * 1.3); float2 c = frac(q) - .5; float r = length(c * float2(1, .82)), hole = 1 - smoothstep(.16, .34, r); nt.xy += c / (r + .02) * hole * (1 - hole) * 2.6 * _Detail * f; s.col *= 1 - hole * .55 * saturate(_Detail * 2.2) * f; ao *= 1 - hole * .4 * f;
                    float fibre = Noise(i.uv * float2(2600, 700)); s.col *= .95 + .10 * fibre; s.rough *= .92 + .16 * Noise(i.uv * 37);
                }
                #endif
            #endif
                s.n = normalize(nt.x * t + nt.y * bt + nt.z * n); s.g = n;
            #if defined(_KIND_EYE)
                s.n = n;
                #if !defined(PADEL_PHONE)
                {   // the iris lies behind a clear dome: it shifts with the view, the dome carries the highlight
                    float3 px = ddx(i.ws), py = ddy(i.ws); float2 ux = ddx(i.uv), uy = ddy(i.uv); float3 r1 = cross(py, n), r2 = cross(n, px); float det = dot(px, r1), k = det < 0 ? -1 : 1; float3 gu = k * (ux.x * r1 + uy.x * r2), gv = k * (ux.y * r1 + uy.y * r2); float ml = rsqrt(max(dot(gu, gu), dot(gv, gv)) + 1e-20); gu *= ml; gv *= ml;
                    float2 e = i.uv - .5; float r = length(e) / .083, in1 = 1 - smoothstep(.86, 1.04, r); float2 vt = float2(dot(s.v, gu), dot(s.v, gv)) / (dot(s.v, n) + .55); float2 uv = i.uv - vt * .021 * in1 * (1 - r * r * .55);
                    half3 c2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb; float3 L = _MainLightPosition.xyz; float2 lt = float2(dot(L, gu), dot(L, gv)); half cup = saturate(.5 - dot(e / .083, lt) * .75); c2 *= lerp(1, .66 + .80 * cup * cup, in1);
                    half rim = smoothstep(.72, .98, r) * (1 - smoothstep(1.0, 1.22, r)); c2 *= 1 - .55 * rim; half lid = saturate(.62 + dot(n, float3(0, -1, 0)) * 1.1 + .30); c2 *= lerp(.55, 1, lid); s.col = c2;
                    s.n = normalize(n + (gu * e.x + gv * e.y) / .083 * .20 * (1 - smoothstep(.9, 1.35, r)));
                }
                #endif
            #endif
                if (dot(n, s.v) < 0 && !front) { s.n = -s.n; s.g = -s.g; }
            #if defined(PADEL_PHONE) && defined(_KIND_SKIN)
                { float3 nx = ddx(s.n), ny = ddy(s.n); float r2 = s.rough * s.rough; s.rough = sqrt(sqrt(saturate(r2 * r2 + min((dot(nx, nx) + dot(ny, ny)) * .5, .18)))); }   // a bumpy pixel gets a wide, calm highlight instead of a glint
            #endif
            #if defined(_KIND_HAIR)
                if (_Strand < .5) { float3 px = ddx(i.ws), py = ddy(i.ws); float2 uvx = ddx(i.uv), uvy = ddy(i.uv); float3 st = px * uvy.x - py * uvx.x; float l = dot(st, st); s.tan = l > 1e-20 ? st * rsqrt(l) : bt; }
                half r = Hash(floor(float2(i.uv.x * 240, 3))); s.thin = (r - .5) * .16; s.col *= .72 + .5 * r;
                #if defined(_PADEL_ALPHA) && !defined(PADEL_PHONE)
                { float st = i.uv.x * 8, ty = saturate(1 - i.uv.y); float l1 = Grain(float2(st * 6, ty * 1.6 + floor(st) * 5)), l2 = Grain(float2(st * 15 + 9, ty * 1.1)); float lock = l1 * .6 + l2 * .4; s.thin += (lock - .5) * .30; s.col *= lerp(.52, 1.34, lock); s.n = normalize(s.n + t * (l1 - .5) * .9); }
                #endif
                ao = lerp(.45, 1, saturate(i.uv.y < 0 ? 1 : 1.15 - i.uv.y * .8)); s.n = normalize(lerp(s.n, n, .5));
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
                
            #if defined(_KIND_HAIR) && !defined(PADEL_PHONE)
                { float3 bent = normalize(s.v - s.tan * dot(s.v, s.tan) + s.n * .6); c += SampleSH(reflect(-s.v, bent)) * _Tint2.rgb * (.16 * _Specular * ao * (.5 + r)); }
            #endif
            #if defined(_KIND_SKIN) && !defined(PADEL_PHONE)
                c += amb * s.col * pow(saturate(ao * so.indirectAmbientOcclusion), half3(.62, .92, 1.05));
            #else
                c += amb * s.col * ao * so.indirectAmbientOcclusion;
            #endif
                half refl = 0;
            #if defined(_KIND_EYE)
                refl = .055 + .6 * Pow4(1 - nv);
            #elif defined(_KIND_SKIN)
                refl = (.028 + .30 * Pow4(1 - nv)) * s.spec;
            #elif defined(_KIND_CLOTH)
                refl = (.02 + .10 * Pow4(1 - nv)) * s.spec;
            #endif
                if (refl > 0) c += GlossyEnvironmentReflection(reflect(-s.v, s.n), i.ws, saturate(s.rough), so.indirectAmbientOcclusion, d.normalizedScreenSpaceUV, true) * refl;
                
            #if defined(PADEL_PHONE)
                c = min(max(c, 0), 8);   // also removes invalid numbers, which the glow would spread
            #endif
                c = MixFog(c, i.fog); return half4(c, alpha);
            }
            #endif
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
            #include "Precise.hlsl"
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
                CutHair(HairAlpha(i.uv, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a), i.cs.xy);
            #endif
                return half4(normalize(i.n), 0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "MotionVectors" Tags { "LightMode"="MotionVectors" } ColorMask RG Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _PADEL_ALPHA
            #if defined(_PADEL_ALPHA)
            #define PADEL_CUT(uv, cs) CutHair(HairAlpha(uv, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a), cs.xy)
            #endif
            #include "Motion.hlsl"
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
                CutHair(HairAlpha(i.uv, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a), i.cs.xy);
            #endif
                return i.cs.z;
            }
            ENDHLSL
        }
    }
}
