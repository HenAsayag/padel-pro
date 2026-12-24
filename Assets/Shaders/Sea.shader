Shader "Padel/Sea"
{
    Properties { _Deep ("Deep", Color) = (.03,.10,.18,1) _Sky ("Sky reflection", Color) = (.9,.55,.4,1) _SunColor ("Sun", Color) = (1,.7,.4,1) _SunDir ("Sun", Vector) = (0,.1,1,0) _Haze ("Haze", Color) = (1,.65,.45,1) _HazeFar ("Haze distance", Float) = 2200 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Precise.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Deep, _Sky, _SunColor, _Haze; float4 _SunDir; float _HazeFar;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(float4 p : POSITION) { V o; o.ws = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.ws); return o; }
            float H(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + 1), f.x), f.y); }
            #if defined(SHADER_API_MOBILE) || defined(SHADER_API_GLES3)
            float W(float2 p) { float t = _Time.y; return N(p * .06 + t * .25) * 1.2 + N(p * .23 - t * .5) * .6; }
            #else
            float W(float2 p) { float t = _Time.y; return N(p * .06 + t * .25) * 1.2 + N(p * .17 - t * .4) * .5 + N(p * .6 + t * .8) * .2; }
            #endif
            half4 Frag(V i) : SV_Target
            {
                float3 v = _WorldSpaceCameraPos - i.ws; float d = length(v); v /= d; float2 p = i.ws.xz; float e = 1 + d * .012; float h = W(p); float k = 1.6 / (1 + d * .004); float3 n = normalize(float3((h - W(p + float2(e, 0))) / e * k, 1, (h - W(p + float2(0, e))) / e * k)); float3 s = normalize(_SunDir.xyz);
                half f = .03 + .97 * pow(1 - saturate(dot(n, v)), 5); half3 c = lerp(_Deep.rgb, _Sky.rgb, f * .85); float3 r = reflect(-v, n); c += _SunColor.rgb * (pow(saturate(dot(r, s)), 220) * 6 + pow(saturate(dot(r, s)), 18) * .22);
                return half4(lerp(c, _Haze.rgb, 1 - exp(-d / _HazeFar)), 1);
            }
            ENDHLSL
        }
    }
}
