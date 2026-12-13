using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SubmarineCall
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "ontech7.silksong.submarinecall";
        public const string Name = "Submarine Call";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> ExportTemplate;
        internal static string PluginDir;
        internal static string DataDir;

        private void Awake()
        {
            Log = Logger;
            PluginDir = Path.GetDirectoryName(Info.Location);
            DataDir = Path.Combine(Paths.BepInExRootPath, "SubmarineCall");

            Enabled = Config.Bind("General", "Enabled", true,
                "Beastling Call on the Sea of Sorrow islands takes you to the submarine.");
            ExportTemplate = Config.Bind("Sprites", "ExportTemplate", false,
                "Export the beastling frames template to BepInEx/SubmarineCall/template, for making a custom sprite sheet.");

            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);

            var host = new GameObject(nameof(SubmarineCall));
            DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            host.AddComponent<SubmarineChildrenSkin>();
        }
    }
}
