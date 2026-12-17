// Clear soda-lime glass for the bottle: an olive-grey body that is never fully clear, a darker rim and
// base slab, one highlight and reflections from a fixed cubemap. Premultiplied alpha: reflections and the
// highlight keep their full strength where the glass itself is clear, so no angle makes it vanish.
// No refraction or grab pass (Quest budget). Never dissolves.
Shader "Perfume/Glass"
{
    Properties
    {
        _Tint ("Body (alpha: opacity seen face-on)", Color) = (0.62,0.66,0.55,0.2)
        _EdgeTint ("Edge Tint (thick glass)", Color) = (0.2,0.25,0.18,0.55)
        _Smoothness ("Smoothness", Range(0,1)) = 0.95
        [NoScaleOffset] _ReflCube ("Reflection Cubemap", Cube) = "black" {}
        _Reflectivity ("Reflectivity", Range(0,1)) = 0.6
        _BaseThickness ("Base slab height (m)", Float) = 0.005
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Cull Back
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint; float4 _EdgeTint; float _Smoothness; float _Reflectivity; float _BaseThickness;
            CBUFFER_END
            TEXTURECUBE(_ReflCube); SAMPLER(sampler_ReflCube);
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float heightOS : TEXCOORD2; float fog : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.heightOS = v.positionOS.y;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normalWS);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float facing = saturate(dot(n, viewDir));
                float fresnel = pow(1.0 - facing, 3.0);
                float slab = 1.0 - smoothstep(_BaseThickness * 0.6, _BaseThickness * 1.4, i.heightOS);
                float edge = saturate(fresnel + slab * 0.7);
                float4 tint = lerp(_Tint, _EdgeTint, edge);
                Light main = GetMainLight();
                float shininess = exp2(10.0 * _Smoothness + 1.0);
                float3 spec = main.color * pow(saturate(dot(n, normalize(main.direction + viewDir))), shininess) * _Smoothness;
                float mirror = _Reflectivity * (0.08 + 0.92 * fresnel);
                float3 refl = SAMPLE_TEXTURECUBE(_ReflCube, sampler_ReflCube, reflect(-viewDir, n)).rgb * mirror;
                float3 body = tint.rgb * (SampleSH(n) + main.color * 0.4);
                float alpha = saturate(tint.a + mirror * 0.5);
                float3 color = body * tint.a + refl + spec;
                color = MixFogColor(color, unity_FogColor.rgb * alpha, i.fog);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
