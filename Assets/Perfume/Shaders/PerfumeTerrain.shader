// Desert floor (Phase 4 C): three ground layers blended by vertex colour (R desert pavement, G looser gravel,
// B pale wash sand), each a photo tiled in world XZ at its own size, sharpened by the photos' alpha (height) where
// they meet, and a large macro colour-variation texture over world XZ that breaks the repetition. 4 texture samples.
// Light as in Perfume/Desert: the sun without realtime shadows, its baked shadow at dawn, midday and sunset in
// R, G, B and soft sky shading in A, blended with _PerfumeTone. The vertex colours hold the layers, so the baked light
// comes from the mesh's third UV (TEXCOORD2, a Vector4 per vertex), or with "Baked light from texture" from the
// top-down _LightMap that Perfume/Desert's ground uses (one more texture sample, 5 in all).
// Dissolves and reveals with the world exactly like Perfume/Desert (_Group, PerfumeCommon.hlsl).
Shader "Perfume/Terrain"
{
    Properties
    {
        _BaseColor ("Base Color (tint over everything)", Color) = (1,1,1,1)
        _PavementMap ("R: desert pavement (alpha: height)", 2D) = "grey" {}
        _PavementTint ("Pavement tint", Color) = (1,1,1,1)
        _GravelMap ("G: looser gravel (alpha: height)", 2D) = "grey" {}
        _GravelTint ("Gravel tint", Color) = (1,1,1,1)
        _SandMap ("B: wash sand (alpha: height)", 2D) = "grey" {}
        _SandTint ("Sand tint", Color) = (1,1,1,1)
        _Tiling ("Tile size in m: pavement, gravel, sand", Vector) = (1.5, 2, 3, 0)
        _HeightBlend ("Height blend (0 plain mix, 1 the photos' alpha decides)", Range(0,1)) = 0.5
        _BlendContrast ("Blend sharpness (1 soft, 8 crisp)", Range(1,8)) = 3
        [NoScaleOffset] _MacroMap ("Macro colour variation (grey 0.5 = none)", 2D) = "grey" {}
        _MacroArea ("Macro texture: centre x, centre z, size (m)", Vector) = (0, 0, 160, 0)
        _MacroStrength ("Macro strength", Range(0,1)) = 1
        [Toggle(_BAKED_TEXTURE)] _BakedTexture ("Baked light from texture (else from UV3)", Float) = 0
        [NoScaleOffset] _LightMap ("Baked light of the ground (top-down)", 2D) = "white" {}
        _LightArea ("Baked area: centre x, centre z, size (m)", Vector) = (0,0,48,0)
        _Group ("Dissolve Group (1 world)", Float) = 1
        _NoiseScale ("Dissolve Noise Scale", Float) = 7
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _BAKED_TEXTURE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _PavementTint; float4 _GravelTint; float4 _SandTint;
                float4 _Tiling; float4 _MacroArea; float4 _LightArea; float4 _EmissionColor;
                float _HeightBlend; float _BlendContrast; float _MacroStrength; float _Group; float _NoiseScale;
            CBUFFER_END
            TEXTURE2D(_PavementMap); SAMPLER(sampler_PavementMap);
            TEXTURE2D(_GravelMap);
            TEXTURE2D(_SandMap);
            TEXTURE2D(_MacroMap);
            TEXTURE2D(_LightMap); SAMPLER(sampler_LightMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float4 bakedLight : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half3 layers : TEXCOORD2;
                float fog : TEXCOORD3;
                #if !defined(_BAKED_TEXTURE)
                half4 baked : TEXCOORD4;
                #endif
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
                o.layers = v.color.rgb;
                o.fog = ComputeFogFactor(o.positionCS.z);
                #if !defined(_BAKED_TEXTURE)
                o.baked = half4(v.bakedLight);
                #endif
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);

                float2 xz = i.positionWS.xz;
                half4 pavement = SAMPLE_TEXTURE2D(_PavementMap, sampler_PavementMap, xz / _Tiling.x);
                half4 gravel = SAMPLE_TEXTURE2D(_GravelMap, sampler_PavementMap, xz / _Tiling.y);
                half4 sand = SAMPLE_TEXTURE2D(_SandMap, sampler_PavementMap, xz / _Tiling.z);
                half3 macro = SAMPLE_TEXTURE2D(_MacroMap, sampler_PavementMap, (xz - _MacroArea.xy) / _MacroArea.z + 0.5).rgb;

                // Layer shares from the vertex colours, biased by each photo's height and sharpened, so stones of
                // the pavement poke through the sand at the edge of the wash instead of a soft smear.
                half3 w = max(i.layers, half3(0, 0, 0));
                w /= max(w.x + w.y + w.z, half(0.001));
                half3 heights = half3(pavement.a, gravel.a, sand.a);
                half3 b = pow(max(w * lerp(half3(1, 1, 1), heights, half(_HeightBlend)), half3(0.0001, 0.0001, 0.0001)), half(_BlendContrast));
                b /= max(b.x + b.y + b.z, half(0.0001));

                float3 albedo = pavement.rgb * _PavementTint.rgb * b.x + gravel.rgb * _GravelTint.rgb * b.y + sand.rgb * _SandTint.rgb * b.z;
                albedo *= _BaseColor.rgb * lerp(float3(1, 1, 1), 2.0 * macro, _MacroStrength);

                #if defined(_BAKED_TEXTURE)
                half4 baked = SAMPLE_TEXTURE2D(_LightMap, sampler_LightMap, (xz - _LightArea.xy) / _LightArea.z + 0.5);
                #else
                half4 baked = i.baked;
                #endif

                // Light exactly as Perfume/Desert.
                float3 n = normalize(i.normalWS);
                Light sun = GetMainLight();
                float direct = saturate(dot(n, sun.direction)) * dot(baked.rgb, PerfumeToneWeights());
                float3 ambient = SampleSH(n) * (0.8 + 0.3 * n.y) + sun.color * float3(0.14, 0.11, 0.08) * (0.5 - 0.5 * n.y);
                float3 color = albedo * (sun.color * direct + ambient * baked.a) + _EmissionColor.rgb;
                color = MixFog(color, i.fog);
                return half4(PerfumeHaze(color, _Group), 1);
            }
            ENDHLSL
        }
    }
}
