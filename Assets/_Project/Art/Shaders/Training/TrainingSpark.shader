// Sparks that rise from a fire: small round lights, added to the picture.
Shader "Ushqyr/Training/Spark"
{
    Properties { _Light("Brightness", Float) = 6 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+25" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "TrainingFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Light;
            CBUFFER_END
            struct A { float3 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A a) { V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformWorldToHClip(TransformObjectToWorld(a.p)); o.c = a.c; o.uv = a.uv * 2 - 1; return o; }
            half4 Frag(V i) : SV_Target { half d = saturate(1 - dot(i.uv, i.uv)); return half4(i.c.rgb * (d * d * i.c.a * _Light), 0); }
            ENDHLSL
        }
    }
}
