// Burnt ground round a seat of fire: ash, soot and a creeping glowing edge. Laid over the ground by EduFire; uv runs -1..1.
Shader "Ushqyr/Training/Scorch"
{
    Properties { _Glow("Glow", Float) = 1.6 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -2, -2
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "TrainingFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Glow;
            CBUFFER_END
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; float fog : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A a) { V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.w = TransformObjectToWorld(a.p); o.p = TransformWorldToHClip(o.w); o.uv = a.uv; o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 q = float3(i.w.x, 0, i.w.z);
                float r = length(i.uv) + (Fbm(q * 1.1) - 0.5) * 0.75 + (Noise3(q * 6) - 0.5) * 0.14;
                float burnt = 1 - smoothstep(0.60, 0.74, r), soot = (1 - smoothstep(0.55, 1.0, r)) * 0.55;
                float ash = smoothstep(0.48, 0.8, Fbm(q * 13 + 9) * 0.6 + Noise3(q * 2 + 4) * 0.4) * burnt;
                half3 albedo = lerp(half3(0.015, 0.013, 0.012), half3(0.20, 0.19, 0.18), ash * 0.8);
                float rim = smoothstep(0.035, 0.0, abs(r - 0.655)) * smoothstep(0.5, 0.8, Noise3(q * 3.1 + float3(0, _Time.y * 0.35, 0)));
                float coals = Cracks(q * 8 + Noise3(q * 5) * 0.6);
                albedo *= 0.6 + 0.6 * saturate(coals * 3);
                float bed = smoothstep(0.5, 0.05, r) * smoothstep(0.13, 0.0, coals) * smoothstep(0.25, 0.7, Noise3(q * 2.3 + float3(0, _Time.y * 0.4, 0)));
                float hot = saturate(rim * 0.8 + bed);
                Light sun = GetMainLight();
                half3 c = albedo * (sun.color * saturate(sun.direction.y) + SampleSH(float3(0, 1, 0)));
                c += half3(1, 0.14, 0.015) * hot * _Glow;
                float alpha = saturate(max(burnt * 0.94, soot) + hot) * smoothstep(1.0, 0.9, length(i.uv));
                c = lerp(c, 0.5 + 1.8 * smoothstep(0.75, 0.1, r), _EduThermal);
                c = MixFog(c, i.fog);
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
