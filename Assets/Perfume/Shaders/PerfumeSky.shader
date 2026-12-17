// Three-colour gradient sky for a large inverted sphere, with optional stars. Part of the world, so it
// dissolves in and out with it; the haze lifts it towards white during a transition.
Shader "Perfume/Sky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.81,0.88,0.94,1)
        _HorizonColor ("Horizon", Color) = (0.95,0.85,0.75,1)
        _GroundColor ("Ground", Color) = (0.7,0.62,0.55,1)
        _Stars ("Stars", Range(0,1)) = 0
        _Group ("Dissolve Group", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+500" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _TopColor; float4 _HorizonColor; float4 _GroundColor; float _Stars; float _Group;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; float3 positionWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                // Always the farthest thing, however far away the mountains stand.
                #if UNITY_REVERSED_Z
                o.positionCS.z = o.positionCS.w * 1e-6;
                #else
                o.positionCS.z = o.positionCS.w * (1.0 - 1e-6);
                #endif
                o.dir = normalize(v.positionOS.xyz);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                // Dissolve on the direction so the far sphere breaks up in large soft patches.
                PerfumeDissolveClip(_Group, _PerfumeHead.xyz + d * 1000.0, 0.12);
                float up = d.y;
                float3 c = up >= 0 ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(up), 0.55))
                                   : lerp(_HorizonColor.rgb, _GroundColor.rgb, saturate(-up * 4.0));
                float star = step(0.9985, PerfumeHash(floor(d * 420.0))) * saturate(up * 3.0) * _Stars;
                c += star * 0.9;
                return half4(PerfumeHaze(c, _Group), 1);
            }
            ENDHLSL
        }
    }
}
