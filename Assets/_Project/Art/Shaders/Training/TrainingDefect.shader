// A fault on a structure: flaking paint, rust that has run down, cracks, and the ring an inspector has sprayed round it.
// uv runs -1..1 over the patch. Laid on the surface; the ring keeps it findable from several metres.
Shader "Ushqyr/Training/Defect"
{
    Properties { _Ring("Ring", Color) = (1, 0.78, 0.02, 1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-60" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "TrainingFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Ring;
            CBUFFER_END
            struct A { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(a.p);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(a.n);
                o.uv = float4(a.uv, Hash31(floor(TransformObjectToWorld(float3(0, 0, 0)) * 4)) * 40, ComputeFogFactor(o.p.z));
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.uv.xy;
                float3 q = float3(uv, i.uv.z);
                // The bare, rusted place with a ragged edge; below it the rust has run.
                float r = length(uv * float2(1.15, 1.0)) + (Fbm(q * 2.6) - 0.5) * 0.75;
                float bare = 1 - smoothstep(0.50, 0.56, r);
                float run = smoothstep(0.45, 0.75, Noise3(float3(uv.x * 9, uv.y * 0.8, i.uv.z))) * smoothstep(0.1, -0.3, uv.y) * smoothstep(-0.98, -0.55, uv.y) * smoothstep(0.62, 0.35, abs(uv.x));
                float grain = Fbm(q * 9);
                half3 rust = lerp(half3(0.10, 0.028, 0.010), half3(0.40, 0.14, 0.035), grain);
                // Cracks: thin lines where a warped noise crosses its middle.
                float2 bent = uv + (float2(Noise3(q * 3), Noise3(q * 3 + 11)) - 0.5) * 0.5;
                float crack = min(abs(Noise3(float3(bent * 2.3, i.uv.z + 5)) - 0.5), abs(Noise3(float3(bent * 3.7, i.uv.z + 9)) - 0.5) * 1.5);
                crack = (1 - smoothstep(0.008, 0.028, crack)) * smoothstep(0.85, 0.55, length(uv));
                half3 albedo = lerp(rust, half3(0.012, 0.010, 0.010), crack);
                float alpha = saturate(max(bare, run * 0.7) + crack);
                // The sprayed ring.
                float ring = 1 - smoothstep(0.035, 0.075, abs(length(uv) - 0.88 + (Noise3(q * 2 + 3) - 0.5) * 0.06));
                ring *= 0.75 + 0.25 * smoothstep(0.2, 0.6, Noise3(q * 22));
                albedo = lerp(albedo, _Ring.rgb, ring);
                alpha = max(alpha, ring);
                float3 n = normalize(i.n + (float3(grain, Fbm(q * 9 + 5), Fbm(q * 9 + 8)) - 0.5) * bare * 0.8);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.w));
                half3 c = albedo * (sun.color * saturate(dot(n, sun.direction)) * sun.shadowAttenuation + SampleSH(n));
                c = MixFog(c, i.uv.w);
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
