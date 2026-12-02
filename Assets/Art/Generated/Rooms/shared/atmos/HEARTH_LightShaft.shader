// Additive light shaft for window beams and lamp cones. Mesh UVs: U runs across the beam (soft at both edges), V runs from the opening (0) to where it lands (1).
// Fades out when the camera is close, so walking through a beam does not show a flat sheet.
// 2026-12-01: softens where it meets walls and floors (camera depth texture), slow drifting dust density in world space,
// and the HearthAtmosphereDirector Effects switch (_HearthFxOff).
Shader "HEARTH/LightShaft"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.5, 0.6, 1, 1)
        _Intensity ("Intensity", Float) = 0.2
        _EdgeSoftness ("Edge Softness", Range(0.5, 6)) = 2.2
        _LengthFalloff ("Length Falloff", Range(0.5, 4)) = 2
        _NearFade ("Fade Out Closer Than (m)", Float) = 1.6
        _DepthFade ("Soft Edge Against Surfaces (m)", Float) = 0.35
        _Dust ("Dust Variation", Range(0, 1)) = 0.5
        _DustScale ("Dust Scale (per m)", Float) = 2.5
        _DustSpeed ("Dust Drift Speed", Float) = 0.12
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+90" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Shaft"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _EdgeSoftness;
                half _LengthFalloff;
                half _NearFade;
                half _DepthFade;
                half _Dust;
                half _DustScale;
                half _DustSpeed;
            CBUFFER_END
            float _HearthFxOff;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fogFactor : TEXCOORD1;
                float viewDepth : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
            };

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = lerp(Hash13(i), Hash13(i + float3(1, 0, 0)), f.x);
                float b = lerp(Hash13(i + float3(0, 1, 0)), Hash13(i + float3(1, 1, 0)), f.x);
                float c = lerp(Hash13(i + float3(0, 0, 1)), Hash13(i + float3(1, 0, 1)), f.x);
                float d = lerp(Hash13(i + float3(0, 1, 1)), Hash13(i + float3(1, 1, 1)), f.x);
                return lerp(lerp(a, b, f.y), lerp(c, d, f.y), f.z);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.viewDepth = -TransformWorldToView(positionWS).z;
                o.positionWS = positionWS;
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half edge = smoothstep(0.0, 1.0, saturate((1.0 - abs(i.uv.x * 2.0 - 1.0)) * _EdgeSoftness));
                half along = pow(saturate(1.0 - i.uv.y), _LengthFalloff) * smoothstep(0.0, 0.08, i.uv.y);
                half nearFade = saturate((i.viewDepth - _NearFade * 0.4) / max(_NearFade, 0.01));
                float sceneEye = LinearEyeDepth(SampleSceneDepth(i.screenPos.xy / i.screenPos.w), _ZBufferParams);
                half soft = saturate((sceneEye - i.viewDepth) / max(_DepthFade, 0.001));
                float3 q = i.positionWS * _DustScale + float3(0.2, 1.0, 0.1) * (_Time.y * _DustSpeed);
                half n = Noise3(q) * 0.65 + Noise3(q * 2.3 + 7.1) * 0.35;
                half dust = lerp(1.0, 0.45 + 1.1 * n, _Dust);
                half3 col = _Color.rgb * _Intensity * edge * along * nearFade * soft * dust * (1.0 - _HearthFxOff);
                // Built-in fog only when it is on (ComputeFogIntensity returns 0 without a fog keyword);
                // with the HEARTH atmosphere the stylised fog pass fogs these after transparents.
            #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                col *= ComputeFogIntensity(i.fogFactor);
            #endif
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
