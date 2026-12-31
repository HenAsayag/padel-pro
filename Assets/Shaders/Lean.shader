// Everything on phones and in browsers that is not a player: one light, one shadow, the second light and the sky per corner. One shader for many things keeps the number of changes per picture low.
Shader "Padel/Lean"
{
    Properties
    {
        [MainTexture] _BaseMap ("Colour", 2D) = "white" {} [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1) _Gloss ("Gloss", Range(0,1)) = .3 _Metal ("Metal", Range(0,1)) = 0 _Glass ("Glass", Float) = 0 _Vertex ("Colour of the corners", Float) = 0
        [HideInInspector] _Src ("", Float) = 1 [HideInInspector] _Dst ("", Float) = 0 [HideInInspector] _ZW ("", Float) = 1 [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; half4 _BaseColor; half _Gloss, _Metal, _Glass, _Vertex;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Blend [_Src] [_Dst] ZWrite [_ZW] Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half4 _PadelRim, _PadelRimCol;
            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; }; struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; half3 n : TEXCOORD2; half3 amb : TEXCOORD3; half fog : TEXCOORD4; half3 tint : TEXCOORD5; };
            V Vert(A i) { V o; o.ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; o.n = TransformObjectToWorldNormal(i.n); o.amb = SampleSH(o.n) + _PadelRimCol.rgb * saturate(dot(o.n, _PadelRim.xyz)); o.fog = ComputeFogFactor(o.cs.z); o.tint = lerp(half3(1, 1, 1), i.c.rgb, _Vertex); return o; }
            half4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor; t.rgb *= i.tint; half3 n = normalize(i.n), v = GetWorldSpaceNormalizeViewDir(i.ws); if (!front) n = -n; Light m = GetMainLight(TransformWorldToShadowCoord(i.ws)); half sh = m.shadowAttenuation, nl = saturate(dot(n, m.direction)), fr = Pow4(1 - saturate(dot(n, v))); half3 h = SafeNormalize(m.direction + v); half nh = saturate(dot(n, h));
                if (_Glass > .5) { half f = .06 + .50 * fr; half3 c = SampleSH(reflect(-v, n)) * f + m.color * (pow(nh, 400) * 3 * sh) + i.amb * t.rgb * .3; half a = saturate(f + _BaseColor.a); return half4(lerp(unity_FogColor.rgb * a, c, saturate(ComputeFogIntensity(i.fog))), a); }
                half shin = exp2(3 + _Gloss * 6); half3 sp = lerp(half3(.04, .04, .04), t.rgb, _Metal) * (_Gloss * pow(nh, shin) * (shin + 8) * .06), env = SampleSH(reflect(-v, n)) * lerp(.02 + .25 * fr, .55 + .45 * fr, _Metal) * lerp(half3(1, 1, 1), t.rgb, _Metal) * _Gloss;
                half foot = i.ws.y < -.3 ? 1 : lerp(1, lerp(.50, 1, smoothstep(-.05, .85, i.ws.y)), 1 - abs(n.y)); half3 c = t.rgb * (1 - .7 * _Metal) * (m.color * nl * sh * lerp(1, foot, .5) + i.amb * foot) + sp * m.color * nl * sh + env; return half4(MixFog(c, i.fog), t.a);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float4 Vert(float4 p : POSITION, float3 n : NORMAL) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p.xyz), TransformObjectToWorldNormal(n), _LightDirection))); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); } half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
