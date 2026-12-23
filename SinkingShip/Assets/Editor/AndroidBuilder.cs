using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// Makes a test install file (APK) for Android. It only writes a file on this PC: android\SinkingShip.apk. Needs Android Build Support (Unity Hub, Installs, Add modules).
/// It is signed with the test key that the Android tools make by themselves in the user's own folder (.android\debug.keystore), never in the project. A shop such as Google Play needs an own key.
/// Afterwards switch the build target back to Windows.
public static class AndroidBuilder
{
    [MenuItem("Sinking Ship/6 Make Android test file")]
    public static void Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android)) { SessionState.SetString("apk", "Android Build Support is missing"); Debug.LogWarning("Android Build Support is missing: Unity Hub, Installs, Manage, Add modules."); return; }
        SessionState.SetString("apk", "running"); var android = NamedBuildTarget.Android; Settings();
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Medium); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.useCustomKeystore = false; EditorUserBuildSettings.buildAppBundle = false; EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        var sky = (TextureImporter)AssetImporter.GetAtPath("Assets/Sea/Sky.hdr"); var s = sky.GetPlatformTextureSettings("Android");
        if (!s.overridden || s.maxTextureSize != 1024 || s.format != TextureImporterFormat.ASTC_4x4) { s.overridden = true; s.maxTextureSize = 1024; s.format = TextureImporterFormat.ASTC_4x4; sky.SetPlatformTextureSettings(s); sky.SaveAndReimport(); }
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "android")); Directory.CreateDirectory(dir);
        // the icon only while this is made: left on, it would also make the web version half a megabyte bigger
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/Icon.png") }, IconKind.Any);
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Scenes/Sea.unity" }, locationPathName = Path.Combine(dir, "SinkingShip.apk"), target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android });
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[0], IconKind.Any); AssetDatabase.SaveAssets();
        string note = r.summary.result + " " + (r.summary.totalSize / 1048576) + " MB, " + r.summary.totalTime.TotalSeconds.ToString("F0") + " s, errors " + r.summary.totalErrors + "\n";
        foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) note += m.content + "\n";
        SessionState.SetString("apk", note);
    }
    /// Name, sideways only, and the home Wi-Fi for two players. Works without Android Build Support.
    public static void Settings()
    {
        PlayerSettings.productName = "Sinking Ship"; PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sinkingshipgame.app");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.forceInternetPermission = true;      // two players talk to the PC on the home Wi-Fi; the rest works without any network
        AssetDatabase.SaveAssets();
    }
}
