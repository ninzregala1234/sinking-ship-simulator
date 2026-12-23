using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// Makes the web version for the iPad. It only writes files on this PC, in the folder web-new.
public static class WebBuilder
{
    [MenuItem("Sinking Ship/5 Make web version")]
    public static void Build() { To("web-new"); }
    /// Into another folder beside the project, to test without touching web-new.
    public static void To(string folder)
    {
        SessionState.SetString("web", "running");
        var web = NamedBuildTarget.WebGL;
        PlayerSettings.productName = "Sinking Ship"; PlayerSettings.runInBackground = false; PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.Medium);
        PlayerSettings.WebGL.template = "PROJECT:Ship"; PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip; PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        EditorUserBuildSettings.webGLBuildSubtarget = WebGLTextureSubtarget.ASTC;           // the kind of pictures an iPad can read

        var sky = (TextureImporter)AssetImporter.GetAtPath("Assets/Sea/Sky.hdr"); var s = sky.GetPlatformTextureSettings("WebGL");
        if (!s.overridden || s.maxTextureSize != 1024 || s.format != TextureImporterFormat.ASTC_4x4) { s.overridden = true; s.maxTextureSize = 1024; s.format = TextureImporterFormat.ASTC_4x4; sky.SetPlatformTextureSettings(s); sky.SaveAndReimport(); }

        // shaders made ready behind the loading screen (list made by Warmer.cs), so the game does not stop for them later
        var g = new SerializedObject(UnityEngine.Rendering.GraphicsSettings.GetGraphicsSettings()); var pre = g.FindProperty("m_PreloadedShaders"); pre.arraySize = 1; pre.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<ShaderVariantCollection>("Assets/Game/Warm.shadervariants"); g.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();

        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", folder));             // looked at first, then copied to web-build
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Sea.unity" }, locationPathName = dir, target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL });
        string note = r.summary.result + " " + (r.summary.totalSize / 1048576) + " MB, " + r.summary.totalTime.TotalSeconds.ToString("F0") + " s, errors " + r.summary.totalErrors + "\n";
        foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) note += m.content + "\n";
        SessionState.SetString("web", note);
    }
}

/// The web version never had the colour step at the end of the picture (it was left out by accident, and then came back by accident and made the sea too dark).
/// Players know the web look without it, and it is lighter for the iPad. So it is switched off here, only in the web version and the Android app.
class WebLook : UnityEditor.Build.IProcessSceneWithReport
{
    public int callbackOrder => 0;
    public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, UnityEditor.Build.Reporting.BuildReport report)
    {
        if (report == null || report.summary.platform != BuildTarget.WebGL && report.summary.platform != BuildTarget.Android) return;
        foreach (var o in scene.GetRootGameObjects()) foreach (var c in o.GetComponentsInChildren<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(true)) c.renderPostProcessing = false;
    }
}
