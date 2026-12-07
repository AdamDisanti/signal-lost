// Voxel fire (Adam's 12-06 playtest: "a voxel style fire effect similar to our new game wide smoke effects... small
// voxels in high quantity"). Drawn on cube mesh particles (EffectMaterials.MakeVoxelFire): every fire, flame jet,
// fireball and ember in the game. Each cube glows with its own colour (it lights itself, so a dark night or a red sky
// doesn't dim it), brighter than white so the bloom catches it, with a little per-face shading so the cubes still
// read as blocks:
//
//  - the particle's colour (vertex colour) is the block's colour (white-hot, yellow, orange, red as it ages) and alpha;
//  - faces turned to the camera are the brightest, faces seen edge-on a little darker, the tops a touch brighter;
//  - _Glow lifts the colour above 1 for the bloom; fog applies, so far fires sink into the haze a little.
Shader "Signal Lost/Voxel Fire"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Range(0, 6)) = 2.2
        _Shade ("Face Shading", Range(0, 1)) = 0.4
        _FogAmount ("Fog Amount", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "VoxelFire"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _Glow;
                half _Shade;
                half _FogAmount;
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
                float3 viewWS : TEXCOORD1;
                half4 color : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                // Particle geometry already comes in world space (object-to-world is the identity), so this is exact.
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewWS = GetWorldSpaceViewDir(positionWS);
                output.color = input.color * _Tint;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float3 v = normalize(input.viewWS);
                half faces = lerp(1.0, 0.72 + 0.28 * saturate(dot(n, v)) + 0.12 * saturate(n.y), _Shade);
                half3 colour = input.color.rgb * _Glow * faces;
                colour = lerp(colour, MixFog(colour, input.fog), _FogAmount);
                return half4(colour, input.color.a);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
