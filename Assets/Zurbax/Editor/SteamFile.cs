using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;

namespace Zurbax.EditorTools
{
    /// <summary>
    /// Real servers on a PC need one file from Valve's Steamworks SDK. Valve does not let it be passed around with a
    /// project, so it is not in the repository: this takes it out of the zip you downloaded yourself.
    /// </summary>
    public static class SteamFile
    {
        private const string Folder = "Assets/Steam", File64 = Folder + "/steam_api64.dll", Inside = "redistributable_bin/win64/steam_api64.dll";

        public static bool Here => File.Exists(File64);

        [MenuItem("ZURBAX/Add Steam (pick the SDK zip)", priority = 22)]
        public static void Add()
        {
            string zip = EditorUtility.OpenFilePanel("The Steamworks SDK you downloaded", "", "zip"); if (zip == "") return;
            try
            {
                using (var stream = File.OpenRead(zip)) using (var all = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry found = null; foreach (ZipArchiveEntry e in all.Entries) if (e.FullName.Replace('\\', '/').EndsWith(Inside, System.StringComparison.OrdinalIgnoreCase)) found = e;
                    if (found == null) { EditorUtility.DisplayDialog("ZURBAX", "That zip has no " + Inside + " in it.\n\nPick the Steamworks SDK zip from partner.steamgames.com.", "OK"); return; }
                    Directory.CreateDirectory(Folder); using (Stream from = found.Open()) using (var to = File.Create(File64)) from.CopyTo(to);
                }
            }
            catch (System.Exception e) when (e is IOException || e is InvalidDataException || e is System.UnauthorizedAccessException) { EditorUtility.DisplayDialog("ZURBAX", "Could not read or write it: " + e.Message + "\n\nIf Steam is already added, restart Unity and try again.", "OK"); return; }
            AssetDatabase.ImportAsset(File64, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(File64) is PluginImporter p)
            {
                p.SetCompatibleWithAnyPlatform(false); p.SetCompatibleWithEditor(true); p.SetEditorData("OS", "Windows"); p.SetEditorData("CPU", "x86_64");
                p.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true); p.SetPlatformData(BuildTarget.StandaloneWindows64, "CPU", "x86_64"); p.SetCompatibleWithPlatform(BuildTarget.Android, false); p.SaveAndReimport();
            }
            EditorUtility.DisplayDialog("ZURBAX", "Steam is in.\n\nStart Steam, sign in, then press Play or use ZURBAX > Build for Windows.", "OK");
        }

        /// <summary>A PC build without it works, but has only bots.</summary>
        public static bool Fine() => Here || EditorUtility.DisplayDialog("ZURBAX", "Steam is not added yet, so this build will only have bots.\n\nZURBAX > Add Steam puts it in.", "Build anyway", "Stop");
    }
}
