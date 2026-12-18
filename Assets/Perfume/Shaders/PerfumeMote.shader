// Floating motes (Phase 4 F): small, soft, warm pollen-like particles for the world's particle systems. Each particle
// quad draws a round soft dot made in the shader (no texture), its centre at _Core of the quad's half size, so a mote
// looks smaller and softer than the old textured dot of the same particle size. Particle colour x _Tint, soft
// premultiplied blend (_Additive adds a little glow, 1 = fully additive like the old material). Motes fade out when
// closer to the eye than _NearFade, so none sits like dust on the lens or between the eyes and the bottle.
// They fade with the world into the transition glow (_Group). No soft particles (no depth texture).
Shader "Perfume/Mote"
{
    Properties
    {
        _Tint ("Warm tint (x particle colour; alpha: opacity)", Color) = (1.0,0.86,0.66,0.7)
        _Core ("Dot size (0..1 of the quad)", Range(0.1,1)) = 0.5
        _Additive ("Glow (0 soft blend, 1 additive)", Range(0,1)) = 0.2
        _NearFade ("Fade out closer than (m): gone at x, full at y", Vector) = (0.35, 0.8, 0, 0)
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
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PerfumeCommon.hlsl"
            #if !defined(PERFUME_TRANSITION_GLOW)
            // Older PerfumeCommon.hlsl: fade with the haze instead.
            float PerfumeGlowAmount(float group) { return group > 8.5 ? 0.0 : saturate(_PerfumeDissolve.z); }
            #endif
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint; float4 _NearFade; float _Core; float _Additive; float _Group;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float fog : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                float nearFade = smoothstep(_NearFade.x, _NearFade.y, distance(positionWS, GetCameraPositionWS()));
                o.color = half4(v.color.rgb * _Tint.rgb, v.color.a * _Tint.a * nearFade * (1.0 - PerfumeGlowAmount(_Group)));
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r = length(i.uv * 2.0 - 1.0) / _Core;
                float k = saturate(1.0 - r);
                float alpha = i.color.a * k * k * (3.0 - 2.0 * k);
                float3 color = MixFog(float3(i.color.rgb), i.fog);
                return half4(color * alpha, alpha * (1.0 - _Additive));
            }
            ENDHLSL
        }
    }
}
