// Surface of a landscape whose light was baked by "5a Build Mojave Ghost World": one sun without realtime
// shadows. The baked light has the sun's shadow at dawn, midday and sunset in R, G and B and soft shading in A;
// _PerfumeTone blends between them. Objects carry it in their vertex colours, the ground in a texture seen from above
// (its vertex colours are its tint instead, and its second UV says how much is sand and bare stone, for the detail
// photos tiled over it). Rocks and the slab may use a normal map.
// Stones without good UVs (the slab, the plinth) can take their photo and normal map by world position instead
// (_WORLDTILE): the two sides the surface faces most are sampled and blended, so nothing stretches and no seam shows.
// Only for things that never move, or the stone would slide through its pattern.
// The magnolia (_BLOOM, 2026-12-21): its bud dissolves away while its open flower dissolves in through the same noise
// in the object's own space (_Fade 0..1; _FadeIn 1 for the one that appears), a faint gold at the dissolving edge, and
// a soft gold light round the flower's centre (_BloomGlow, _GlowCentre: object-space centre and radius).
// Its pale petals hold back (_PetalShade) and nothing on it passes _Brightest (Phase 6.5): it burnt white at midday.
Shader "Perfume/Desert"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BaseMap ("Base Map", 2D) = "white" {}
        [Toggle(_NORMALMAP)] _UseNormalMap ("Normal map", Float) = 0
        [NoScaleOffset][Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Float) = 1
        [Toggle(_WORLDTILE)] _UseWorldTile ("Photo and normal map by world position (no UVs)", Float) = 0
        _WorldTile ("Size of one tile by world position (m)", Float) = 0.4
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
        [Toggle(_BLOOM)] _UseBloom ("Bloom: fade through noise, gold centre (magnolia)", Float) = 0
        _Fade ("Bloom fade 0..1", Range(0, 1)) = 0
        _FadeIn ("Bloom: appears as the fade rises (1) or disappears (0)", Float) = 0
        _FadeScale ("Bloom noise scale (per m, object space)", Float) = 60
        [HDR] _BloomGlow ("Bloom gold light", Color) = (0,0,0,1)
        _GlowCentre ("Bloom gold light: centre (object space), radius (m)", Vector) = (0,0,0,0)
        _PetalShade ("Bloom: how much of their light the pale petals keep", Range(0, 1)) = 1
        _Brightest ("Bloom: nothing gets brighter than this (linear; bright parts are eased towards it)", Range(0.1, 1)) = 1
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
            #pragma shader_feature_local _WORLDTILE
            #pragma shader_feature_local_fragment _EMISSIONMASK
            #pragma shader_feature_local _BLOOM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _BaseMap_ST; float4 _LightArea; float4 _EmissionColor; float4 _DetailTiling; float4 _Wind; float _Group; float _NoiseScale; float _BumpScale; float _WorldTile;
                float4 _BloomGlow; float4 _GlowCentre; float _Fade; float _FadeIn; float _FadeScale; float _PetalShade; float _Brightest;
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
                #if defined(_NORMALMAP) && !defined(_WORLDTILE)
                float4 tangentWS : TEXCOORD5;
                #endif
                #if defined(_GROUND)
                float2 mix : TEXCOORD6;
                #endif
                #if defined(_BLOOM)
                float3 positionOS : TEXCOORD7;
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
                #if defined(_NORMALMAP) && !defined(_WORLDTILE)
                o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w * GetOddNegativeScale());
                #endif
                #if defined(_GROUND)
                o.mix = v.mix;
                #endif
                #if defined(_BLOOM)
                o.positionOS = v.positionOS.xyz;
                #endif
                return o;
            }
            #if defined(_WORLDTILE)
            // The flat coordinates of p seen along a world axis (axis is 1 for x, y or z, else 0). On the sides the photo
            // lies turned by a quarter, so its grain runs level like the beds of sandstone instead of down like streaks.
            float2 AlongAxis(float3 p, float3 axis)
            {
                return p.yz * axis.x + p.xz * axis.y + p.yx * axis.z;
            }
            // The same the other way round: a slope in those coordinates as a world direction.
            float3 FromAxis(float2 slope, float3 axis)
            {
                return float3(0.0, slope.x, slope.y) * axis.x + float3(slope.x, 0.0, slope.y) * axis.y + float3(slope.y, slope.x, 0.0) * axis.z;
            }
            #endif
            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);
                #if defined(_BLOOM)
                // The same noise for the bud and the open flower (same object space), so what one loses the other gains.
                float3 q = i.positionOS * _FadeScale;
                float bloomNoise = 0.65 * PerfumeNoise(q) + 0.35 * PerfumeNoise(q * 3.7);
                float bloomCut = (bloomNoise - _Fade * 1.06 + 0.03) * (_FadeIn > 0.5 ? -1.0 : 1.0);
                clip(bloomCut);
                // A faint gold where it is dissolving, only while the fade runs.
                float bloomEdge = saturate(1.0 - bloomCut / 0.05) * step(0.001, _Fade) * step(_Fade, 0.999);
                #endif
                #if defined(_WORLDTILE)
                // The two world axes the surface faces most. Each weight is measured from the third axis, so a side has
                // no weight left at the moment it is exchanged for another.
                float3 facing = abs(normalize(i.normalWS));
                float3 first = facing.x >= facing.y && facing.x >= facing.z ? float3(1, 0, 0) : (facing.y >= facing.z ? float3(0, 1, 0) : float3(0, 0, 1));
                float3 second = first.x > 0.5 ? (facing.y >= facing.z ? float3(0, 1, 0) : float3(0, 0, 1))
                              : (first.y > 0.5 ? (facing.x >= facing.z ? float3(1, 0, 0) : float3(0, 0, 1))
                                               : (facing.x >= facing.y ? float3(1, 0, 0) : float3(0, 1, 0)));
                float third = min(facing.x, min(facing.y, facing.z));
                float2 weight = max(float2(dot(facing, first), dot(facing, second)) - third, float2(0.0001, 0.0));
                weight *= weight;
                weight /= weight.x + weight.y;
                // Mip levels from the position itself, so no line shows where the axes change.
                float3 tile = i.positionWS / _WorldTile;
                float3 tileDx = ddx(tile), tileDy = ddy(tile);
                float2 uv1 = AlongAxis(tile, first), dx1 = AlongAxis(tileDx, first), dy1 = AlongAxis(tileDy, first);
                float2 uv2 = AlongAxis(tile, second), dx2 = AlongAxis(tileDx, second), dy2 = AlongAxis(tileDy, second);
                half4 photo = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv1, dx1, dy1) * weight.x
                            + SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv2, dx2, dy2) * weight.y;
                #else
                half4 photo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                #endif
                float3 albedo = photo.rgb * _BaseColor.rgb;
                #if defined(_BLOOM)
                // The petals only: leaves and branch are darker and keep their colour.
                float petal = smoothstep(0.3, 0.55, min(albedo.r, min(albedo.g, albedo.b)));
                albedo *= lerp(1.0, _PetalShade, petal);
                #endif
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
                #if defined(_NORMALMAP) && defined(_WORLDTILE)
                float2 slope1 = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BumpMap, uv1, dx1, dy1), _BumpScale).xy;
                float2 slope2 = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BumpMap, uv2, dx2, dy2), _BumpScale).xy;
                n = normalize(n + FromAxis(slope1, first) * weight.x + FromAxis(slope2, second) * weight.y);
                #elif defined(_NORMALMAP)
                float3 bent = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                float3 t = normalize(i.tangentWS.xyz);
                n = normalize(TransformTangentToWorld(bent, half3x3(t, cross(n, t) * i.tangentWS.w, n)));
                #endif
                Light sun = GetMainLight();
                float direct = saturate(dot(n, sun.direction)) * dot(baked.rgb, PerfumeToneWeights());
                #if defined(_BLOOM)
                // Thin petals let light through: turned away or folded into each other they stay pale, not grey.
                direct = max(direct, 0.4 * petal);
                #endif
                // Sky light from above, and a little sunlight thrown back up by the ground.
                float3 ambient = SampleSH(n) * (0.8 + 0.3 * n.y) + sun.color * float3(0.14, 0.11, 0.08) * (0.5 - 0.5 * n.y);
                float3 emission = _EmissionColor.rgb;
                #if defined(_EMISSIONMASK)
                // A soft glow gradient painted into the mask (the musk in its dish), not a flat glowing surface.
                emission *= SAMPLE_TEXTURE2D(_EmissionMask, sampler_EmissionMask, i.uv).r;
                #endif
                #if defined(_BLOOM)
                float glowNear = _GlowCentre.w > 0.0 ? saturate(1.0 - length(i.positionOS - _GlowCentre.xyz) / _GlowCentre.w) : 0.0;
                emission += _BloomGlow.rgb * (glowNear * glowNear + 0.6 * bloomEdge);
                #endif
                float3 color = albedo * (sun.color * direct + ambient * baked.a) + emission;
                #if defined(_BLOOM)
                // Eased towards the brightest value instead of cut off there, so the folds still show in full sun and glow.
                float knee = 0.55 * _Brightest;
                color = min(color, knee + (_Brightest - knee) * (1.0 - exp(-max(color - knee, 0.0) / (_Brightest - knee))));
                #endif
                color = MixFog(color, i.fog);
                return half4(PerfumeHaze(color, _Group), alpha);
            }
            ENDHLSL
        }
    }
}
