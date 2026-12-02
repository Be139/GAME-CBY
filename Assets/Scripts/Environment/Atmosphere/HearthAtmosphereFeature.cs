using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// URP renderer feature that runs the HEARTH atmosphere layer for every game, scene and cinematic camera:
///   1. Sky/fog/effect parameters - read from the camera's evaluated volume stack (HearthAtmosphereSky, HearthAtmosphereFog) and
///      published as global shader values before the skybox draws, so each camera gets the sky and fog of the space it stands in.
///   2. Stylised fog - one full-screen pass after transparents (Hidden/HEARTH/AtmosphereFog) using the camera depth texture.
/// Lives on the URP renderer asset (URP-HighFidelity-Renderer). Layer switches come from <see cref="HearthAtmosphereDirector"/>.
/// </summary>
public sealed class HearthAtmosphereFeature : ScriptableRendererFeature
{
    [Tooltip("Hidden/HEARTH/AtmosphereFog. Kept as a reference so the shader is included in builds.")]
    [SerializeField] private Shader fogShader;
    [SerializeField] private RenderPassEvent fogEvent = RenderPassEvent.AfterRenderingTransparents;

    private Material fogMaterial;
    private ParamsPass paramsPass;
    private FogPass fogPass;

    public override void Create()
    {
        if (fogShader == null) fogShader = Shader.Find("Hidden/HEARTH/AtmosphereFog");
        paramsPass = new ParamsPass();
        paramsPass.renderPassEvent = RenderPassEvent.AfterRenderingOpaques;
        fogPass = new FogPass();
        fogPass.renderPassEvent = fogEvent;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        CameraType type = renderingData.cameraData.cameraType;
        if (type == CameraType.Preview || type == CameraType.Reflection) return;
        if (renderingData.cameraData.renderType == CameraRenderType.Overlay) return;

        VolumeStack stack = VolumeManager.instance.stack;
        HearthAtmosphereFog fog = stack.GetComponent<HearthAtmosphereFog>();
        HearthAtmosphereSky sky = stack.GetComponent<HearthAtmosphereSky>();
        bool fogOn = HearthAtmosphereDirector.FogLayerOn && fog != null && fog.IsActive() && fogShader != null;

        paramsPass.Capture(sky, fog);
        // Light shafts, glow cards and dust soften against surfaces through the depth texture.
        paramsPass.ConfigureInput(HearthAtmosphereDirector.EffectsLayerOn ? ScriptableRenderPassInput.Depth : ScriptableRenderPassInput.None);
        renderer.EnqueuePass(paramsPass);

        if (!fogOn) return;
        if (fogMaterial == null) fogMaterial = CoreUtils.CreateEngineMaterial(fogShader);
        fogPass.Setup(fogMaterial);
        fogPass.ConfigureInput(ScriptableRenderPassInput.Depth);
        renderer.EnqueuePass(fogPass);
    }

    protected override void Dispose(bool disposing)
    {
        CoreUtils.Destroy(fogMaterial);
        fogMaterial = null;
    }

    /// <summary>Publishes sky and fog values for the camera being rendered.</summary>
    private sealed class ParamsPass : ScriptableRenderPass
    {
        private static readonly int SkyActiveId = Shader.PropertyToID("_HearthSkyActive");
        private static readonly int SkyTopId = Shader.PropertyToID("_HearthSkyTop");
        private static readonly int SkyMidId = Shader.PropertyToID("_HearthSkyMid");
        private static readonly int SkyHorizonId = Shader.PropertyToID("_HearthSkyHorizonColor");
        private static readonly int SkyGroundId = Shader.PropertyToID("_HearthSkyGround");
        private static readonly int SkyGlowId = Shader.PropertyToID("_HearthSkyGlow");
        private static readonly int SkyShapeId = Shader.PropertyToID("_HearthSkyShape");
        private static readonly int SkyFxId = Shader.PropertyToID("_HearthSkyFx");
        private static readonly int SkyCloudLitId = Shader.PropertyToID("_HearthSkyCloudLit");
        private static readonly int SkyCloudShadeId = Shader.PropertyToID("_HearthSkyCloudShade");
        private static readonly int SkyGlowDirId = Shader.PropertyToID("_HearthSkyGlowDirection");
        private static readonly int AirColorId = Shader.PropertyToID("_HearthAirColor");
        private static readonly int AirRangeId = Shader.PropertyToID("_HearthAirRange");
        private static readonly int FogNearId = Shader.PropertyToID("_HearthFogNear");
        private static readonly int FogFarId = Shader.PropertyToID("_HearthFogFar");
        private static readonly int FogRangeId = Shader.PropertyToID("_HearthFogRange");
        private static readonly int FogHeightId = Shader.PropertyToID("_HearthFogHeight");
        private static readonly int FogHazeId = Shader.PropertyToID("_HearthFogHaze");
        private static readonly int FogGlowId = Shader.PropertyToID("_HearthFogGlow");
        private static readonly int MatHorizonId = Shader.PropertyToID("_Horizon");
        private static readonly int MatGlowDirId = Shader.PropertyToID("_GlowDir");

