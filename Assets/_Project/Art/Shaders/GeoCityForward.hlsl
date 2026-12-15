// The forward pass of "Ushqyr/Geo City": URP's lit fragment with the surface made richer before it is lit.
#ifndef GEO_CITY_FORWARD_INCLUDED
#define GEO_CITY_FORWARD_INCLUDED

#ifndef REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
#define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
#endif

#include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

TEXTURE2D(_GeoMask);
TEXTURE2D(_GeoFacadeNormal);        SAMPLER(sampler_GeoFacadeNormal);
TEXTURE2D_ARRAY(_GeoDetail);        SAMPLER(sampler_GeoDetail);
TEXTURE2D_ARRAY(_GeoDetailNormal);

// the kinds of surface, in the order of GeoCityLook.Layers:
// plain, asphalt, paving, dirt, grass, plaster, brick, gravel, sheet, foliage, water, granite, sandstone
#define GEO_LAYERS 13
#define GEO_FIRST_ROCK 11
// metres one tile of each covers; how strongly its colour and its relief show; how smooth it is
static const float kGeoTile[GEO_LAYERS]   = { 4.0, 3.0, 3.0, 4.0, 3.0, 4.0, 2.2, 3.0, 2.0, 2.5, 4.0, 7.0, 9.0 };
static const half  kGeoColour[GEO_LAYERS] = { 0.0, 1.0, 0.9, 1.0, 1.0, 0.6, 0.85, 1.0, 0.7, 1.0, 0.0, 1.0, 1.0 };
static const half  kGeoRelief[GEO_LAYERS] = { 0.0, 0.8, 0.5, 0.9, 0.9, 0.4, 0.8, 0.9, 0.9, 1.1, 0.0, 1.1, 1.0 };
static const half  kGeoSmooth[GEO_LAYERS] = { 0.15, 0.22, 0.18, 0.04, 0.04, 0.08, 0.08, 0.08, 0.42, 0.06, 0.92, 0.12, 0.06 };

void GeoCityFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    // what kind of surface this is: the palette's mask is one pixel wide, a terrain's has a pixel for each cell
    int layer = clamp((int)round(SAMPLE_TEXTURE2D_LOD(_GeoMask, sampler_PointClamp, input.uv, 0).r * 255.0), 0, GEO_LAYERS - 1);

    // the detail lies on the world, in metres, on the plane the surface faces most
    float3 nGeo = normalize(input.normalWS);
    float3 an = abs(nGeo);
    float3 p = input.positionWS;
    bool wall = an.y < 0.6;
    float2 duv;
    float3 dT, dB;
    if (!wall)            { duv = p.xz; dT = float3(1, 0, 0); dB = float3(0, 0, 1); }
    else if (an.x > an.z) { duv = p.zy; dT = float3(0, 0, 1); dB = float3(0, 1, 0); }
    else                  { duv = p.xy; dT = float3(1, 0, 0); dB = float3(0, 1, 0); }
    duv /= kGeoTile[layer];

    half3 detail = SAMPLE_TEXTURE2D_ARRAY(_GeoDetail, sampler_GeoDetail, duv, layer).rgb;
    // the same detail seven times larger breaks the repeat that shows from the air
    half3 wide = SAMPLE_TEXTURE2D_ARRAY(_GeoDetail, sampler_GeoDetail, duv * 0.137 + 0.37, layer).rgb;
    half2 relief = SAMPLE_TEXTURE2D_ARRAY(_GeoDetailNormal, sampler_GeoDetail, duv, layer).rg * 2.0 - 1.0;

    float3 rockLean = 0;
    UNITY_BRANCH
    if (layer >= GEO_FIRST_ROCK)
    {
        // rock turns every way: all three planes, each as much as the surface faces it, so no seam shows where one hands over
        float3 w = an * an * an * an;
        w /= w.x + w.y + w.z;
        float3 q = p / kGeoTile[layer];
        // the two upright planes share their height, so beds of rock run on round a corner
        detail = SAMPLE_TEXTURE2D_ARRAY(_GeoDetail, sampler_GeoDetail, q.zy, layer).rgb * w.x
               + SAMPLE_TEXTURE2D_ARRAY(_GeoDetail, sampler_GeoDetail, q.xz, layer).rgb * w.y
               + SAMPLE_TEXTURE2D_ARRAY(_GeoDetail, sampler_GeoDetail, q.xy, layer).rgb * w.z;
        wide = SAMPLE_TEXTURE2D_ARRAY(_GeoDetail, sampler_GeoDetail, float2((q.x + q.z) * 0.06, q.y * 0.17) + 0.37, layer).rgb;
        half2 rx = SAMPLE_TEXTURE2D_ARRAY(_GeoDetailNormal, sampler_GeoDetail, q.zy, layer).rg * 2.0 - 1.0;
        half2 ry = SAMPLE_TEXTURE2D_ARRAY(_GeoDetailNormal, sampler_GeoDetail, q.xz, layer).rg * 2.0 - 1.0;
        half2 rz = SAMPLE_TEXTURE2D_ARRAY(_GeoDetailNormal, sampler_GeoDetail, q.xy, layer).rg * 2.0 - 1.0;
        rockLean = float3(0, rx.y, rx.x) * w.x + float3(ry.x, 0, ry.y) * w.y + float3(rz.x, rz.y, 0) * w.z;
        relief = 0;
    }

    // the facade bands' own relief and glass: u runs along the wall, v up
    half3 facade = half3(0.5, 0.5, 0);
    if (wall) facade = SAMPLE_TEXTURE2D(_GeoFacadeNormal, sampler_GeoFacadeNormal, input.uv).rgb;
    half pane = facade.b;

    half strength = kGeoColour[layer] * (1.0 - pane);
    half3 tint = lerp(half3(1, 1, 1), detail * 2.0, strength) * lerp(half3(1, 1, 1), wide * 2.0, strength * 0.6);
    surfaceData.albedo = saturate(surfaceData.albedo * tint);

    float3 n = nGeo + (dT * relief.x + dB * relief.y + rockLean) * kGeoRelief[layer] * (1.0 - pane);
    if (wall)
    {
        float3 along = normalize(cross(float3(0, 1, 0), nGeo));
        n += (along * (facade.r * 2.0 - 1.0) + float3(0, 1, 0) * (facade.g * 2.0 - 1.0)) * 1.5;
    }
    n = normalize(n);

    // a pane is dark and mirrors the sky
    surfaceData.smoothness = lerp(kGeoSmooth[layer], 0.93, pane);
    surfaceData.metallic = 0;
    surfaceData.occlusion = 1;

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    inputData.normalWS = n;
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

    InitializeBakedGIData(input, inputData);

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
    color.rgb = MixFog(color.rgb, inputData.fogCoord);
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent());

    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
