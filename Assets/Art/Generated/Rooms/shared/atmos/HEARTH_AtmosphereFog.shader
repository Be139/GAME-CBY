// Full-screen stylised fog drawn by HearthAtmosphereFeature after transparents (values come from the HearthAtmosphereFog volume override).
// Two layers, composited front to back:
//   air        - short-range haze inside a space (colour, start, end, opacity)
//   atmosphere - long-range colour gradient (near colour -> far colour), thicker near the ground (height falloff),
//                turning into the sky's horizon colour, with a warm forward glow towards the sunset direction.
// Sky pixels get only a horizon haze, so buildings melt into the sky instead of ending at a hard silhouette.
// Output is premultiplied (Blend One OneMinusSrcAlpha): scene * (1 - a) + fog.
Shader "Hidden/HEARTH/AtmosphereFog"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Name "HearthAtmosphereFog"
            ZTest Always
            ZWrite Off
            Cull Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float4 _HearthAirColor;          // rgb haze colour, a opacity
            float4 _HearthAirRange;          // x start, y end (m)
            float4 _HearthFogNear;           // rgb colour where the atmosphere starts
            float4 _HearthFogFar;            // rgb colour at the end, a opacity
            float4 _HearthFogRange;          // x start, y end (m), z curve, w sky blend
            float4 _HearthFogHeight;         // x base height, y falloff per metre, z share kept high up
            float4 _HearthFogHaze;           // x sky haze, y haze height (view direction y)
            float4 _HearthFogGlow;           // rgb glow colour * strength, a power
            float4 _HearthSkyHorizonColor;   // rgb horizon colour of the sky
            float4 _HearthSkyGlowDirection;  // xz direction towards the sunset

            struct Attributes { uint vertexID : SV_VertexID; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;
                float raw = SampleSceneDepth(uv);
            #if UNITY_REVERSED_Z
                bool isSky = raw < 1e-7;
            #else
                bool isSky = raw > 0.9999999;
                raw = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, raw);
            #endif
                float3 nearWS = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP);
                float3 dir = normalize(nearWS - _WorldSpaceCameraPos);
                float3 posWS = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float dist = isSky ? 1e6 : length(posWS - _WorldSpaceCameraPos);

                // atmosphere (distance)
                float farT = saturate((dist - _HearthFogRange.x) / max(_HearthFogRange.y - _HearthFogRange.x, 0.001));
                float farA = _HearthFogFar.a * pow(farT, max(_HearthFogRange.z, 0.05));
                float above = max(posWS.y - _HearthFogHeight.x, 0.0);
                farA *= lerp(_HearthFogHeight.z, 1.0, exp(-above * _HearthFogHeight.y));
                float3 farCol = lerp(_HearthFogNear.rgb, _HearthFogFar.rgb, farT);
                farCol = lerp(farCol, _HearthSkyHorizonColor.rgb, _HearthFogRange.w * farT);
                if (isSky)
                {
                    float hz = 1.0 - smoothstep(0.0, max(_HearthFogHaze.y, 0.001), dir.y);
                    farA = _HearthFogHaze.x * hz;
                    farCol = lerp(_HearthFogFar.rgb, _HearthSkyHorizonColor.rgb, _HearthFogRange.w);
                }
                float3 g = normalize(float3(_HearthSkyGlowDirection.x, 0.12, _HearthSkyGlowDirection.z) + 1e-5);
                float glow = pow(saturate(dot(dir, g)), max(_HearthFogGlow.a, 1.0));
                farCol += _HearthFogGlow.rgb * glow;

                // air (inside a space)
                float airT = saturate((dist - _HearthAirRange.x) / max(_HearthAirRange.y - _HearthAirRange.x, 0.001));
                float airA = _HearthAirColor.a * airT;

                float3 rgb = farCol * farA * (1.0 - airA) + _HearthAirColor.rgb * airA;
                float a = 1.0 - (1.0 - farA) * (1.0 - airA);
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
