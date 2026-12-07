// Voxel smoke for Cindermaw's smokescreens (docs/liquid-effects.md, docs/desert-revamp.md, 12-05; Lawson: "Cinder maws
// smoke effect is also mediocre make a voxel style smoke effect"). Drawn on cube mesh particles (SmokeCloud in
// BossFx.cs): each cube is lit flat per face, so the cloud reads as stacked blocks of smoke, not soft sprites.
//
//  - The particle's colour (vertex colour) is the block's grey and its alpha;
//  - faces turned to the sun are lighter, faces turned away darker, the top faces a little brighter still;
//  - faces turned down pick up a warm under-glow (the lava and fire below) that the material can tint or switch off;
//  - fog applies, so the far clouds sink into the haze like the rest of the scene.
Shader "Signal Lost/Voxel Smoke"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _UnderGlow ("Under-glow", Color) = (1, 0.38, 0.12, 1)
        _UnderGlowStrength ("Under-glow Strength", Range(0, 2)) = 0.45
        _Shade ("Face Shading", Range(0, 1)) = 0.85
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "VoxelSmoke"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half4 _UnderGlow;
                half _UnderGlowStrength;
                half _Shade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                half4 color : TEXCOORD1;
                float fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // Particle geometry already comes in world space (object-to-world is the identity), so this is exact.
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color * _Tint;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                Light sun = GetMainLight();
                // Flat per-face shading: lit faces lighter, shadowed faces darker, tops a touch brighter.
                half lambert = saturate(dot(n, sun.direction));
                half faces = lerp(1.0, 0.5 + 0.5 * lambert + 0.25 * saturate(n.y), _Shade);
                // Mostly its own grey, only partly tinted by the sun and sky, so a red inferno sky doesn't turn it to mud.
                half3 light = 0.6 + 0.4 * (sun.color * 0.7 + SampleSH(n) * 0.6);
                half3 colour = input.color.rgb * light * faces;
                // The glow from below on the down-facing faces.
                colour += _UnderGlow.rgb * _UnderGlowStrength * saturate(-n.y) * input.color.a;
                colour = MixFog(colour, input.fog);
                return half4(colour, input.color.a);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
