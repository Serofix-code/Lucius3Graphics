using BepInEx.Configuration;
using UnityEngine;

namespace Lucius3Graphics
{
    internal static class Settings
    {
        internal static ConfigFile File;
        internal static ConfigEntry<bool> Enabled, FullTextures, AmbientOcclusion, BetterReflections, BetterVolumetrics, Grade;
        internal static ConfigEntry<KeyCode> MenuKey;
        internal static ConfigEntry<int> Shadows;
        internal static ConfigEntry<float> ShadowDistance, ShadowDarkness, DetailDistance, AOStrength, Haze, Saturation, Cold, Contrast, BlackLift, Fade, GradeStrength, Vignette, ColorFringe, MenuScale;

        internal static void Bind(ConfigFile f)
        {
            File = f;
            Enabled = f.Bind("General", "Enabled", true, "Turn the new look on or off");
            MenuKey = f.Bind("General", "MenuKey", KeyCode.F9, "Opens the graphics menu");
            MenuScale = f.Bind("General", "MenuScale", 0f, "Size of the menu. 0 picks one that fits your resolution");

            FullTextures = f.Bind("Detail", "FullTextures", true, "Full size textures. The game's High preset loads them at half size");
            Shadows = f.Bind("Detail", "Shadows", 2, new ConfigDescription("0 leaves shadows as the game has them, 1 sharper, 2 sharpest", new AcceptableValueRange<int>(0, 2)));
            ShadowDistance = f.Bind("Detail", "ShadowDistance", 150f, new ConfigDescription("How far away shadows are drawn, in meters. The game uses 50", new AcceptableValueRange<float>(30f, 400f)));
            ShadowDarkness = f.Bind("Detail", "ShadowDarkness", 0.85f, new ConfigDescription("How dark sun and moon shadows are. The game uses 0.6", new AcceptableValueRange<float>(0.3f, 1f)));
            DetailDistance = f.Bind("Detail", "DetailDistance", 2f, new ConfigDescription("How far away the detailed models stay. 1 is the game's", new AcceptableValueRange<float>(1f, 4f)));

            AmbientOcclusion = f.Bind("Lighting", "AmbientOcclusion", true, "Soft shadows in corners, under things and between people. The game has it but turned off");
            AOStrength = f.Bind("Lighting", "AOStrength", 1f, new ConfigDescription("How strong the ambient occlusion is", new AcceptableValueRange<float>(0f, 2f)));
            BetterReflections = f.Bind("Lighting", "BetterReflections", true, "Full resolution screen space reflections that reach further");
            BetterVolumetrics = f.Bind("Lighting", "BetterVolumetrics", true, "Smoother light shafts and fog light");
            Haze = f.Bind("Lighting", "Haze", 0.0005f, new ConfigDescription("Haze far away, in the fog color the game picks for each time of day. 0 keeps the game's", new AcceptableValueRange<float>(0f, 0.004f)));

            Grade = f.Bind("Look", "Grade", true, "A colder, greyer grade on top of the game's own");
            GradeStrength = f.Bind("Look", "GradeStrength", 1f, new ConfigDescription("How much of the grade is used", new AcceptableValueRange<float>(0f, 1f)));
            Saturation = f.Bind("Look", "Saturation", 0.78f, new ConfigDescription("Color. 1 keeps the game's", new AcceptableValueRange<float>(0f, 1.5f)));
            Cold = f.Bind("Look", "Cold", 0.8f, new ConfigDescription("How cold and blue the picture goes, most in the shadows", new AcceptableValueRange<float>(0f, 1f)));
            Contrast = f.Bind("Look", "Contrast", 0.15f, new ConfigDescription("Soft film contrast", new AcceptableValueRange<float>(-0.5f, 1f)));
            BlackLift = f.Bind("Look", "BlackLift", 0.01f, new ConfigDescription("Raises pure black a little, like film", new AcceptableValueRange<float>(0f, 0.1f)));
            Fade = f.Bind("Look", "Fade", 0.2f, new ConfigDescription("Takes color out of bright parts more than dark ones", new AcceptableValueRange<float>(0f, 1f)));
            Vignette = f.Bind("Look", "Vignette", 0.12f, new ConfigDescription("Darker edges, 0 is off", new AcceptableValueRange<float>(0f, 0.5f)));
            ColorFringe = f.Bind("Look", "ColorFringe", 0.4f, new ConfigDescription("The game's color fringe at the edges. 1 is the game's, 0 is none", new AcceptableValueRange<float>(0f, 1f)));
        }

        internal static readonly string[] PresetNames = { "Bleak realistic", "Game colors, more detail", "Lighter on the GPU" };

        internal static void Preset(int i)
        {
            Enabled.Value = true;
            foreach (var e in new ConfigEntryBase[] { FullTextures, Shadows, ShadowDistance, ShadowDarkness, DetailDistance, AmbientOcclusion, AOStrength, BetterReflections, BetterVolumetrics, Haze, Grade, GradeStrength, Saturation, Cold, Contrast, BlackLift, Fade, Vignette, ColorFringe })
                e.BoxedValue = e.DefaultValue;
            if (i == 1)
            {
                Grade.Value = false;
                Vignette.Value = 0;
                ColorFringe.Value = 1;
                ShadowDarkness.Value = 0.6f;
            }
            else if (i == 2)
            {
                Shadows.Value = 1;
                ShadowDistance.Value = 90;
                DetailDistance.Value = 1.5f;
                BetterReflections.Value = false;
                BetterVolumetrics.Value = false;
            }
            if (i == 1) Haze.Value = 0;
        }
    }
}
