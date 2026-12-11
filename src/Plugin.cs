using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Lucius3Graphics
{
    [BepInPlugin(Guid, Name, Version)]
    [BepInProcess("Lucius3.exe")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "serofix.lucius3graphics";
        public const string Name = "Lucius III Graphics";
        public const string Version = "0.1.0";

        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            Settings.Bind(Config);
            var harmony = new Harmony(Guid);
            foreach (var type in typeof(Patches).GetNestedTypes(AccessTools.all))
            {
                try { harmony.CreateClassProcessor(type).Patch(); }
                catch (System.Exception e) { Log.LogError("Patch " + type.Name + " failed: " + e); }
            }
            var go = new GameObject("Lucius3Graphics") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Look>();
            go.AddComponent<Menu>();
#if SELFTEST
            go.AddComponent<SelfTest>();
#endif
            Log.LogInfo(Name + " " + Version + " loaded, press " + Settings.MenuKey.Value + " in game for the menu");
        }
    }
}
