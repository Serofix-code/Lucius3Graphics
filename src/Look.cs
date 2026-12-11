using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityStandardAssets.CinematicEffects;
using UnityStandardAssets.ImageEffects;

namespace Lucius3Graphics
{
    // Puts the new settings on the game's camera, lights and quality level, and takes them off again.
    // The game changes some of these itself (options menu, chapter changes), so they are checked twice a second.
    internal class Look : MonoBehaviour
    {
        internal static Look Instance;
        internal static bool ShowOriginal;

        readonly Tweaks _tweaks = new Tweaks();
        Camera _cam;
        Colorful.LookupFilter3D _grade;
        VignetteAndChromaticAberration _vignette;
        Texture2D _lut;
        string _lutFor;
        bool _on;
        internal static bool Active => Instance && Instance._on;
        float _next;
        int _bakes;
        float _gameFog = -1, _ourFog = -1;

        void Awake() => Instance = this;

        bool Wanted => Settings.Enabled.Value && !ShowOriginal;

        void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            Refresh();
        }

        // rebuild: take everything off first, for when a setting was switched off and has to go back to the game's value
        internal void Refresh(bool rebuild = false)
        {
            if (rebuild && _on) _tweaks.RestoreAll(); // On puts back what is still wanted
            var cam = Camera.main;
            if (cam != _cam && _cam) Off();
            _cam = cam;
            if (!cam) return;
            if (Wanted) On(cam);
            else if (_on) Off();
        }

        void Off()
        {
            if (!_on) return;
            _on = false;
            _tweaks.RestoreAll();
            if (_grade) _grade.enabled = false;
            if (_vignette) _vignette.enabled = false;
            RestoreQuality();
            if (_gameFog >= 0) RenderSettings.fogDensity = _gameFog;
            _ourFog = -1;
            Plugin.Log.LogInfo("Original look");
        }

        void On(Camera cam)
        {
            if (!_on) Plugin.Log.LogInfo("New look on " + cam.name);
            _on = true;
            Quality();
            Lights();
            Effects(cam);
            Colors(cam);
            Fog();
        }

        // the game sets fog for each time of day and chapter, the haze only ever adds to it
        void Fog()
        {
            float now = RenderSettings.fogDensity;
            if (_ourFog < 0 || Mathf.Abs(now - _ourFog) > 1e-7f) _gameFog = now;
            float want = Mathf.Max(_gameFog, Settings.Haze.Value);
            if (Mathf.Abs(now - want) > 1e-7f) RenderSettings.fogDensity = want;
            _ourFog = want;
        }

        // what the game's quality preset had, taken before the first change and again when the game picks another level
        class Snapshot
        {
            public int Level, TextureLimit, Cascades, PixelLights;
            public ShadowResolution ShadowRes;
            public float ShadowDistance, LodBias;
            public Vector3 Split;
            public AnisotropicFiltering Aniso;
        }
        Snapshot _quality;

        void TakeQuality()
        {
            int level = QualitySettings.GetQualityLevel();
            if (_quality != null && _quality.Level == level) return;
            _quality = new Snapshot
            {
                Level = level,
                TextureLimit = QualitySettings.masterTextureLimit,
                Cascades = QualitySettings.shadowCascades,
                PixelLights = QualitySettings.pixelLightCount,
                ShadowRes = QualitySettings.shadowResolution,
                ShadowDistance = QualitySettings.shadowDistance,
                LodBias = QualitySettings.lodBias,
                Split = QualitySettings.shadowCascade4Split,
                Aniso = QualitySettings.anisotropicFiltering,
            };
        }

        void RestoreQuality()
        {
            var q = _quality;
            if (q == null || q.Level != QualitySettings.GetQualityLevel()) return; // the game already set a fresh preset
            if (QualitySettings.masterTextureLimit != q.TextureLimit) QualitySettings.masterTextureLimit = q.TextureLimit;
            QualitySettings.shadowCascades = q.Cascades;
            QualitySettings.pixelLightCount = q.PixelLights;
            QualitySettings.shadowResolution = q.ShadowRes;
            QualitySettings.shadowDistance = q.ShadowDistance;
            QualitySettings.lodBias = q.LodBias;
            QualitySettings.shadowCascade4Split = q.Split;
            QualitySettings.anisotropicFiltering = q.Aniso;
        }

