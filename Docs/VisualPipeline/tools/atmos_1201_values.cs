// Tuning values for atmos_1201.cs (run both with tools/atmos_1201.sh). Colours are linear-ish Unity colours as typed in the inspector.
// ---- global look (SampleSceneProfile_Dusk) ----
var V_BaseExposure = 0.62f;
var V_BaseContrast = 24f;
var V_BaseSaturation = 14f;
var V_SplitShadows = new UnityEngine.Color(0.28f, 0.38f, 0.56f, 1f);
var V_SplitHighlights = new UnityEngine.Color(0.6f, 0.52f, 0.44f, 1f);
var V_SplitBalance = -20f;
var V_SmhShadows = new UnityEngine.Vector4(0.96f, 1f, 1.12f, 0f);
var V_SmhHighlights = new UnityEngine.Vector4(1.05f, 1f, 0.92f, 0f);
var V_BloomThreshold = 0.9f;
var V_BloomIntensity = 0.6f;
var V_BloomScatter = 0.72f;
var V_BloomTint = new UnityEngine.Color(1f, 0.92f, 0.84f, 1f);
var V_VignetteIntensity = 0.34f;
var V_VignetteColor = new UnityEngine.Color(0.04f, 0.03f, 0.08f, 1f);
var V_GrainIntensity = 0.2f;
var V_ChromaticAberration = 0.06f;
// distance atmosphere over the city
var V_FogNear = new UnityEngine.Color(0.10f, 0.11f, 0.24f, 1f);
var V_FogFar = new UnityEngine.Color(0.26f, 0.22f, 0.42f, 1f);
var V_FogOpacity = 0.8f;
var V_FogStart = 35f;
var V_FogEnd = 650f;
var V_FogCurve = 0.75f;
var V_FogHeightFalloff = 0.02f;
var V_FogHeightFloor = 0.18f;
var V_FogSkyBlend = 0.65f;
var V_SkyHaze = 0.5f;
var V_HazeHeight = 0.12f;
var V_GlowColor = new UnityEngine.Color(1f, 0.5f, 0.28f, 1f);
var V_GlowStrength = 0.35f;
var V_GlowPower = 5f;
// painted sky detail
var V_SkyStars = 0.35f;
var V_SkyClouds = 0.55f;
var V_CloudHeight = 0.1f;
// ---- per space: name|air r,g,b|air opacity|air start|air end|bloom intensity|bloom threshold|shadow tint x,y,z,offset ----
var V_Spaces =
    "Grade_Lobby|0.45,0.32,0.20|0.2|4|40|0.75|0.85|1.0,0.99,1.04,0;" +
    "Grade_Halls17F|0.16,0.20,0.36|0.25|2|28|0.6|0.9|0.95,0.98,1.15,-0.02;" +
    "Grade_NoahRoom|0.20,0.22,0.42|0.07|1|8|0.65|0.9|0.96,1.0,1.12,0;" +
    "Grade_F01Living|0.60,0.52,0.42|0.14|1.5|12|0.8|0.85|0.98,1.0,1.08,0;" +
    "Grade_F02|0.26,0.30,0.38|0.12|1.5|14|0.6|0.9|0.95,1.0,1.1,0;" +
    "Grade_F03|0.22,0.28,0.27|0.12|1.5|14|0.6|0.9|0.95,1.02,1.08,0;" +
    "Grade_F04|0.32,0.20,0.36|0.14|1.5|14|0.7|0.88|0.92,1.02,1.16,0";
// ---- per-space colour grade tweaks on top of the 11-15 grades: name|colour filter r,g,b|saturation|contrast ----
var V_SpaceGrades =
    "Grade_Halls17F|0.88,0.93,1.0|-4|26";
// ---- companion robot camera (machine vision) ----
var V_MvTemperature = -8f;
var V_MvSaturation = -12f;
var V_MvGrain = 0.25f;
var V_MvAberration = 0.12f;
var V_MvWeight = 0.7f;
// ---- effects ----
var V_ShaftDust = 0.55f;
