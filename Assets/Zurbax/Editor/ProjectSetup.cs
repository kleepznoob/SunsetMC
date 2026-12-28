using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace Zurbax.EditorTools
{
    /// <summary>
    /// Sets the whole project up the first time it is opened: render pipeline, scene, Quest player settings and
    /// OpenXR. It can be run again from the ZURBAX menu and only changes what is not right yet.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        private const string Settings = "Assets/Zurbax/Settings", Scene = "Assets/Zurbax/Main.unity", Done = "ProjectSettings/ZurbaxSetup.txt", Version = "5";
        private const string Loader = "UnityEngine.XR.OpenXR.OpenXRLoader";
        private static int _tries;

        static ProjectSetup()
        {
            if (File.Exists(Done) && File.ReadAllText(Done).Trim() == Version) return;
            EditorApplication.delayCall += FirstTime;
        }

        private static void FirstTime()
        {
            // Wait until Unity has finished importing, or the assets made here could be lost.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.delayCall += FirstTime; return; }
            bool ok = Run();
            // The XR packages sometimes need one more pass before their settings exist.
            if (!ok && ++_tries < 3) EditorApplication.delayCall += FirstTime;
        }

        [MenuItem("ZURBAX/Set up project again", priority = 1)]
        public static void Again() => Run();

        private static bool Run()
        {
            bool ok = true; var log = new List<string>();
            void Do(string what, Action a) { try { a(); log.Add("ok      " + what); } catch (Exception e) { ok = false; log.Add("FAILED  " + what + ": " + e.Message); Debug.LogException(e); } }
            if (!AssetDatabase.IsValidFolder(Settings)) AssetDatabase.CreateFolder("Assets/Zurbax", "Settings");
            Do("pictures", Pictures); Do("render pipeline", Pipeline); Do("player settings", Player); Do("scene", MainScene);
            Do("OpenXR on Quest", () => Xr(BuildTargetGroup.Android, new[] { "MetaQuestFeature", "OculusTouchControllerProfile" }, new[] { "MetaQuestTouchPlusControllerProfile", "MetaQuestTouchProControllerProfile", "FoveatedRenderingFeature", "XrPerformanceSettingsFeature" }));
            Do("OpenXR on PC", () => Xr(BuildTargetGroup.Standalone, new[] { "OculusTouchControllerProfile" }, new[] { "MetaQuestTouchPlusControllerProfile", "MetaQuestTouchProControllerProfile", "ValveIndexControllerProfile", "HTCViveControllerProfile", "MicrosoftMotionControllerProfile" }));
            AssetDatabase.SaveAssets();
            if (ok) File.WriteAllText(Done, Version + "\n");
            Debug.Log("ZURBAX setup\n" + string.Join("\n", log) + (ok ? "\nPress Play. With no headset: WASD and SPACE push, the mouse looks, T watches a demo." : "\nRun ZURBAX > Set up project again."));
            return ok;
        }

        /// <summary>A picture that Unity did not import leaves whatever it belongs on plain white. So those are imported again.</summary>
        private static void Pictures()
        {
            const string art = "Assets/Zurbax/Resources/Art"; var lost = new List<string>();
            foreach (string f in Directory.GetFiles(art, "*.png", SearchOption.AllDirectories))
            {
                string p = f.Replace('\\', '/'); if (AssetDatabase.LoadAssetAtPath<Texture2D>(p) != null) continue;
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport); if (AssetDatabase.LoadAssetAtPath<Texture2D>(p) == null) lost.Add(p);
            }
            if (lost.Count > 0) throw new Exception("Unity cannot read " + string.Join(", ", lost));
        }

        // ---------------------------------------------------------------- drawing

        private static void Pipeline()
        {
            string rendererPath = Settings + "/Renderer.asset", pipePath = Settings + "/Pipeline.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null) { renderer = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(renderer, rendererPath); }
            renderer.renderingMode = RenderingMode.Forward; renderer.depthPrimingMode = DepthPrimingMode.Disabled; renderer.intermediateTextureMode = IntermediateTextureMode.Auto; renderer.shadowTransparentReceive = false;
            EditorUtility.SetDirty(renderer);

            var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipePath);
            if (pipe == null) { pipe = UniversalRenderPipelineAsset.Create(renderer); AssetDatabase.CreateAsset(pipe, pipePath); }
            pipe.supportsHDR = false; pipe.msaaSampleCount = 4; pipe.supportsCameraDepthTexture = false; pipe.supportsCameraOpaqueTexture = false; pipe.useSRPBatcher = true;
            pipe.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled; pipe.renderScale = 1f; pipe.shadowDistance = 0;
            EditorUtility.SetDirty(pipe);

            GraphicsSettings.defaultRenderPipeline = pipe; int now = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipe; QualitySettings.vSyncCount = 0; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable; }
            QualitySettings.SetQualityLevel(now, false);
            foreach (string f in new[] { "ProjectSettings/QualitySettings.asset", "ProjectSettings/GraphicsSettings.asset" })
                foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(f)) if (o != null) EditorUtility.SetDirty(o);
        }

        // ---------------------------------------------------------------- player

        private static void Player()
        {
            NamedBuildTarget quest = NamedBuildTarget.Android;
            PlayerSettings.productName = "ZURBAX"; if (PlayerSettings.companyName == "DefaultCompany") PlayerSettings.companyName = "ZURBAX";
            PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.runInBackground = true;
            if (PlayerSettings.GetApplicationIdentifier(quest).Contains("DefaultCompany") || !PlayerSettings.GetApplicationIdentifier(quest).Contains("zurbax")) PlayerSettings.SetApplicationIdentifier(quest, "com.zurbax.game");
            PlayerSettings.SetScriptingBackend(quest, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32; PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceInternetPermission = true; PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft; PlayerSettings.stripEngineCode = true;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        }

        // ---------------------------------------------------------------- scene

        private static void MainScene()
        {
            if (!File.Exists(Scene))
            {
                // The game builds itself when it starts, so the scene only has to exist.
                UnityEngine.SceneManagement.Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.white;
                if (!EditorSceneManager.SaveScene(s, Scene)) throw new Exception("could not save " + Scene);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            if (string.IsNullOrEmpty(EditorSceneManager.GetActiveScene().path) && !EditorSceneManager.GetActiveScene().isDirty) EditorSceneManager.OpenScene(Scene);
        }

        // ---------------------------------------------------------------- headset

        private static void Xr(BuildTargetGroup group, string[] must, string[] may)
        {
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget all);
            if (all == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/XR")) AssetDatabase.CreateFolder("Assets", "XR");
                all = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(all, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset"); EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, all, true);
            }
            XRGeneralSettings s = all.SettingsForBuildTarget(group);
            if (s == null) { s = ScriptableObject.CreateInstance<XRGeneralSettings>(); s.name = group + " Settings"; AssetDatabase.AddObjectToAsset(s, all); all.SetSettingsForBuildTarget(group, s); }
            if (s.Manager == null) { var m = ScriptableObject.CreateInstance<XRManagerSettings>(); m.name = group + " Providers"; AssetDatabase.AddObjectToAsset(m, all); s.Manager = m; }
            s.InitManagerOnStart = true; EditorUtility.SetDirty(s); EditorUtility.SetDirty(all); AssetDatabase.SaveAssets();

            bool has = false; foreach (XRLoader l in s.Manager.activeLoaders) has |= l != null && l.GetType().Name == "OpenXRLoader";
            if (!has && !XRPackageMetadataStore.AssignLoader(s.Manager, Loader, group)) throw new Exception("could not switch OpenXR on");
            AssetDatabase.SaveAssets();

            OpenXRSettings x = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (x == null) throw new Exception("OpenXR settings are not there yet");
            var on = new List<string>();
            foreach (OpenXRFeature f in x.GetFeatures<OpenXRFeature>())
            {
                string n = f.GetType().Name; if (Array.IndexOf(must, n) < 0 && Array.IndexOf(may, n) < 0) continue;
                f.enabled = true; on.Add(n); EditorUtility.SetDirty(f);
            }
            x.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced; EditorUtility.SetDirty(x); AssetDatabase.SaveAssets();
            foreach (string n in must) if (!on.Contains(n)) throw new Exception(n + " was not found");
        }

        // ---------------------------------------------------------------- builds

        [MenuItem("ZURBAX/Build for Quest (.apk)", priority = 20)]
        public static void BuildQuest()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("ZURBAX", "Android Build Support is not installed.\n\nIn Unity Hub: Installs > the gear next to 6000.3 > Add modules > Android Build Support, with both boxes under it.", "OK"); return;
            }
            if (!Run()) return;
            Build(BuildTargetGroup.Android, BuildTarget.Android, "Builds/ZURBAX.apk");
        }

        [MenuItem("ZURBAX/Build for Windows", priority = 21)]
        public static void BuildWindows() { if (SteamFile.Fine() && Run()) Build(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64, "Builds/Windows/ZURBAX.exe"); }

        private static void Build(BuildTargetGroup group, BuildTarget target, string to)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target && !EditorUserBuildSettings.SwitchActiveBuildTarget(group, target)) { Debug.LogError("ZURBAX: could not switch to " + target); return; }
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = to, target = target, targetGroup = group });
            if (r.summary.result == BuildResult.Succeeded) { Debug.Log("ZURBAX: built " + to + ", " + r.summary.totalSize / 1048576 + " MB"); EditorUtility.RevealInFinder(to); }
            else Debug.LogError("ZURBAX: the build failed with " + r.summary.totalErrors + " errors. The messages above say why.");
        }

        [MenuItem("ZURBAX/Delete my save", priority = 40)]
        public static void DeleteSave()
        {
            string p = Path.Combine(Application.persistentDataPath, "zurbax.txt");
            if (File.Exists(p) && EditorUtility.DisplayDialog("ZURBAX", "Delete your level, scrap and hats on this computer?", "Delete", "Keep")) File.Delete(p);
        }
    }
}