        void Quality()
        {
            TakeQuality();
            var q = _quality;
            int tex = Settings.FullTextures.Value ? 0 : q.TextureLimit;
            if (QualitySettings.masterTextureLimit != tex) QualitySettings.masterTextureLimit = tex; // reloads textures, so only when it changes
            int shadows = Settings.Shadows.Value;
            var res = shadows >= 2 ? ShadowResolution.VeryHigh : shadows == 1 ? ShadowResolution.High : q.ShadowRes;
            int cascades = shadows > 0 ? 4 : q.Cascades;
            float dist = shadows > 0 ? Settings.ShadowDistance.Value : q.ShadowDistance;
            // most of the detail goes close to the camera, where Lucius and the people are
            var split = shadows > 0 ? new Vector3(0.04f, 0.12f, 0.35f) : q.Split;
            if (QualitySettings.shadowResolution != res) QualitySettings.shadowResolution = res;
            if (QualitySettings.shadowCascades != cascades) QualitySettings.shadowCascades = cascades;
            if (Mathf.Abs(QualitySettings.shadowDistance - dist) > 0.01f) QualitySettings.shadowDistance = dist;
            if (QualitySettings.shadowCascade4Split != split) QualitySettings.shadowCascade4Split = split;
            float bias = Settings.DetailDistance.Value;
            if (Mathf.Abs(QualitySettings.lodBias - bias) > 0.01f) QualitySettings.lodBias = bias;
            int lights = Mathf.Max(q.PixelLights, 8);
            if (QualitySettings.pixelLightCount != lights) QualitySettings.pixelLightCount = lights;
            if (QualitySettings.anisotropicFiltering != AnisotropicFiltering.ForceEnable) QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        }

        void Lights()
        {
            int shadows = Settings.Shadows.Value;
            foreach (var l in FindObjectsOfType<Light>())
            {
                if (!l.isActiveAndEnabled || l.shadows == LightShadows.None) continue;
                // the sun's shadow strength is faded by the game itself, see Patches
                if (l.type == LightType.Directional)
                {
                    if (shadows > 0) _tweaks.Set(l, "shadowResolution", shadows >= 2 ? "VeryHigh" : "High");
                }
                else if (shadows > 0) _tweaks.Set(l, "shadowResolution", "High");
            }
        }

