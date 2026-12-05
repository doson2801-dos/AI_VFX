using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>
    /// Builds a portable WebGL demo of SlotFive_Match3 into &lt;project&gt;/Builds/WebGL_SlotFive_&lt;yyyyMMdd&gt;/.
    /// WebGL PlayerSettings are changed only for the duration of the build and restored afterwards;
    /// the previous active build target is switched back too.
    /// Output: uncompressed (static hosting without special headers), custom minimal portrait index.html.
    /// Status is written to Builds/webgl_build_status.txt so the build can be polled from outside (MCP).
    /// </summary>
    public static class SlotFiveWebGLBuild
    {
        public const string ScenePath = "Assets/SlotFive/Scenes/SlotFive_Match3.unity";
        public const string ProductName = "Slot Five Demo";
        const int RefWidth = 540;
        const int RefHeight = 960;
        const string CodeOptimizationKey = "CodeOptimization";   // UnityEditor.WebGL.UserBuildSettings.kCodeOptimization

        public static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        public static string BuildsDir => Path.Combine(ProjectRoot, "Builds");
        public static string StatusFile => Path.Combine(BuildsDir, "webgl_build_status.txt");

        [MenuItem("Slot Five/Build WebGL Demo")]
        public static void BuildFromMenu() => Build();

        /// <summary>
        /// Blocking build. Switch the active target to WebGL first (and let scripts recompile) for the most
        /// reliable result; if another target is active, BuildPlayer switches and this method switches back.
        /// </summary>
        public static string Build()
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            Directory.CreateDirectory(BuildsDir);
            string folderName = "WebGL_SlotFive_" + DateTime.Now.ToString("yyyyMMdd");
            string outDir = Path.Combine(BuildsDir, folderName);
            File.WriteAllText(StatusFile, "RUNNING " + DateTime.Now.ToString("s") + " " + outDir);

            var prevTarget = EditorUserBuildSettings.activeBuildTarget;
            var prevGroup = BuildPipeline.GetBuildTargetGroup(prevTarget);

            // Remember every PlayerSettings value touched (WebGL-only or shared web values).
            var prevCompression = PlayerSettings.WebGL.compressionFormat;
            var prevFallback = PlayerSettings.WebGL.decompressionFallback;
            var prevCaching = PlayerSettings.WebGL.dataCaching;
            var prevTemplate = PlayerSettings.WebGL.template;
            var prevStrip = PlayerSettings.GetManagedStrippingLevel(BuildTargetGroup.WebGL);
            var prevProduct = PlayerSettings.productName;
            int prevW = PlayerSettings.defaultWebScreenWidth;
            int prevH = PlayerSettings.defaultWebScreenHeight;
            var prevCodeGen = PlayerSettings.GetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.WebGL);
            var prevIl2CppCfg = PlayerSettings.GetIl2CppCompilerConfiguration(BuildTargetGroup.WebGL);
            string prevCodeOpt = EditorUserBuildSettings.GetPlatformSettings("WebGL", CodeOptimizationKey);

            var started = DateTime.Now;
            string result;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.decompressionFallback = false;
                PlayerSettings.WebGL.dataCaching = true;
                PlayerSettings.WebGL.template = "APPLICATION:Minimal";
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.High);
                PlayerSettings.productName = ProductName;
                PlayerSettings.defaultWebScreenWidth = RefWidth;
                PlayerSettings.defaultWebScreenHeight = RefHeight;
                // Smallest .wasm: size-optimised IL2CPP output + "Disk Size with LTO" (Build Settings > Code Optimization).
                PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.WebGL, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
                PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.WebGL, Il2CppCompilerConfiguration.Master);
                EditorUserBuildSettings.SetPlatformSettings("WebGL", CodeOptimizationKey, "DiskSizeLTO");

                if (Directory.Exists(outDir)) Directory.Delete(outDir, true);

                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = outDir,
                    target = BuildTarget.WebGL,
                    targetGroup = BuildTargetGroup.WebGL,
                    options = BuildOptions.None,
                };
                BuildReport report = BuildPipeline.BuildPlayer(opts);
                var s = report.summary;
                result = s.result + " time=" + (DateTime.Now - started).TotalSeconds.ToString("F0") + "s size=" +
                         (s.totalSize / (1024f * 1024f)).ToString("F1") + "MB errors=" + s.totalErrors + " dir=" + outDir;
                if (s.result == BuildResult.Succeeded) WriteIndexHtml(outDir);
            }
            catch (Exception e)
            {
                result = "EXCEPTION " + e.Message;
                Debug.LogException(e);
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = prevCompression;
                PlayerSettings.WebGL.decompressionFallback = prevFallback;
                PlayerSettings.WebGL.dataCaching = prevCaching;
                PlayerSettings.WebGL.template = prevTemplate;
                PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, prevStrip);
                PlayerSettings.productName = prevProduct;
                PlayerSettings.defaultWebScreenWidth = prevW;
                PlayerSettings.defaultWebScreenHeight = prevH;
                PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.WebGL, prevCodeGen);
                PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.WebGL, prevIl2CppCfg);
                EditorUserBuildSettings.SetPlatformSettings("WebGL", CodeOptimizationKey, prevCodeOpt ?? "");
                AssetDatabase.SaveAssets();
            }

            if (EditorUserBuildSettings.activeBuildTarget != prevTarget)
                EditorUserBuildSettings.SwitchActiveBuildTarget(prevGroup, prevTarget);

            File.WriteAllText(StatusFile, "DONE " + result);
            Debug.Log("[SlotFiveWebGLBuild] " + result);
            return result;
        }

        /// <summary>Replaces the template page with a dependency-free portrait page that scales the canvas to the window.</summary>
        static void WriteIndexHtml(string outDir)
        {
            string buildDir = Path.Combine(outDir, "Build");
            string loader = Directory.GetFiles(buildDir, "*.loader.js").Select(Path.GetFileName).First();
            string baseName = loader.Substring(0, loader.Length - ".loader.js".Length);

            var html = new StringBuilder();
            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html lang=\"vi\">");
            html.AppendLine("<head>");
            html.AppendLine("<meta charset=\"utf-8\">");
            html.AppendLine("<meta name=\"viewport\" content=\"width=device-width, height=device-height, initial-scale=1.0, user-scalable=no, shrink-to-fit=yes\">");
            html.AppendLine("<title>" + ProductName + "</title>");
            html.AppendLine("<style>");
            html.AppendLine("html,body{margin:0;padding:0;width:100%;height:100%;background:#111;overflow:hidden;}");
            // No CSS transform on the canvas' ancestors: Unity maps pointer coordinates with offsets that ignore transforms.
            html.AppendLine("#wrap{position:absolute;left:0;top:0;}");
            html.AppendLine("#unity-canvas{display:block;width:100%;height:100%;background:#000;outline:none;touch-action:none;}");
            html.AppendLine("#bar{position:absolute;left:10%;right:10%;top:50%;height:8px;background:#333;border-radius:4px;overflow:hidden;}");
            html.AppendLine("#fill{width:0;height:100%;background:#e8b64a;}");
            html.AppendLine("#msg{position:absolute;left:5%;right:5%;top:56%;color:#ccc;font:14px sans-serif;text-align:center;}");
            html.AppendLine("</style>");
            html.AppendLine("</head>");
            html.AppendLine("<body>");
            html.AppendLine("<div id=\"wrap\"><canvas id=\"unity-canvas\" tabindex=\"-1\"></canvas><div id=\"bar\"><div id=\"fill\"></div></div><div id=\"msg\">Đang tải...</div></div>");
            html.AppendLine("<script>");
            html.AppendLine("var W=" + RefWidth + ",H=" + RefHeight + ";");
            html.AppendLine("var wrap=document.getElementById('wrap');");
            html.AppendLine("function fit(){var s=Math.min(window.innerWidth/W,window.innerHeight/H);var w=Math.floor(W*s),h=Math.floor(H*s);" +
                            "wrap.style.width=w+'px';wrap.style.height=h+'px';wrap.style.left=Math.floor((window.innerWidth-w)/2)+'px';wrap.style.top=Math.floor((window.innerHeight-h)/2)+'px';}");
            html.AppendLine("window.addEventListener('resize',fit);fit();");
            html.AppendLine("var b='Build/" + baseName + "';");
            html.AppendLine("var config={dataUrl:b+'.data',frameworkUrl:b+'.framework.js',codeUrl:b+'.wasm',streamingAssetsUrl:'StreamingAssets',companyName:" +
                            Js(PlayerSettings.companyName) + ",productName:" + Js(ProductName) + ",productVersion:" + Js(PlayerSettings.bundleVersion) + ",autoSyncPersistentDataPath:true" +
                            ",showBanner:function(m,t){console.log(t+': '+m);if(t==='error'){document.getElementById('msg').textContent=m;}}};");
            html.AppendLine("var canvas=document.getElementById('unity-canvas');");
            html.AppendLine("var s=document.createElement('script');s.src=b+'.loader.js';");
            html.AppendLine("s.onload=function(){createUnityInstance(canvas,config,function(p){document.getElementById('fill').style.width=(100*p)+'%';})" +
                            ".then(function(u){window.unityInstance=u;document.getElementById('bar').remove();document.getElementById('msg').remove();canvas.focus();})" +
                            ".catch(function(e){document.getElementById('msg').textContent='Lỗi: '+e;});};");
            html.AppendLine("document.body.appendChild(s);");
            html.AppendLine("canvas.addEventListener('pointerdown',function(){canvas.focus();});");
            html.AppendLine("</script>");
            html.AppendLine("</body>");
            html.AppendLine("</html>");
            File.WriteAllText(Path.Combine(outDir, "index.html"), html.ToString(), new UTF8Encoding(false));
        }

        static string Js(string v) => "\"" + (v ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }
}
