// What the fire, smoke and flood of the training scenarios share. Set from EduFire: _EduThermal (1 in the thermal view),
// _EduSoft (1 when the camera gives a depth texture), _EduSmokeWind (the wind that leans flames, m/s).
#ifndef USHQYR_TRAINING_FX
#define USHQYR_TRAINING_FX
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
float _EduThermal, _EduSoft;
float4 _EduSmokeWind;

float Hash31(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
float Noise3(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(Hash31(i), Hash31(i + float3(1, 0, 0)), f.x), lerp(Hash31(i + float3(0, 1, 0)), Hash31(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(Hash31(i + float3(0, 0, 1)), Hash31(i + float3(1, 0, 1)), f.x), lerp(Hash31(i + float3(0, 1, 1)), Hash31(i + float3(1, 1, 1)), f.x), f.y), f.z);
}
float Fbm(float3 p) { return Noise3(p) * 0.53 + Noise3(p * 2.1 + 7.1) * 0.27 + Noise3(p * 4.3 + 3.7) * 0.14 + Noise3(p * 8.7) * 0.06; }

float3 Hash33(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }
// How far a point is from the crack between two lumps: charred wood and coal break into blocks.
float Cracks(float3 p)
{
    float3 i = floor(p), f = p - i;
    float a = 8, b = 8;
    for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
            for (int z = -1; z <= 1; z++)
            {
                float3 c = float3(x, y, z);
                float3 d = c + Hash33(i + c) - f;
                float s = dot(d, d);
                if (s < a) { b = a; a = s; } else b = min(b, s);
            }
    return sqrt(b) - sqrt(a);
}

// 1 where nothing solid is close behind the pixel, falling to 0 where it touches: no straight cut at the ground.
float SoftEdge(float4 positionCS, float eyeDepth, float range)
{
    float2 uv = GetNormalizedScreenSpaceUV(positionCS);
    float scene = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
    return lerp(1.0, saturate((scene - eyeDepth) / range), _EduSoft);
}
#endif
