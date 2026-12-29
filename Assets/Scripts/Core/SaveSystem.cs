using System;
using System.IO;
using UnityEngine;

namespace KFood.Core
{
    /// <summary>세이브 파일 입출력. 임시 파일에 먼저 쓰고 바꿔치기해서 저장 중 꺼져도 원본이 남는다.</summary>
    public static class SaveSystem
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "kfood_save.json");

        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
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
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(d));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch (Exception e) { Debug.LogWarning($"[Save] 저장 실패: {e.Message}"); }
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
