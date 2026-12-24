// Paints the whole sky into a wide picture, for phones and browsers. Not a second pass of the sky: Unity draws all passes of a skybox.
Shader "Hidden/Padel/SkyPicture"
{
    Properties
    {
        _Top ("Zenith", Color) = (.1,.2,.5,1) _Mid ("Middle", Color) = (.6,.4,.5,1) _Low ("Horizon", Color) = (1,.6,.3,1) _Ground ("Below", Color) = (.1,.1,.12,1)
        _SunDir ("Sun direction", Vector) = (0,.1,1,0) _SunColor ("Sun", Color) = (1,.8,.5,1) _SunSize ("Sun size", Float) = .03 _Glow ("Glow", Float) = 1
        _Cloud ("Cloud amount", Range(0,1)) = .5 _CloudLit ("Cloud light", Color) = (1,.7,.5,1) _CloudDark ("Cloud shade", Color) = (.4,.3,.4,1) _Stars ("Stars", Range(0,1)) = 0 [NoScaleOffset] _SkyMap ("Painted sky", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #include "Sky.hlsl"
        ENDHLSL
        Pass
        {   // the whole sky as a picture; the lines near the horizon are finer
            Name "Picture" ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.cs = TransformObjectToHClip(p.xyz); o.uv = uv; return o; }
            half4 Frag(V i) : SV_Target { float a = (i.uv.x - .5) * 6.28318531, y = i.uv.y * 2 - 1; y *= abs(y); float r = sqrt(saturate(1 - y * y)); return min(Paint(float3(sin(a) * r, y, cos(a) * r)), 40); }
            ENDHLSL
        }
    }
}
