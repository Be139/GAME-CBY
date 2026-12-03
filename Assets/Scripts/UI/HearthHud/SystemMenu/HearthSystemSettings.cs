using System;
using System.Collections.Generic;

// The settings page shared by the title screen and the pause menu: the four volume channels of
// HearthAudioSettingsController (saved to PlayerPrefs by that controller) and the display mode.
public static class HearthSystemSettings
{
    public const int VolumeStep = 10;

    public static List<HearthMenuOption> BuildOptions(Action onBack)
    {
        List<HearthMenuOption> options = new List<HearthMenuOption>
        {
            Volume("MASTER VOLUME", HearthAudioChannel.Master),
            Volume("DIALOGUE VOLUME", HearthAudioChannel.Dialogue),
            Volume("AMBIENT VOLUME", HearthAudioChannel.Ambient),
            Volume("EFFECTS VOLUME", HearthAudioChannel.SFX),
            HearthMenuOption.Setting(
                "DISPLAY",
                () => Arrows(HearthDisplayPolicy.IsFullscreen ? "FULLSCREEN" : "WINDOWED"),
                direction => HearthDisplayPolicy.SetFullscreen(!HearthDisplayPolicy.IsFullscreen)),
            new HearthMenuOption("BACK", onBack)
        };
        return options;
    }

    public static int GetVolume(HearthAudioChannel channel)
    {
        HearthAudioSettingsController settings = HearthAudioSettingsController.Resolve();
        return settings != null ? settings.GetVolume(channel) : 100;
    }

    public static void StepVolume(HearthAudioChannel channel, int direction)
    {
        HearthAudioSettingsController settings = HearthAudioSettingsController.Resolve();
        if (settings == null)
        {
            return;
        }

        // snap to the 10-step grid: 85 goes to 90 or 80
        int current = settings.GetVolume(channel);
        int next = direction > 0
            ? (current / VolumeStep + 1) * VolumeStep
            : ((current - 1) / VolumeStep) * VolumeStep;
        settings.SetVolume(channel, Math.Max(0, Math.Min(100, next)));
    }

    private static HearthMenuOption Volume(string label, HearthAudioChannel channel)
    {
        return HearthMenuOption.Setting(
            label,
            () => Arrows(GetVolume(channel).ToString()),
            direction => StepVolume(channel, direction));
    }

    private static string Arrows(string value)
    {
        return "<    " + value + "    >";
    }
}
