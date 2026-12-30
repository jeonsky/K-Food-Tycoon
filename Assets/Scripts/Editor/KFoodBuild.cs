using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KFood.EditorTools
{
    /// <summary>메뉴 한 번으로 빌드하고, itch.io에 바로 올릴 수 있는 zip까지 만든다.</summary>
    public static class KFoodBuild
    {
        const string Version = "0.2.0";
        const string Scene = "Assets/Scenes/SampleScene.unity";

        [MenuItem("K-Food/빌드/웹 (itch.io용)", priority = 100)]
        static void Web()
        {
            if (!Ready(BuildTargetGroup.WebGL, BuildTarget.WebGL)) return;
            PlayerSettings.WebGL.template = "PROJECT:KFood";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;          // 서버가 압축 헤더를 안 보내도 열리게
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.nameFilesAsHashes = true;              // 새 버전을 올렸을 때 예전 캐시가 남지 않게
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

            string dir = "Builds/Web", zip = $"Builds/KFoodTycoon_v{Version}_web.zip";
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            if (!Build(BuildTarget.WebGL, dir)) return;
            if (File.Exists(zip)) File.Delete(zip);
            ZipFile.CreateFromDirectory(dir, zip);
            Debug.Log($"[K-Food] 웹 빌드 완료: {zip} ({new FileInfo(zip).Length / 1048576f:0.0}MB)");
            EditorUtility.RevealInFinder(zip);
        }

        [MenuItem("K-Food/빌드/맥 앱", priority = 101)]
        static void Mac()
        {
            if (!Ready(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX)) return;
            string app = $"Builds/Mac/KFoodTycoon_v{Version}.app";
            if (Build(BuildTarget.StandaloneOSX, app)) EditorUtility.RevealInFinder(app);
        }

        static bool Ready(BuildTargetGroup group, BuildTarget target)
        {
            if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("K-Food 빌드", "Play를 멈춘 뒤 다시 눌러 주세요.", "확인"); return false; }
            if (!BuildPipeline.IsBuildTargetSupported(group, target)) { EditorUtility.DisplayDialog("K-Food 빌드", $"Unity Hub에서 {target} 모듈을 먼저 설치해 주세요.", "확인"); return false; }
            PlayerSettings.bundleVersion = Version;
            // 삭제된 URP 에셋을 가리키는 품질 설정이 남아 있으면 빌드에 영향을 줄 수 있어 비운다
            int now = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = null; }
            QualitySettings.SetQualityLevel(now, false);
            AssetDatabase.SaveAssets();
            return true;
        }

        static bool Build(BuildTarget target, string path)
        {
            Directory.CreateDirectory("Builds");
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = path, target = target, options = BuildOptions.None });
            if (r.summary.result == BuildResult.Succeeded) return true;
            Debug.LogError($"[K-Food] 빌드 실패: 에러 {r.summary.totalErrors}개. 콘솔의 빨간 줄을 확인해 주세요.");
            return false;
        }
    }
}
