// Painted dusk sky: three bands (zenith, mid, horizon) plus a warm glow on the sunset side. Replaces the procedural sky so the city reads as layered colour.
// _GlowDir is the direction towards the sunset (world space, y ignored); set it to match the sun light.
Shader "HEARTH/SkyGradient"
{
    Properties
    {
        _Top ("Zenith", Color) = (0.035, 0.05, 0.16, 1)
        _Mid ("Mid Sky", Color) = (0.16, 0.2, 0.47, 1)
        _Horizon ("Horizon", Color) = (0.62, 0.45, 0.62, 1)
        _Glow ("Sunset Glow", Color) = (1, 0.56, 0.32, 1)
        _Ground ("Below Horizon", Color) = (0.07, 0.07, 0.13, 1)
        _MidHeight ("Mid Band Height", Range(0.05, 0.8)) = 0.28
        _HorizonHeight ("Horizon Band Height", Range(0.01, 0.4)) = 0.09
        _GlowDir ("Glow Direction (xz)", Vector) = (0.5, 0, -0.866, 0)
        _GlowWidth ("Glow Width", Range(0.5, 8)) = 2.2
        _GlowHeight ("Glow Height", Range(0.02, 0.6)) = 0.16
        _Exposure ("Exposure", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top; half4 _Mid; half4 _Horizon; half4 _Glow; half4 _Ground;
                half _MidHeight; half _HorizonHeight; float4 _GlowDir; half _GlowWidth; half _GlowHeight; half _Exposure;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half h = d.y;
                half3 col = lerp(_Mid.rgb, _Top.rgb, smoothstep(_MidHeight, 0.85, h));
                col = lerp(_Horizon.rgb, col, smoothstep(0.0, _HorizonHeight + _MidHeight * 0.5, h));
                float2 g = normalize(_GlowDir.xz + 1e-5);
                half side = saturate(dot(normalize(d.xz + 1e-5), g) * 0.5 + 0.5);
                half glow = pow(side, _GlowWidth) * (1.0 - smoothstep(0.0, _GlowHeight, abs(h)));
                col = lerp(col, _Glow.rgb, glow * _Glow.a);
                col = lerp(_Ground.rgb, col, smoothstep(-0.06, 0.0, h));
                return half4(col * _Exposure, 1);
            }
            ENDHLSL
        }
    }
}
