// Desert floor (Phase 4 C, rebuilt in Phase 5.2): sandy soil, stony patches, cracked crust and pale wash sand. One
// texture holds the four grounds as brightness (R, G, B, A); each gets its colour here. It is read twice, the second
// time turned and at another size, and noise with the grounds' own relief picks between the two readings, so no tile
// repeats. A macro map over 256 m says where stones and crust lie and varies brightness and warmth; a second, smaller
// reading of it breaks up the edges. Vertex colour B is the wash, G adds stones. Made by build_mojave_ground.py.
// 4 texture samples, 5 with the baked light from a texture.
// Light as in Perfume/Desert: the sun without realtime shadows, its baked shadow at dawn, midday and sunset in
// R, G, B and soft sky shading in A, blended with _PerfumeTone. The baked light comes from the mesh's third UV
// (TEXCOORD2, a Vector4 per vertex), or with "Baked light from texture" from the top-down _LightMap.
// Dissolves and reveals with the world exactly like Perfume/Desert (_Group, PerfumeCommon.hlsl).
Shader "Perfume/Terrain"
{
    Properties
    {
        _BaseColor ("Base Color (tint over everything)", Color) = (1,1,1,1)
        [NoScaleOffset] _DetailMap ("Brightness of R sand, G stony soil, B crust, A wash sand", 2D) = "grey" {}
        _DetailTile ("Tile size in m: first and second reading", Vector) = (2, 2.9, 0, 0)
        _SandColor ("Sandy soil", Color) = (0.6,0.54,0.45,1)
        _StonyColor ("Stony soil", Color) = (0.55,0.5,0.42,1)
        _CrustColor ("Cracked crust", Color) = (0.63,0.57,0.48,1)
        _WashColor ("Wash sand", Color) = (0.68,0.62,0.53,1)
        _HeightBlend ("Height blend (0 plain mix, 1 the relief decides)", Range(0,1)) = 0.7
        _BlendContrast ("Blend sharpness (1 soft, 8 crisp)", Range(1,8)) = 3
        [NoScaleOffset] _MacroMap ("R brightness, G warmth (0.5 none), B stones, A crust", 2D) = "grey" {}
        _MacroArea ("Macro map: centre x, centre z, size, small size (m)", Vector) = (0, 0, 256, 19.7)
        _ScrubColor ("Far plain: tint where low shrubs cover it (A how much)", Color) = (0.8,0.82,0.74,0)
        _ScrubReach ("Far plain: starts at, full at (m)", Vector) = (45, 150, 0, 0)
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
                float4 _BaseColor; float4 _SandColor; float4 _StonyColor; float4 _CrustColor; float4 _WashColor;
                float4 _DetailTile; float4 _MacroArea; float4 _LightArea; float4 _EmissionColor; float4 _ScrubColor; float4 _ScrubReach;
                float _HeightBlend; float _BlendContrast; float _Group; float _NoiseScale;
            CBUFFER_END
            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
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
                half4 macro = SAMPLE_TEXTURE2D(_MacroMap, sampler_DetailMap, (xz - _MacroArea.xy) / _MacroArea.z + 0.5);
                half4 small = SAMPLE_TEXTURE2D(_MacroMap, sampler_DetailMap, xz.yx / _MacroArea.w);
                // The second reading is turned by 37 degrees.
                float2 turned = float2(0.7986 * xz.x - 0.6018 * xz.y, 0.6018 * xz.x + 0.7986 * xz.y);
                half4 one = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, xz / _DetailTile.x);
                half4 two = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, turned / _DetailTile.y + 0.37);
                half4 relief = lerp(one, two, saturate((small.g - 0.5) * 9.0 + 0.5 + (two.r - one.r)));

                // Shares: the wash first, then crust, then stones; sand is what is left. The relief sharpens the edges, so
                // stones stand out of the sand and the crust's cracks fill with it.
                half edge = (small.r - 0.5) * 2.0 + (small.g - 0.5);
                half wash = saturate(i.layers.b);
                half crust = saturate(macro.a * 1.8 + edge * 2.5 - 0.6) * (1.0 - wash);
                half stony = saturate(macro.b * 1.6 + 0.5 * i.layers.g + edge * 2.5 - 0.25) * (1.0 - wash - crust);
                half4 share = half4(max(1.0 - wash - crust - stony, 0.0), stony, crust, wash);
                share = pow(max(share * lerp(half4(1, 1, 1, 1), 2.0 * relief, half(_HeightBlend)), half(0.0001)), half(_BlendContrast));
                share /= dot(share, half4(1, 1, 1, 1));

                float4 bright = 2.0 * relief * share;
                // Sand lies between the stones: grey gaps would make the gravel look like a road, bright stones like terrazzo.
                // Grit rather than stones: a flat picture of stones shows as printed flecks, so the ones that stand out are
                // real (ScatterFlora). The soil between is darker than sand, so stony ground reads as patches from afar.
                float3 stones = _StonyColor.rgb * lerp(0.68, 1.18, smoothstep(0.12, 0.75, 0.6 * relief.y + 0.4 * relief.x)) * (0.8 + 0.4 * relief.y);
                float3 albedo = _SandColor.rgb * bright.x + stones * share.y + _CrustColor.rgb * bright.z + _WashColor.rgb * bright.w;
                float warmth = macro.g - 0.5 + 0.5 * (small.g - 0.5);
                albedo *= _BaseColor.rgb * (2.0 * macro.r) * (0.7 + 0.6 * small.r) * (1.0 + warmth * float3(0.3, 0.0, -0.4));

                // Seen flat from far away, shrubs too small to draw one by one still colour the plain, in drifts; the wash stays pale.
                float far = smoothstep(_ScrubReach.x, _ScrubReach.y, length(xz)) * (1.0 - wash);
                albedo *= lerp(float3(1, 1, 1), _ScrubColor.rgb, saturate(far * _ScrubColor.a * (0.55 + 1.8 * macro.g - 0.45)));

                #if defined(_BAKED_TEXTURE)
                half4 baked = SAMPLE_TEXTURE2D(_LightMap, sampler_LightMap, (xz - _LightArea.xy) / _LightArea.z + 0.5);
                #else
                half4 baked = i.baked;
                #endif

                // Light exactly as Perfume/Desert.
                float3 n = normalize(i.normalWS);
                Light sun = GetMainLight();
                // Grains and small stones catch a low sun that only grazes the flat ground.
                float direct = saturate((dot(n, sun.direction) + 0.14) / 1.14) * dot(baked.rgb, PerfumeToneWeights());
                float3 ambient = SampleSH(n) * (0.8 + 0.3 * n.y) + sun.color * float3(0.14, 0.11, 0.08) * (0.5 - 0.5 * n.y);
                float3 color = albedo * (sun.color * direct + ambient * baked.a) + _EmissionColor.rgb;
                color = MixFog(color, i.fog);
                return half4(PerfumeHaze(color, _Group), 1);
            }
            ENDHLSL
        }
    }
}
