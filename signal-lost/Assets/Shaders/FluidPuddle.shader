// A spilled fluid puddle: the coolant leaking from Vrenn's wrecked Skimmer (docs/desert-revamp.md, 12-05; Lawson: "the
// oil under the car and the broken elements looks bad replace it with a proper fluid looking puddle"). Made for the
// DesertLavaPuddle meshes (tools/blender/desert_ruins.py), squashed flat: a puddle whose UV.x runs 0 at the middle to 1
// at its rim.
//
// The look, all in world space so neighbouring puddles read as one spill:
//  - a deep, glossy liquid: the colour of what's under it, darkened, with the sky and the sun mirrored in it (fresnel);
//  - slow ripples (moving waves bending its normal) and the odd drip ring spreading out;
//  - an oily rainbow sheen drifting over it;
//  - a thin, see-through edge where it soaks into the sand, so it has no hard outline.
Shader "Signal Lost/Fluid Puddle"
{
    Properties
    {
        _DeepColor ("Deep Colour", Color) = (0.03, 0.14, 0.15, 1)
        _ShallowColor ("Shallow Colour", Color) = (0.1, 0.42, 0.4, 1)
        _GlowColor ("Glow", Color) = (0.15, 0.9, 0.8, 1)
        _Glow ("Glow Strength", Range(0, 2)) = 0.35
        _Sheen ("Oil Sheen", Range(0, 1)) = 0.45
        _Ripple ("Ripple Strength", Range(0, 1)) = 0.35
        _RippleScale ("Ripple Scale (per m)", Float) = 2.2
        _Smoothness ("Smoothness", Range(0, 1)) = 0.92
        // How much of the sky it mirrors at a low angle (12-07: black oil read as pale blue sky from eye height).
        _Mirror ("Sky Mirror", Range(0, 1)) = 1
        _EdgeSoftness ("Edge Softness", Range(0.02, 0.6)) = 0.22
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Fluid"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _GlowColor;
                half _Glow;
                half _Sheen;
                half _Ripple;
                float _RippleScale;
                half _Smoothness;
                half _Mirror;
                half _EdgeSoftness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float rim : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            // The surface's height for the ripples: a few slow waves crossing, a noisy chop and, now and then, a drip ring.
            float Surface(float2 p, float t)
            {
                float h = sin(dot(p, float2(0.8, 0.6)) * 1.3 + t * 1.6) * 0.35
                        + sin(dot(p, float2(-0.5, 0.86)) * 1.9 - t * 1.2) * 0.25
                        + sin(dot(p, float2(0.95, -0.3)) * 2.7 + t * 2.1) * 0.15;
                h += (Noise(p * 1.7 + t * 0.4) - 0.5) * 0.5;
                // Drip rings: one per cell of a coarse grid, each spreading and fading on its own clock.
                float2 cell = floor(p * 0.35);
                float2 centre = (cell + 0.25 + 0.5 * float2(Hash(cell), Hash(cell + 7.1))) / 0.35;
                float phase = frac(t * 0.25 + Hash(cell + 3.3));
                float r = length(p - centre) - phase * 3.0;
                h += sin(r * 6.0) * exp(-r * r * 6.0) * (1.0 - phase) * 0.6;
                return h;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionWS = positionWS;
                output.rim = input.uv.x;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float2 p = input.positionWS.xz * _RippleScale;
                // The ripples' normal from the height's slope (flat liquid, so up plus the slope).
                const float e = 0.05;
                float h0 = Surface(p, t);
                float dx = (Surface(p + float2(e, 0), t) - h0) / e, dz = (Surface(p + float2(0, e), t) - h0) / e;
                float calm = 1.0 - smoothstep(0.55, 1.0, input.rim) * 0.7; // shallower, stiller at the edge
                float3 n = normalize(float3(-dx * _Ripple * 0.12 * calm, 1.0, -dz * _Ripple * 0.12 * calm));

                float3 v = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 l = sun.direction;
                float ndv = saturate(dot(n, v));
                half fresnel = 0.04 + 0.96 * pow(1.0 - ndv, 5.0);

                // Body colour: deep in the middle, shallower and paler towards the rim, a faint glow of its own.
                half depth = smoothstep(0.0, 0.85, 1.0 - input.rim);
                half3 body = lerp(_ShallowColor.rgb, _DeepColor.rgb, depth);
                half3 lit = body * (sun.color * (saturate(dot(n, l)) * 0.5 + 0.2) * sun.shadowAttenuation + SampleSH(n) * 0.6);
                lit += _GlowColor.rgb * _Glow * depth * (0.6 + 0.4 * Noise(input.positionWS.xz * 0.8 + t * 0.15));

                // Reflections: the sky (the scene's reflection probe or its ambient) and the sun's glint.
                float3 r = reflect(-v, n);
                half3 sky = GlossyEnvironmentReflection(r, 1.0 - _Smoothness, 1.0);
                float3 hv = normalize(l + v);
                half spec = pow(saturate(dot(n, hv)), lerp(32, 900, _Smoothness)) * 6.0 * sun.shadowAttenuation;

                // Oil sheen: a rainbow that shifts with the angle and drifts over the surface.
                float film = Noise(input.positionWS.xz * 0.9 + float2(t * 0.05, -t * 0.03)) * 3.0 + ndv * 2.0;
                half3 rainbow = 0.5 + 0.5 * cos(6.2831 * (film + float3(0.0, 0.33, 0.67)));
                half sheen = _Sheen * smoothstep(0.35, 0.75, Noise(input.positionWS.xz * 0.45 - t * 0.02)) * (0.3 + fresnel);

                half3 colour = lerp(lit, sky, fresnel * _Mirror) + sun.color * spec + rainbow * sheen * 0.35;
                colour = MixFog(colour, input.fog);
                // Soaks into the sand at the edge: fades out over the outer part, with a wobbly line.
                float edge = 1.0 - smoothstep(1.0 - _EdgeSoftness, 1.0, input.rim + (Noise(input.positionWS.xz * 3.0) - 0.5) * 0.12);
                half alpha = saturate(lerp(0.55, 0.96, depth) + fresnel * 0.3) * edge;
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
