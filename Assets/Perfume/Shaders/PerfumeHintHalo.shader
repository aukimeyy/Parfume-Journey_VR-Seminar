// The hint halo (2026-12-21): a soft round glow round an ingredient that may be picked up (the magnolia's bud), so the
// hint reads from the standing spot where the emission on a pale object alone does not. One quad (corners at +-0.5 in
// its own x and y), turned to face the eye in the vertex shader (no script), as wide as the object's x scale, and moved
// _TowardsEye metres towards the eye (negative: behind the object, whose own shape then stays clear). Additive (alpha 0), no texture:
// _Color x _Glow (set each frame by BaseIngredient through a property block, 0 when the hint is off) with a smooth
// fall-off from the middle. No light, no fog (it is about 1 m from the eyes). It fades with the world into the transition
// glow (_Group).
Shader "Perfume/HintHalo"
{
    Properties
    {
        [HDR] _Color ("Halo colour", Color) = (0.6, 0.6, 0.56, 1)
        _Glow ("Strength now (0..1, set by script)", Range(0, 1)) = 0
        _Core ("Bright middle (share of the radius)", Range(0, 1)) = 0.25
        _TowardsEye ("Towards the eye (m)", Float) = 0.04
        _Group ("Dissolve Group (1 world, 9 never)", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Cull Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PerfumeCommon.hlsl"
            #if !defined(PERFUME_TRANSITION_GLOW)
            float PerfumeGlowAmount(float group) { return group > 8.5 ? 0.0 : saturate(_PerfumeDissolve.z); }
            #endif
            CBUFFER_START(UnityPerMaterial)
                float4 _Color; float _Glow; float _Core; float _TowardsEye; float _Group;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float strength : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 centre = TransformObjectToWorld(float3(0, 0, 0));
                float size = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                float3 toEye = normalize(GetCameraPositionWS() - centre);
                float3 positionWS = centre + toEye * _TowardsEye + (right * v.positionOS.x + up * v.positionOS.y) * size;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = v.uv;
                o.strength = _Glow * (1.0 - PerfumeGlowAmount(_Group));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.uv * 2.0 - 1.0);
                float k = saturate(1.0 - r);
                // Soft all the way out, brighter towards the middle.
                float fall = k * k * (3.0 - 2.0 * k) * lerp(1.0, 1.0 + 1.5 * saturate(1.0 - r / max(0.01, _Core)), 0.5);
                return half4(_Color.rgb * fall * i.strength, 0.0);
            }
            ENDHLSL
        }
    }
}
