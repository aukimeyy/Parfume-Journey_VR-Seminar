// The Blanche world (linen, wood, flowers, meadow). Sun and sky light were baked apart in Blender
// (Tools/Blender/Blanche/quest_kit.py), as plain amounts without colour, so each tone only brings its own sun and sky colour:
//   colour = photo * (sun colour * baked sun + ambient colour * baked sky)
// Where the two amounts come from:
//   nothing chosen   UV2 of the mesh = (sun, sky) per vertex: flowers, basket, posts
//   _LIGHT_ATLAS     UV2 = place in _LightMap (R sun, G sky): the linen, whose folds need a picture
//   _LIGHT_GROUND    _LightMap seen from above, _Area metres wide around the standing spot: deck, meadow, grass
//   _LIGHT_ITEM      computed as it is held: an ingredient turns in the hand, so only its own hollows (UV2.y) are baked
// Vertex colour R = how far a vertex moves in the wind (0 at pegs and roots). Dissolves and reveals like Perfume/Desert.
Shader "Perfume/Blanche"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BaseMap ("Base Map (alpha: cut-out)", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal strength (0 = not read)", Range(0,2)) = 0
        [NoScaleOffset] _LightMap ("Baked light (R sun, G sky)", 2D) = "white" {}
        _LightTop ("Brightest value in the baked light", Float) = 1.25
        _Area ("Width of the ground light (m)", Float) = 24
        [KeywordEnum(Vertex, Atlas, Ground, Item)] _Light ("Baked light from", Float) = 0
        [Toggle(_CUTOUT)] _Cutout ("Cut-out", Float) = 0
        _Translucency ("Light through a held petal", Range(0,1)) = 0.35
        _Macro ("Meadow: large light and dark patches", Range(0,1)) = 0
        _Wind ("Wind: sway (m), waves per metre, speed, change of light", Vector) = (0,1,1,0)
        _WindDir ("Wind direction (x, z)", Vector) = (0.45, -0.89, 0, 0)
        _Group ("Dissolve Group (1 world, 2-4 spawn groups)", Float) = 1
        _NoiseScale ("Dissolve Noise Scale", Float) = 7
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Toggle] _AlphaToMask ("Soft cut-out edges with MSAA", Float) = 0
        _Fade ("Meadow: gives way to the sky picture's meadow (from m, to m; 0 = never)", Vector) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            Blend [_SrcBlend] [_DstBlend], One [_DstBlend]
            AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local _LIGHT_VERTEX _LIGHT_ATLAS _LIGHT_GROUND _LIGHT_ITEM
            #pragma shader_feature_local_fragment _CUTOUT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _BaseMap_ST; float4 _Wind; float4 _WindDir; float4 _EmissionColor; float4 _Fade;
                float _BumpScale; float _LightTop; float _Area; float _Translucency; float _Macro; float _Group; float _NoiseScale;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_LightMap); SAMPLER(sampler_LightMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float2 light : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float4 uv : TEXCOORD3; // xy photo, zw light
                float2 fogShade : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.uv = float4(TRANSFORM_TEX(v.uv, _BaseMap), v.light);
                #if defined(_LIGHT_GROUND)
                o.uv.zw = p.xz / _Area + 0.5;
                #endif
                // Slow waves that run along with the wind, stronger and weaker as gusts pass.
                float t = _Time.y * _Wind.z;
                float along = dot(p.xz, _WindDir.xy) * _Wind.y, across = dot(p.xz, float2(-_WindDir.y, _WindDir.x)) * _Wind.y;
                float gust = 0.6 + 0.4 * sin(t * 0.41 - along * 0.13 + across * 0.09);
                float2 wave = float2(t * 1.25 - along * 1.3 + across * 1.7 + p.y * _Wind.y * 1.2, t * 2.35 - along * 2.6 - across * 2.9 + p.y * _Wind.y * 2.1);
                float moved = v.color.r * gust;
                float push = dot(sin(wave), float2(0.68, 0.32)) * moved;
                p.xz += _WindDir.xy * (push * _Wind.x);
                p.y += abs(push) * _Wind.x * 0.12;
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                // The cloth catches more and less light as the wave passes through it.
                o.fogShade = float2(ComputeFogFactor(o.positionCS.z), 1.0 + dot(cos(wave), float2(0.6, 0.4)) * moved * _Wind.w);
                return o;
            }

            // White cloth in full sun would burn out: the brightest part bends softly below white.
            float3 Shoulder(float3 c)
            {
                float3 over = max(c - 0.62, 0.0);
                return min(c, 0.62) + 0.36 * (1.0 - exp(-over / 0.36));
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy);
                float alpha = 1.0;
                #if defined(_CUTOUT)
                alpha = saturate((tex.a - 0.5) / max(fwidth(tex.a), 0.0001) + 0.5);
                clip(alpha - 0.02);
                #endif
                float3 albedo = tex.rgb * _BaseColor.rgb;
                UNITY_BRANCH if (_Macro > 0.001)
                {
                    // The same picture very large: no two patches of the meadow look alike, and the repeat is hidden.
                    float large = dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv.xy * 0.061 + 0.37, 3.0).rgb, float3(0.3, 0.6, 0.1));
                    float larger = dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv.yx * 0.0137, 4.0).rgb, float3(0.3, 0.6, 0.1));
                    albedo *= lerp(1.0, clamp((large + larger) * 5.9, 0.55, 1.6), _Macro);
                }

                Light sun = GetMainLight();
                float3 n = normalize(i.normalWS) * (front ? 1.0 : -1.0);
                float relief = 1.0;
                UNITY_BRANCH if (_BumpScale > 0.001)
                {
                    float3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.xy), _BumpScale);
                    float3 side = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w;
                    float3 fine = normalize(bump.x * i.tangentWS.xyz + bump.y * side + bump.z * i.normalWS) * (front ? 1.0 : -1.0);
                    relief = clamp(1.0 + dot(fine - n, sun.direction) * 1.2, 0.35, 1.6);
                    n = fine;
                }

                float2 light;
                #if defined(_LIGHT_ATLAS)
                light = SAMPLE_TEXTURE2D(_LightMap, sampler_LightMap, i.uv.zw).rg * _LightTop;
                #elif defined(_LIGHT_GROUND)
                // Open meadow beyond the baked square.
                float2 edge = abs(i.uv.zw - 0.5);
                float inside = 1.0 - smoothstep(0.42, 0.49, max(edge.x, edge.y));
                light = lerp(float2(0.667, 0.97), SAMPLE_TEXTURE2D(_LightMap, sampler_LightMap, i.uv.zw).rg * _LightTop, inside);
                #elif defined(_LIGHT_ITEM)
                float ndl = dot(n, sun.direction);
                light = float2(saturate(ndl) + saturate(-ndl) * _Translucency, 1.0) * lerp(0.45, 1.0, i.uv.w);
                #else
                light = max(i.uv.zw, float2(0.0, 0.25)); // thin stalks hide from their own sky in the bake
                #endif
                float3 ambient = SampleSH(float3(0, 1, 0));
                float3 color = albedo * (sun.color * (light.x * relief * i.fogShade.y) + ambient * (light.y * lerp(1.0, relief, 0.4)));
                color = Shoulder(color) + _EmissionColor.rgb;
                color = MixFog(color, i.fogShade.x);
                #if defined(_LIGHT_GROUND)
                if (_Fade.y > 0.0)
                    alpha *= 1.0 - smoothstep(_Fade.x, _Fade.y, length(i.positionWS.xz));
                #endif
                return half4(PerfumeHaze(color, _Group), alpha);
            }
            ENDHLSL
        }
    }
}
