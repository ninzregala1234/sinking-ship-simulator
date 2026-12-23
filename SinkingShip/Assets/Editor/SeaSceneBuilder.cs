using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Builds the sea, sky, sun and ship scene from scratch. Safe to run again.
public static class SeaSceneBuilder
{
    const string Sea = "Assets/Sea/", Ship = "Assets/Ship/", ScenePath = "Assets/Scenes/Sea.unity";

    [MenuItem("Sinking Ship/1 Import ship")]
    public static void ImportShip()
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath(Ship + "Titanic.fbx");
        mi.bakeAxisConversion = false; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
        foreach (var n in new[] { "Ship_Hull", "Ship_Deck", "Ship_Paint" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Ship + n + ".mat"); m.shader = Shader.Find("Sinking Ship/Ship"); m.SetColor("_BaseColor", n == "Ship_Hull" ? Color.white : new Color(.86f, .85f, .83f)); EditorUtility.SetDirty(m);
        }
        mi.SaveAndReimport();
    }

    [MenuItem("Sinking Ship/2 Make sea textures")]
    public static void MakeTextures()
    {
        const int S = 512; var h = new float[S * S]; var foam = new Color[S * S]; var nrm = new Color[S * S];
        var rnd = new System.Random(7);
        // ripples: many small waves that repeat exactly at the edges
        for (int w = 0; w < 56; w++)
        {
            double ang = (rnd.NextDouble() - .5) * 2.4, f = 3 + 30 * System.Math.Pow(rnd.NextDouble(), 1.4);
            int kx = (int)System.Math.Round(System.Math.Sin(ang) * f), ky = (int)System.Math.Round(System.Math.Cos(ang) * f);
            float len = Mathf.Max(1, Mathf.Sqrt(kx * kx + ky * ky)), amp = Mathf.Pow(len, -1.15f), ph = (float)rnd.NextDouble() * 6.283f;
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                h[y * S + x] += amp * Mathf.Sin(6.2831853f * (kx * x + ky * y) / S + ph);
        }
        // foam: bubbly cells, also repeating
        const int C = 14; var pts = new Vector2[C * C];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2((float)rnd.NextDouble(), (float)rnd.NextDouble());
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float gx = (h[y * S + (x + 1) % S] - h[y * S + (x + S - 1) % S]) * 9f, gy = (h[((y + 1) % S) * S + x] - h[((y + S - 1) % S) * S + x]) * 9f;
            var n = new Vector3(-gx, -gy, 1).normalized; nrm[y * S + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f);
            float px = (x + h[y * S + x] * 14) * C / S, py = (y + h[((y + 90) % S) * S + x] * 14) * C / S, d1 = 9, d2 = 9;
            int cx = Mathf.FloorToInt(px), cy = Mathf.FloorToInt(py);
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
            {
                var p = pts[((cy + j) % C + C) % C * C + ((cx + i) % C + C) % C];
                float d = new Vector2(cx + i + p.x - px, cy + j + p.y - py).magnitude;
                if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
            }
            float v = Mathf.Clamp01(1 - (d2 - d1) * 2.3f) * Mathf.Clamp01(.65f + h[y * S + x] * .5f);
            foam[y * S + x] = new Color(v, v, v);
        }
        Save("Ripples", nrm, S, true); Save("Foam", foam, S, false);
    }

    static void Save(string n, Color[] c, int s, bool normal)
    {
        var t = new Texture2D(s, s, TextureFormat.RGB24, false, true); t.SetPixels(c); t.Apply();
        File.WriteAllBytes(Sea + n + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(Sea + n + ".png");
        var ti = (TextureImporter)AssetImporter.GetAtPath(Sea + n + ".png");
        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.sRGBTexture = false;
        ti.wrapMode = TextureWrapMode.Repeat; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 6; ti.mipmapEnabled = true; ti.SaveAndReimport();
    }

    static Mesh OceanMesh()
    {
        const int Seg = 240; var rings = new System.Collections.Generic.List<float>();
        for (float r = 3; r < 9000; r += Mathf.Max(3f, r * .026f)) rings.Add(r);
        var v = new Vector3[rings.Count * Seg + 1]; var idx = new System.Collections.Generic.List<int>();
        for (int i = 0; i < rings.Count; i++) for (int s = 0; s < Seg; s++)
        {
            float a = s * Mathf.PI * 2 / Seg; v[1 + i * Seg + s] = new Vector3(Mathf.Sin(a) * rings[i], 0, Mathf.Cos(a) * rings[i]);
            int b = 1 + i * Seg + s, c = 1 + i * Seg + (s + 1) % Seg;
            if (i == 0) { idx.Add(0); idx.Add(b); idx.Add(c); }
            else { int p = b - Seg, q = c - Seg; idx.Add(p); idx.Add(b); idx.Add(c); idx.Add(p); idx.Add(c); idx.Add(q); }
        }
        var m = new Mesh { name = "Ocean", indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = v };
        m.SetTriangles(idx, 0); m.bounds = new Bounds(Vector3.zero, new Vector3(18000, 60, 18000)); return m;
    }

    static T Put<T>(T o, string path) where T : Object
    {
        var old = AssetDatabase.LoadAssetAtPath<T>(path);
        if (old == null) { AssetDatabase.CreateAsset(o, path); return o; }
        EditorUtility.CopySerialized(o, old); old.name = Path.GetFileNameWithoutExtension(path); EditorUtility.SetDirty(old); return old;
    }

    static Cubemap ImportSky(bool readable)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(Sea + "Sky.hdr");
        ti.textureShape = TextureImporterShape.TextureCube; ti.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
        ti.sRGBTexture = false; ti.isReadable = readable; ti.mipmapEnabled = true; ti.filterMode = FilterMode.Trilinear; ti.maxTextureSize = 4096;
        ti.textureCompression = readable ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Cubemap>(Sea + "Sky.hdr");
    }

    static Vector3 Dir(CubemapFace f, float u, float v)
    {
        switch (f)
        {
            case CubemapFace.PositiveX: return new Vector3(1, -v, -u); case CubemapFace.NegativeX: return new Vector3(-1, -v, u);
            case CubemapFace.PositiveY: return new Vector3(u, 1, v); case CubemapFace.NegativeY: return new Vector3(u, -1, -v);
            case CubemapFace.PositiveZ: return new Vector3(u, -v, 1); default: return new Vector3(-u, -v, -1);
        }
    }

    [MenuItem("Sinking Ship/3 Build sea scene")]
    public static void Build()
    {
        // where is the sun in the sky picture, and how bright is the sky
        var cube = ImportSky(true); int mip = 2, s = Mathf.Max(1, cube.width >> mip); float best = -1; Vector3 toSun = Vector3.up;
        Color top = Color.black, side = Color.black; int nt = 0, ns = 0;
        for (int f = 0; f < 6; f++)
        {
            var px = cube.GetPixels((CubemapFace)f, mip);
            for (int i = 0; i < px.Length; i++)
            {
                var d = Dir((CubemapFace)f, ((i % s) + .5f) / s * 2 - 1, ((i / s) + .5f) / s * 2 - 1).normalized; float l = px[i].maxColorComponent;
                if (l > best) { best = l; toSun = d; }
                var c = px[i]; c.r = Mathf.Min(c.r, 4); c.g = Mathf.Min(c.g, 4); c.b = Mathf.Min(c.b, 4);
                if (d.y > .6f) { top += c; nt++; } else if (d.y > .02f && d.y < .25f) { side += c; ns++; }
            }
        }
        top /= nt; side /= ns; top = Color.Lerp(top, Color.white * top.grayscale * 1.15f, .55f); side = Color.Lerp(side, Color.white * side.grayscale * 1.1f, .5f); cube = ImportSky(false);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var skyMat = Put(new Material(Shader.Find("Skybox/Cubemap")), Sea + "Sky.mat");
        skyMat.SetTexture("_Tex", cube); skyMat.SetFloat("_Exposure", 1f); skyMat.SetColor("_Tint", Color.gray);
        RenderSettings.skybox = skyMat; RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = top * 1.05f; RenderSettings.ambientEquatorColor = side * .75f; RenderSettings.ambientGroundColor = new Color(.05f, .11f, .14f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = cube; RenderSettings.reflectionIntensity = .8f;
        RenderSettings.fog = false;

        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1f, .94f, .84f); sun.intensity = 2.0f;
        sun.shadows = LightShadows.Soft; sun.shadowStrength = .92f; sun.transform.rotation = Quaternion.LookRotation(-toSun); RenderSettings.sun = sun;

        var sea = new GameObject("Sea"); sea.AddComponent<Waves>();
        var om = Put(new Material(Shader.Find("Sinking Ship/Ocean")), Sea + "Ocean.mat");
        om.SetColor("_Deep", new Color(.018f, .115f, .16f)); om.SetTexture("_Ripples", AssetDatabase.LoadAssetAtPath<Texture2D>(Sea + "Ripples.png"));
        om.SetTexture("_FoamTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Sea + "Foam.png")); om.SetTexture("_Sky", cube);
        sea.AddComponent<MeshFilter>().sharedMesh = Put(OceanMesh(), Sea + "Ocean.asset");
        var mr = sea.AddComponent<MeshRenderer>(); mr.sharedMaterial = om; mr.shadowCastingMode = ShadowCastingMode.Off;

        var ship = new GameObject("Ship"); ship.AddComponent<ShipFloat>();
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Ship + "Titanic.fbx")); model.transform.SetParent(ship.transform, false);
        foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) if (r.name.EndsWith("_Wires")) r.shadowCastingMode = ShadowCastingMode.Off;
        PrefabUtility.SaveAsPrefabAssetAndConnect(ship, Ship + "Ship.prefab", InteractionMode.AutomatedAction);

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>();
        cam.fieldOfView = 40; cam.nearClipPlane = 1; cam.farClipPlane = 9500; cam.allowHDR = true;
        var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        cam.gameObject.AddComponent<OrbitCamera>().target = ship.transform;

        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.DeleteAsset(Sea + "Look.asset"); AssetDatabase.CreateAsset(prof, Sea + "Look.asset");
        var tone = prof.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var bloom = prof.Add<Bloom>(true); bloom.threshold.Override(1.3f); bloom.intensity.Override(.25f); bloom.scatter.Override(.6f);
        var colr = prof.Add<ColorAdjustments>(true); colr.postExposure.Override(.35f); colr.contrast.Override(6); colr.saturation.Override(4);
        foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
        var vol = new GameObject("Look").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = prof;

        foreach (var n in new[] { "PC_RPAsset", "Mobile_RPAsset" })
        {
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/" + n + ".asset"); bool pc = n[0] == 'P';
            a.shadowDistance = 700; a.shadowCascadeCount = pc ? 4 : 2; a.msaaSampleCount = pc ? 4 : 2;
            var so = new SerializedObject(a);
            var p = so.FindProperty("m_MainLightShadowmapResolution"); if (p != null) p.intValue = pc ? 4096 : 2048;
            so.ApplyModifiedProperties(); EditorUtility.SetDirty(a);
        }
        EditorSceneManager.SaveScene(scene, ScenePath); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("SEA SCENE BUILT sun " + toSun + " peak " + best + " top " + top + " side " + side + " sky " + cube.width);
    }
}
