// Molten lava for Cindermaw's inferno (docs/desert-revamp.md, 12-05; Lawson: "this lava looks horrible. I want it replaced
// with a proper fluid looking puddle"). Made for the DesertLavaPuddle meshes (tools/blender/desert_ruins.py): a domed
// puddle whose UV.x runs 0 at the middle to 1 at its rim.
//
// The look, all in world space so neighbouring puddles flow as one:
//  - molten rock that slowly churns (domain-warped noise drifting over time), from deep red through orange to yellow-hot
//    veins, glowing (unlit) with a wet sun highlight and a little fresnel sheen;
//  - plates of dark crust riding on it, broken into cells with glowing cracks between them, drifting with the flow;
//  - a cooled, crusted rim where the puddle meets the ground;
//  - slow swells rolling over the dome (vertex).
// _Heat (1 molten, 0 cold) is driven by CindermawInferno: as he dies the lava crusts over black, the cracks fading last.
Shader "Signal Lost/Molten Lava"
{
    Properties
    {
        _HotColor ("Hot Colour", Color) = (1, 0.72, 0.2, 1)
        _MidColor ("Molten Colour", Color) = (1, 0.3, 0.04, 1)
        _DeepColor ("Deep Colour", Color) = (0.42, 0.05, 0.02, 1)
        _CrustColor ("Crust Colour", Color) = (0.09, 0.06, 0.05, 1)
        _Heat ("Heat", Range(0, 1)) = 1
        _Glow ("Glow", Range(0, 4)) = 1.8
        _FlowSpeed ("Flow Speed", Float) = 0.35
        _Scale ("Pattern Scale (per m)", Float) = 0.6
        _CrustAmount ("Crust Amount", Range(0, 1)) = 0.28
        _Smoothness ("Smoothness", Range(0, 1)) = 0.85
        _Swell ("Swell (m)", Range(0, 0.1)) = 0.025
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Lava"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _HotColor;
                half4 _MidColor;
                half4 _DeepColor;
                half4 _CrustColor;
                half _Heat;
                half _Glow;
                float _FlowSpeed;
                float _Scale;
                half _CrustAmount;
                half _Smoothness;
                float _Swell;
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
                float3 normalWS : TEXCOORD1;
                float rim : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            float2 Hash2(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash2(i).x, b = Hash2(i + float2(1, 0)).x, c = Hash2(i + float2(0, 1)).x, d = Hash2(i + float2(1, 1)).x;
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0, a = 0.5;
                for (int o = 0; o < 4; o++)
                {
                    v += a * Noise(p);
                    p = p * 2.03 + float2(1.7, 9.2);
                    a *= 0.5;
                }
                return v;
            }

            // Cells for the crust plates: the gap between the nearest and second-nearest seed (0 on a crack), and a value
            // per cell (so some plates are crust and some are open lava).
            float2 Cells(float2 p, float t)
            {
                float2 i = floor(p), f = frac(p);
                float d1 = 8.0, d2 = 8.0, id = 0.0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = float2(x, y);
                        float2 h = Hash2(i + g);
                        float2 seed = g + 0.5 + 0.38 * sin(t * 0.6 + 6.2831 * h);
                        float d = length(seed - f);
                        if (d < d1) { d2 = d1; d1 = d; id = h.x; }
                        else if (d < d2) d2 = d;
                    }
                return float2(d2 - d1, id);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float dome = 1.0 - smoothstep(0.7, 0.98, input.uv.x);
                float t = _Time.y;
                positionWS.y += dome * _Swell * _Heat * (sin(t * 1.7 + positionWS.x * 1.3 + positionWS.z * 0.9) * 0.6 + sin(t * 1.1 - positionWS.z * 1.7) * 0.4);
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.rim = input.uv.x;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y * _FlowSpeed;
                float2 p = input.positionWS.xz * _Scale;
                // The churn: warp the pattern by itself, so it folds and flows rather than scrolling.
                float2 q = float2(Fbm(p + float2(0.0, t * 0.6)), Fbm(p + float2(5.2, 1.3) - float2(t * 0.5, 0.0)));
                float heat = Fbm(p + 2.6 * q + float2(t * 0.8, -t * 0.4));
                float veins = pow(saturate(1.0 - abs(Fbm(p * 2.2 - q * 1.5 + t) - 0.5) * 3.2), 3.0);

                // Crust plates drifting on it, with glowing cracks between.
                float2 cell = Cells(p * 1.5 + q * 1.2 + float2(t * 0.25, t * 0.1), _Time.y * _FlowSpeed);
                float crack = 1.0 - smoothstep(0.015, 0.07, cell.x);  // thin glowing seams
                float plate = step(1.0 - _CrustAmount, frac(cell.y * 7.13 + heat * 0.35)) * (1.0 - crack);
                float rimCrust = smoothstep(0.8, 0.96, input.rim);
                float crust = saturate(max(plate * smoothstep(0.25, 0.45, heat + 0.15), rimCrust));
                crust = lerp(1.0, crust, _Heat);                   // cooling: everything crusts over

                half3 molten = lerp(_DeepColor.rgb, _MidColor.rgb, smoothstep(0.25, 0.65, heat));
                molten = lerp(molten, _HotColor.rgb, saturate(veins * 0.9 + smoothstep(0.62, 0.8, heat)));

                // Lighting: the crust is lit like rock; the molten part glows, wet, with a sun highlight and sheen.
                float3 n = normalize(input.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 l = sun.direction;
                half lambert = saturate(dot(n, l)) * 0.7 + 0.3;
                half3 crustLit = _CrustColor.rgb * (sun.color * lambert * sun.shadowAttenuation + SampleSH(n));
                float3 h = normalize(l + v);
                half spec = pow(saturate(dot(n, h)), lerp(16, 220, _Smoothness)) * _Smoothness * 1.4;
                half fresnel = pow(1.0 - saturate(dot(n, v)), 4.0);

                half glow = _Glow * _Heat;
                half3 colour = lerp(molten * glow + sun.color * spec * 0.6 + _HotColor.rgb * fresnel * 0.3 * _Heat, crustLit, crust);
                // The cracks between plates (and in the cooled crust, faintly, as it dies) still glow.
                half crackGlow = crack * (1.0 - rimCrust * 0.7) * lerp(0.15, 1.0, _Heat) * smoothstep(0.0, 0.35, _Heat + 0.05);
                colour += _MidColor.rgb * crackGlow * crust * _Glow * 0.8;
                colour = MixFog(colour, input.fog);
                return half4(colour, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
