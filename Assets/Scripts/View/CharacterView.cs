using System.Collections.Generic;
using UnityEngine;

namespace KFood.View
{
    public enum Pose { Idle, Walk, Sit, Eat, Cook, Carry, Place }

    /// <summary>관절별로 나뉜 동물 모델을 코드로 움직인다. 애니메이션 클립 없이 걷기·앉기·먹기·요리를 표현한다.</summary>
    public class CharacterView : MonoBehaviour
    {
        struct Part { public Transform T; public Vector3 Pos; public Quaternion Rot; }
        readonly Dictionary<string, Part> parts = new Dictionary<string, Part>();
        Transform model;
        float phase, hop;
        public Pose Pose;
        /// <summary>걸음 빠르기. 이동 속도에 맞춰야 발이 미끄러져 보이지 않는다.</summary>
        public float Stride = 1f;
        float walkPhase;
        public Transform Hand { get; private set; }

        public static CharacterView Create(string key, Transform parent)
        {
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * (key == "staff_tiger" ? 1f : key.StartsWith("staff") ? .92f : .86f);     // 가게가 넓어 보이게 손님을 조금 작게
            var v = go.AddComponent<CharacterView>();
            v.model = Assets3D.Spawn("Characters/" + key, go.transform).transform;
            foreach (var t in v.model.GetComponentsInChildren<Transform>())
                v.parts[t.name] = new Part { T = t, Pos = t.localPosition, Rot = t.localRotation };
            v.Hand = new GameObject("Hand").transform;
            v.Hand.SetParent(go.transform, false);
            v.Hand.localPosition = new Vector3(0, .52f, .52f);
            v.phase = Random.value * 10f;
            return v;
        }

        public void Hop() => hop = 1f;

        void Set(string n, Quaternion rot, Vector3 offset = default)
        {
            if (!parts.TryGetValue(n, out var p)) return;
            float k = 1f - Mathf.Exp(-14f * Time.deltaTime);
            p.T.localRotation = Quaternion.Slerp(p.T.localRotation, rot * p.Rot, k);
            p.T.localPosition = Vector3.Lerp(p.T.localPosition, p.Pos + offset, k);
        }

        static Quaternion X(float a) => Quaternion.Euler(a, 0, 0);

        void Update()
        {
            float t = Time.time + phase;
            walkPhase += Time.deltaTime * Stride;
            float lean = 0, legL = 0, legR = 0, armL = 0, armR = 0, headX = 0, headZ = 0, lift = 0;
            switch (Pose)
            {
                case Pose.Idle:
                    armL = armR = Mathf.Sin(t * 2f) * 4f; headZ = Mathf.Sin(t * 1.3f) * 4f; lift = Mathf.Abs(Mathf.Sin(t * 2f)) * .012f; break;
                case Pose.Walk:
                    float s = Mathf.Sin((walkPhase + phase) * 11f);
                    legL = s * 34f; legR = -s * 34f; armL = -s * 30f; armR = s * 30f; lift = Mathf.Abs(s) * .05f; headZ = s * 3f; break;
                case Pose.Sit:
                    legL = legR = -85f; armL = armR = -28f; headZ = Mathf.Sin(t * 1.5f) * 6f; break;
                case Pose.Eat:
                    legL = legR = -85f; armL = -45f - Mathf.Max(0, Mathf.Sin(t * 8f)) * 55f; armR = -35f; headX = Mathf.Sin(t * 8f) * 7f + 6f; break;
                case Pose.Cook:
                    armL = -62f + Mathf.Sin(t * 9f) * 16f; armR = -62f - Mathf.Sin(t * 9f) * 16f; headX = 9f; headZ = Mathf.Sin(t * 3f) * 4f; lift = Mathf.Abs(Mathf.Sin(t * 4.5f)) * .02f; break;
                case Pose.Carry:
                    float w = Mathf.Sin((walkPhase + phase) * 11f);
                    legL = w * 34f; legR = -w * 34f; armL = armR = -78f; lift = Mathf.Abs(w) * .04f; break;
                case Pose.Place:
                    armL = armR = -66f; lean = 13f; headX = 10f; break;
            }
            hop = Mathf.Max(0, hop - Time.deltaTime * 2.2f);
            float jump = Mathf.Sin(hop * Mathf.PI) * .28f;
            var up = Vector3.up * lift;
            Set("LegL", X(legL)); Set("LegR", X(legR));
            Set("ArmL", X(armL), up); Set("ArmR", X(armR), up);
            Set("Body", X(lean), up);
            Set("Head", Quaternion.Euler(headX, 0, headZ), up * 1.3f + new Vector3(0, -lean * .0012f, lean * .006f));
            Set("Tail", Quaternion.Euler(0, Mathf.Sin(t * 5f) * 16f, 0), up);
            model.localPosition = new Vector3(0, jump, 0);
        }
    }
}
