// Procedural sky: gradient, sun or moon, two cloud layers lit from the sun's side, stars.
Shader "Padel/Sky"
{
    Properties
    {
        _Top ("Zenith", Color) = (.1,.2,.5,1) _Mid ("Middle", Color) = (.6,.4,.5,1) _Low ("Horizon", Color) = (1,.6,.3,1) _Ground ("Below", Color) = (.1,.1,.12,1)
        _SunDir ("Sun direction", Vector) = (0,.1,1,0) _SunColor ("Sun", Color) = (1,.8,.5,1) _SunSize ("Sun size", Float) = .03 _Glow ("Glow", Float) = 1
        _Cloud ("Cloud amount", Range(0,1)) = .5 _CloudLit ("Cloud light", Color) = (1,.7,.5,1) _CloudDark ("Cloud shade", Color) = (.4,.3,.4,1) _Stars ("Stars", Range(0,1)) = 0 [NoScaleOffset] _SkyMap ("Painted sky", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        HLSLINCLUDE
        #include "Sky.hlsl"
        ENDHLSL
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _ _PAINTED
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; }; TEXTURE2D(_SkyMap); SAMPLER(sampler_SkyMap);
            V Vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = TransformObjectToWorldDir(p.xyz, false); return o; }
            half4 Frag(V i) : SV_Target
            {
            #if defined(_PAINTED)
                float3 d = normalize(i.d); return half4(SAMPLE_TEXTURE2D_LOD(_SkyMap, sampler_SkyMap, float2(atan2(d.x, d.z) / 6.28318531 + .5, sign(d.y) * sqrt(abs(d.y)) * .5 + .5), 0).rgb, 1);
            #else
                return Paint(i.d);
            #endif
            }
            ENDHLSL
        }
    }
}
