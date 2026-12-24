// Apple chips really round "half" to 16 bits. The computer look needs the full range (tight highlights, many bright lights),
// so on a Mac everything after this line uses 32 bits. Include it after Unity's own files.
#if defined(SHADER_API_METAL) && !defined(SHADER_API_MOBILE)
#define half float
#define half2 float2
#define half3 float3
#define half4 float4
#define half3x3 float3x3
#endif
