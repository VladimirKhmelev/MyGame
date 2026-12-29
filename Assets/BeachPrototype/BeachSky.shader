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

            // Two overlapping ridges in angular space, behind the playable island.
            float Ridge(float2 bearing, float2 axis, float span)
            {
                float d = length(bearing - axis) / span;
                return saturate(1.0 - d * d);
            }

            // Distant gull silhouettes in angular coordinates, with short flaps between glides.
            float Gull(float2 p, float phase)
            {
                float flap = sin(phase * 6.8) * smoothstep(0.05, 0.82, sin(phase * 1.3));
                float x = abs(p.x);
                float arc = x * (1.36 - 1.48 * x + flap * 0.68);
                float edge = abs(p.y - arc) - (0.055 + 0.09 * (1.0 - x));
                return 1.0 - smoothstep(-0.05, 0.09, max(edge, x - 1.0));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                half3 sky = lerp(_Horizon.rgb * half3(1.18, 1.07, 1.0),
                    _Zenith.rgb * half3(0.65, 1.15, 1.34), saturate(direction.y * 1.85));
                float sun = dot(direction, _SunDirection.xyz);
                half glow = smoothstep(0.80, 1.0, sun);
                sky = lerp(sky, half3(1.0, 0.82, 0.60), glow * glow * 0.34);
                sky = lerp(sky, half3(1.0, 0.98, 0.86), smoothstep(0.99948, 0.99975, sun));

                // Project the noise onto a plane so clouds compress towards the horizon.
                float2 cloudUv = direction.xz * (0.30 / (0.15 + max(direction.y, 0.0)))
                    + float2(0.31 + _Time.y * 0.0015, 0.63);
                half density = SAMPLE_TEXTURE2D(_CloudMap, sampler_CloudMap, cloudUv).r;
                half upwind = SAMPLE_TEXTURE2D(_CloudMap, sampler_CloudMap,
                    cloudUv + _SunDirection.xz * 0.022).r;
                half wisps = SAMPLE_TEXTURE2D(_CloudMap, sampler_CloudMap, cloudUv * 3.8).r;
                density += (wisps - 0.5) * 0.21;
                half clouds = smoothstep(0.498, 0.54, density) * smoothstep(0.012, 0.155, direction.y);
                half light = smoothstep(-0.079, 0.070, density - upwind);
                half3 cloudColor = lerp(half3(0.44, 0.58, 0.76), half3(1.0, 0.97, 0.89),
                    light * 0.84 + glow * 0.15);
                sky = lerp(sky, cloudColor, clouds * 0.96);
                if (direction.y < 0.19)
                {
                    float2 b = normalize(direction.xz + 0.00001);
                    float peaks = max(Ridge(b, float2(0.6, 0.8), 0.36),
                        Ridge(b, float2(-0.96, 0.28), 0.28) * 0.68);
                    peaks = max(peaks, Ridge(b, float2(0.28, -0.96), 0.43) * 0.82);
                    float n = SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, b * 1.9, 0).r;
                    float jag = SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, b * 8.5, 0).r;
                    float h = peaks * clamp(0.084 + (n - 0.45) * 0.23 + (jag - 0.5) * 0.044, 0.015, 0.18);
                    float y = max(0.0002, direction.y);
                    half3 ridge = lerp(half3(0.26, 0.48, 0.55), half3(0.12, 0.35, 0.39),
                        smoothstep(y, y + 0.003, peaks * (0.026 + 0.085 * (jag - 0.4))));
                    ridge = lerp(_Horizon.rgb, ridge, smoothstep(-0.046, 0.055, y));
                    sky = lerp(sky, ridge, smoothstep(y, y + 0.003, h));
                }
                float t = _Time.y;
                float2 flight = float2(cos(t * 0.087), sin(t * 0.087));
                float2 p = float2(dot(direction.xz, float2(-flight.y, flight.x)),
                    direction.y - 0.174 - 0.035 * sin(t * 0.39));
                if (dot(direction.xz, flight) > 0.9 && all(abs(p) < 0.16))
                {
                    float flock = Gull(p / 0.023, t)
                        + Gull((p + float2(0.068, 0.028 + 0.012 * sin(t))) / 0.017, t + 2.3)
                        + Gull((p + float2(0.108, -0.022 + 0.01 * cos(t))) / 0.015, t + 4.7);
                    sky = lerp(sky, half3(0.13, 0.22, 0.27), saturate(flock) * 0.82);
                }
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
