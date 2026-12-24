// The sky itself, for the shader that draws it and the one that paints it into a picture.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Precise.hlsl"
CBUFFER_START(UnityPerMaterial)
half4 _Top, _Mid, _Low, _Ground, _SunColor, _CloudLit, _CloudDark; float4 _SunDir; float _SunSize, _Glow, _Cloud, _Stars;
CBUFFER_END
float H(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
    float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + 1), f.x), f.y); }
    float F(float2 p) { float s = 0, a = .5; for (int i = 0; i < 5; i++) { s += a * N(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 3.1; a *= .5; } return s; }
    half4 Paint(float3 dir)
    {
        float3 d = normalize(dir), s = normalize(_SunDir.xyz); float y = d.y; half3 c = lerp(_Low.rgb, _Mid.rgb, smoothstep(0, .22, y)); c = lerp(c, _Top.rgb, smoothstep(.12, .75, y));
        float ds = saturate(dot(d, s)); c += _SunColor.rgb * (pow(ds, 6) * .16 + pow(ds, 40) * .35 + pow(ds, 400) * .5) * _Glow;
        if (_Stars > 0 && y > 0) { float2 q = d.xz / (1 + y) * 190; float h = H(floor(q)); float2 f = frac(q) - .5; c += step(.985, h) * smoothstep(.28, 0, length(f)) * _Stars * (.4 + frac(h * 91)) * saturate(y * 4) * (.8 + .2 * sin(_Time.y * 2 + h * 900)); }
        float sun = smoothstep(cos(_SunSize), cos(_SunSize * .82), dot(d, s)); 
        if (y > .005)
        {
            float2 q = d.xz / (y + .16) * .75 + _Time.y * .0035; float n = F(q * 1.5 + F(q * .8) * .6), m = F((q + s.xz * .10) * 1.5 + F((q + s.xz * .10) * .8) * .6); float a = smoothstep(1 - _Cloud, 1 - _Cloud + .34, n + .12) * saturate(y * 9); half lit = saturate(.5 + (n - m) * 3.2 + pow(ds, 5) * .7);
            half3 cc = lerp(_CloudDark.rgb, _CloudLit.rgb, lit) + _SunColor.rgb * pow(ds, 24) * .5 * _Glow; c = lerp(c, cc, a * .85); sun *= 1 - a * .9;
        }
        c += sun * _SunColor.rgb * 9 * _Glow; c = lerp(_Ground.rgb, c, smoothstep(-.03, .002, y)); return half4(c, 1);
    }