        private bool skyActive;
        private Color skyTop, skyMid, skyHorizon, skyGround, skyGlow, cloudLit, cloudShade;
        private Vector4 skyShape, skyFx, glowDir;
        private Color airColor, fogNear, fogFar, fogGlow;
        private Vector4 airRange, fogRange, fogHeight, fogHaze;

        public void Capture(HearthAtmosphereSky sky, HearthAtmosphereFog fog)
        {
            Material skybox = RenderSettings.skybox;
            bool skyboxHasBands = skybox != null && skybox.HasProperty(MatHorizonId);
            glowDir = skyboxHasBands && skybox.HasProperty(MatGlowDirId) ? skybox.GetVector(MatGlowDirId) : new Vector4(0.5f, 0f, -0.866f, 0f);

            skyActive = HearthAtmosphereDirector.SkyLayerOn && sky != null && sky.IsActive();
            if (skyActive)
            {
                skyTop = sky.zenith.value;
                skyMid = sky.mid.value;
                skyHorizon = sky.horizon.value;
                skyGround = sky.ground.value;
                skyGlow = sky.glow.value;
                skyGlow.a = sky.glowAmount.value;
                skyShape = new Vector4(sky.midHeight.value, sky.horizonHeight.value, sky.glowWidth.value, sky.glowHeight.value);
                skyFx = new Vector4(sky.exposure.value, sky.stars.value, sky.clouds.value, sky.cloudHeight.value);
                cloudLit = sky.cloudLit.value;
                cloudShade = sky.cloudShade.value;
            }
            else
            {
                skyHorizon = skyboxHasBands ? skybox.GetColor(MatHorizonId) : new Color(0.557f, 0.431f, 0.651f);
            }

            if (fog != null)
            {
                airColor = fog.airColor.value;
                airColor.a = fog.airOpacity.value;
                airRange = new Vector4(fog.airStart.value, Mathf.Max(fog.airEnd.value, fog.airStart.value + 0.01f), 0f, 0f);
                fogNear = fog.nearColor.value;
                fogFar = fog.farColor.value;
                fogFar.a = fog.farOpacity.value;
                fogRange = new Vector4(fog.farStart.value, Mathf.Max(fog.farEnd.value, fog.farStart.value + 0.01f), fog.curve.value, fog.skyBlend.value);
                fogHeight = new Vector4(fog.heightBase.value, fog.heightFalloff.value, fog.heightFloor.value, 0f);
                fogHaze = new Vector4(fog.skyHaze.value, fog.hazeHeight.value, 0f, 0f);
                fogGlow = fog.glowColor.value * fog.glowStrength.value;
                fogGlow.a = fog.glowPower.value;
            }
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            CommandBuffer cmd = CommandBufferPool.Get();
            cmd.SetGlobalFloat(SkyActiveId, skyActive ? 1f : 0f);
            cmd.SetGlobalColor(SkyHorizonId, skyHorizon);
            cmd.SetGlobalVector(SkyGlowDirId, glowDir);
            if (skyActive)
            {
                cmd.SetGlobalColor(SkyTopId, skyTop);
                cmd.SetGlobalColor(SkyMidId, skyMid);
                cmd.SetGlobalColor(SkyGroundId, skyGround);
                cmd.SetGlobalColor(SkyGlowId, skyGlow);
                cmd.SetGlobalVector(SkyShapeId, skyShape);
                cmd.SetGlobalVector(SkyFxId, skyFx);
                cmd.SetGlobalColor(SkyCloudLitId, cloudLit);
                cmd.SetGlobalColor(SkyCloudShadeId, cloudShade);
            }
            cmd.SetGlobalColor(AirColorId, airColor);
            cmd.SetGlobalVector(AirRangeId, airRange);
            cmd.SetGlobalColor(FogNearId, fogNear);
            cmd.SetGlobalColor(FogFarId, fogFar);
            cmd.SetGlobalVector(FogRangeId, fogRange);
            cmd.SetGlobalVector(FogHeightId, fogHeight);
            cmd.SetGlobalVector(FogHazeId, fogHaze);
            cmd.SetGlobalColor(FogGlowId, fogGlow);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }

    /// <summary>Draws the fog as one full-screen triangle blended over the camera colour.</summary>
    private sealed class FogPass : ScriptableRenderPass
    {
        private readonly ProfilingSampler sampler = new ProfilingSampler("HEARTH Atmosphere Fog");
        private Material material;

        public void Setup(Material fogMaterial)
        {
            material = fogMaterial;
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (material == null) return;
            CommandBuffer cmd = CommandBufferPool.Get();
            using (new ProfilingScope(cmd, sampler))
            {
                cmd.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 3, 1);
            }
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
}
