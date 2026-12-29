using System;
using System.Collections.Generic;
using UnityEngine;

namespace KFood.View
{
    /// <summary>Resources에서 모델·스프라이트를 읽어 캐시한다. 모든 모델은 같은 로우폴리 머티리얼을 쓴다.</summary>
    public static class Assets3D
    {
        static Material mat;
        static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() { mat = null; models.Clear(); icons.Clear(); }

        public static Material Mat
        {
            get
            {
                if (mat == null)
                {
                    var sh = Resources.Load<Shader>("Shaders/LowPoly");
                    if (sh == null) Debug.LogError("[Art] Shaders/LowPoly 셰이더를 찾을 수 없음");
                    mat = new Material(sh) { name = "LowPoly" };
                }
                return mat;
            }
        }

        public static GameObject Spawn(string path, Transform parent)
        {
            if (!models.TryGetValue(path, out var src))
            {
                src = Resources.Load<GameObject>("Models/" + path);
                models[path] = src;
                if (src == null) Debug.LogWarning($"[Art] Models/{path} 을(를) 찾을 수 없음");
            }
            var go = src != null ? UnityEngine.Object.Instantiate(src, parent) : new GameObject(path);
            if (src == null) go.transform.SetParent(parent, false);
            go.name = path;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = Mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
            return go;
        }

        public static Sprite Icon(string name)
        {
            if (icons.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("Icons/" + name);
            if (s == null)
            {
                var t = Resources.Load<Texture2D>("Icons/" + name);
                if (t != null) s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100f);
                else Debug.LogWarning($"[Art] Icons/{name} 을(를) 찾을 수 없음");
            }
            icons[name] = s;
            return s;
        }
    }

    /// <summary>가게 배치 좌표. 모델 제작 스크립트가 함께 내보낸 layout.json을 그대로 읽는다.</summary>
    [Serializable]
    public class ShopLayout
    {
        public Vector3[] stoves, tables, queue, passes;
        public Vector3 cook, server, spawn, exit, door, aisle, camPos, camTarget;
        public float seatDx, plateDx, tableH, counterH, fov;

        public static ShopLayout Load() => JsonUtility.FromJson<ShopLayout>(Resources.Load<TextAsset>("Data/layout").text);

        public static float SeatSide(int seat) => seat % 2 == 0 ? -1f : 1f;
        public Vector3 Seat(int seat) => tables[seat / 2] + new Vector3(SeatSide(seat) * seatDx, 0, 0);
        public Vector3 Plate(int seat) => tables[seat / 2] + new Vector3(SeatSide(seat) * plateDx, tableH, 0);
    }
}
