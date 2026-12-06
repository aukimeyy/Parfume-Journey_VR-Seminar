// Translucent two-sided surface for petals, acrylic and veils: soft wrap lighting that also lets
// light through from behind, alpha blending, the shared dissolve, and an optional bloom that
// scales each flower head around its centre (stored in UV2) by the global _PerfumeBloom.
Shader "Perfume/Petal"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,0.75)
        _BaseMap ("Base Map", 2D) = "white" {}
        _Translucency ("Back-light", Range(0,1)) = 0.6
        _Group ("Dissolve Group", Float) = 1
        _NoiseScale ("Dissolve Noise Scale", Float) = 9
        _UseBloom ("Bloom from UV2 centre", Float) = 0
        _ClosedScale ("Closed bud scale", Range(0,1)) = 0.18
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float4 _BaseMap_ST; float _Translucency; float _Group; float _NoiseScale; float _UseBloom; float _ClosedScale;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; float2 uv3 : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = v.positionOS.xyz;
                if (_UseBloom > 0.5)
                {
                    // UV2 = head centre x/z, UV3.x = head centre y (object space of the combined mesh).
                    float3 c = float3(v.uv2.x, v.uv3.x, v.uv2.y);
                    p = c + (p - c) * lerp(_ClosedScale, 1.0, saturate(_PerfumeBloom));
                }
                o.positionWS = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                float3 n = normalize(i.normalWS);
                Light main = GetMainLight();
                float ndl = dot(n, main.direction);
                float wrap = saturate((abs(ndl) + 0.4) / 1.4);
                float back = saturate(-ndl) * _Translucency;
                float3 color = tex.rgb * (main.color * (wrap + back) + SampleSH(n));
                color = MixFog(color, i.fog);
                return half4(PerfumeHaze(color, _Group), tex.a);
            }
            ENDHLSL
        }
    }
}
