// The room around the start panel, before the boutique: seen from inside a dome, each pixel works out where its line of
// sight meets the floor, so the floor has its real depth in both eyes. Drawn first and behind everything; _Shown fades it
// into the glow colour, which is also the camera's background.
Shader "Perfume/Start Room"
{
    Properties
    {
        _Floor ("Floor near the visitor", Color) = (0.62, 0.55, 0.46, 1)
        _Horizon ("Where floor and wall meet", Color) = (0.80, 0.74, 0.65, 1)
        _Wall ("Wall", Color) = (0.86, 0.81, 0.72, 1)
        _Ceiling ("Above", Color) = (0.70, 0.65, 0.58, 1)
        _Radius ("Distance of the wall (m)", Float) = 5
        _Shown ("Shown (0 the plain glow)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Background" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Floor; float4 _Horizon; float4 _Wall; float4 _Ceiling; float _Radius; float _Shown;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 eye = GetCameraPositionWS();
                float3 to = normalize(i.positionWS - eye);
                float2 flat = to.xz / max(length(to.xz), 0.0001);
                // The wall: a circle of _Radius round the middle of the floor.
                float along = dot(eye.xz, flat);
                float wallAt = -along + sqrt(max(along * along - dot(eye.xz, eye.xz) + _Radius * _Radius, 0.01));
                float height = eye.y + to.y / max(length(to.xz), 0.0001) * wallAt;
                float2 floorAt = eye.xz + to.xz * (max(eye.y, 0.1) / max(-to.y, 0.0001));
                float away = saturate(length(floorAt) / _Radius);
                float3 ground = lerp(_Floor.rgb, _Horizon.rgb, away * away);
                // The wall is brightest a little above eye height and darkens towards the ceiling.
                float3 wall = lerp(_Horizon.rgb, _Wall.rgb, smoothstep(0.0, 1.4, height));
                wall = lerp(wall, _Ceiling.rgb, smoothstep(1.8, 5.5, height));
                // Floor and wall meet in a soft curve, not in an edge.
                float3 color = lerp(ground, wall, smoothstep(-0.03, 0.12, height));
                color = lerp(PerfumeGlowColor(), color, _Shown);
                return half4(PerfumeDither(color, i.positionCS.xy), 1.0);
            }
            ENDHLSL
        }
    }
}