        void Effects(Camera cam)
        {
            var ao = cam.GetComponent<AmplifyOcclusionEffect>();
            if (ao && Settings.AmbientOcclusion.Value)
            {
                _tweaks.Set(ao, "ApplyMethod", "Deferred");
                _tweaks.Set(ao, "SampleCount", "High");
                _tweaks.Set(ao, "PerPixelNormals", "GBuffer");
                _tweaks.Set(ao, "Intensity", Settings.AOStrength.Value);
                _tweaks.Set(ao, "Radius", 1.1f);
                _tweaks.Set(ao, "PowerExponent", 1.6f);
                _tweaks.Set(ao, "Bias", 0.05f);
                _tweaks.Set(ao, "Downsample", false);
                _tweaks.Set(ao, "BlurEnabled", true);
                _tweaks.Set(ao, "BlurRadius", "_2");
                _tweaks.Set(ao, "BlurPasses", 2);
                _tweaks.Set(ao, "BlurDepthThreshold", 0.5f);
                _tweaks.Set(ao, "enabled", true);
            }

            var ssr = cam.GetComponent<ScreenSpaceReflection>();
            if (ssr && ssr.enabled && Settings.BetterReflections.Value)
            {
                _tweaks.Set(ssr, "settings.reflectionSettings.maxSteps", 64);
                _tweaks.Set(ssr, "settings.reflectionSettings.rayStepSize", 2);
                _tweaks.Set(ssr, "settings.basicSettings.maxDistance", 60f);
                _tweaks.Set(ssr, "settings.basicSettings.fadeDistance", 40f);
                _tweaks.Set(ssr, "settings.basicSettings.screenEdgeFading", 0.05f);
                _tweaks.Set(ssr, "settings.advancedSettings.resolution", "FullResolution");
                _tweaks.Set(ssr, "settings.advancedSettings.bilateralUpsample", true);
                _tweaks.Set(ssr, "settings.advancedSettings.reduceBanding", true);
                _tweaks.Set(ssr, "settings.advancedSettings.improveCorners", true);
                _tweaks.Set(ssr, "settings.advancedSettings.highQualitySharpReflections", true);
            }

            var hx = cam.GetComponent<HxVolumetricCamera>();
            if (hx && Settings.BetterVolumetrics.Value)
            {
                _tweaks.Set(hx, "resolution", "half");
                _tweaks.Set(hx, "SampleCount", 8);
                _tweaks.Set(hx, "DirectionalSampleCount", 12);
                _tweaks.Set(hx, "MaxDirectionalRayDistance", 64f);
            }

            var sky = cam.GetComponent<AtmosphericScattering>();
            if (sky && Settings.BetterVolumetrics.Value)
            {
                _tweaks.Set(sky, "LightShaftQuality", "High");
                _tweaks.Set(sky, "SampleCount", 32);
            }

            // the game's own color fringe, made smaller so edges stay clean
            var ca = cam.GetComponent<Colorful.ChromaticAberration>();
            if (ca)
            {
                float k = Settings.ColorFringe.Value;
                _tweaks.Set(ca, "GreenRefraction", 1f + 0.002f * k);
                _tweaks.Set(ca, "BlueRefraction", 1f + 0.003f * k);
            }
        }

        void Colors(Camera cam)
        {
            if (Settings.Grade.Value)
            {
                if (!_grade || _grade.gameObject != cam.gameObject) _grade = cam.GetComponent<Colorful.LookupFilter3D>() ?? cam.gameObject.AddComponent<Colorful.LookupFilter3D>();
                var look = new Grade.Look
                {
                    Saturation = Settings.Saturation.Value,
                    Cold = Settings.Cold.Value,
                    Contrast = Settings.Contrast.Value,
                    Lift = Settings.BlackLift.Value,
                    Fade = Settings.Fade.Value,
                };
                string key = look.Saturation + "|" + look.Cold + "|" + look.Contrast + "|" + look.Lift + "|" + look.Fade;
                if (_lutFor != key)
                {
                    if (_lut) Destroy(_lut);
                    _lut = Grade.Bake(look);
                    _lut.name += " " + ++_bakes; // the filter only rebuilds when the name changes
                    _lutFor = key;
                }
                _grade.LookupTexture = _lut;
                _grade.Amount = Settings.GradeStrength.Value;
                _grade.enabled = true;
            }
            else if (_grade) _grade.enabled = false;

            if (Settings.Vignette.Value > 0)
            {
                if (!_vignette || _vignette.gameObject != cam.gameObject)
                {
                    _vignette = cam.gameObject.AddComponent<VignetteAndChromaticAberration>();
                    _vignette.vignetteShader = Shader.Find("Hidden/Vignetting");
                    _vignette.separableBlurShader = Shader.Find("Hidden/SeparableBlur");
                    _vignette.chromAberrationShader = Shader.Find("Hidden/ChromaticAberration");
                    _vignette.chromaticAberration = 0;
                    _vignette.axialAberration = 0;
                    _vignette.blur = 0;
                    if (!_vignette.vignetteShader) Plugin.Log.LogWarning("No vignette shader in this game version");
                }
                _vignette.intensity = Settings.Vignette.Value;
                _vignette.enabled = true;
            }
            else if (_vignette) _vignette.enabled = false;
        }
    }
}
