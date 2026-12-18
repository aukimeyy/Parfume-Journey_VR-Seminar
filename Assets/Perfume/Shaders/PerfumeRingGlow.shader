// An engraved circle in the slab stone (Phase 4 E), drawn on a flat quad (UV 0..1, pivot in its centre) laid just
// above the stone. The groove darkens the stone, with its wall that faces away from the sun in deeper shade; when a
// script raises _Glow (0..1, while the bottle or the test paper is held near it) the groove fills with a soft warm light
// that spills a little onto the stone around it, breathing very slowly. Nothing shows outside the ring.
// Premultiplied: the groove's shade multiplies the stone, the glow adds to it. Dissolves with the world (_Group) and
// lets go while the world fades into the transition glow. No fog (it is 1 m from the eyes).
Shader "Perfume/RingGlow"
{
    Properties
    {
        _Glow ("Glow (0 off, 1 full; set by script)", Range(0,1)) = 0
        _GlowColor ("Glow colour", Color) = (1.0,0.80,0.56,1)
        _RingRadius ("Ring radius (0..1 of the quad's half size)", Range(0.1,0.95)) = 0.8
        _RingWidth ("Groove width (same units)", Range(0.005,0.2)) = 0.045
        _Engrave ("Groove shade", Range(0,1)) = 0.4
        _Halo ("Glow spilling onto the stone", Range(0,1)) = 0.3
        _HaloWidth ("Spill width (same units)", Range(0.01,0.5)) = 0.1
        _Breath ("Slow breathing of the glow", Range(0,0.5)) = 0.1
        _Group ("Dissolve Group (1 world)", Float) = 1
        _NoiseScale ("Dissolve Noise Scale", Float) = 7
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-40" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Cull Back
            Blend One OneMinusSrcAlpha
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"
            #if !defined(PERFUME_TRANSITION_GLOW)
            // Older PerfumeCommon.hlsl: fade with the haze instead.
            float PerfumeGlowAmount(float group) { return group > 8.5 ? 0.0 : saturate(_PerfumeDissolve.z); }
            #endif
            CBUFFER_START(UnityPerMaterial)
                float4 _GlowColor;
                float _Glow; float _RingRadius; float _RingWidth; float _Engrave; float _Halo; float _HaloWidth; float _Breath;
                float _Group; float _NoiseScale;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 centreWS : TEXCOORD2;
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
                o.centreWS = TransformObjectToWorld(float3(0, 0, 0));
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);

                float r = length(i.uv * 2.0 - 1.0);
                float aa = max(fwidth(r), 0.0001);
                float halfWidth = _RingWidth * 0.5;
                float d = abs(r - _RingRadius);
                float groove = 1.0 - smoothstep(halfWidth - aa, halfWidth + aa, d);

                // Across the groove: -1 at its inner edge, +1 at its outer edge. The inner wall faces outwards, the
                // outer wall inwards; the wall turned towards the sun is lighter, the other in shade.
                Light sun = GetMainLight();
                float across = clamp((r - _RingRadius) / max(halfWidth, 0.0001), -1.0, 1.0);
                float2 outward = i.positionWS.xz - i.centreWS.xz;
                outward /= max(length(outward), 0.0001);
                float2 sunFlat = sun.direction.xz;
                float sunSide = dot(outward, sunFlat / max(length(sunFlat), 0.0001));
                float wallToSun = -across * sunSide; // > 0: this wall faces the sun
                float shade = groove * _Engrave * saturate(0.7 - 0.5 * wallToSun * abs(across));

                float breath = 1.0 + _Breath * sin(_Time.y * 1.3);
                float halo = exp(-(d * d) / max(_HaloWidth * _HaloWidth, 0.000001)) * _Halo * saturate((1.0 - r) / 0.08);
                float glow = _Glow * breath * (groove + halo);

                float fade = 1.0 - PerfumeGlowAmount(_Group);
                float3 color = _GlowColor.rgb * glow * fade;
                float alpha = shade * (1.0 - 0.8 * _Glow) * fade;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
