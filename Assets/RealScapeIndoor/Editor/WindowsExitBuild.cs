#if UNITY_EDITOR_WIN
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.Build;

namespace RealScapeIndoor {
internal static class WindowsExitBuild {
    [PostProcessBuild(900)]
    static void InstallHost(BuildTarget target, string path) {
        if (target != BuildTarget.StandaloneWindows64 || EditorUserBuildSettings.development
            || UnityEngine.Application.unityVersion != "6000.3.16f1") return;
        var root = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
        var script = Path.Combine(root, "Tools", "BuildWindowsHost.ps1");
        var editor = Path.GetDirectoryName(EditorApplication.applicationPath);
        var output = Path.Combine(root, "Temp", "ExitPlayer");
        var start = new System.Diagnostics.ProcessStartInfo {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -NonInteractive -File \"{script}\" -Editor \"{editor}\" -Output \"{output}\"",
            UseShellExecute = false, CreateNoWindow = true
        };
        using (var task = System.Diagnostics.Process.Start(start)) {
            task.WaitForExit();
            if (task.ExitCode != 0) throw new BuildFailedException("RealScape Windows host failed. Check Tools/BuildWindowsHost.ps1 and VS 2022 C++ tools.");
        }
        File.Copy(Path.Combine(output, "build", "bin", "x64", "Master", "WindowsPlayer.exe"), path, true);
    }
}
}
#endif
