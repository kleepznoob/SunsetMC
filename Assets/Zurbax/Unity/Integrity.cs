using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Zurbax.Core;
using UnityEngine;

namespace Zurbax.View
{
    /// <summary>
    /// Asks the device what the Inspector wants to know: when the game starts, and again now and then on another
    /// thread, because some tools only climb in later. Nothing it reads is sent anywhere or written down.
    /// </summary>
    public static class Integrity
    {
        /// <summary>
        /// SHA-256 of the certificate the real game is signed with. Empty means it is not compared. A development
        /// build writes the one it has in the log, ready to be pasted here.
        /// </summary>
        private const string Signer = "";
        private const float Every = 20f;

        /// <summary>Set to see the red screen without a rooted headset.</summary>
        public static Finding Pretend;

        private static readonly Evidence Known = new Evidence();
        private static Task<Finding> _again;
        private static float _next;

        /// <summary>Call from the main thread: some of it can only be asked there.</summary>
        public static Finding Look()
        {
            _again = null; _next = Time.unscaledTime + Every;
            if (Pretend.Kind != Tamper.None) return Pretend;
            // The editor is full of tools that hook into things. That is its job.
            if (Application.isEditor) return default;
            Known.Exists = p => { try { return File.Exists(p) || Directory.Exists(p); } catch (Exception) { return false; } };
            Known.WantedSigner = Signer;
            if (Application.isMobilePlatform) Known.ModFolder = "/sdcard/ModData/" + Application.identifier; else Known.GameFolder = Path.GetDirectoryName(Application.dataPath) ?? "";
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var build = new AndroidJavaClass("android.os.Build")) Known.BuildTags = build.GetStatic<string>("TAGS") ?? "";
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var app = player.GetStatic<AndroidJavaObject>("currentActivity")) using (var pm = app.Call<AndroidJavaObject>("getPackageManager"))
                using (var info = pm.Call<AndroidJavaObject>("getPackageInfo", Application.identifier, 0x08000000)) using (var sign = info.Get<AndroidJavaObject>("signingInfo"))
                {
                    AndroidJavaObject[] all = sign.Call<AndroidJavaObject[]>("getApkContentsSigners"); byte[] raw = (byte[])(Array)all[0].Call<sbyte[]>("toByteArray");
                    using (var sha = System.Security.Cryptography.SHA256.Create()) Known.Signer = BitConverter.ToString(sha.ComputeHash(raw)).Replace("-", "");
                }
                if (Debug.isDebugBuild) Debug.Log("ZURBAX: this copy is signed with " + Known.Signer);
            }
            catch (Exception e) { Debug.LogWarning("ZURBAX: could not read who signed this copy. " + e.Message); Known.WantedSigner = ""; }
#endif
            return Ask(Debug.isDebugBuild);
        }

        /// <summary>Call every frame. Now and then it looks again.</summary>
        public static Finding Watch()
        {
            if (Pretend.Kind != Tamper.None) return Pretend;
            if (_again != null) { if (!_again.IsCompleted) return default; Finding f = _again.Status == TaskStatus.RanToCompletion ? _again.Result : default; _again = null; return f; }
            if (Application.isEditor || Time.unscaledTime < _next) return default;
            _next = Time.unscaledTime + Every; bool debug = Debug.isDebugBuild; _again = Task.Run(() => Ask(debug));
            return default;
        }

        private static Finding Ask(bool debug)
        {
            var e = new Evidence { Exists = Known.Exists, BuildTags = Known.BuildTags, GameFolder = Known.GameFolder, ModFolder = Known.ModFolder, Signer = Known.Signer, WantedSigner = Known.WantedSigner };
            e.Mounts = Read("/proc/self/mounts");
            var files = new List<string>();
            foreach (string line in Read("/proc/self/maps").Split('\n')) { int at = line.IndexOf('/'); if (at < 0) continue; string f = line.Substring(at); if (files.Count == 0 || files[files.Count - 1] != f) files.Add(f); }
            if (files.Count == 0) try { foreach (System.Diagnostics.ProcessModule m in System.Diagnostics.Process.GetCurrentProcess().Modules) files.Add(m.FileName); } catch (Exception) { /* Not every platform can list them. */ }
            e.Mapped = files;
            var code = new List<string>(); foreach (System.Reflection.Assembly a in AppDomain.CurrentDomain.GetAssemblies()) code.Add(a.GetName().Name); e.Assemblies = code;
            // A development build is meant to be debugged.
            if (!debug) foreach (string line in Read("/proc/self/status").Split('\n')) if (line.StartsWith("TracerPid:", StringComparison.Ordinal)) int.TryParse(line.Substring(10).Trim(), out e.Tracer);
            return Inspector.Check(e);
        }

        private static string Read(string path) { try { return File.Exists(path) ? File.ReadAllText(path) : ""; } catch (Exception) { return ""; } }
    }
}
