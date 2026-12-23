using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// Makes the web version for the iPad. It only writes files on this PC, in the folder web-new.
public static class WebBuilder
{
    [MenuItem("Sinking Ship/5 Make web version")]
    public static void Build()
    {
        SessionState.SetString("web", "running");
        var web = NamedBuildTarget.WebGL;
        PlayerSettings.productName = "Sinking Ship"; PlayerSettings.runInBackground = false; PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.Medium);
        PlayerSettings.WebGL.template = "PROJECT:Ship"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;           // the kind of pictures an iPad can read

        var sky = (TextureImporter)AssetImporter.GetAtPath("Assets/Sea/Sky.hdr"); var s = sky.GetPlatformTextureSettings("WebGL");
        if (!s.overridden || s.maxTextureSize != 1024 || s.format != TextureImporterFormat.RGB9E5) { s.overridden = true; s.maxTextureSize = 1024; s.format = TextureImporterFormat.RGB9E5; sky.SetPlatformTextureSettings(s); sky.SaveAndReimport(); }

        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "web-new"));             // looked at first, then copied to web-build
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Sea.unity" }, locationPathName = dir, target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL });
        string note = r.summary.result + " " + (r.summary.totalSize / 1048576) + " MB, " + r.summary.totalTime.TotalSeconds.ToString("F0") + " s, errors " + r.summary.totalErrors + "\n";
        foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) note += m.content + "\n";
        SessionState.SetString("web", note);
    }
}