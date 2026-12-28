// Flat hand-drawn colour: picture x vertex colour x tint, no lighting. One shader for maps, apes, boards,
// enemies, water and sky, so the SRP Batcher can draw nearly everything in the game together.
// Vertex colours arrive as sRGB, the way they were picked, and are made linear here.
// Fog is our own (two globals set by MapView): Unity's fog keywords would be stripped from builds.
Shader "Zurbax/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap("Picture", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _Scroll("Scroll per second", Vector) = (0, 0, 0, 0)
        _Cutoff("Cut below (needs ZURBAX_HOLES)", Range(0, 1)) = 0
        _AlphaOnly("Picture only has alpha (letters)", Range(0, 1)) = 0
        _FogAmount("Fog", Range(0, 1)) = 1
        _Behind("Behind everything (sky)", Range(0, 1)) = 0
        _Glow("Shines in the dark", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Destination", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest("Depth test", Float) = 4
        [ToggleUI] _ZWrite("Write depth", Float) = 1
        [ToggleUI] _Coverage("Smooth cut edges (needs MSAA)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Toon"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            ZTest [_ZTest]
            Cull [_Cull]
            AlphaToMask [_Coverage]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            // A headset skips what is hidden behind a wall, but only if the wall's shader cannot cut holes. So that is a version of its own.
            #pragma multi_compile_local_fragment _ ZURBAX_HOLES

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Night.hlsl"
            #include "Pixels.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseMap_TexelSize;
                half4 _BaseColor;
                float4 _Scroll;
                half _Cutoff;
                half _AlphaOnly;
                half _FogAmount;
                half _Behind;
                half _Glow;
            CBUFFER_END

            half4 _RipFogColor;
            float4 _RipFogRange;

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                #if UNITY_REVERSED_Z
                    output.positionCS.z = lerp(output.positionCS.z, 0.0, _Behind);
                #else
                    output.positionCS.z = lerp(output.positionCS.z, output.positionCS.w * 0.99999, _Behind);
                #endif
                output.uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw + frac(_Scroll.xy * _Time.y);
                output.color = half4(SRGBToLinear(input.color.rgb), input.color.a) * _BaseColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                // Letters are the one thing that is not made of pixels.
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, lerp(Square(input.uv, _BaseMap_TexelSize), input.uv, _AlphaOnly));
                c.rgb = max(c.rgb, _AlphaOnly);
                c *= input.color;
                #if defined(ZURBAX_HOLES)
                    c.a = saturate((c.a - _Cutoff) / max(fwidth(c.a), 0.0001) + 0.5);
                    clip(c.a - 0.01);
                #endif
                float away = distance(input.positionWS, GetCameraPositionWS());
                half fog = saturate((away - _RipFogRange.x) * _RipFogRange.y) * _FogAmount;
                c.rgb = lerp(c.rgb, _RipFogColor.rgb, fog);
                c.rgb = lerp(Night(c.rgb, input.positionWS), c.rgb, _Glow);
                return c;
            }
            ENDHLSL
        }
    }
}
