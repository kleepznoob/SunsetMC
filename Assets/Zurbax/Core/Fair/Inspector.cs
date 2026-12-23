using System;
using System.Collections.Generic;

namespace Zurbax.Core
{
    public enum Tamper { None, Root, Mods, Hooked, Repacked }

    /// <summary>What the check at the door found, in words for the player and a code for whoever has to help them.</summary>
    public struct Finding
    {
        public Tamper Kind;
        public string Title, Fix, Code, What;
    }

    /// <summary>Everything the device can tell about itself. The view fills it in, tests make it up.</summary>
    public sealed class Evidence
    {
        public Func<string, bool> Exists = _ => false;
        /// <summary>Files mapped into the game: its own libraries, and anything somebody else put there.</summary>
        public IEnumerable<string> Mapped = Array.Empty<string>();
        /// <summary>Names of the C# assemblies in the game.</summary>
        public IEnumerable<string> Assemblies = Array.Empty<string>();
        public string Mounts = "", BuildTags = "", GameFolder = "", ModFolder = "";
        /// <summary>The process that is debugging this one, or 0.</summary>
        public int Tracer;
        /// <summary>Who signed this copy of the game, and who should have. Not compared when the second is empty.</summary>
        public string Signer = "", WantedSigner = "";
    }

    /// <summary>
    /// Looks for a rooted headset, mod loaders and hooking tools before the game starts. Nothing it reads leaves the
    /// device. It stops the easy ways in; somebody who takes the game apart can cut this out, like any check that
    /// runs on their own machine.
    /// </summary>
    public static class Inspector
    {
        private static readonly string[] SuFolders = { "/system/bin/", "/system/xbin/", "/sbin/", "/su/bin/", "/system/sd/xbin/", "/system/bin/.ext/", "/vendor/bin/", "/odm/bin/", "/product/bin/", "/data/local/", "/data/local/bin/", "/data/local/xbin/" };
        private static readonly string[] RootFiles = { "/sbin/magisk", "/system/bin/magisk", "/sbin/.magisk", "/debug_ramdisk/.magisk", "/data/adb/magisk", "/data/adb/ksu", "/data/adb/ap", "/system/app/Superuser.apk", "/system/app/SuperSU.apk" };
        private static readonly string[] RootMounts = { "magisk", "KSU", "APatch" };
        private static readonly (string Has, string Name)[] ModLibs =
        {
            ("melonloader", "MelonLoader"), ("lemonloader", "LemonLoader"), ("bepinex", "BepInEx"), ("doorstop", "BepInEx"), ("libmodloader", "Scotland2"), ("libscotland2", "Scotland2"), ("libsl2.so", "Scotland2"), ("questloader", "QuestLoader"), ("libdobby", "Dobby"), ("xposed", "Xposed"), ("lspd", "LSPosed"), ("libriru", "Riru"), ("zygisk", "Zygisk"), ("unityexplorer", "UnityExplorer")
        };
        private static readonly (string Has, string Name)[] HookLibs = { ("frida", "Frida"), ("libgadget", "Frida"), ("substrate", "Substrate"), ("gameguardian", "GameGuardian"), ("cheatengine", "Cheat Engine"), ("ceserver", "Cheat Engine") };
        private static readonly (string Has, string Name)[] ModCode = { ("0Harmony", "Harmony"), ("HarmonyX", "Harmony"), ("BepInEx", "BepInEx"), ("MelonLoader", "MelonLoader"), ("MonoMod", "MonoMod"), ("UnityExplorer", "UnityExplorer") };
        private static readonly (string File, string Name)[] ModFiles = { ("BepInEx", "BepInEx"), ("doorstop_config.ini", "BepInEx"), ("MelonLoader", "MelonLoader"), ("UserLibs", "MelonLoader") };

        public static Finding Check(Evidence e)
        {
            // The worst news first: a rooted headset can hide everything after it.
            foreach (string f in SuFolders) if (e.Exists(f + "su")) return Root("R1");
            foreach (string f in RootFiles) if (e.Exists(f)) return Root("R2");
            foreach (string m in RootMounts) if (Has(e.Mounts, m, StringComparison.Ordinal)) return Root("R3");
            if (Has(e.BuildTags, "test-keys")) return Root("R4");

            foreach (string path in e.Mapped)
            {
                if (path.StartsWith("/data/adb/", StringComparison.Ordinal)) return Root("R5");
                string file = path.Substring(path.LastIndexOfAny(Slashes) + 1);
                foreach (var h in HookLibs) if (Has(file, h.Has)) return Hooked(h.Name, "H1");
                foreach (var m in ModLibs) if (Has(file, m.Has)) return Mods(m.Name, "M1");
            }
            foreach (string a in e.Assemblies) foreach (var m in ModCode) if (a.StartsWith(m.Has, StringComparison.OrdinalIgnoreCase)) return Mods(m.Name, "M2");
            if (e.GameFolder != "") foreach (var m in ModFiles) if (e.Exists(e.GameFolder + "/" + m.File)) return Mods(m.Name, "M3");
            if (e.ModFolder != "" && e.Exists(e.ModFolder)) return Mods("the mod folder", "M4");
            if (e.Tracer != 0) return Hooked("the debugger", "H2");
            if (e.WantedSigner != "" && !string.Equals(e.Signer, e.WantedSigner, StringComparison.OrdinalIgnoreCase)) return new Finding { Kind = Tamper.Repacked, Title = "SOMEBODY REPACKED THIS GAME", Fix = "DELETE IT AND INSTALL THE REAL ONE", Code = "P1", What = "" };
            return default;
        }

        private static readonly char[] Slashes = { '/', '\\' };
        private static bool Has(string s, string part, StringComparison how = StringComparison.OrdinalIgnoreCase) => !string.IsNullOrEmpty(s) && s.IndexOf(part, how) >= 0;
        private static Finding Root(string code) => new Finding { Kind = Tamper.Root, Title = "ROOT FOUND. NO DIVING.", Fix = "UNROOT YOUR HEADSET, THEN START AGAIN", Code = code, What = "root" };
        private static Finding Mods(string what, string code) => new Finding { Kind = Tamper.Mods, Title = "MODS FOUND. NO DIVING.", Fix = "REMOVE " + what.ToUpperInvariant() + ", THEN START AGAIN", Code = code, What = what };
        private static Finding Hooked(string what, string code) => new Finding { Kind = Tamper.Hooked, Title = "SOMETHING HAS ITS HANDS IN THIS GAME", Fix = "CLOSE " + what.ToUpperInvariant() + ", THEN START AGAIN", Code = code, What = what };
    }
}
