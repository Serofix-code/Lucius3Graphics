#if SELFTEST
using System;
using System.Collections;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Lucius3Graphics
{
    // Development only. Runs in a hidden copy of the game with its own save folder:
    // copies a save in, continues it, writes what the camera renders with and pictures from a few angles, then quits.
    internal class SelfTest : MonoBehaviour
    {
        static string Prefix = "";
        static string Dir => Environment.GetEnvironmentVariable("GFX_SHOTS");

        static void Write(string name, string text) => File.WriteAllText(Path.Combine(Dir, name), text);

        static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
            foreach (var d in Directory.GetDirectories(from)) CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
        }

        internal static void Shoot(Camera cam, string file, int w = 1600, int h = 900)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, cam.hdr ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default);
            var was = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            cam.targetTexture = was;
            RenderTexture.ReleaseTemporary(rt);
            if (file != null) File.WriteAllBytes(file, t.EncodeToPNG());
            Destroy(t);
        }

        // the player stands still at a place so the world around it loads
        static void Hold(Vector3 at)
        {
            var p = Player.Get;
            if (p.transform.parent) p.transform.parent = null;
            p.GetComponent<CharacterController>().enabled = false;
            p.GetComponent<CapsuleCollider>().enabled = false;
            var body = p.GetComponent<Rigidbody>();
            if (!body.isKinematic) body.velocity = Vector3.zero;
            body.isKinematic = true;
            p.transform.position = at;
            if (WorldManager.Get) WorldManager.Get.refreshArea = true;
        }

        // the same view with the game's look and with the new one, and with GFX_VARIANTS the new one with one part left out each
        IEnumerator Pair(Camera cam, string name, Vector3 pos, Quaternion rot)
        {
            var shots = new List<KeyValuePair<string, Action<bool>>>
            {
                new KeyValuePair<string, Action<bool>>("a", null),
                new KeyValuePair<string, Action<bool>>("b", null),
            };
            if (Environment.GetEnvironmentVariable("GFX_VARIANTS") == "1")
            {
                shots.Add(new KeyValuePair<string, Action<bool>>("nograde", on => Settings.Grade.Value = !on));
                shots.Add(new KeyValuePair<string, Action<bool>>("novignette", on => Settings.Vignette.Value = on ? 0 : (float)Settings.Vignette.DefaultValue));
                shots.Add(new KeyValuePair<string, Action<bool>>("novolume", on => Settings.BetterVolumetrics.Value = !on));
                shots.Add(new KeyValuePair<string, Action<bool>>("noao", on => Settings.AmbientOcclusion.Value = !on));
                shots.Add(new KeyValuePair<string, Action<bool>>("noreflect", on => Settings.BetterReflections.Value = !on));
                shots.Add(new KeyValuePair<string, Action<bool>>("noshadow", on => Settings.Shadows.Value = on ? 0 : 2));
            }
            foreach (var shot in shots)
            {
                bool original = shot.Key == "a";
                // a part that is left out has to go back to the game's value, so start from the original each time
                Look.ShowOriginal = true;
                Look.Instance.Refresh();
                shot.Value?.Invoke(true);
                Look.ShowOriginal = original;
                Look.Instance.Refresh();
                for (int k = 0; k < 10; k++) yield return null;
                // the game opens its pause menu (with a sepia filter) when the hidden window has no focus
                var vintage = cam.GetComponent<Colorful.VintageFast>();
                if (vintage) vintage.enabled = false;
                // the camera script puts it back every frame, so set it right before rendering
                cam.transform.position = pos;
                cam.transform.rotation = rot;
                for (int k = 0; k < 6; k++) Shoot(cam, null); // lets the temporal effects settle
                Shoot(cam, Path.Combine(Dir, "shot_" + Prefix + name + "_" + shot.Key + ".png"));
                shot.Value?.Invoke(false);
            }
        }

        static void Quit(string why)
        {
            Plugin.Log.LogInfo("SelfTest " + why);
            System.Threading.Thread.Sleep(2500); // let the log reach the disk
            System.Diagnostics.Process.GetCurrentProcess().Kill();
        }

        IEnumerator Start()
        {
            if (string.IsNullOrEmpty(Dir)) yield break;
            Directory.CreateDirectory(Dir);
            float begin = Time.realtimeSinceStartup;
            while (!(Game.Get && Game.Get.mainMenuLoaded))
            {
                if (Time.realtimeSinceStartup - begin > 120) Quit("no main menu");
                yield return new WaitForSecondsRealtime(0.5f);
            }
            string from = Environment.GetEnvironmentVariable("GFX_SAVE_FROM");
            string here = Application.persistentDataPath;
            if (string.IsNullOrEmpty(from) || here.Contains("Shiver Games")) Quit("refusing to run on the real save folder " + here);
            foreach (var d in Directory.GetDirectories(from))
                if (!Path.GetFileName(d).Equals("Unity", StringComparison.OrdinalIgnoreCase)) CopyTree(d, Path.Combine(here, Path.GetFileName(d)));
            Plugin.Log.LogInfo("SelfTest save copied to " + here);
            yield return new WaitForSecondsRealtime(2f);
            Game.Get.Continue("AUTOSAVE");

            begin = Time.realtimeSinceStartup;
            while (!(Game.Get && Player.Get && PlayerCamera.Get && Camera.main && !Game.Get.mainMenuLoaded && !Game.Get.LoadingScreen))
            {
                if (Time.realtimeSinceStartup - begin > 300) Quit("never got in game");
                yield return new WaitForSecondsRealtime(0.5f);
            }
            Plugin.Log.LogInfo("SelfTest in game after " + (Time.realtimeSinceStartup - begin).ToString("0") + " s");
            yield return new WaitForSecondsRealtime(12f); // streaming and the fade in

            string light = Environment.GetEnvironmentVariable("GFX_LIGHT");
            if (!string.IsNullOrEmpty(light) && EnvironmentManager.Get) { EnvironmentManager.Get.Set(light); yield return new WaitForSecondsRealtime(3f); }
            Prefix = string.IsNullOrEmpty(light) ? "" : light + "_";
            var cam = Camera.main;
            Look.ShowOriginal = true;
            Look.Instance.Refresh();
            Write("probe_camera.txt", Probe.Camera(cam));
            Write("probe_world.txt", Probe.World());
            Write("probe_shaders.txt", Probe.Shaders());

            var t = cam.transform;
            yield return StartCoroutine(Pair(cam, "here_0", t.position, Quaternion.Euler(8, t.eulerAngles.y, 0)));
            yield return StartCoroutine(Pair(cam, "here_1", t.position, Quaternion.Euler(8, t.eulerAngles.y + 180, 0)));

            // Lucius up close
            var me = Player.Get.transform;
            Vector3 face = me.position + Vector3.up * 1.25f;
            Vector3 eye = face + me.forward * 1.6f + me.right * 0.4f + Vector3.up * 0.1f;
            yield return StartCoroutine(Pair(cam, "lucius", eye, Quaternion.LookRotation(face - eye)));

            var places = FindObjectsOfType<MapTarget>().Where(m => m.building != Game.GameBuilding.None && !m.GetComponent<Player>() && !m.GetComponent<BirdMovement>()).OrderBy(m => m.building.ToString()).ToList();
            Plugin.Log.LogInfo("SelfTest places: " + string.Join(", ", places.Select(m => m.building.ToString()).ToArray()));
            string want = Environment.GetEnvironmentVariable("GFX_PLACES") ?? "";
            var pick = want.Length > 0 ? places.Where(m => want.Split(',').Contains(m.building.ToString())).ToList() : places.Where((m, i) => i % Mathf.Max(1, places.Count / 4) == 0).Take(4).ToList();
            foreach (var place in pick)
            {
                Vector3 target = place.transform.position;
                Vector3 spot = target + Quaternion.Euler(0, place.transform.eulerAngles.y, 0) * Vector3.forward * 16f;
                if (Physics.Raycast(spot + Vector3.up * 300f, Vector3.down, out var hit, 600f, ~0, QueryTriggerInteraction.Ignore)) spot = hit.point;
                Hold(spot);
                for (float w = 0; w < 10f; w += 0.25f) { Hold(spot); yield return new WaitForSecondsRealtime(0.25f); }
                Vector3 at = spot + Vector3.up * 1.7f;
                Vector3 look = target + Vector3.up * 3f - at;
                yield return StartCoroutine(Pair(cam, place.building.ToString(), at, Quaternion.LookRotation(look)));
            }
            Write("probe_camera_new.txt", Probe.Camera(cam));
            Write("probe_world_new.txt", Probe.World());
            Quit("done");
        }
    }
}
#endif
