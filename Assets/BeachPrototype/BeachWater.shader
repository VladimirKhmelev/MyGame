Shader "Beach Prototype/Water"
{
    Properties
    {
        _DeepColor ("Deep Water", Color) = (0.046, 0.42, 0.57, 1)
        _ReefColor ("Reef Water", Color) = (0.14, 0.65, 0.67, 1)
        _ShallowColor ("Shallows", Color) = (0.31, 0.84, 0.70, 1)
        _FoamColor ("Foam", Color) = (0.92, 0.99, 0.90, 1)
        _SunDirection ("Sun Direction", Vector) = (0, 0.6, 0.8, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-100" }

        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ReefColor;
                half4 _ShallowColor;
                half4 _FoamColor;
                float4 _SunDirection;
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
                float depth : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                // Restrict displacement to the densely tessellated shallows.
                float waveFade = 1.0 - smoothstep(1.10, 1.55, input.uv.x);
                // Keep swells from flooding isolated pockets on the nearly level beach.
                waveFade *= lerp(0.25, 1.0, smoothstep(-0.02, 0.42, input.uv.y));
                float2 xz = output.positionWS.xz;
                output.positionWS.y += (sin(dot(xz, float2(0.56, 0.42)) - _Time.y * 1.35) * 0.052
                    + sin(dot(xz, float2(-0.31, 1.13)) + _Time.y * 0.93) * 0.025) * waveFade;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.shore = input.uv.x;
                output.depth = input.uv.y;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;
                float time = _Time.y;
                // PC URP already provides opaque depth. Estimate vertical water thickness.
                float raw = SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS));
                float eye = LinearEyeDepth(raw, _ZBufferParams);
                float depth = max(0.0, input.depth + input.positionWS.y);
                if (GetCameraPositionWS().y > input.positionWS.y && eye > input.positionCS.w - 0.001
                    && eye < _ProjectionParams.z * 0.99)
                    depth = max(0.0, eye - input.positionCS.w) *
                        saturate((GetCameraPositionWS().y - input.positionWS.y) / input.positionCS.w);
                half reef = smoothstep(0.05, 1.15, depth);
                half deep = smoothstep(1.03, 1.62, input.shore);
                // An optical shoreline tint follows the baked seabed depth.
                half3 bed = lerp(_ShallowColor.rgb * half3(1.12, 0.84, 0.68), _ShallowColor.rgb,
                    smoothstep(-0.01, 0.23, depth));
                half3 water = lerp(bed, _ReefColor.rgb, reef);
                water = lerp(water * half3(0.42, 1.33, 1.57), _DeepColor.rgb * half3(0.6, 1.12, 1.36), deep);

                float2 longWave = float2(0.64, 0.35);
                float2 shortWave = float2(-0.72, 1.61);
                float swell, swellSlope, ripple, rippleSlope;
                sincos(dot(xz, longWave) - time * 1.28, swell, swellSlope);
                sincos(dot(xz, shortWave) + time * 1.10 + swell * 0.69, ripple, rippleSlope);
                float3 toCamera = GetCameraPositionWS() - input.positionWS;
                float cameraDistance = length(toCamera);
                half detail = 1.0 - smoothstep(16.0, 108.0, cameraDistance);
                float2 slope = (longWave * swellSlope * 0.105 + shortWave * rippleSlope * 0.056) * detail;
                float2 chop = sin(xz * float2(5.8, 8.3) + float2(ripple, swell) * 2.4 + time * float2(1.7,-1.35));
                float glint = sin(dot(xz, float2(12.1, -6.4)) + chop.x + time * 2.0);
                half fine = 1.0 - smoothstep(7.0, 38.0, cameraDistance);
                slope += (chop * 0.065 + glint * 0.035) * fine;
                float3 normal = normalize(float3(-slope.x, 1.0, -slope.y));
                float3 view = toCamera / max(cameraDistance, 0.01);
                half grazing = 1.0 - saturate(dot(normal, view));
                half sheen = grazing * grazing * grazing;
                half sunlit = saturate(dot(normal, _SunDirection.xyz));
                water *= 0.95 + sunlit * 0.10 + (swell * 0.041 + ripple * 0.026) * detail;
                water = lerp(water, half3(0.28, 0.47, 0.56), sheen * lerp(0.07, 0.22, reef));
                float3 halfDirection = normalize(_SunDirection.xyz + view);
                half spark = pow(saturate(dot(normal, halfDirection)), 58.0) * detail;
                half crest = smoothstep(1.16, 1.56, swell * 0.94 + ripple * 0.64) * detail;
                water = lerp(water, _FoamColor.rgb, spark * lerp(0.08, 0.42, reef) + crest * 0.073);

                float weave = sin(dot(xz, float2(2.4, -1.9)) + time * 0.63 + ripple);
                float lace = chop.x * chop.y + glint * 0.42;
                half wash = 1.0 - smoothstep(0.003, 0.031 + lace * 0.014, depth);
                float breakDepth = 0.14 + swell * 0.078 + weave * 0.04 + lace * 0.018;
                float band = abs(depth - breakDepth);
                float aa = min(fwidth(depth), 0.085);
                half breaker = (1.0 - smoothstep(0.015, 0.045 + aa, band))
                    * smoothstep(-0.64, 0.48, ripple + weave * 0.62);
                half foam = saturate((wash * (0.72 + 0.24 * lace) + breaker * (0.53 + lace * 0.32)) * detail);
                half caustic = 1.0 - smoothstep(0.0, 0.24, abs(chop.x + chop.y + weave * 0.68));
                water += half3(0.12,0.22,0.17) * caustic * (1.0 - reef) * fine;
                half flecks = smoothstep(1.68, 2.42, lace + weave + ripple * 0.4)
                    * fine * smoothstep(0.08, 0.32, depth);
                water += half3(0.54,0.64,0.60) * flecks * (0.50 + 0.50 * glint);
                water = lerp(water, _FoamColor.rgb, foam);
                half opacity = saturate(0.24 + smoothstep(0.0, 0.58, depth) * 0.76 + foam + sheen * 0.42 + deep);
                return half4(BlendDistanceFog(water, input.positionCS), opacity);
            }
            ENDHLSL
        }
    }
}
