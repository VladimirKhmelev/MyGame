Shader "Beach Prototype/Water"
{
    Properties
    {
        _DeepColor ("Deep Water", Color) = (0.046, 0.42, 0.57, 1)
        _ShallowColor ("Shallows", Color) = (0.31, 0.84, 0.70, 1)
        _FoamColor ("Foam", Color) = (0.92, 0.99, 0.90, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _FoamColor;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float shore : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                // Restrict displacement to the densely tessellated shallows.
                float waveFade = 1.0 - smoothstep(1.05, 1.42, input.uv.x);
                output.positionWS.y += sin(dot(output.positionWS.xz, float2(0.47, 0.28))
                    - _Time.y * 1.6) * waveFade * 0.046;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.shore = input.uv.x;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;
                float time = _Time.y;
                half deep = smoothstep(1.0, 1.55, input.shore);
                half3 water = lerp(_ShallowColor.rgb, _DeepColor.rgb, deep);

                float swell = sin(dot(xz, float2(0.72, 0.35)) - time * 1.35);
                float ripple = sin(dot(xz, float2(-0.49, 1.8)) + time * 1.15 + swell * 1.2);
                float distanceToCamera = distance(xz, GetCameraPositionWS().xz);
                half rippleFade = 1.0 - smoothstep(25.0, 105.0, distanceToCamera);
                water *= 1.0 + (swell * 0.047 + ripple * 0.027) * rippleFade;
                water = lerp(water, _FoamColor.rgb,
                    smoothstep(0.86, 1.35, ripple * 0.75 + swell * 0.65) * 0.1 * rippleFade);

                float breaker = 1.012 + 0.009 * sin(time * 1.7 + xz.x * 0.24 + xz.y * 0.18);
                float foamDistance = abs(input.shore - breaker);
                float foamWidth = max(fwidth(input.shore), 0.0015);
                half foam = 1.0 - smoothstep(0.002, 0.008 + foamWidth, foamDistance);
                water = lerp(water, _FoamColor.rgb, foam * (0.45 + 0.33 * swell * ripple));
                return half4(BlendDistanceFog(water, input.positionCS), 1.0);
            }
            ENDHLSL
        }
    }
}
