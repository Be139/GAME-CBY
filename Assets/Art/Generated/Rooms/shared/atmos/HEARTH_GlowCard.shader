// Soft additive glow that always faces the camera. Put it on a Quad at a lamp; the object's X/Y scale is the glow's size in metres.
// No texture: the falloff is computed. Fog dims it with distance so far glows do not float in front of fogged buildings.
// 2026-12-01: soft edge where the card cuts into a wall (camera depth texture) and the HearthAtmosphereDirector Effects switch (_HearthFxOff).
Shader "HEARTH/GlowCard"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.75, 0.45, 1)
        _Intensity ("Intensity", Float) = 0.6
        _Falloff ("Falloff", Range(1, 8)) = 3
        _NearFade ("Fade Out Closer Than (m)", Float) = 0.6
        _DepthFade ("Soft Edge Against Surfaces (m)", Float) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+100" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Glow"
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
                half _Falloff;
                half _NearFade;
                half _DepthFade;
            CBUFFER_END
            float _HearthFxOff;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float fogFactor : TEXCOORD1; float viewDepth : TEXCOORD2; float4 screenPos : TEXCOORD3; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 originVS = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                float2 size = float2(length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)), length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21)));
                float3 positionVS = originVS + float3(v.positionOS.xy * size, 0);
                o.positionCS = TransformWViewToHClip(positionVS);
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.viewDepth = -originVS.z;
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half d = length(i.uv - 0.5) * 2.0;
                half a = pow(saturate(1.0 - d), _Falloff);
                half nearFade = saturate((i.viewDepth - _NearFade * 0.5) / max(_NearFade, 0.01));
                float sceneEye = LinearEyeDepth(SampleSceneDepth(i.screenPos.xy / i.screenPos.w), _ZBufferParams);
                half soft = saturate((sceneEye - i.viewDepth) / max(_DepthFade, 0.001));
                half3 col = _Color.rgb * _Intensity * a * nearFade * soft * (1.0 - _HearthFxOff);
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
