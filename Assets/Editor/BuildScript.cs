using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Shoot.EditorTools
{
    /// <summary>
    /// 命令行 WebGL 构建入口：tuanjie build -executeMethod Shoot.EditorTools.BuildScript.BuildWebGL
    /// </summary>
    public static class BuildScript
    {
        const string OutputPath = "Build/WebGL";

        [MenuItem("Tools/Shoot/构建 WebGL")]
        public static void BuildWebGL()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[BuildScript] 构建场景列表为空");
                EditorApplication.Exit(1);
                return;
            }

            // itch.io 不会给 .gz 附加 Content-Encoding，开着压缩会导致加载失败
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            Debug.Log("[BuildScript] 开始构建 WebGL，场景数=" + scenes.Length);
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;

            Debug.Log($"[BuildScript] 构建结果={summary.result} 大小={summary.totalSize / (1024 * 1024)}MB 耗时={summary.totalTime}");

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("[BuildScript] 构建失败: " + summary.result);
                EditorApplication.Exit(1);
                return;
            }

            EditorApplication.Exit(0);
        }
    }
}
