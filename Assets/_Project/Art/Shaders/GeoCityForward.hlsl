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

float4 _GeoGround;      // x: 1 on a stretch of terrain (drawn from the pictures below), y: metres a cell, zw: how much of the pictures a metre is

// which kinds lie on top where two meet: stones and tufts stand over the sand between them
static const half  kGeoRaise[GEO_LAYERS]  = { 0.0, 0.10, 0.12, 0.0, 0.16, 0.0, 0.0, 0.05, 0.0, 0.15, -0.2, 0.2, 0.2 };

float GeoHash(float2 c)
{
    float3 q = frac(float3(c.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

// smooth noise from 0 to 1, one lump a unit
float GeoNoise(float2 x)
{
    float2 i = floor(x), f = x - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(GeoHash(i), GeoHash(i + float2(1, 0)), f.x), lerp(GeoHash(i + float2(0, 1)), GeoHash(i + 1.0), f.x), f.y);
}

// lighter and darker stretches, metres to tens of metres wide, so that a repeated detail never shows as a pattern from the air
half GeoMottle(float2 m)
{
    return (half)(GeoNoise(m / 47.0) * 0.5 + GeoNoise(m / 13.0 + 7.3) * 0.3 + GeoNoise(m / 3.7 + 3.1) * 0.2);
}

// the ground's own pictures (GeoGround.cs): how much of each of eight kinds, and the colour of the green ones and of the rest
TEXTURE2D(_GeoWeightA);             SAMPLER(sampler_GeoWeightA);
TEXTURE2D(_GeoWeightB);
TEXTURE2D(_GeoGreen);
TEXTURE2D(_GeoBare);
static const int kGeoGroundKind[8] = { 4, 3, 2, 1, 7, 11, 12, 0 };

struct GeoGroundMix { half3 colour; int top; int under; half share; };  // share: how much of the lower one shows

// The two strongest kinds of ground at a place. The place is pushed about by noise, so that a border is never a ruled line,
// and the relief of the two decides who shows: tufts reach into the soil, soil lies in the gaps of the paving.
GeoGroundMix GeoMixGround(float2 uv, float2 metres)
{
    float2 push = (float2(GeoNoise(metres / 1.7), GeoNoise(metres / 1.7 + 31.7)) - 0.5) * 1.1
                + (float2(GeoNoise(metres / 0.45 + 11.1), GeoNoise(metres / 0.45 + 57.9)) - 0.5) * 0.35
                + (float2(GeoNoise(metres / 6.3 + 5.7), GeoNoise(metres / 6.3 + 91.3)) - 0.5) * 0.45 * _GeoGround.y;
    uv += push * _GeoGround.zw;
    half4 a = SAMPLE_TEXTURE2D(_GeoWeightA, sampler_GeoWeightA, uv), b = SAMPLE_TEXTURE2D(_GeoWeightB, sampler_GeoWeightA, uv);
    half weight[8] = { a.r, a.g, a.b, a.a, b.r, b.g, b.b, b.a };
    GeoGroundMix m;
    int first = 0, next = 0;
    half best = -1, second = -1;
    for (int i = 0; i < 8; i++)
    {
        if (weight[i] > best) { second = best; next = first; best = weight[i]; first = i; }
        else if (weight[i] > second) { second = weight[i]; next = i; }
    }
    second = max(second, 0.0h);
    m.top = kGeoGroundKind[first];
    m.under = kGeoGroundKind[next];
    m.share = second / max(best + second, 0.001h);
    half3 green = SAMPLE_TEXTURE2D(_GeoGreen, sampler_GeoWeightA, uv).rgb, bare = SAMPLE_TEXTURE2D(_GeoBare, sampler_GeoWeightA, uv).rgb;
    if (m.share < 0.02h) { m.under = m.top; m.share = 0; m.colour = first == 0 ? green : bare; return m; }
    half ha = SAMPLE_TEXTURE2D_ARRAY(_GeoDetail, sampler_GeoDetail, metres / kGeoTile[m.top], m.top).g + kGeoRaise[m.top];
    half hb = SAMPLE_TEXTURE2D_ARRAY(_GeoDetail, sampler_GeoDetail, metres / kGeoTile[m.under], m.under).g + kGeoRaise[m.under];
    // half and half at the border itself; the relief moves that point by up to a third of the way
    half lean = m.share + (hb - ha) * 0.55h * m.share * 2.0h;
    m.share = smoothstep(0.06h, 0.94h, lean);
    half greenness = (first == 0 ? 1.0h - m.share : 0.0h) + (next == 0 ? m.share : 0.0h);
    // where grass runs out it is thin and dry
    half edge = (first == 0 || next == 0) ? saturate(4.0h * greenness * (1.0h - greenness)) : 0.0h;
    m.colour = lerp(bare, green * lerp(half3(1, 1, 1), half3(1.22, 1.04, 0.82), edge * 0.8h), greenness);
    return m;
}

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

    // the ground: one kind passes into the next
    int under = layer;
    half share = 0;
    UNITY_BRANCH
    if (_GeoGround.x > 0.5)
    {
        GeoGroundMix ground = GeoMixGround(input.uv, p.xz);
        layer = ground.top;
        under = ground.under;
        share = ground.share;
        surfaceData.albedo = ground.colour;
    }
    bool wall = an.y < 0.6;
    float2 duv;
    float3 dT, dB;
    if (!wall)            { duv = p.xz; dT = float3(1, 0, 0); dB = float3(0, 0, 1); }
    else if (an.x > an.z) { duv = p.zy; dT = float3(0, 0, 1); dB = float3(0, 1, 0); }
    else                  { duv = p.xy; dT = float3(1, 0, 0); dB = float3(0, 1, 0); }
    duv /= kGeoTile[layer];

    half3 detail = SAMPLE_TEXTURE2D_ARRAY(_GeoDetail, sampler_GeoDetail, duv, layer).rgb;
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
        half2 rx = SAMPLE_TEXTURE2D_ARRAY(_GeoDetailNormal, sampler_GeoDetail, q.zy, layer).rg * 2.0 - 1.0;
        half2 ry = SAMPLE_TEXTURE2D_ARRAY(_GeoDetailNormal, sampler_GeoDetail, q.xz, layer).rg * 2.0 - 1.0;
        half2 rz = SAMPLE_TEXTURE2D_ARRAY(_GeoDetailNormal, sampler_GeoDetail, q.xy, layer).rg * 2.0 - 1.0;
        rockLean = float3(0, rx.y, rx.x) * w.x + float3(ry.x, 0, ry.y) * w.y + float3(rz.x, rz.y, 0) * w.z;
        relief = 0;
    }

    half colourful = kGeoColour[layer], bumpy = kGeoRelief[layer], smooth = kGeoSmooth[layer];
    UNITY_BRANCH
    if (share > 0.004h)
    {
        float2 uvUnder = p.xz / kGeoTile[under];
        half3 d2 = SAMPLE_TEXTURE2D_ARRAY(_GeoDetail, sampler_GeoDetail, uvUnder, under).rgb;
        half2 r2 = SAMPLE_TEXTURE2D_ARRAY(_GeoDetailNormal, sampler_GeoDetail, uvUnder, under).rg * 2.0 - 1.0;
        detail = lerp(detail, d2, share);
        if (wall) r2 = 0;
        relief = lerp(relief, r2, share);
        colourful = lerp(colourful, kGeoColour[under], share);
        bumpy = lerp(bumpy, kGeoRelief[under], share);
        smooth = lerp(smooth, kGeoSmooth[under], share);
    }

    // the facade bands' own relief and glass: u runs along the wall, v up
    half3 facade = half3(0.5, 0.5, 0);
    if (wall) facade = SAMPLE_TEXTURE2D(_GeoFacadeNormal, sampler_GeoFacadeNormal, input.uv).rgb;
    half pane = facade.b;

    half strength = colourful * (1.0 - pane);
    half3 tint = lerp(half3(1, 1, 1), detail * 2.0, strength);
    if (!wall)
    {
        half mottle = GeoMottle(p.xz) - 0.5h;
        tint *= 1.0h + mottle * 0.42h * strength;
        // dry and green stretches of a meadow
        if (layer == 4) tint *= lerp(half3(1, 1, 1), half3(1.16, 1.02, 0.80), saturate(mottle * 2.2h) * (1.0h - share));
    }
    else if (layer >= GEO_FIRST_ROCK) tint *= 0.85h + 0.3h * (half)GeoNoise(float2((p.x + p.z) / 60.0, p.y / 9.0));
    UNITY_BRANCH
    if (layer == 9)
    {
        // leaves: sprays of light and dark, hollows between them, and a ragged edge where the crown meets the sky
        half spray = (half)GeoNoise(float2(p.x + p.y * 0.7, p.z - p.y * 0.6) / 0.42), bough = (half)GeoNoise(float2(p.x - p.y * 0.5, p.z + p.y * 0.8) / 1.3 + 17.0);
        half leafy = spray * 0.6h + bough * 0.4h;
        tint *= 0.5h + leafy;
        half facing = (half)abs(dot(nGeo, normalize(GetWorldSpaceViewDir(p))));
        clip(facing * 1.9h + leafy - 0.62h);
        rockLean = float3(spray - 0.5h, bough - 0.3h, (half)GeoNoise(float2(p.z + p.y, p.x) / 0.5 + 5.0) - 0.5h) * 1.1;
    }
    surfaceData.albedo = saturate(surfaceData.albedo * tint);

    float3 n = nGeo + (dT * relief.x + dB * relief.y + rockLean) * bumpy * (1.0 - pane);
    if (wall)
    {
        float3 along = normalize(cross(float3(0, 1, 0), nGeo));
        n += (along * (facade.r * 2.0 - 1.0) + float3(0, 1, 0) * (facade.g * 2.0 - 1.0)) * 1.5;
    }
    n = normalize(n);

    // a pane is dark and mirrors the sky
    surfaceData.smoothness = lerp(smooth, 0.93, pane);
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
