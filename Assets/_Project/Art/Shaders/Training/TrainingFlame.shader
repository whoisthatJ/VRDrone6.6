// A sheet of simulated flame that turns to the eye, stands on its lower edge and leans with the wind.
Shader "Ushqyr/Training/Flame"
{
    Properties
    {
        [NoScaleOffset] _Sheet("Flames (8 x 8)", 2D) = "black" {}
        _Fps("Frames a second", Float) = 30
        _Light("Brightness", Float) = 1.45
        _Cover("Hides what is behind", Range(0,1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "DisableBatching"="True" }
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
            float _Fps, _Light, _Cover;
            CBUFFER_END
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float4 uv : TEXCOORD0; float4 k : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            V Vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 foot = TransformObjectToWorld(float3(0, 0, 0));
                float2 size = float2(length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)), length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21)));
                float3 eye = GetCameraPositionWS() - foot;
                float3 right = normalize(cross(float3(0, 1, 0), eye + float3(0.0001, 0, 0)));
                // Seen from above a standing sheet would be a line: it tips back a little towards the eye.
                float3 up = normalize(lerp(float3(0, 1, 0), normalize(cross(eye, right)), 0.45));
                float seed = Hash31(foot * 3.17);
                float3 w = foot + right * a.p.x * size.x * (seed > 0.5 ? 1 : -1) + up * a.p.y * size.y;
                w.xz += _EduSmokeWind.xz * 0.09 * size.y * a.p.y * a.p.y;
                o.p = TransformWorldToHClip(w);
                float f = frac(_Time.y * _Fps / 64.0 + seed) * 64.0, f0 = floor(f), f1 = fmod(f0 + 1, 64);
                float2 cell = float2(a.uv.x, a.uv.y) * 0.992 + 0.004;
                o.uv = float4((float2(fmod(f0, 8), 7 - floor(f0 / 8)) + cell) / 8, (float2(fmod(f1, 8), 7 - floor(f1 / 8)) + cell) / 8);
                o.k = float4(f - f0, ComputeFogFactor(o.p.z), -TransformWorldToView(w).z, a.p.y);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 t = lerp(SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, i.uv.xy), SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, i.uv.zw), i.k.x);
                float3 light = -log(1.0 - min(t.rgb, 0.985)) / 1.1;       // the sheet stores it through a soft shoulder
                float bright = dot(light, float3(0.5, 0.4, 0.1));
                float near = saturate((i.k.z - 0.3) * 1.5) * lerp(0.35, 1, SoftEdge(i.p, i.k.z, 0.25)) * smoothstep(0.0, 0.09, i.k.w);
                float cover = saturate(max(t.a, bright * 1.6)) * _Cover;
                float3 c = light * _Light;
                // For a thermal camera the hot gas is a bright, soft shape.
                c = lerp(c, saturate(bright * 2.5) * 3.2, _EduThermal);
                c = MixFogColor(c, 0, i.k.y);
                return half4(c, cover) * near;
            }
            ENDHLSL
        }
    }
}
