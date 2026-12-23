// Everything beyond 120 m as one pre-rendered 360 degree picture on a curved ring round the standing spot.
// The mesh: UV0.x 0..1 over yaw -180..180 degrees (0.5 = ahead, +Z), UV0.y 0..1 over elevation -3..18 degrees seen from
// (0, 1.6, 0); UV1.x = 0 on the left half (yaw below 0), 1 on the right, the same on all three corners of a triangle.
// Each tone has two pictures (left and right half) with straight alpha; the sky shows through where alpha is 0.
// A tone without its own pictures (_HasTone) shows midday's, tinted; its empty slots are never read. So one texture read
// while a tone shows, two while two tones with pictures blend.
// The picture has its light and haze baked in. What the ingredient responses change on the sun is laid over it as a ratio
// to the tone's own sun (_SunRef...), and the scene's fog comes on top in a small share. Dissolves with the world.
Shader "Perfume/DistanceRing"
{
    Properties
    {
        [NoScaleOffset] _DawnLeft ("Dawn, left half (yaw -180..0)", 2D) = "black" {}
        [NoScaleOffset] _DawnRight ("Dawn, right half (yaw 0..180)", 2D) = "black" {}
        [NoScaleOffset] _MiddayLeft ("Midday, left half (always needed)", 2D) = "black" {}
        [NoScaleOffset] _MiddayRight ("Midday, right half (always needed)", 2D) = "black" {}
        [NoScaleOffset] _SunsetLeft ("Sunset, left half", 2D) = "black" {}
        [NoScaleOffset] _SunsetRight ("Sunset, right half", 2D) = "black" {}
        _HasTone ("Tones with their own pictures (dawn, -, sunset): 1 yes, 0 use midday tinted", Vector) = (0,1,0,0)
        _FallbackDawn ("Tint of midday's picture for a missing dawn", Color) = (1,0.86,0.76,1)
        _FallbackSunset ("Tint of midday's picture for a missing sunset", Color) = (1,0.74,0.54,1)
        _Exposure ("Brightness per tone (dawn, midday, sunset)", Vector) = (1,1,1,0)
        _SunRefDawn ("Dawn's sun colour, as in the profile", Color) = (1,0.81,0.57,1)
        _SunRefMidday ("Midday's sun colour, as in the profile", Color) = (1,0.96,0.88,1)
        _SunRefSunset ("Sunset's sun colour, as in the profile", Color) = (1,0.74,0.36,1)
        _SunRefIntensity ("The sun's intensity per tone, as in the profile", Vector) = (2,1.9,3.2,0)
        _SunStrength ("How far the picture follows a changed sun", Range(0,1)) = 0.8
        _SunRange ("Sun ratio: lowest, highest", Vector) = (0.35,1.8,0,0)
        _FogStrength ("Share of the scene's fog (the picture has haze baked in)", Range(0,1)) = 0.3
        _FogDistance ("Distance the fog is taken at (m; 0 = the ring's own)", Float) = 600
        _SkyTintStrength ("How far the picture follows a response's sky tint", Range(0,1)) = 0.6
        _Group ("Dissolve Group", Float) = 1
        _NoiseScale ("Dissolve Noise Scale (spawn groups only)", Float) = 0.12
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-100" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _HasTone; float4 _FallbackDawn; float4 _FallbackSunset; float4 _Exposure;
                float4 _SunRefDawn; float4 _SunRefMidday; float4 _SunRefSunset; float4 _SunRefIntensity; float4 _SunRange;
                float _SunStrength; float _SkyTintStrength; float _FogStrength; float _FogDistance; float _Group; float _NoiseScale;
            CBUFFER_END
            // Set by WorldRig with the sky's own tint; black (never set) means none.
            float4 _PerfumeDistanceTint;
            TEXTURE2D(_DawnLeft); TEXTURE2D(_DawnRight);
            TEXTURE2D(_MiddayLeft); TEXTURE2D(_MiddayRight);
            TEXTURE2D(_SunsetLeft); TEXTURE2D(_SunsetRight);
            // Midday's pictures always exist, so their sampler (clamped) serves all six.
            SAMPLER(sampler_MiddayLeft);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 side : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 uvSide : TEXCOORD1; // uv within the half's own picture, z = 1 on the right half
                half3 sun : TEXCOORD2;
                float fog : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // The present sun against the one the picture was made for, 1 while no response runs. WorldRig blends the sun's
            // colour between two tones in sRGB, so the reference is blended the same way: the ratio stays 1 in a cross-fade.
            half3 SunRatio()
            {
                float3 w = PerfumeToneWeights();
                float3 reference = w.x * LinearToSRGB(_SunRefDawn.rgb) + w.y * LinearToSRGB(_SunRefMidday.rgb) + w.z * LinearToSRGB(_SunRefSunset.rgb);
                reference = SRGBToLinear(reference) * dot(w, _SunRefIntensity.xyz);
                float3 ratio = GetMainLight().color / max(reference, 0.01);
                float3 tint = dot(_PerfumeDistanceTint.rgb, 1.0) > 0.0 ? _PerfumeDistanceTint.rgb : float3(1.0, 1.0, 1.0);
                return half3(lerp(float3(1.0, 1.0, 1.0), clamp(ratio, _SunRange.x, _SunRange.y), _SunStrength) * lerp(float3(1.0, 1.0, 1.0), tint, _SkyTintStrength));
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uvSide = float3(v.uv.x * 2.0 - v.side.x, v.uv.y, v.side.x);
                o.sun = SunRatio();
                o.fog = _FogDistance > 0.0 ? ComputeFogFactorZ0ToFar(_FogDistance) : ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // One read, from the half this triangle belongs to. The slopes are taken before the branch.
            half4 ReadHalf(TEXTURE2D(leftHalf), TEXTURE2D(rightHalf), float3 uvSide, float2 dx, float2 dy)
            {
                half4 c;
                UNITY_BRANCH if (uvSide.z > 0.5)
                    c = half4(SAMPLE_TEXTURE2D_GRAD(rightHalf, sampler_MiddayLeft, uvSide.xy, dx, dy));
                else
                    c = half4(SAMPLE_TEXTURE2D_GRAD(leftHalf, sampler_MiddayLeft, uvSide.xy, dx, dy));
                return c;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 dx = ddx(i.uvSide.xy);
                float2 dy = ddy(i.uvSide.xy);
                PerfumeDissolveClip(_Group, i.positionWS, _NoiseScale);

                // A tone without pictures hands its weight, tinted, to midday.
                float3 w = PerfumeToneWeights();
                float dawnOwn = _HasTone.x > 0.5 ? w.x : 0.0;
                float sunsetOwn = _HasTone.z > 0.5 ? w.z : 0.0;
                float dawnLent = w.x - dawnOwn;
                float sunsetLent = w.z - sunsetOwn;
                float midday = w.y + dawnLent + sunsetLent;
                half3 middayTint = half3(w.y * _Exposure.y + dawnLent * _Exposure.x * _FallbackDawn.rgb + sunsetLent * _Exposure.z * _FallbackSunset.rgb);

                // Added up weighted by alpha, so where one tone's picture is empty its colour does not bleed into the other's.
                half3 sum = 0;
                half alpha = 0;
                UNITY_BRANCH if (midday > 0.001)
                {
                    half4 c = ReadHalf(_MiddayLeft, _MiddayRight, i.uvSide, dx, dy);
                    sum += c.rgb * c.a * middayTint;
                    alpha += c.a * half(midday);
                }
                UNITY_BRANCH if (dawnOwn > 0.001)
                {
                    half4 c = ReadHalf(_DawnLeft, _DawnRight, i.uvSide, dx, dy);
                    sum += c.rgb * c.a * half(dawnOwn * _Exposure.x);
                    alpha += c.a * half(dawnOwn);
                }
                UNITY_BRANCH if (sunsetOwn > 0.001)
                {
                    half4 c = ReadHalf(_SunsetLeft, _SunsetRight, i.uvSide, dx, dy);
                    sum += c.rgb * c.a * half(sunsetOwn * _Exposure.z);
                    alpha += c.a * half(sunsetOwn);
                }

                // Back to straight alpha: fog and haze change the colour only, and the blend weighs it by alpha once, so a
                // see-through pixel neither darkens nor fogs the sky behind it.
                float3 color = sum / max(alpha, half(0.002)) * i.sun;
                color = lerp(color, MixFog(color, i.fog), _FogStrength);
                return half4(half3(PerfumeHaze(color, _Group)), saturate(alpha));
            }
            ENDHLSL
        }
    }
}
