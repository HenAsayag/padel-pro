// Particles, trails and light beams. _Shape: 0 soft disc, 1 ring, 2 solid, 3 beam
Shader "Padel/Fx"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) _Shape ("Shape", Float) = 0 _Add ("Additive", Range(0,1)) = 0 }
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
            half4 _Color; float _Shape, _Add;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            V Vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.c = i.c * _Color; o.uv = i.uv; return o; }
            half4 Frag(V i) : SV_Target
            {
                float d = length(i.uv - .5) * 2; half a = _Shape < .5 ? pow(saturate(1 - d), 1.6) : _Shape < 1.5 ? smoothstep(.62, .84, d) * smoothstep(1, .88, d) : _Shape < 2.5 ? 1 : pow(saturate(1 - abs(i.uv.x - .5) * 2), 1.5) * i.uv.y * i.uv.y;
                a *= i.c.a; return half4(i.c.rgb * a, a * (1 - _Add));
            }
            ENDHLSL
        }
    }
}
