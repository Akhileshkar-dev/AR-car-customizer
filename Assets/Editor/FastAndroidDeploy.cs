#if UNITY_EDITOR
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class FastAndroidDeploy
{
    [MenuItem("AR Customizer/Build APK (Bypass SurfaceFlinger Error)")]
    public static void BuildApkOnly()
    {
        BuildApk(false);
    }

    [MenuItem("AR Customizer/Build and Install to Phone")]
    public static void BuildAndInstall()
    {
        BuildApk(true);
    }

    private static void BuildApk(bool installAndRun)
    {
        string buildDir = "Builds";
        if (!Directory.Exists(buildDir))
        {
            Directory.CreateDirectory(buildDir);
        }

        string apkPath = Path.Combine(buildDir, "AR_Car_Customizer.apk");

        string[] scenes = new string[]
        {
            "Assets/Scenes/IntroScene.unity",
            "Assets/Scenes/CarSelectionScene.unity",
            "Assets/Scenes/MainScene.unity"
        };

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = apkPath,
            target = BuildTarget.Android,
            options = BuildOptions.None // Standard build without AutoRunPlayer prevents SurfaceFlinger crash
        };

        UnityEngine.Debug.Log($"[FastDeploy] Starting Android APK build to '{apkPath}'...");
        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            UnityEngine.Debug.Log($"[FastDeploy] APK Build Succeeded! File size: {summary.totalSize / (1024 * 1024)} MB");

            if (installAndRun)
            {
                InstallAndLaunch(apkPath);
            }
        }
        else
        {
            UnityEngine.Debug.LogError($"[FastDeploy] APK Build Failed with {summary.totalErrors} error(s).");
        }
    }

    private static void InstallAndLaunch(string apkPath)
    {
        string adbPath = @"D:\unity hub\6000.5.6f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe";
        if (!File.Exists(adbPath))
        {
            adbPath = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe");
        }
        if (!File.Exists(adbPath))
        {
            adbPath = "adb";
        }

        UnityEngine.Debug.Log($"[FastDeploy] Installing APK onto connected device via ADB...");
        RunProcess(adbPath, $"install -r \"{apkPath}\"");

        string packageName = PlayerSettings.applicationIdentifier;
        if (string.IsNullOrEmpty(packageName))
        {
            packageName = "com.UnityTechnologies.com.unity.template.urpblank";
        }
        UnityEngine.Debug.Log($"[FastDeploy] Launching app: {packageName}...");
        RunProcess(adbPath, $"shell monkey -p {packageName} -c android.intent.category.LAUNCHER 1");
    }

    private static void RunProcess(string fileName, string args)
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (Process proc = Process.Start(psi))
            {
                proc.WaitForExit(120000);
                string output = proc.StandardOutput.ReadToEnd();
                string error = proc.StandardError.ReadToEnd();
                if (!string.IsNullOrEmpty(output)) UnityEngine.Debug.Log($"[ADB Output] {output.Trim()}");
                if (!string.IsNullOrEmpty(error)) UnityEngine.Debug.LogWarning($"[ADB Stderr] {error.Trim()}");
            }
        }
        catch (System.Exception ex)
        {
            UnityEngine.Debug.LogError($"[FastDeploy] Process execution error: {ex.Message}");
        }
    }
}
#endif
