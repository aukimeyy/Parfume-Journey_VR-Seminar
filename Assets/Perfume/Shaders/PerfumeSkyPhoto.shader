// A photographed sky for each tone (dawn, midday, sunset), blended with _PerfumeTone. Each picture is a strip of the
// sky from 8 degrees below the horizon to straight up, turned so its sun stands where the world's sun is
// (Tools/Blender/build_mojave_sky.py). The mip level comes from a seam-free u, so where the strip wraps around
// no line shows. Dissolves with the world like Perfume/Sky.
Shader "Perfume/Sky Photo"
{
    Properties
    {
        [NoScaleOffset] _SkyDawn ("Dawn", 2D) = "grey" {}
        [NoScaleOffset] _SkyMidday ("Midday", 2D) = "grey" {}
        [NoScaleOffset] _SkySunset ("Sunset", 2D) = "grey" {}
        _Exposure ("Brightness per tone (dawn, midday, sunset)", Vector) = (1,1,1,0)
        _Group ("Dissolve Group", Float) = 1
        _Tint ("Tint, set while the visit runs by an ingredient's response (white = the photo as it is)", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+500" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Exposure; float4 _Tint; float _Group;
            CBUFFER_END
            TEXTURE2D(_SkyDawn); TEXTURE2D(_SkyMidday); TEXTURE2D(_SkySunset);
            SAMPLER(sampler_SkyDawn);
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS.xyz));
                #if UNITY_REVERSED_Z
                o.positionCS.z = o.positionCS.w * 1e-6;
                #else
                o.positionCS.z = o.positionCS.w * (1.0 - 1e-6);
                #endif
                o.dir = v.positionOS.xyz;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d = normalize(i.dir);
                PerfumeDissolveClip(_Group, _PerfumeHead.xyz + d * 1000.0, 0.12);
                // 0 deg = ahead (+z), 90 deg = right (+x); elevation -8..90 deg over the strip.
                float2 uv = float2(0.5 + atan2(d.x, d.z) * (0.5 / PI), saturate((degrees(asin(clamp(d.y, -1.0, 1.0))) + 8.0) / 98.0));
                // atan2 jumps from 1 to 0 behind the visitor: take the change of u from a copy that jumps elsewhere.
                float wrapped = frac(uv.x + 0.5);
                float2 dx = float2(abs(ddx(uv.x)) < abs(ddx(wrapped)) ? ddx(uv.x) : ddx(wrapped), ddx(uv.y));
                float2 dy = float2(abs(ddy(uv.x)) < abs(ddy(wrapped)) ? ddy(uv.x) : ddy(wrapped), ddy(uv.y));
                float3 w = PerfumeToneWeights() * _Exposure.xyz;
                float3 c = 0;
                UNITY_BRANCH if (w.x > 0.001) c += w.x * SAMPLE_TEXTURE2D_GRAD(_SkyDawn, sampler_SkyDawn, uv, dx, dy).rgb;
                UNITY_BRANCH if (w.y > 0.001) c += w.y * SAMPLE_TEXTURE2D_GRAD(_SkyMidday, sampler_SkyDawn, uv, dx, dy).rgb;
                UNITY_BRANCH if (w.z > 0.001) c += w.z * SAMPLE_TEXTURE2D_GRAD(_SkySunset, sampler_SkyDawn, uv, dx, dy).rgb;
                c = PerfumeHaze(c * _Tint.rgb, _Group);
                // Up to half a step of 8-bit noise (sized for the sRGB target), so smooth gradients show no bands.
                float noise = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.5;
                return half4(c + noise * (2.0 / 255.0) * sqrt(max(c, 0.0)), 1);
            }
            ENDHLSL
        }
    }
}
