// How far every point moved since the last frame: DLSS and the other temporal smoothing need it.
// Before including: Core.hlsl, and PADEL_CUT(uv, cs) when parts are cut out.
#ifndef PADEL_MOTION
#define PADEL_MOTION
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
struct MA { float4 pos : POSITION; float2 uv : TEXCOORD0; float3 old : TEXCOORD4; };
struct MV { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 now : TEXCOORD1; float4 was : TEXCOORD2; };
MV Vert(MA i)
{
    MV o; o.cs = TransformObjectToHClip(i.pos.xyz); o.uv = i.uv; o.now = mul(_NonJitteredViewProjMatrix, mul(UNITY_MATRIX_M, i.pos));
    o.was = mul(_PrevViewProjMatrix, mul(UNITY_PREV_MATRIX_M, unity_MotionVectorsParams.x == 1 ? float4(i.old, 1) : i.pos)); return o;
}
float4 Frag(MV i) : SV_Target
{
#if defined(PADEL_CUT)
    PADEL_CUT(i.uv, i.cs);
#endif
    return float4(CalcNdcMotionVectorFromCsPositions(i.now, i.was), 0, 0);
}
#endif
