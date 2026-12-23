// Plants that sway (Phase 4 D: grass, flowers, creosote tips): a cut-out photo or leaf texture with soft MSAA edges
// (alpha to coverage, like Perfume/Desert's plant cards), drawn from both sides, with a subtle wind sway weighted by
// the vertex colour's red channel (0 = still, at the foot; 1 = full sway, at the tips).
// Light as in Perfume/Desert (baked sun shadow per tone in RGB, sky shading in A). The vertex colours carry the sway,
// so the baked light comes from the mesh's third UV (TEXCOORD2, a Vector4 per vertex) when "Baked light in UV3" is on,
// otherwise from the constant _UnbakedLight. Dissolves and reveals with the world exactly like Perfume/Desert.
// Naseberry (2026-12-21): plants whose foot (UV3 = x, z, 1) lies within _PerfumeRevive.x metres of the standing spot
// turn towards _PerfumeReviveTint by _PerfumeRevive.y, the whole plant at once (globals set by WorldRig; 0 = no change).
// Before the tint their own colour is kept only by the share _PerfumeRevive.z, so yellow grass and grey shrubs turn the same
// green. Each plant has its own strength and hue, and the change runs out towards the radius (Phase 6.5).
// Far plants (_FarBlend: from, to, share) take on _FarTint, the scrub's colour in the distance picture behind them.
// The same shader without sway: Perfume/VegetationStatic.
Shader "Perfume/Vegetation"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BaseMap ("Base Map (alpha: cut-out)", 2D) = "white" {}
        _Translucency ("Light through the leaves from behind", Range(0,1)) = 0.25
        [Toggle(_BAKED_UV3)] _BakedUV3 ("Baked light in UV3 (else _UnbakedLight)", Float) = 0
        _UnbakedLight ("Light when not baked: dawn, midday, sunset sun, sky", Vector) = (1,1,1,0.9)
        _Wind ("Wind: slow sway (m), quick flutter (m), speed", Vector) = (0.03, 0.006, 1, 0)
        _WindDir ("Wind direction (x, z)", Vector) = (0.91, 0.41, 0, 0)
        _FarTint ("Colour of the far plants", Color) = (0.5, 0.45, 0.35, 1)
        _FarBlend ("Far plants: from (m), to (m), share of that colour", Vector) = (100, 130, 0, 0)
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
                float4 _BaseColor; float4 _BaseMap_ST; float4 _UnbakedLight; float4 _Wind; float4 _WindDir; float4 _EmissionColor; float4 _FarTint; float4 _FarBlend;
                float _Translucency; float _Group; float _NoiseScale;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            // Globals, not per material: x radius (m), y amount 0..1; tint rgb.
            float4 _PerfumeRevive;
            float4 _PerfumeReviveTint;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 bakedLight : TEXCOORD2;
                float4 foot : TEXCOORD3;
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
                half2 revive : TEXCOORD5;
                half2 card : TEXCOORD6;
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
                // A slow sway and a quick flutter, out of step from plant to plant and from tip to tip.
                float t = _Time.y * _Wind.z;
                float phase = dot(o.positionWS.xz, float2(0.31, 0.17));
                float sway = sin(t * 1.1 + phase) * _Wind.x + sin(t * 3.7 + phase * 3.0 + v.positionOS.y * 4.0) * _Wind.y;
                o.positionWS.xz += _WindDir.xy * (v.color.r * sway);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                #if defined(_BAKED_UV3)
                o.baked = half4(v.bakedLight);
                #else
                o.baked = half4(_UnbakedLight);
                #endif
                // The whole plant or none of it: judged at its foot, only where a foot was written (z = 1).
                float away = length(v.foot.xy);
                float2 own = frac(sin(float2(dot(v.foot.xy, float2(12.9898, 78.233)), dot(v.foot.xy, float2(39.346, 11.135)))) * 43758.5453);
                float reach = max(_PerfumeRevive.x, 0.001);
                o.revive = half2(v.foot.z * (1.0 - smoothstep(0.4 * reach, reach, away)) * lerp(0.6, 1.0, own.x) * saturate(_PerfumeRevive.y), own.y);
                o.card = half2(v.color.b, v.foot.z * _FarBlend.z * smoothstep(_FarBlend.x, _FarBlend.y, away));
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
                // Crossed cards (vertex colour blue) vanish while seen edge-on, where they would be a hard vertical line.
                float3 face = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));
                float side = abs(dot(face, GetWorldSpaceNormalizeViewDir(i.positionWS)));
                alpha *= lerp(1.0, smoothstep(0.12, 0.32, side), i.card.x);
                clip(alpha - 0.02);
                float3 albedo = tex.rgb * _BaseColor.rgb;
                float grey = dot(albedo, float3(0.299, 0.587, 0.114));
                albedo = saturate(lerp(grey.xxx, albedo, lerp(1.0, max(_PerfumeRevive.z, 0.0), i.revive.x)));
                // From a yellower to a bluer green.
                float3 green = _PerfumeReviveTint.rgb * lerp(float3(1.1, 0.98, 0.9), float3(0.88, 1.0, 1.05), i.revive.y);
                albedo *= lerp(float3(1.0, 1.0, 1.0), green, i.revive.x);
                albedo = lerp(albedo, _FarTint.rgb, i.card.y);

                // Cards carry normals that point up on both sides: turning those over would make every second bush dark.
                float3 n = normalize(i.normalWS);
                n *= front || n.y > 0.75 ? 1.0 : -1.0;
                Light sun = GetMainLight();
                float sunlit = dot(i.baked.rgb, PerfumeToneWeights());
                float ndl = dot(n, sun.direction);
                float direct = (saturate(ndl) + saturate(-ndl) * _Translucency) * sunlit;
                float3 ambient = SampleSH(n) * (0.8 + 0.3 * n.y) + sun.color * float3(0.14, 0.11, 0.08) * (0.5 - 0.5 * n.y);
                float3 color = albedo * (sun.color * direct + ambient * max(i.baked.a, 0.4)) + _EmissionColor.rgb;
                color = MixFog(color, i.fog);
                return half4(PerfumeHaze(color, _Group), alpha);
            }
            ENDHLSL
        }
    }
}
