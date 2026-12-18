// The participant's tracked hands: a calm, neutral, slightly translucent skin with a soft bright rim, so the
// hands read clearly without looking like a game glove. _Alpha drops while something is held (TrackedHand), so
// the fingers never seem to cut into the bottle. Writes depth, so only the front of the hand is seen.
Shader "Perfume/Hand"
{
    Properties
    {
        _Color ("Colour", Color) = (0.91,0.88,0.84,1)
        _RimColor ("Rim", Color) = (1,0.98,0.95,1)
        _Alpha ("Opacity", Range(0,1)) = 0.85
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color; float4 _RimColor; float _Alpha;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normalWS);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float rim = pow(1.0 - saturate(dot(n, viewDir)), 2.5);
                Light main = GetMainLight();
                float3 light = SampleSH(n) + main.color * (0.35 + 0.65 * saturate(dot(n, main.direction))) * 0.6;
                float3 color = lerp(_Color.rgb * light, _RimColor.rgb, rim * 0.6);
                return half4(color, _Alpha * lerp(0.75, 1.0, rim));
            }
            ENDHLSL
        }
    }
}
