// Charred timber that still glows in its cracks.
Shader "Ushqyr/Training/Embers"
{
    Properties { _Glow("Glow", Float) = 3 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "TrainingFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Glow;
            CBUFFER_END
            struct A { float3 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float3 o : TEXCOORD2; float fog : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w = TransformObjectToWorld(a.p);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(a.n);
                o.o = a.p;
                o.fog = ComputeFogFactor(o.p.z);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.n);
                float grain = Fbm(i.o * 11), crack = Cracks(i.o * 16 + (grain - 0.5) * 0.8);
                half3 albedo = lerp(half3(0.012, 0.011, 0.010), half3(0.16, 0.15, 0.14), smoothstep(0.55, 0.8, grain) * saturate(n.y));   // ash lies on top
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.w));
                half3 c = albedo * (sun.color * saturate(dot(n, sun.direction)) * sun.shadowAttenuation + SampleSH(n));
                float heart = saturate(1.15 - length(i.o.xz) * 0.95) * (0.65 + 0.35 * saturate(-n.y + 0.4));
                float breath = 0.55 + 0.45 * Noise3(i.o * 3 + float3(0, _Time.y * 0.7, 0));
                float hot = heart * breath * (smoothstep(0.16, 0.0, crack) + 0.22 * smoothstep(0.4, 0.75, Noise3(i.o * 4 + 20)) * (0.4 + grain));
                c += lerp(half3(0.9, 0.09, 0.01), half3(1, 0.42, 0.09), saturate(hot)) * hot * _Glow;
                c = lerp(c, 3.2, _EduThermal);
                c = MixFog(c, i.fog);
                return half4(c, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
