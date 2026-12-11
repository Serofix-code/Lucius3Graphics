using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Lucius3Graphics
{
    // Writes what the game renders with: the camera's effects and their settings, quality, fog, lights
    internal static class Probe
    {
        const BindingFlags Fields = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        static bool Simple(Type t) => t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(Vector2) || t == typeof(Vector3) || t == typeof(Vector4) || t == typeof(Color) || t == typeof(Quaternion) || t == typeof(LayerMask);

        static string Show(object v)
        {
            if (v == null) return "null";
            if (v is UnityEngine.Object o) return o ? o.GetType().Name + ":" + o.name : "none";
            if (v is float f) return f.ToString("0.###");
            return v.ToString();
        }

        static void Dump(StringBuilder sb, object obj, string indent, int depth)
        {
            foreach (var f in obj.GetType().GetFields(Fields))
            {
                if (f.IsPrivate && !f.IsDefined(typeof(SerializeField), true)) continue;
                object v;
                try { v = f.GetValue(obj); } catch { continue; }
                var t = f.FieldType;
                if (Simple(t) || typeof(UnityEngine.Object).IsAssignableFrom(t)) sb.Append(indent).Append(f.Name).Append(" = ").Append(Show(v)).Append('\n');
                else if (v != null && depth < 2 && !(v is IEnumerable) && (t.IsValueType || t.IsDefined(typeof(SerializableAttribute), false)))
                {
                    sb.Append(indent).Append(f.Name).Append(":\n");
                    Dump(sb, v, indent + "  ", depth + 1);
                }
                else if (v is Array a) sb.Append(indent).Append(f.Name).Append(" = [").Append(a.Length).Append("]\n");
            }
        }

        public static string Camera(Camera cam)
        {
            var sb = new StringBuilder();
            sb.Append("camera ").Append(cam.name).Append(" hdr=").Append(cam.hdr).Append(" path=").Append(cam.actualRenderingPath).Append(" depth=").Append(cam.depthTextureMode)
              .Append(" far=").Append(cam.farClipPlane).Append(" fov=").Append(cam.fieldOfView).Append(" msaa=").Append(cam.allowMSAA).Append('\n');
            foreach (var c in cam.GetComponents<Component>())
            {
                var b = c as Behaviour;
                sb.Append("- ").Append(c.GetType().FullName).Append(b ? (b.enabled ? " ON" : " off") : "").Append('\n');
                if (c is MonoBehaviour) Dump(sb, c, "    ", 0);
            }
            return sb.ToString();
        }

        public static string World()
        {
            var sb = new StringBuilder();
            sb.Append("quality ").Append(QualitySettings.names[QualitySettings.GetQualityLevel()]).Append(" of ").Append(string.Join(",", QualitySettings.names)).Append('\n');
            sb.Append(" shadows=").Append(QualitySettings.shadows).Append(" res=").Append(QualitySettings.shadowResolution).Append(" dist=").Append(QualitySettings.shadowDistance)
              .Append(" cascades=").Append(QualitySettings.shadowCascades).Append(" split=").Append(QualitySettings.shadowCascade4Split).Append(" proj=").Append(QualitySettings.shadowProjection)
              .Append(" nearPlane=").Append(QualitySettings.shadowNearPlaneOffset).Append('\n');
            sb.Append(" aniso=").Append(QualitySettings.anisotropicFiltering).Append(" msaa=").Append(QualitySettings.antiAliasing).Append(" lodBias=").Append(QualitySettings.lodBias)
              .Append(" maxLod=").Append(QualitySettings.maximumLODLevel).Append(" pixelLights=").Append(QualitySettings.pixelLightCount).Append(" texLimit=").Append(QualitySettings.masterTextureLimit)
              .Append(" softParticles=").Append(QualitySettings.softParticles).Append(" probes=").Append(QualitySettings.realtimeReflectionProbes).Append(" billboards=").Append(QualitySettings.billboardsFaceCameraPosition)
              .Append(" blendWeights=").Append(QualitySettings.blendWeights).Append(" vsync=").Append(QualitySettings.vSyncCount).Append(" space=").Append(QualitySettings.activeColorSpace).Append('\n');
            sb.Append("fog on=").Append(RenderSettings.fog).Append(" mode=").Append(RenderSettings.fogMode).Append(" color=").Append(RenderSettings.fogColor).Append(" density=").Append(RenderSettings.fogDensity)
              .Append(" start=").Append(RenderSettings.fogStartDistance).Append(" end=").Append(RenderSettings.fogEndDistance).Append('\n');
            sb.Append("ambient mode=").Append(RenderSettings.ambientMode).Append(" sky=").Append(RenderSettings.ambientSkyColor).Append(" eq=").Append(RenderSettings.ambientEquatorColor)
              .Append(" ground=").Append(RenderSettings.ambientGroundColor).Append(" int=").Append(RenderSettings.ambientIntensity).Append(" refl=").Append(RenderSettings.reflectionIntensity)
              .Append(" skybox=").Append(RenderSettings.skybox ? RenderSettings.skybox.name + "/" + RenderSettings.skybox.shader.name : "none").Append(" sun=").Append(RenderSettings.sun ? RenderSettings.sun.name : "none").Append('\n');
            var lights = UnityEngine.Object.FindObjectsOfType<Light>();
            sb.Append("lights ").Append(lights.Length).Append(" on=").Append(lights.Count(l => l.isActiveAndEnabled)).Append(" shadowed=").Append(lights.Count(l => l.isActiveAndEnabled && l.shadows != LightShadows.None)).Append('\n');
            foreach (var l in lights.Where(l => l.isActiveAndEnabled && (l.type == LightType.Directional || l.shadows != LightShadows.None)).Take(25))
                sb.Append("  ").Append(l.name).Append(' ').Append(l.type).Append(" int=").Append(l.intensity.ToString("0.##")).Append(" col=").Append(l.color).Append(" shadows=").Append(l.shadows)
                  .Append(" str=").Append(l.shadowStrength).Append(" res=").Append(l.shadowResolution).Append(" range=").Append(l.range).Append(" bias=").Append(l.shadowBias).Append(" nb=").Append(l.shadowNormalBias)
                  .Append(" comps=").Append(string.Join(",", l.GetComponents<MonoBehaviour>().Select(m => m.GetType().Name + (m.enabled ? "" : "(off)")).ToArray())).Append('\n');
            return sb.ToString();
        }

        public static string Shaders()
        {
            return string.Join("\n", Resources.FindObjectsOfTypeAll<Shader>().Select(s => s.name).Distinct().OrderBy(n => n).ToArray());
        }
    }
}
