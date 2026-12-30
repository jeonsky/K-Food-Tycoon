using System.IO;
using UnityEditor;
using UnityEngine;

namespace KFood.EditorTools
{
    /// <summary>모델·아이콘·사운드를 폴더에 넣기만 하면 게임에 맞는 임포트 설정이 자동으로 적용된다.</summary>
    public class KFoodImporter : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        void OnPreprocessModel()
        {
            if (!assetPath.Contains("Resources/Models/")) return;
            var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.importAnimation = false;
            m.animationType = ModelImporterAnimationType.None;
            m.importCameras = m.importLights = m.importBlendShapes = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("Resources/Audio/bgm_")) return;
            var a = (AudioImporter)assetImporter;
            var set = a.defaultSampleSettings;
            set.loadType = AudioClipLoadType.CompressedInMemory;    // 긴 배경음은 압축한 채로 올려 메모리를 아낀다
            set.compressionFormat = AudioCompressionFormat.Vorbis;
            set.quality = .8f;
            a.defaultSampleSettings = set;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/Icons/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = SpriteImportMode.Single;
            t.mipmapEnabled = true;
            t.alphaIsTransparency = true;
        }
    }

    public static class KFoodMenu
    {
        static string SavePath => Path.Combine(Application.persistentDataPath, "kfood_save.json");

        [MenuItem("K-Food/세이브 초기화")]
        static void ResetSave()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[K-Food] 플레이를 멈춘 뒤 초기화해 주세요."); return; }
            if (File.Exists(SavePath)) File.Delete(SavePath);
            Debug.Log("[K-Food] 세이브를 지웠습니다.");
        }

        static KFood.Core.Game Running => Object.FindAnyObjectByType<KFood.Core.Game>();

        [MenuItem("K-Food/테스트/유로 +10,000")] static void Euro() { if (Running) Running.State.AddEuro(10000); }
        [MenuItem("K-Food/테스트/화제성 +500")] static void Buzz() { if (Running) Running.State.AddBuzz(500); }
        [MenuItem("K-Food/테스트/바이럴 발동")] static void Viral() { if (Running) Running.Sim.StartViral(); }
        [MenuItem("K-Food/테스트/첫 바이럴 화면 다시 보기")] static void Reel() { if (Running) { Running.State.Save.reelSeen = false; Running.Sim.StartViral(); } }
        [MenuItem("K-Food/테스트/연구 즉시 완료")] static void Research() { if (Running) Running.State.Save.researchEndsAt = 0; }

        [MenuItem("K-Food/스크린샷 저장")]
        static void Shot()
        {
            Directory.CreateDirectory("Screenshots");
            string p = $"Screenshots/kfood_{System.DateTime.Now:yyyyMMdd_HHmmss}.png";
            ScreenCapture.CaptureScreenshot(p);
            Debug.Log($"[K-Food] 저장: {p}");
        }
    }
}
