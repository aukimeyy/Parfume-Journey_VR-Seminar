// Pale, clear perfume inside the bottle (Phase 4 E). The fill level is a plane in world space: it stays level however
// the bottle is tilted, and _WobbleX/_WobbleZ (slopes, set by a script) tip it a little after a movement. Fragments
// above the plane are cut away; back faces seen through that opening draw the liquid's top surface.
// Fake refraction (no grab pass): seen through the thick glass, the liquid is widened sideways around the bottle's
// axis, as a glass cylinder does. Never dissolves (the bottle lives in Core).
// Fix round 2: clear, not milky. The light on the liquid is kept between _MinLight and _MaxLight (the midday sun made it
// white), and the surface line is a bright line with a darker one below it, on the near and the far wall.
// Premultiplied alpha: the line and the highlight keep their strength although the liquid itself is almost clear.
// Draw it before Perfume/BottleGlass (this: Transparent, glass: Transparent+10).
Shader "Perfume/Liquid"
{
    Properties
    {
        _Color ("Liquid (alpha: opacity seen face-on)", Color) = (0.80,0.74,0.52,0.18)
        _SurfaceColor ("Top surface (alpha: opacity)", Color) = (0.90,0.85,0.68,0.14)
        _EdgeColor ("Bright line where the surface meets the glass (alpha: strength)", Color) = (1.0,0.98,0.92,0.65)
        _LineWidth ("Height of that line (m)", Float) = 0.0012
        _LineShade ("Darker line below it", Range(0,1)) = 0.3
        _FillCentre ("Centre of the liquid (object space)", Vector) = (0,0.04,0,0)
        _Fill ("Level above that centre (world m)", Float) = 0
        _WobbleX ("Wobble X (slope, set by script)", Range(-0.3,0.3)) = 0
        _WobbleZ ("Wobble Z (slope, set by script)", Range(-0.3,0.3)) = 0
        _Refraction ("Widening seen through the glass", Range(0,0.3)) = 0.1
        _Smoothness ("Smoothness", Range(0,1)) = 0.9
        _NeutralLight ("Light without colour (tones change brightness, never hue)", Range(0,1)) = 1
        _MinLight ("Lowest brightness of the light on the liquid", Range(0,1)) = 0.35
        _MaxLight ("Highest brightness of the light on the liquid", Range(0,2)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite On
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color; float4 _SurfaceColor; float4 _EdgeColor; float4 _FillCentre;
                float _Fill; float _WobbleX; float _WobbleZ; float _Refraction; float _Smoothness;
                float _NeutralLight; float _MinLight; float _MaxLight; float _LineWidth; float _LineShade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 level : TEXCOORD2; // x: this point above the surface (m), y: the eye above the surface (m)
                float fog : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Height of p above the liquid's surface plane (negative = inside the liquid). Linear in p, so it can be
            // worked out per vertex and interpolated exactly.
            float AboveSurface(float3 p, float3 centre)
            {
                float3 d = p - centre;
                return d.y - _Fill + _WobbleX * d.x + _WobbleZ * d.z;
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 centre = TransformObjectToWorld(_FillCentre.xyz);
                float3 camera = GetCameraPositionWS();
                // The level is taken from the true position, before the refraction offset.
                o.level = float2(AboveSurface(positionWS, centre), AboveSurface(camera, centre));

                // Widen the liquid sideways (as seen from this eye) around the bottle's own axis.
                float3 axis = TransformObjectToWorldDir(float3(0, 1, 0));
                float3 toPoint = positionWS - centre;
                float3 radial = toPoint - dot(toPoint, axis) * axis;
                float3 side = SafeNormalize(cross(axis, camera - centre));
                positionWS += side * (dot(radial, side) * _Refraction);

                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(-i.level.x);
                // Back faces are the top surface only when the eye is above it; from below the level they would
                // only double the liquid behind its front faces.
                if (!front)
                    clip(i.level.y);

                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 n = front ? normalize(i.normalWS) : normalize(float3(_WobbleX, 1.0, _WobbleZ));
                Light sun = GetMainLight();
                float facing = saturate(dot(n, viewDir));
                // The product is never recoloured by a tone: the light keeps its brightness, loses its hue, and stays
                // between _MinLight and _MaxLight.
                float3 lit = SampleSH(n) + sun.color * (0.45 + 0.55 * saturate(dot(n, sun.direction)));
                lit = lerp(lit, Luminance(lit).xxx, _NeutralLight);
                float lum = Luminance(lit);
                lit = (lum > 0.001 ? lit / lum : float3(1, 1, 1)) * min(max(lum, _MinLight), _MaxLight);
                float3 sunNeutral = lerp(sun.color, Luminance(sun.color).xxx, _NeutralLight);
                float shininess = exp2(10.0 * _Smoothness + 1.0);
                float3 highlight = sunNeutral * pow(saturate(dot(n, normalize(sun.direction + viewDir))), shininess) * _Smoothness * 0.6;

                float4 look = front ? _Color : _SurfaceColor;
                // Where the surface meets the glass: a thin bright line, and a darker one just below it.
                float depth = -i.level.x / max(_LineWidth, 0.0001);
                float edge = saturate(1.5 - depth) * _EdgeColor.a;
                float shade = saturate(depth - 0.5) * saturate(2.5 - depth) * _LineShade;
                float alpha = saturate(look.a + (1.0 - facing) * (1.0 - facing) * 0.1);
                float3 color = look.rgb * lit * alpha * (1.0 - shade);
                alpha = alpha + (1.0 - alpha) * shade;
                color = lerp(color, _EdgeColor.rgb * lit, edge);
                alpha = lerp(alpha, 1.0, edge);
                color = MixFogColor(color + highlight, unity_FogColor.rgb * alpha, i.fog);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
