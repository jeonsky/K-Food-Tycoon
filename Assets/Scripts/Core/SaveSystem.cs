using System;
using System.IO;
using UnityEngine;

namespace KFood.Core
{
    /// <summary>세이브 입출력. 웹에서는 브라우저 저장소(PlayerPrefs)를, 그 외에는 파일을 쓴다. 임시 파일에 먼저 쓰고 바꿔치기해서 저장 중 꺼져도 원본이 남는다.</summary>
    public static class SaveSystem
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "kfood_save.json");
        const string Key = "kfood_save";

        public static SaveData Load()
        {
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                string json = PlayerPrefs.GetString(Key, "");
                if (json.Length == 0) return null;
#else
                if (!File.Exists(FilePath)) return null;
                string json = File.ReadAllText(FilePath);
#endif
                var d = JsonUtility.FromJson<SaveData>(json);
                return d != null && d.cities != null && d.cities.Count > 0 && d.menus.Count > 0 ? d : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] 불러오기 실패, 새 게임으로 시작: {e.Message}");
                return null;
            }
        }

        public static void Write(SaveData d)
        {
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(d));
                PlayerPrefs.Save();
#else
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(d));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
#endif
            }
            catch (Exception e) { Debug.LogWarning($"[Save] 저장 실패: {e.Message}"); }
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
