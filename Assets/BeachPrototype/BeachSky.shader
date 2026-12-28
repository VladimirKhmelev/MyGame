Shader "Beach Prototype/Sky"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.71, 0.88, 0.90, 1)
        _Zenith ("Zenith", Color) = (0.22, 0.63, 0.83, 1)
        _SunDirection ("Sun Direction", Vector) = (0, 0.6, 0.8, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Horizon;
                half4 _Zenith;
                float4 _SunDirection;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.direction = positionOS;
                return output;
            }

            float Cloud(float3 direction, float3 center, float width, float height)
            {
                float2 offset = float2(dot(direction, float3(center.z, 0, -center.x)),
                    direction.y - center.y);
                offset *= float2(width, height);
                float2 body = (offset + float2(0.014, 0.014)) * float2(6.6, 28.0);
                float2 crown = (offset - float2(0.014, 0.026)) * float2(12.0, 22.0);
                float2 tuft = (offset + float2(0.052, -0.003)) * float2(17.0, 26.0);
                float shape = min(min(dot(body, body), dot(crown, crown)), dot(tuft, tuft));
                return (1.0 - smoothstep(0.60, 1.25, shape))
                    * smoothstep(0.65, 0.9, dot(direction, center));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, smoothstep(0.0, 0.63, direction.y));
                float sun = dot(direction, _SunDirection.xyz);
                sky = lerp(sky, half3(1.0, 0.82, 0.58), smoothstep(0.90, 1.0, sun) * 0.28);
                sky = lerp(sky, half3(1.0, 0.97, 0.78), smoothstep(0.9992, 0.99965, sun));

                float clouds = max(Cloud(direction, float3(-0.54, 0.26, 0.80), 0.85, 1.0),
                    Cloud(direction, float3(0.34, 0.17, 0.925), 1.15, 1.38));
                clouds = max(clouds, Cloud(direction, float3(0.79, 0.29, -0.53), 0.77, 1.07));
                clouds = max(clouds, Cloud(direction, float3(0.95, 0.14, 0.26), 0.85, 1.62) * 0.53);
                half3 cloudColor = lerp(half3(0.70, 0.79, 0.83), half3(0.99, 0.95, 0.85),
                    smoothstep(0.07, 0.36, direction.y));
                return half4(lerp(sky, cloudColor, clouds * 0.72), 1.0);
            }
            ENDHLSL
        }
    }
}
