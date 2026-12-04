using System.IO;
using System.Linq;
using GaleRacing;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// 網頁版（WebGL）一鍵建置 → 專案根目錄的 docs 資料夾（GitHub Pages 直接從這裡提供遊戲）。
/// ・選單：GaleRacing ▸ 建置網頁版（WebGL → docs）
/// ・命令列：Unity.exe -batchmode -quit -projectPath ... -buildTarget WebGL -executeMethod GaleWebGLBuild.BuildBatch
///
/// 遊戲的材質都在執行時用 Shader.Find 建立，打包時 Unity 看不到 → 會變成粉紅色。
/// 這裡用遊戲本身的 MatLib 產生一組「參考材質」放進 Resources，讓建置只保留實際用到的著色器變體；
/// 天空盒與 3D 文字著色器很小，直接加進「永遠包含的著色器」。
/// </summary>
public static class GaleWebGLBuild
{
    const string RefDir = "Assets/Resources/ShaderRefs";

    [MenuItem("GaleRacing/建置網頁版（WebGL → docs）")]
    public static void BuildMenu() => Build(false);
    public static void BuildBatch() => Build(true);

    static void Build(bool batch)
    {
        MakeShaderRefs();
        AlwaysInclude("Skybox/Procedural", "GaleRacing/Text3D");

        PlayerSettings.productName = "疾風賽道 3D";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;   // GitHub Pages 不會送 Content-Encoding 標頭 → 讓瀏覽器端自行解壓
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.runInBackground = true;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) scenes = new[] { "Assets/Scenes/SampleScene.unity" };

        string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs"));
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes, locationPathName = outDir, target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, options = BuildOptions.None,
        });
        bool ok = report.summary.result == BuildResult.Succeeded;
        if (ok)
        {
            File.WriteAllText(Path.Combine(outDir, ".nojekyll"), "");   // 讓 GitHub Pages 不要用 Jekyll 處理檔案
            FitWindow(Path.Combine(outDir, "index.html"));
        }
        Debug.Log($"[GaleRacing] WebGL 建置{(ok ? "成功" : "失敗")}：{report.summary.result}，大小 {report.summary.totalSize / 1048576f:0.0} MB，輸出 {outDir}");
        if (batch) EditorApplication.Exit(ok ? 0 : 1);
    }

    /// <summary>把預設的 960×600 小框改成填滿整個瀏覽器視窗，標題也改成遊戲名稱。</summary>
    static void FitWindow(string html)
    {
        if (!File.Exists(html)) return;
        const string css = "<style>html,body{margin:0;width:100%;height:100%;overflow:hidden;background:#000}" +
            "#unity-container.unity-desktop{position:fixed;left:0;top:0;width:100%;height:100%;transform:none}" +
            "#unity-fullscreen-container{width:100% !important;height:100% !important}" +
            "#unity-canvas{width:100% !important;height:100% !important;display:block;background:#000}" +
            "#unity-footer{display:none}</style>";
        string s = File.ReadAllText(html)
            .Replace("<html lang=\"en-us\">", "<html lang=\"zh-Hant\">")
            .Replace("Unity Web Player | ", "")
            .Replace("fullscreenContainer.style.width = \"960px\";", "")
            .Replace("fullscreenContainer.style.height = \"600px\";", "")
            .Replace("</head>", css + "\n  </head>");
        File.WriteAllText(html, s, new System.Text.UTF8Encoding(false));
    }

    /// <summary>用遊戲自己的 MatLib 產生參考材質（關鍵字與執行時完全相同）存進 Resources。</summary>
    static void MakeShaderRefs()
    {
        Directory.CreateDirectory(RefDir);
        var tex = new Texture2D(4, 4);
        Save("Lit", MatLib.Lit(Color.white, 0.3f, 0f, tex, new Vector2(2, 2)));
        Save("LitPlain", MatLib.Lit(Color.white, 0.8f, 1f));
        Save("Emissive", MatLib.Emissive(Color.white, Color.white, 2f, tex, tex));
        Save("EmissivePlain", MatLib.Emissive(Color.white, Color.white, 2f));
        Save("Glass", MatLib.Glass(new Color(0.1f, 0.1f, 0.1f, 0.6f)));
        Save("Unlit", MatLib.Unlit(Color.white));
        Save("UnlitTex", MatLib.Unlit(Color.white, tex));
        Save("UnlitTransparent", MatLib.Unlit(Color.white, tex, true, false));
        Save("UnlitAdditive", MatLib.Unlit(Color.white, null, true, true));
        Save("ParticleAlpha", MatLib.Particle(tex, false));
        Save("ParticleAdditive", MatLib.Particle(tex, true));
        AssetDatabase.SaveAssets();
    }

    static void Save(string name, Material m)
    {
        // 執行時的貼圖不是專案資產，存檔前清掉，只保留著色器與關鍵字
        foreach (var p in m.GetTexturePropertyNames()) m.SetTexture(p, null);
        string path = $"{RefDir}/{name}.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
    }

    static void AlwaysInclude(params string[] names)
    {
        var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
        if (gs == null) { Debug.LogWarning("[GaleRacing] 找不到 GraphicsSettings"); return; }
        var so = new SerializedObject(gs); var arr = so.FindProperty("m_AlwaysIncludedShaders");
        foreach (var n in names)
        {
            var sh = Shader.Find(n); if (sh == null) { Debug.LogWarning("[GaleRacing] 找不到著色器 " + n); continue; }
            bool has = false; for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) has = true;
            if (!has) { arr.InsertArrayElementAtIndex(arr.arraySize); arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh; }
        }
        so.ApplyModifiedProperties(); AssetDatabase.SaveAssets();
    }
}
