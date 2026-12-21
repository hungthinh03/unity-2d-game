using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NordicPlatformer.Editor
{
    public static class WebGLDockerBuild
    {
        [MenuItem("Tools/Build WebGL for Docker")]
        public static void BuildWebGLForDocker()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Debug.LogError("[WebGLDockerBuild] Không có scene nào được bật trong Build Settings.");
                return;
            }

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outputDir = Path.Combine(projectRoot, "DockerWebGL", "WebGLBuild");
            Directory.CreateDirectory(outputDir);

            // Gzip works directly with DockerWebGL/nginx.conf without HTTPS Brotli restrictions on localhost.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[WebGLDockerBuild] Build WebGL thành công tại: {outputDir}\nChạy trong PowerShell tại DockerWebGL/: docker compose up --build -d");
            }
            else
            {
                Debug.LogError($"[WebGLDockerBuild] Build WebGL thất bại: {report.summary.result} ({report.summary.totalErrors} lỗi).");
            }
        }
    }
}
