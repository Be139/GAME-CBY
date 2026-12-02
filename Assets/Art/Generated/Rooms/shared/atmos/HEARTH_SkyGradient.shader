// Painted dusk sky: three bands (zenith, mid, horizon) plus a warm glow on the sunset side. Replaces the procedural sky so the city reads as layered colour.
// _GlowDir is the direction towards the sunset (world space, y ignored); set it to match the sun light.
// 2026-12-01: thin painted cloud streaks lit on the sunset side, faint twinkling stars, and volume control: when a HearthAtmosphereSky
// override is active for the camera, HearthAtmosphereFeature sets _HearthSkyActive and the _HearthSky* globals, which replace the material values.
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
        _Stars ("Stars", Range(0, 1)) = 0
        _Clouds ("Cloud Streaks", Range(0, 1)) = 0
        _CloudHeight ("Cloud Height", Range(0, 0.6)) = 0.12
        _CloudLit ("Cloud Lit Side", Color) = (1, 0.62, 0.45, 1)
        _CloudShade ("Cloud Shade", Color) = (0.12, 0.1, 0.22, 1)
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
                half _Stars; half _Clouds; half _CloudHeight; half4 _CloudLit; half4 _CloudShade;
            CBUFFER_END

            // Set per camera by HearthAtmosphereFeature from the HearthAtmosphereSky volume override.
            float _HearthSkyActive;
            float4 _HearthSkyTop, _HearthSkyMid, _HearthSkyHorizonColor, _HearthSkyGround, _HearthSkyGlow;
            float4 _HearthSkyShape;   // x mid height, y horizon height, z glow width, w glow height
            float4 _HearthSkyFx;      // x exposure, y stars, z clouds, w cloud height
            float4 _HearthSkyCloudLit, _HearthSkyCloudShade;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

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
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                bool g = _HearthSkyActive > 0.5;
                half3 top = g ? _HearthSkyTop.rgb : _Top.rgb;
                half3 mid = g ? _HearthSkyMid.rgb : _Mid.rgb;
                half3 hor = g ? _HearthSkyHorizonColor.rgb : _Horizon.rgb;
                half3 gnd = g ? _HearthSkyGround.rgb : _Ground.rgb;
                half4 glowC = g ? _HearthSkyGlow : _Glow;
                half midH = g ? _HearthSkyShape.x : _MidHeight;
                half horH = g ? _HearthSkyShape.y : _HorizonHeight;
                half glowW = g ? _HearthSkyShape.z : _GlowWidth;
                half glowH = g ? _HearthSkyShape.w : _GlowHeight;
                half expo = g ? _HearthSkyFx.x : _Exposure;
                half stars = g ? _HearthSkyFx.y : _Stars;
                half clouds = g ? _HearthSkyFx.z : _Clouds;
                half cloudH = g ? _HearthSkyFx.w : _CloudHeight;
                half3 cloudLit = g ? _HearthSkyCloudLit.rgb : _CloudLit.rgb;
                half3 cloudShade = g ? _HearthSkyCloudShade.rgb : _CloudShade.rgb;

                float3 d = normalize(i.dir);
                half h = d.y;
                half3 col = lerp(mid, top, smoothstep(midH, 0.85, h));
                col = lerp(hor, col, smoothstep(0.0, horH + midH * 0.5, h));
                float2 gd = normalize(_GlowDir.xz + 1e-5);
                half side = saturate(dot(normalize(d.xz + 1e-5), gd) * 0.5 + 0.5);
                half glow = pow(side, glowW) * (1.0 - smoothstep(0.0, glowH, abs(h)));
                col = lerp(col, glowC.rgb, glow * glowC.a);

                // painted cloud streaks: thin bands around the cloud height, lit warm on the sunset side
                half band = exp(-pow((h - cloudH) / 0.055, 2.0));
                float3 q = float3(d.x * 2.4, h * 28.0, d.z * 2.4) + float3(_Time.y * 0.004, 0.0, 0.0);
                half n = Noise3(q) * 0.6 + Noise3(q * 2.7 + 3.1) * 0.3 + Noise3(q * 6.3 + 7.7) * 0.1;
                half streak = smoothstep(0.5, 0.74, n) * band * clouds;
                half3 cloudCol = lerp(cloudShade, cloudLit, pow(side, 1.6));
                col = lerp(col, cloudCol, streak);

                // faint stars above the mid band, hidden by clouds
                float3 sp = d * 260.0;
                float3 cell = floor(sp);
                float rnd = Hash13(cell);
                half star = step(0.9965, rnd) * saturate(1.0 - length(frac(sp) - 0.5) * 3.2);
                half twinkle = 0.65 + 0.35 * sin(_Time.y * (1.5 + rnd * 4.0) + rnd * 40.0);
                col += star * twinkle * stars * smoothstep(0.12, 0.45, h) * (1.0 - streak) * 0.8;

                col = lerp(gnd, col, smoothstep(-0.06, 0.0, h));
                return half4(col * expo, 1);
            }
            ENDHLSL
        }
    }
}
