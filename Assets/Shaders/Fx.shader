// Particles, trails, light beams and marks on the floor. _Shape: 0 soft disc, 1 ring, 2 solid, 3 beam, 4 mark where the ball lands, 5 thin ring
Shader "Padel/Fx"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) _Shape ("Shape", Float) = 0 _Add ("Additive", Range(0,1)) = 0 _Edge ("Line", Float) = .05 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Precise.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; float _Shape, _Add, _Edge;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            V Vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.c = i.c * _Color; o.uv = i.uv; return o; }
            half4 Frag(V i) : SV_Target
            {
                float d = length(i.uv - .5) * 2;
                if (_Shape > 3.5)
                {   // never thinner than a pixel, with a dark line on both sides, so it can be read on a blue, green or sandy floor
                    float f = max(fwidth(d), 1e-4), w = max(_Edge, f * .8), off = abs(d - .8); half line_ = 1 - smoothstep(w, w + f, off), dark = (1 - smoothstep(w + .03, w + .03 + max(f, .05), off)) * .42, a4 = line_;
                    if (_Shape < 4.5) { a4 = max(a4, (1 - smoothstep(.8 - f, .8, d)) * .20); a4 = max(a4, 1 - smoothstep(.14, .14 + f, d)); dark = max(dark, (1 - smoothstep(.17, .22 + f, d)) * .42); }
                    return half4(i.c.rgb * a4, saturate(max(a4, dark))) * i.c.a;
                }
                half a = _Shape < .5 ? pow(saturate(1 - d), 1.6) : _Shape < 1.5 ? smoothstep(.62, .84, d) * smoothstep(1, .88, d) : _Shape < 2.5 ? 1 : pow(saturate(1 - abs(i.uv.x - .5) * 2), 1.5) * i.uv.y * i.uv.y;
                a *= i.c.a; return half4(i.c.rgb * a, a * (1 - _Add));
            }
            ENDHLSL
        }
    }
}
