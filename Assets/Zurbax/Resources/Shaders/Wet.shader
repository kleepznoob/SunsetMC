// Raw meat and fresh blood: one warm lamp, soft daylight, a normal map and a sharp wet shine that mirrors a
// made-up bright ceiling. It is lit on purpose. Everything else in the game is flat, so this is what looks real.
Shader "Zurbax/Wet"
{
    Properties
    {
        [MainTexture] _BaseMap("Picture", 2D) = "white" {}
        [Normal] _BumpMap("Bumps", 2D) = "bump" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _Bump("Bump strength", Range(0, 2)) = 1
        _Wet("Wetness", Range(0, 1)) = 0.85
        _Cutoff("Cut below (0 = off)", Range(0, 1)) = 0
        _UseColor("Use vertex colour", Range(0, 1)) = 1
        _FogAmount("Fog", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Destination", Float) = 0
        [ToggleUI] _ZWrite("Write depth", Float) = 1
        _Push("Pull towards the eye", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Wet"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            Offset [_Push], [_Push]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local_fragment _ ZURBAX_HOLES

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "Night.hlsl"
            #include "Pixels.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseMap_TexelSize;
                float4 _BumpMap_TexelSize;
                half4 _BaseColor;
                half _Bump;
                half _Wet;
                half _Cutoff;
                half _UseColor;
                half _FogAmount;
            CBUFFER_END

            half4 _RipFogColor;
            float4 _RipFogRange;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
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
                float3 normalWS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                output.color = lerp(half4(1, 1, 1, 1), half4(SRGBToLinear(input.color.rgb), input.color.a), _UseColor) * _BaseColor;
                return output;
            }

            // A dim room with a bright strip of ceiling and a taller, narrower light to one side.
            half3 Room(float3 r, half blur)
            {
                half up = smoothstep(0.90 - blur, 0.95 + blur * 0.5, (half)r.y);
                half side = smoothstep(0.93 - blur, 0.97 + blur * 0.5, (half)dot(r, float3(0.93, 0.36, 0.05)));
                half3 dim = lerp(half3(0.030, 0.034, 0.042), half3(0.085, 0.095, 0.115), saturate(r.y * 0.5 + 0.5));
                return dim + half3(1.0, 0.98, 0.94) * (up * 1.6 + side * 1.4);
            }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 dux = ddx(input.uv), duy = ddy(input.uv);
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, Square(input.uv, _BaseMap_TexelSize)) * input.color;
                #if defined(ZURBAX_HOLES)
                    clip(c.a - _Cutoff);
                    c.a = 1;
                #endif

                // The meshes change every frame and carry no tangents, so the bump directions come from the picture itself.
                float3 n = normalize(input.normalWS) * (front ? 1.0 : -1.0);
                float3 dpx = ddx(input.positionWS), dpy = ddy(input.positionWS);
                float3 px = cross(dpy, n), py = cross(n, dpx);
                float3 t = px * dux.x + py * duy.x, b = px * dux.y + py * duy.y;
                float scale = rsqrt(max(max(dot(t, t), dot(b, b)), 1e-20));
                float handed = dot(cross(dpx, dpy), n) < 0 ? -1.0 : 1.0;
                half3 bump = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, Square(input.uv, _BumpMap_TexelSize)), _Bump);
                n = normalize((t * bump.x + b * bump.y) * scale * handed + n * bump.z);

                float3 toEye = GetCameraPositionWS() - input.positionWS;
                float away = length(toEye);
                float3 v = toEye / max(away, 1e-4);
                const float3 lamp = float3(0.392, 0.840, -0.448) * 0.9529;

                half wrap = saturate(dot(n, lamp) * 0.9 + 0.1);
                half3 light = half3(1.0, 0.95, 0.88) * wrap * 0.83 + lerp(half3(0.13, 0.10, 0.10), half3(0.25, 0.25, 0.27), saturate(n.y * 0.5 + 0.5));
                // Shinier where you look along the surface, but never milky: blood has to stay dark.
                half edge = pow(1.0 - max(dot(n, v), 0.12), 5.0);
                half3 h = normalize(lamp + v);
                half gloss = exp2(5.0 + 6.0 * _Wet);
                half shine = pow(saturate(dot(n, h)), gloss) * (gloss + 8.0) * 0.012 * step(0.0, dot(n, lamp));
                half mirror = (0.035 + 0.22 * edge) * lerp(0.25, 1.0, _Wet);
                half3 rgb = c.rgb * light + Room(reflect(-v, n), 0.30 * (1.0 - _Wet) + 0.03) * mirror * input.color.g + min(shine, 3.0) * half3(1.0, 0.96, 0.9) * 0.55 * input.color.g;

                half fog = saturate((away - _RipFogRange.x) * _RipFogRange.y) * _FogAmount;
                return half4(Night(lerp(rgb, _RipFogColor.rgb, fog), input.positionWS), c.a);
            }
            ENDHLSL
        }
    }
}
