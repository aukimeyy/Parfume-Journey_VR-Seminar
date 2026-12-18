// Clear bottle glass (Phase 4 E): nearly colourless face-on, a neutral grey-green band where the glass is seen edge-on,
// Fresnel reflections of the tone's reflection probe, one sun highlight, a heavy base block that shows the scene bent
// through it, and a rim glow (Fresnel x the sun's colour) so the bottle stands out without a second light.
// Fix round 1: the product is never recoloured by a tone. Light on the glass keeps its brightness and loses its hue
// (_NeutralLight), never falls below _MinLight, and reflections keep only _ReflectionHue of their colour; only the rim
// keeps some of the sun's hue (_RimHue).
// Fix round 2: the body is really clear; the edges and the base block carry the visibility. The edges lose the
// background (dark on a pale sky) and add bright Fresnel light (bright on dark ground). _MaxLight keeps the midday sun
// from turning the tints into white haze. Bright lines mark the top and the foot of the base block.
// Premultiplied alpha: reflections, highlight and rim keep their full strength where the glass itself is clear.
// No grab pass and no opaque/depth texture: the liquid's refraction offset is done in Perfume/Liquid's vertex stage.
// Never dissolves (the bottle lives in Core; display bottles are hidden by PerfumeBottle.SetShown).
Shader "Perfume/BottleGlass"
{
    Properties
    {
        _Tint ("Body tint (alpha: opacity seen face-on)", Color) = (0.80,0.83,0.82,0.03)
        _EdgeTint ("Edge tint (thick glass seen edge-on)", Color) = (0.30,0.35,0.33,0.55)
        _EdgeStart ("Edge band starts (0 face-on .. 1 edge-on)", Range(0,0.8)) = 0.35
        _BaseTint ("Base block tint (alpha: its opacity)", Color) = (0.50,0.60,0.57,0.30)
        _BaseBottom ("Bottom of the glass (object space y, m)", Float) = 0
        _BaseThickness ("Base block height (m above the bottom)", Float) = 0.012
        _BaseLine ("Bright lines at the top and foot of the base block", Range(0,1)) = 0.6
        _Smoothness ("Smoothness", Range(0,1)) = 0.96
        _Reflectivity ("Reflection strength", Range(0,1)) = 1
        _F0 ("Reflectance seen face-on", Range(0,0.2)) = 0.05
        _Refraction ("Scene seen through the base block", Range(0,1)) = 0.3
        _HighlightStrength ("Sun highlight", Range(0,2)) = 1
        _RimStrength ("Rim glow (Fresnel x sun colour)", Range(0,2)) = 0.3
        _RimPower ("Rim width (higher = thinner)", Range(1,8)) = 4
        _RimHue ("How much of the sun's hue the rim keeps", Range(0,1)) = 0.5
        _NeutralLight ("Light without colour (tones change brightness, never hue)", Range(0,1)) = 1
        _ReflectionHue ("How much of the reflections' colour stays", Range(0,1)) = 0.3
        _MinLight ("Lowest brightness of the light on the glass", Range(0,1)) = 0.35
        _MaxLight ("Highest brightness of the light on the glass", Range(0,2)) = 0.8
        [Toggle(_TONE_CUBES)] _ToneCubes ("Blend three tone cubemaps by _PerfumeTone (instead of the reflection probe)", Float) = 0
        [NoScaleOffset] _CubeDawn ("Dawn reflection", Cube) = "black" {}
        [NoScaleOffset] _CubeMidday ("Midday reflection", Cube) = "black" {}
        [NoScaleOffset] _CubeSunset ("Sunset reflection", Cube) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Cull Back
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _TONE_CUBES
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PerfumeCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint; float4 _EdgeTint; float4 _BaseTint;
                float _EdgeStart; float _BaseBottom; float _BaseThickness; float _BaseLine;
                float _Smoothness; float _Reflectivity; float _F0; float _Refraction;
                float _HighlightStrength; float _RimStrength; float _RimPower; float _RimHue;
                float _NeutralLight; float _ReflectionHue; float _MinLight; float _MaxLight; float _ToneCubes;
                float4 _CubeDawn_HDR; float4 _CubeMidday_HDR; float4 _CubeSunset_HDR;
            CBUFFER_END
            TEXTURECUBE(_CubeDawn); TEXTURECUBE(_CubeMidday); TEXTURECUBE(_CubeSunset);
            SAMPLER(sampler_CubeDawn);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float heightOS : TEXCOORD2;
                float fog : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // A cubemap texel to linear colour; falls back to the raw value if Unity left the decode vector empty.
            half3 DecodeCube(half4 encoded, float4 decode)
            {
                return decode.x > 0.0 ? DecodeHDREnvironment(encoded, decode) : encoded.rgb;
            }

            // Keeps brightness, drops hue by amount (0 unchanged, 1 grey).
            float3 Desaturate(float3 c, float amount)
            {
                return lerp(c, Luminance(c).xxx, amount);
            }

            // Light on the glass: hue removed, kept between _MinLight and _MaxLight.
            float3 GlassLight(float3 light)
            {
                light = Desaturate(light, _NeutralLight);
                float lum = Luminance(light);
                float3 hue = lum > 0.001 ? light / lum : float3(1, 1, 1);
                return hue * min(max(lum, _MinLight), _MaxLight);
            }

            // What the glass reflects (or shows through it) along dir.
            half3 Environment(half3 dir, half perceptualRoughness)
            {
                #if defined(_TONE_CUBES)
                float3 w = PerfumeToneWeights();
                half mip = PerceptualRoughnessToMipmapLevel(perceptualRoughness);
                half3 c = 0;
                UNITY_BRANCH if (w.x > 0.001) c += w.x * DecodeCube(SAMPLE_TEXTURECUBE_LOD(_CubeDawn, sampler_CubeDawn, dir, mip), _CubeDawn_HDR);
                UNITY_BRANCH if (w.y > 0.001) c += w.y * DecodeCube(SAMPLE_TEXTURECUBE_LOD(_CubeMidday, sampler_CubeDawn, dir, mip), _CubeMidday_HDR);
                UNITY_BRANCH if (w.z > 0.001) c += w.z * DecodeCube(SAMPLE_TEXTURECUBE_LOD(_CubeSunset, sampler_CubeDawn, dir, mip), _CubeSunset_HDR);
                return c;
                #else
                // URP's own probe lookup (GlobalIllumination.hlsl): the reflection probe assigned to this renderer.
                return GlossyEnvironmentReflection(dir, perceptualRoughness, half(1.0));
                #endif
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.heightOS = v.positionOS.y - _BaseBottom;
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
                float grazing = 1.0 - facing;
                float fresnel = _F0 + (1.0 - _F0) * pow(grazing, 5.0);
                half roughness = half(1.0 - _Smoothness);

                // The base block: a little denser, with a bright line where its top surface catches the light and a fainter
                // one along its foot.
                float h = i.heightOS;
                float base = 1.0 - smoothstep(_BaseThickness * 0.85, _BaseThickness, h);
                float lineDist = (h - _BaseThickness) / max(_BaseThickness * 0.15, 0.0001);
                float footDist = h / max(_BaseThickness * 0.12, 0.0001);
                // On the side walls only: the whole underside lies at the foot's height.
                float upright = dot(n, TransformObjectToWorldDir(float3(0, 1, 0)));
                float baseLine = (exp(-lineDist * lineDist) + 0.6 * exp(-footDist * footDist)) * _BaseLine * (1.0 - upright * upright);

                // Thick glass seen edge-on: a band that takes away the background, under the bright Fresnel light.
                float edge = smoothstep(_EdgeStart, 0.85, grazing);
                float4 tint = lerp(_Tint, _EdgeTint, edge);
                tint = lerp(tint, _BaseTint, base);

                Light sun = GetMainLight();
                float3 ambient = SampleSH(n);
                float3 light = GlassLight(ambient + sun.color * 0.35);
                float3 body = tint.rgb * light * tint.a;

                float3 reflectDir = reflect(-viewDir, n);
                float3 env = Desaturate(Environment(reflectDir, roughness), 1.0 - _ReflectionHue);
                float3 reflection = env * fresnel * _Reflectivity;
                float shininess = exp2(10.0 * _Smoothness + 1.0);
                float3 sunNeutral = Desaturate(sun.color, _NeutralLight);
                float3 highlight = sunNeutral * pow(saturate(dot(n, normalize(sun.direction + viewDir))), shininess) * _HighlightStrength;
                float rimMask = pow(grazing, _RimPower);
                float3 rim = Desaturate(sun.color, 1.0 - _RimHue) * rimMask * _RimStrength;

                // Through the base block the scene is bent: the probe along the refracted ray, without its hue.
                float3 inside = 0;
                UNITY_BRANCH if (base > 0.001)
                {
                    float3 bent = refract(-viewDir, n, 0.667);
                    float3 seen = Desaturate(Environment(bent, min(roughness + 0.15, 1.0)), 1.0 - _ReflectionHue);
                    inside = seen * _BaseTint.rgb * (base * _Refraction * _BaseTint.a);
                }
                float3 lineLight = light * baseLine;

                float3 color = body + inside + reflection + highlight + rim + lineLight;
                float alpha = saturate(tint.a + fresnel * _Reflectivity * 0.5 + rimMask * _RimStrength * 0.25 + baseLine * 0.3);
                color = MixFogColor(color, unity_FogColor.rgb * alpha, i.fog);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
