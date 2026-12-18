// Surface of a landscape whose light was baked by "5a Build Mojave Ghost World": one sun without realtime
// shadows. The baked light has the sun's shadow at dawn, midday and sunset in R, G and B and soft shading in A;
// _PerfumeTone blends between them. Objects carry it in their vertex colours, the ground in a texture seen from above
// (its vertex colours are its tint instead, and its second UV says how much is sand and bare stone, for the detail
// photos tiled over it). Rocks and the slab may use a normal map.
Shader "Perfume/Desert"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BaseMap ("Base Map", 2D) = "white" {}
        [Toggle(_NORMALMAP)] _UseNormalMap ("Normal map", Float) = 0
        [NoScaleOffset][Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Float) = 1
        [Toggle(_GROUND)] _Ground ("Ground (light from the texture)", Float) = 0
        [NoScaleOffset] _DetailMap ("Ground detail: gravel, sand, stone (grey 0.5 = none)", 2D) = "grey" {}
        _DetailTiling ("Ground detail size: near (m), far (m), far share", Vector) = (1.6, 7, 0.35, 0)
        [NoScaleOffset] _LightMap ("Baked light of the ground", 2D) = "white" {}
        _LightArea ("Baked area: centre x, centre z, size (m)", Vector) = (0,0,48,0)
        _Group ("Dissolve Group (1 world, 5-7 only at dawn, midday, sunset)", Float) = 1
        _NoiseScale ("Dissolve Noise Scale", Float) = 7
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        [Toggle(_EMISSIONMASK)] _UseEmissionMask ("Emission only where the mask's red channel is", Float) = 0
        [NoScaleOffset] _EmissionMask ("Emission mask (R: strength)", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Toggle(_ALPHATEST)] _AlphaTest ("Cut-out plant photo (alpha)", Float) = 0
        [Toggle(_WIND)] _UseWind ("Sway in the wind (second UV x = how much)", Float) = 0
        _Wind ("Wind: slow sway (m), quick flutter (m), speed", Vector) = (0.035, 0.008, 1, 0)
        [Toggle] _AlphaToMask ("Soft cut-out edges with MSAA (alpha to coverage)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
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
            #pragma shader_feature_local _GROUND
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _ALPHATEST
            #pragma shader_feature_local _WIND
            #pragma shader_feature_local_fragment _EMISSIONMASK
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _BaseMap_ST; float4 _LightArea; float4 _EmissionColor; float4 _DetailTiling; float4 _Wind; float _Group; float _NoiseScale; float _BumpScale;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_LightMap); SAMPLER(sampler_LightMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
            TEXTURE2D(_EmissionMask); SAMPLER(sampler_EmissionMask);
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float2 mix : TEXCOORD1; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fog : TEXCOORD3;
                half4 color : TEXCOORD4;
                #if defined(_NORMALMAP)
                float4 tangentWS : TEXCOORD5;
                #endif
                #if defined(_GROUND)
                float2 mix : TEXCOORD6;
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
                #if defined(_WIND)
                // A slow sway and a quick flutter, out of step from plant to plant; the foot stays put.
                float t = _Time.y * _Wind.z;
                float phase = dot(o.positionWS.xz, float2(0.31, 0.17));
                o.positionWS.xz += float2(1.0, 0.45) * v.mix.x * (sin(t * 1.1 + phase) * _Wind.x + sin(t * 3.7 + phase * 3.0) * _Wind.y);
                #endif
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.color = v.color;
                #if defined(_NORMALMAP)
                o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                #endif
                #if defined(_GROUND)
                o.mix = v.mix;
                #endif
                return o;
            }
            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);
                half4 photo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                float3 albedo = photo.rgb * _BaseColor.rgb;
                #if defined(_ALPHATEST)
                // A sharp edge one pixel wide, which MSAA turns into soft coverage (alpha to coverage).
                float alpha = saturate((photo.a - 0.5) / max(fwidth(photo.a), 0.0001) + 0.5);
                clip(alpha - 0.02);
                #else
                float alpha = 1.0;
                #endif
                #if defined(_GROUND)
                half4 baked = SAMPLE_TEXTURE2D(_LightMap, sampler_LightMap, (i.positionWS.xz - _LightArea.xy) / _LightArea.z + 0.5);
                albedo *= i.color.rgb;
                // Gravel, sand and stone photos as greyscale around 0.5, at two sizes so the tiling does not show.
                float2 xz = i.positionWS.xz;
                float3 detail = lerp(SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, xz / _DetailTiling.x).rgb,
                                     SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, xz / _DetailTiling.y).rgb, _DetailTiling.z);
                float3 share = float3(saturate(1.0 - i.mix.x - i.mix.y), i.mix.x, i.mix.y);
                albedo *= 2.0 * dot(detail, share);
                #else
                half4 baked = i.color;
                #endif
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
                #if defined(_NORMALMAP)
                float3 bent = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                float3 t = normalize(i.tangentWS.xyz);
                n = normalize(TransformTangentToWorld(bent, half3x3(t, cross(n, t) * i.tangentWS.w, n)));
                #endif
                Light sun = GetMainLight();
                float direct = saturate(dot(n, sun.direction)) * dot(baked.rgb, PerfumeToneWeights());
                // Sky light from above, and a little sunlight thrown back up by the ground.
                float3 ambient = SampleSH(n) * (0.8 + 0.3 * n.y) + sun.color * float3(0.14, 0.11, 0.08) * (0.5 - 0.5 * n.y);
                float3 emission = _EmissionColor.rgb;
                #if defined(_EMISSIONMASK)
                // A soft glow gradient painted into the mask (the musk in its dish), not a flat glowing surface.
                emission *= SAMPLE_TEXTURE2D(_EmissionMask, sampler_EmissionMask, i.uv).r;
                #endif
                float3 color = albedo * (sun.color * direct + ambient * baked.a) + emission;
                color = MixFog(color, i.fog);
                return half4(PerfumeHaze(color, _Group), alpha);
            }
            ENDHLSL
        }
    }
}
