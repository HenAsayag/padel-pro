// Off-screen only: recolours a texture. Pixels near the source hue move to the target colour; whites, greys and other colours stay.
Shader "Hidden/Padel/HueShift"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _From, _Width, _Hue, _Sat, _Val, _Dark; float4 _DarkTo;
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.cs = UnityObjectToClipPos(p); o.uv = uv; return o; }
            float3 ToHsv(float3 c) { float4 K = float4(0, -1. / 3, 2. / 3, -1), p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g)), q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r)); float d = q.x - min(q.w, q.y); return float3(abs(q.z + (q.w - q.y) / (6 * d + 1e-10)), d / (q.x + 1e-10), q.x); }
            float3 ToRgb(float3 c) { float3 p = abs(frac(c.xxx + float3(1, 2. / 3, 1. / 3)) * 6 - 3); return c.z * lerp(1, saturate(p - 1), c.y); }
            float4 Frag(V i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv); float3 h = ToHsv(t.rgb); float d = abs(frac(h.x - _From + .5) - .5); float m = (1 - smoothstep(_Width * .8, _Width, d)) * smoothstep(.15, .35, h.y) * smoothstep(.015, .06, h.z); float3 c = ToRgb(float3(_Hue, saturate(h.y * _Sat), h.z * _Val)); c = lerp(t.rgb, c, m);
                float k = _Dark * (1 - m) * (1 - smoothstep(.02, .09, h.z)); c = lerp(c, _DarkTo.rgb * (.6 + h.z * 18), k); return float4(c, t.a);
            }
            ENDHLSL
        }
    }
}
