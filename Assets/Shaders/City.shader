// Distant buildings: walls, balconies and windows are computed, so a whole skyline is one small mesh. uv = metres, colour = wall tint, colour.a = random seed.
Shader "Padel/City"
{
    Properties { _Lights ("Lit windows", Range(0,1)) = .4 _LightColor0a ("Window light", Color) = (1,.75,.4,1) _Glass ("Glass", Color) = (.2,.25,.32,1) _Haze ("Haze", Color) = (.9,.6,.45,1) _HazeFar ("Haze distance", Float) = 700 _Sun ("Sun colour", Color) = (1,.7,.45,1) _Shade ("Shade colour", Color) = (.3,.32,.45,1) _SunDir ("Sun", Vector) = (0,.2,1,0) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Precise.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _LightColor0a, _Glass, _Haze, _Sun, _Shade; float4 _SunDir; float _Lights, _HazeFar;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half3 n : TEXCOORD1; half4 c : COLOR; float3 ws : TEXCOORD2; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; return o; }
            float H(float3 p) { p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
            half4 Frag(V i) : SV_Target
            {
                float seed = i.c.a * 97; bool tower = frac(seed * .37) > .55; float2 size = float2(tower ? 1.7 : 3.1, 3.2); float2 q = i.uv / size, f = frac(q), id = floor(q), w = max(fwidth(q), 1e-4); half roof = step(.7, abs(i.n.y));
                float2 lo = tower ? float2(.05, .16) : float2(.22, .28), hi = tower ? float2(.95, .92) : float2(.78, .80); float2 e = smoothstep(lo - w, lo + w, f) * (1 - smoothstep(hi - w, hi + w, f)); half blur = saturate(max(w.x, w.y) * 1.3 - .35); half win = lerp(e.x * e.y, (hi.x - lo.x) * (hi.y - lo.y), blur) * (1 - roof);
                half nl = saturate(dot(i.n, normalize(_SunDir.xyz))); half3 amb = _Shade.rgb * (.65 + .35 * i.n.y), wall = i.c.rgb * (amb + _Sun.rgb * nl); wall *= tower ? 1 : 1 - .35 * smoothstep(.9 - w.y, .9 + w.y, f.y) * (1 - blur) * (1 - roof);
                float3 v = normalize(i.ws - _WorldSpaceCameraPos); half3 r = reflect(v, i.n); half gl = pow(saturate(dot(r, normalize(_SunDir.xyz))), 60); half3 glass = _Glass.rgb * (.7 + .6 * saturate(r.y)) + _Haze.rgb * .28 + _Sun.rgb * gl * 5;
                float h = H(float3(id, seed)); half on = lerp(step(1 - _Lights, h), _Lights, blur); glass = lerp(glass, _LightColor0a.rgb * (.6 + .9 * frac(h * 37)), on * (.65 + .35 * _Lights));
                half3 c = lerp(wall, glass, win); float dist = distance(i.ws, _WorldSpaceCameraPos); half haze = 1 - exp(-max(0, dist - 40) / _HazeFar); haze = saturate(haze + .12 * saturate(1 - i.ws.y / 30)); return half4(lerp(c, _Haze.rgb, haze), 1);
            }
            ENDHLSL
        }
    }
}
