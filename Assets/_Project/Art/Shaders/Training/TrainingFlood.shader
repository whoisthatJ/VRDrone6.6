// Flood water: brown with silt, small waves, the sky in it at a low angle, thin at the edge where it meets the ground.
Shader "Ushqyr/Training/Flood"
{
    Properties { _Silt("Water", Color) = (0.47, 0.41, 0.31, 1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-40" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "TrainingFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Silt;
            CBUFFER_END
            struct A { float3 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float2 k : TEXCOORD1; float4 edge : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A a) { V o; UNITY_SETUP_INSTANCE_ID(a); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.w = TransformObjectToWorld(a.p); o.p = TransformWorldToHClip(o.w); o.edge = float4(a.p.xz, length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)), length(float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22))); o.k = float2(ComputeFogFactor(o.p.z), -TransformWorldToView(o.w).z); return o; }
            float Waves(float2 p)
            {
                float t = _Time.y;
                return Noise3(float3(p * 0.55 + t * float2(0.22, 0.13), t * 0.25)) * 0.6 + Noise3(float3(p * 1.7 - t * float2(0.3, -0.2), t * 0.5)) * 0.28 + Noise3(float3(p * 5.1 + t * 0.4, t)) * 0.12;
            }
            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // The shore winds: the sheet is a square, the water is not.
                float2 edge = (0.5 - abs(i.edge.xy)) * i.edge.zw;
                float bank = min(edge.x, edge.y) - Fbm(float3(i.w.xz * 0.07, 2)) * 9 - Noise3(float3(i.w.xz * 0.6, 4)) * 0.8 + 1.5;
                bank = min(bank, length(min(edge, 14)) - 9 - Noise3(float3(i.w.xz * 0.1, 8)) * 5);
                clip(bank);
                float e = 0.12, far = saturate(1 - i.k.y / 260);
                float h = Waves(i.w.xz), hx = Waves(i.w.xz + float2(e, 0)), hz = Waves(i.w.xz + float2(0, e));
                float3 n = normalize(float3((h - hx) / e * 0.16 * far, 1, (h - hz) / e * 0.16 * far));
                float3 v = normalize(GetCameraPositionWS() - i.w);
                float fresnel = 0.03 + 0.97 * pow(1 - saturate(dot(n, v)), 5);
                Light sun = GetMainLight();
                float murk = 0.8 + 0.4 * Fbm(float3(i.w.xz * 0.12, _Time.y * 0.03));
                half3 c = _Silt.rgb * murk * (sun.color * saturate(sun.direction.y) * 0.8 + SampleSH(float3(0, 1, 0)));
                float3 up = reflect(-v, n);
                up.y = abs(up.y);
                half3 sky = max(GlossyEnvironmentReflection(up, 0.08, 1.0), SampleSH(normalize(up + float3(0, 0.4, 0))) * 0.9);
                c = lerp(c, sky, fresnel);
                c += sun.color * pow(saturate(dot(n, normalize(sun.direction + v))), 400) * 1.5;
                float shore = SoftEdge(i.p, i.k.y, 0.45);
                float alpha = lerp(0.35, 0.95, shore) * saturate(bank * 1.5);
                c = lerp(c, c * 0.25, _EduThermal);
                c = MixFog(c, i.k.x);
                return half4(c, alpha);
            }
            ENDHLSL
        }
    }
}
