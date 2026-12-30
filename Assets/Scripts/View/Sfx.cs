using System.Collections.Generic;
using KFood.Core;
using UnityEngine;

namespace KFood.View
{
    /// <summary>효과음·배경음. Resources/Audio의 클립을 이름으로 재생한다.</summary>
    public class Sfx : MonoBehaviour
    {
        static Sfx me;
        GameState state;
        AudioSource one, bgm;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();

        public static void Create(Transform parent, GameState s)
        {
            me = new GameObject("Sfx").AddComponent<Sfx>();
            me.transform.SetParent(parent, false);
            me.state = s;
            me.one = me.gameObject.AddComponent<AudioSource>();
            me.bgm = me.gameObject.AddComponent<AudioSource>();
            me.bgm.loop = true;
            me.bgm.volume = 0;
            ApplyMute();
            Bgm(s.City.Key);
            s.CityChanged += c => Bgm(c.Key);
        }

        AudioClip Clip(string n)
        {
            if (!clips.TryGetValue(n, out var c)) clips[n] = c = Resources.Load<AudioClip>("Audio/" + n);
            return c;
        }

        static void Bgm(string city)
        {
            me.next = me.Clip("bgm_" + city);
        }

        const float BgmVolume = .55f;
        AudioClip next;
        bool begun;
        /// <summary>시작 화면을 누른 뒤부터 배경음을 튼다.</summary>
        public static void Begin() { if (me != null) me.begun = true; }

        /// <summary>도시를 옮기면 이전 곡을 줄였다가 새 곡으로 넘어간다.</summary>
        void Update()
        {
            if (!begun) return;
            bool same = bgm.clip == next;
            bgm.volume = Mathf.MoveTowards(bgm.volume, same ? BgmVolume : 0, Time.unscaledDeltaTime * .7f);
            if (same || (bgm.clip != null && bgm.volume > 0)) return;
            bgm.clip = next;
            if (next != null) bgm.Play();
        }

        public static void Play(string name, float volume = .6f)
        {
            if (me == null || !me.begun || me.state.Save.muted) return;
            if (me.last.TryGetValue(name, out float t) && Time.unscaledTime - t < .06f) return;   // 같은 소리가 겹쳐 터지는 것 방지
            me.last[name] = Time.unscaledTime;
            var c = me.Clip(name);
            if (c != null) me.one.PlayOneShot(c, volume);
        }

        public static void ApplyMute() { if (me != null) me.bgm.mute = me.state.Save.muted; }
    }
}
