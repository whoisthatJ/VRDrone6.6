// Puffs of smoke from a rendered sheet that plays once in a puff's life. The sheet holds how the light falls on the puff;
// the sun and the sky of the scene give it its brightness. Particle streams: position, colour, uv, uv2, blend.
Shader "Ushqyr/Training/Smoke"
{
    Properties
    {
        [NoScaleOffset] _Sheet("Puffs (8 x 8)", 2D) = "white" {}
        _Soft("Soft edge, m", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "TrainingFx.hlsl"
            TEXTURE2D(_Sheet); SAMPLER(sampler_Sheet);
            CBUFFER_START(UnityPerMaterial)
            float _Soft;
            CBUFFER_END
            struct A { float3 p : POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float blend : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; float4 k : TEXCOORD1; half3 sky : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 w = TransformObjectToWorld(a.p);
                o.p = TransformWorldToHClip(w);
                o.c = a.c;
                o.uv = a.uv;
                o.sky = SampleSH(half3(0, 0.6, 0)) ;
                o.k = float4(a.blend, ComputeFogFactor(o.p.z), -TransformWorldToView(w).z, 0);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 t = lerp(SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, i.uv.xy), SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, i.uv.zw), i.k.x);
                half alpha = t.a * i.c.a * saturate((i.k.z - 0.4) * 0.8) * SoftEdge(i.p, i.k.z, _Soft);
                alpha *= lerp(1, 0.12, _EduThermal);                      // long infrared goes through smoke
                Light sun = GetMainLight();
                half3 c = i.c.rgb * (t.r * sun.color * 1.15 + i.sky * (0.45 + 0.55 * t.r));
                c = MixFog(c, i.k.y);
                return half4(c * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
