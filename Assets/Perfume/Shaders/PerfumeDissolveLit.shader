// Simple lit surface for the entrance and the worlds: main light, additional lights, flat/SH ambient,
// one Blinn highlight, emission, fog, and the shared noise dissolve plus transition haze.
Shader "Perfume/Dissolve Lit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BaseMap ("Base Map", 2D) = "white" {}
        [Toggle] _PBRMaps ("Use PBR maps (normal, roughness in G, occlusion in R)", Float) = 0
        _BumpMap ("Normal Map (tangent space, GL)", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Float) = 1
        _RoughMap ("Roughness Map (G)", 2D) = "white" {}
        _OcclusionMap ("Occlusion Map (R)", 2D) = "white" {}
        _Smoothness ("Smoothness", Range(0,1)) = 0.3
        _Specular ("Specular Strength", Range(0,1)) = 0.25
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _Group ("Dissolve Group (0 entrance, 1 world, 2-4 world layers, 9 never)", Float) = 0
        _NoiseScale ("Dissolve Noise Scale", Float) = 7
        [HDR] _EdgeColor ("Dissolve Edge", Color) = (1.2,1.1,0.95,1)
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0
        [NoScaleOffset] _ReflCube ("Reflection Cubemap", Cube) = "black" {}
        _Reflectivity ("Reflectivity", Range(0,1)) = 0
        _BackPlain ("Back faces untextured", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float _Smoothness;
                float _Specular;
                float4 _EmissionColor;
                float _Group;
                float _NoiseScale;
                float4 _EdgeColor;
                float _Cutoff;
                float _Reflectivity;
                float _BackPlain;
                float _PBRMaps;
                float _BumpScale;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); TEXTURE2D(_RoughMap); TEXTURE2D(_OcclusionMap);
            TEXTURECUBE(_ReflCube); SAMPLER(sampler_ReflCube);

            // Cotangent frame from screen-space derivatives, so no tangent attribute is needed.
            float3x3 PerfumeTangentFrame(float3 N, float3 p, float2 uv)
            {
                float3 dp1 = ddx(p), dp2 = ddy(p);
                float2 duv1 = ddx(uv), duv2 = ddy(uv);
                float3 dp2perp = cross(dp2, N), dp1perp = cross(N, dp1);
                float3 T = dp2perp * duv1.x + dp1perp * duv2.x;
                float3 B = dp2perp * duv1.y + dp1perp * duv2.y;
                float invmax = rsqrt(max(dot(T, T), dot(B, B)) + 1e-8);
                return float3x3(T * invmax, B * invmax, N);
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fog : TEXCOORD3;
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
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float edge = PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                clip(tex.a - _Cutoff);
                if (!front && _BackPlain > 0.5)
                    tex = half4(1, 1, 1, 1);
                float3 albedo = tex.rgb * _BaseColor.rgb;
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
                float smoothness = _Smoothness;
                float ao = 1.0;
                if (_PBRMaps > 0.5)
                {
                    float3 tn = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv));
                    tn.xy *= _BumpScale;
                    n = normalize(mul(tn, PerfumeTangentFrame(n, i.positionWS, i.uv)));
                    smoothness = 1.0 - SAMPLE_TEXTURE2D(_RoughMap, sampler_BaseMap, i.uv).g;
                    ao = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_BaseMap, i.uv).r;
                }
                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float shininess = exp2(10.0 * smoothness + 1.0);

                Light main = GetMainLight();
                float3 diffuse = main.color * saturate(dot(n, main.direction));
                float3 spec = main.color * pow(saturate(dot(n, normalize(main.direction + viewDir))), shininess) * _Specular * smoothness;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint li = 0u; li < count; ++li)
                {
                    Light l = GetAdditionalLight(li, i.positionWS);
                    float3 c = l.color * l.distanceAttenuation;
                    diffuse += c * saturate(dot(n, l.direction));
                    spec += c * pow(saturate(dot(n, normalize(l.direction + viewDir))), shininess) * _Specular * smoothness;
                }
                #endif
                float3 color = albedo * ao * (diffuse + SampleSH(n)) + spec + _EmissionColor.rgb + _EdgeColor.rgb * edge;
                if (_Reflectivity > 0.001)
                {
                    float fresnel = 0.25 + 0.75 * pow(1.0 - saturate(dot(n, viewDir)), 4.0);
                    float3 refl = SAMPLE_TEXTURECUBE(_ReflCube, sampler_ReflCube, reflect(-viewDir, n)).rgb;
                    color += refl * _Reflectivity * fresnel;
                }
                color = MixFog(color, i.fog);
                return half4(PerfumeHaze(color, _Group), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _BaseMap_ST; float _Smoothness; float _Specular; float4 _EmissionColor;
                float _Group; float _NoiseScale; float4 _EdgeColor; float _Cutoff; float _Reflectivity; float _BackPlain;
                float _PBRMaps; float _BumpScale;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);
                return 0;
            }
            ENDHLSL
        }
    }
}
