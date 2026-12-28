Shader "Beach Prototype/Sky"
{
    Properties
    {
        _Horizon ("Horizon", Color) = (0.71, 0.88, 0.90, 1)
        _Zenith ("Zenith", Color) = (0.22, 0.63, 0.83, 1)
        _CloudMap ("Cloud Coverage", 2D) = "black" {}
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

            TEXTURE2D(_CloudMap);
            SAMPLER(sampler_CloudMap);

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

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half3 sky = lerp(_Horizon.rgb, _Zenith.rgb, smoothstep(0.0, 0.68, direction.y));
                float sun = dot(direction, _SunDirection.xyz);
                half glow = smoothstep(0.80, 1.0, sun);
                sky = lerp(sky, half3(1.0, 0.82, 0.60), glow * glow * 0.34);
                sky = lerp(sky, half3(1.0, 0.98, 0.86), smoothstep(0.99948, 0.99975, sun));

                // Project the noise onto a plane so clouds compress towards the horizon.
                float2 cloudUv = direction.xz * (0.30 / (0.15 + max(direction.y, 0.0)))
                    + float2(0.31, 0.63);
                half density = SAMPLE_TEXTURE2D(_CloudMap, sampler_CloudMap, cloudUv).r;
                half upwind = SAMPLE_TEXTURE2D(_CloudMap, sampler_CloudMap,
                    cloudUv + _SunDirection.xz * 0.022).r;
                half clouds = smoothstep(0.49, 0.61, density) * smoothstep(0.015, 0.22, direction.y);
                half light = smoothstep(-0.079, 0.070, density - upwind);
                half3 cloudColor = lerp(half3(0.51, 0.64, 0.75), half3(1.0, 0.94, 0.84),
                    light * 0.70 + glow * 0.19);
                return half4(lerp(sky, cloudColor, clouds * 0.88), 1.0);
            }
            ENDHLSL
        }
    }
}
