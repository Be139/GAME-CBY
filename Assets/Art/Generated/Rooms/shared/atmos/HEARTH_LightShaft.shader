// Additive light shaft for window beams and lamp cones. Mesh UVs: U runs across the beam (soft at both edges), V runs from the opening (0) to where it lands (1).
// Fades out when the camera is close, so walking through a beam does not show a flat sheet.
Shader "HEARTH/LightShaft"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.5, 0.6, 1, 1)
        _Intensity ("Intensity", Float) = 0.2
        _EdgeSoftness ("Edge Softness", Range(0.5, 6)) = 2.2
        _LengthFalloff ("Length Falloff", Range(0.5, 4)) = 2
        _NearFade ("Fade Out Closer Than (m)", Float) = 1.6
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

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _EdgeSoftness;
                half _LengthFalloff;
                half _NearFade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fogFactor : TEXCOORD1; float viewDepth : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.viewDepth = -TransformWorldToView(positionWS).z;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half edge = smoothstep(0.0, 1.0, saturate((1.0 - abs(i.uv.x * 2.0 - 1.0)) * _EdgeSoftness));
                half along = pow(saturate(1.0 - i.uv.y), _LengthFalloff) * smoothstep(0.0, 0.08, i.uv.y);
                half nearFade = saturate((i.viewDepth - _NearFade * 0.4) / max(_NearFade, 0.01));
                half3 col = _Color.rgb * _Intensity * edge * along * nearFade;
                col *= ComputeFogIntensity(i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
