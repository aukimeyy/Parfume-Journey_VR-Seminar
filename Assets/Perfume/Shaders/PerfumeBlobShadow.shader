// Soft round contact shadow on a flat quad (UV 0..1), multiplied over the ground. No realtime shadows.
// Phase 4: also lets go while its layer fades into the transition glow, so no dark blob sits on the plain glow.
Shader "Perfume/Blob Shadow"
{
    Properties
    {
        _Strength ("Strength", Range(0,1)) = 0.45
        _Group ("Dissolve Group", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-50" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Blend DstColor Zero
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PerfumeCommon.hlsl"
            #if !defined(PERFUME_TRANSITION_GLOW)
            float PerfumeGlowAmount(float group) { return 0.0; }
            #endif
            CBUFFER_START(UnityPerMaterial)
                float _Strength; float _Group;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PerfumeDissolveClip(_Group, i.positionWS, 7.0);
                float d = length(i.uv - 0.5) * 2.0;
                float s = (1.0 - smoothstep(0.2, 1.0, d)) * _Strength * (1.0 - saturate(_PerfumeDissolve.z)) * (1.0 - PerfumeGlowAmount(_Group));
                return half4(1.0 - s.xxx, 1);
            }
            ENDHLSL
        }
    }
}
