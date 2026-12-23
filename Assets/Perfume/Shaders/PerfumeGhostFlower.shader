// The ghost flower (Phase 5.5): a cut-out plant like Perfume/Vegetation, with petals that light shines through and that
// glow when the sun stands behind them. Both states of the flower are in one mesh, so the plant is one draw call:
// vertex colour R sway, G petal, A which petals show: 1 always (stems, leaves), 0.75 from midday on (open), 0.25 at
// dawn (half closed). Hidden petals shrink to nothing. Baked light in UV3 (sun per tone in RGB, sky in A).
Shader "Perfume/GhostFlower"
{
    Properties
    {
        _BaseColor ("Petal Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _BaseMap ("Base Map (alpha: cut-out)", 2D) = "white" {}
        _Spots ("Petals: how strongly the spots show", Range(1, 3)) = 1.9
        _Glow ("Petals: light from behind (x), how narrow (y), light all round (z)", Vector) = (0.55, 3, 0.3, 0)
        _Wind ("Wind: slow sway (m), quick flutter (m), speed", Vector) = (0.012, 0.003, 1, 0)
        _WindDir ("Wind direction (x, z)", Vector) = (0.91, 0.41, 0, 0)
        _Group ("Dissolve Group (1 world)", Float) = 1
        _NoiseScale ("Dissolve Noise Scale", Float) = 7
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            AlphaToMask On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _Glow; float4 _Wind; float4 _WindDir;
                float _Group; float _NoiseScale; float _Spots;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 bakedLight : TEXCOORD2;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fog : TEXCOORD3;
                half4 baked : TEXCOORD4;
                half2 petal : TEXCOORD5; // x petal or not, y how much of it shows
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
                float t = _Time.y * _Wind.z;
                float phase = dot(o.positionWS.xz, float2(2.1, 1.3));
                float sway = sin(t * 1.1 + phase) * _Wind.x + sin(t * 3.7 + phase * 3.0 + v.positionOS.y * 4.0) * _Wind.y;
                o.positionWS.xz += _WindDir.xy * (v.color.r * sway);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.baked = half4(v.bakedLight);
                float dawn = PerfumeToneWeights().x;
                float shows = v.color.a > 0.9 ? 1.0 : (v.color.a > 0.5 ? 1.0 - dawn : dawn);
                o.petal = half2(v.color.g, shows);
                if (shows < 0.002)
                    o.positionCS = float4(0.0, 0.0, -2.0, 1.0);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                // One state gives way to the other in fine grain while the tones cross-fade.
                clip(i.petal.y > 0.998 ? 1.0 : i.petal.y - PerfumeNoise(i.positionWS * 260.0));
                float alpha = saturate((tex.a - 0.5) / max(fwidth(tex.a), 0.0001) + 0.5);
                clip(alpha - 0.02);
                // From a metre away the spots blur into the cream: a sharper level of the picture, and more contrast, keep them.
                static const float3 cream = float3(0.80, 0.79, 0.67);
                float3 spotted = SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, -1.0).rgb;
                spotted = max(cream - (cream - spotted) * _Spots, 0.02) * _BaseColor.rgb;
                float3 albedo = lerp(tex.rgb, spotted, i.petal.x);
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
                Light sun = GetMainLight();
                float sunlit = dot(i.baked.rgb, PerfumeToneWeights());
                float ndl = dot(n, sun.direction);
                float leaf = saturate(ndl) + saturate(-ndl) * 0.25;
                // Thin petals: lit alike from both sides, and bright where the eye looks through them towards the sun.
                float through = pow(saturate(dot(-GetWorldSpaceNormalizeViewDir(i.positionWS), sun.direction)), _Glow.y);
                float petal = _Glow.z + (0.8 - _Glow.z) * abs(ndl) + _Glow.x * through;
                // In the shade the petals keep a little of the light that falls through them.
                sunlit = lerp(sunlit, max(sunlit, 0.22), i.petal.x);
                float3 ambient = SampleSH(n) * (0.8 + 0.3 * n.y) + sun.color * float3(0.14, 0.11, 0.08) * (0.5 - 0.5 * n.y);
                float3 color = albedo * (sun.color * (lerp(leaf, petal, i.petal.x) * sunlit) + ambient * max(i.baked.a, 0.4));
                // Petals never burn out: too much light would turn their cream white, or lemon at sunset.
                color /= lerp(1.0, max(1.0, max(color.r, max(color.g, color.b)) / 0.93), i.petal.x);
                color = MixFog(color, i.fog);
                return half4(PerfumeHaze(color, _Group), alpha);
            }
            ENDHLSL
        }
    }
}
