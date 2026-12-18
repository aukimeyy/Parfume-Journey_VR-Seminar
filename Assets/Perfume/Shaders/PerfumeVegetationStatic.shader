// Plants that never move (Phase 4 D: Joshua trees, Mojave yucca, cholla, barrel cactus, far cards): the same as
// Perfume/Vegetation without the wind. Cut-out with soft MSAA edges (alpha to coverage), drawn from both sides.
// Light as in Perfume/Desert: by default from the vertex colours (baked sun shadow per tone in RGB, sky shading in A),
// exactly what "5a Build Mojave Ghost World" writes into objects today; with "Baked light in UV3" from the mesh's third
// UV instead. Dissolves and reveals with the world exactly like Perfume/Desert.
Shader "Perfume/VegetationStatic"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BaseMap ("Base Map (alpha: cut-out)", 2D) = "white" {}
        _Translucency ("Light through the leaves from behind", Range(0,1)) = 0.15
        [Toggle(_BAKED_UV3)] _BakedUV3 ("Baked light in UV3 (else vertex colour)", Float) = 0
        _Group ("Dissolve Group (1 world, 2-4 spawn groups, 5-7 only at dawn, midday, sunset)", Float) = 1
        _NoiseScale ("Dissolve Noise Scale", Float) = 7
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
        [Toggle] _AlphaToMask ("Soft cut-out edges with MSAA (alpha to coverage)", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _BAKED_UV3
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _BaseMap_ST; float4 _EmissionColor;
                float _Translucency; float _Group; float _NoiseScale;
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
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                #if defined(_BAKED_UV3)
                o.baked = half4(v.bakedLight);
                #else
                o.baked = v.color;
                #endif
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                // A sharp edge one pixel wide, which MSAA turns into soft coverage (alpha to coverage).
                float alpha = saturate((tex.a - 0.5) / max(fwidth(tex.a), 0.0001) + 0.5);
                clip(alpha - 0.02);
                float3 albedo = tex.rgb * _BaseColor.rgb;

                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
                Light sun = GetMainLight();
                float sunlit = dot(i.baked.rgb, PerfumeToneWeights());
                float ndl = dot(n, sun.direction);
                float direct = (saturate(ndl) + saturate(-ndl) * _Translucency) * sunlit;
                float3 ambient = SampleSH(n) * (0.8 + 0.3 * n.y) + sun.color * float3(0.14, 0.11, 0.08) * (0.5 - 0.5 * n.y);
                float3 color = albedo * (sun.color * direct + ambient * i.baked.a) + _EmissionColor.rgb;
                color = MixFog(color, i.fog);
                return half4(PerfumeHaze(color, _Group), alpha);
            }
            ENDHLSL
        }
    }
}
