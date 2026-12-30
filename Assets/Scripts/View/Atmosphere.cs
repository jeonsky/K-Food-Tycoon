using KFood.Core;
using UnityEngine;

namespace KFood.View
{
    // 저장값이 0(고른 적 없음)이면 낮·맑음으로 시작한다
    public enum DayTime { Day = 1, Sunset, Night }
    public enum Weather { Clear = 1, Cloudy, Rain, Snow }

    /// <summary>
    /// 낮·노을·밤과 날씨. 햇빛과 하늘색을 부드럽게 바꾸고, 밤에는 창문·간판·가로등에 불을 켠다.
    /// 플레이어가 직접 고르고, 고른 상태는 저장된다. 분위기만 바꾸며 매출에는 영향을 주지 않는다.
    /// </summary>
    public class Atmosphere : MonoBehaviour
    {
        struct Look
        {
            public Color Sun, Sky, Equator, Ground, Back;
            public float Intensity, Shadow, Glow;
            public static Look Lerp(Look a, Look b, float t) => new Look
            {
                Sun = Color.Lerp(a.Sun, b.Sun, t), Sky = Color.Lerp(a.Sky, b.Sky, t), Equator = Color.Lerp(a.Equator, b.Equator, t),
                Ground = Color.Lerp(a.Ground, b.Ground, t), Back = Color.Lerp(a.Back, b.Back, t),
                Intensity = Mathf.Lerp(a.Intensity, b.Intensity, t), Shadow = Mathf.Lerp(a.Shadow, b.Shadow, t), Glow = Mathf.Lerp(a.Glow, b.Glow, t)
            };
        }

        static readonly int GlowId = Shader.PropertyToID("_KFGlow"), WetId = Shader.PropertyToID("_KFWet"), SnowId = Shader.PropertyToID("_KFSnow");

        GameState state;
        Camera cam;
        Light sun;
        Light[] lamps;
        ParticleSystem[] rain, snow;
        Look look;
        float wet, white;
        bool ready;
        DayTime time;
        Weather weather;

        public static string TimeName(DayTime t) => t == DayTime.Day ? "낮" : t == DayTime.Sunset ? "노을" : "밤";
        public static string WeatherName(Weather w) => w == Weather.Clear ? "맑음" : w == Weather.Cloudy ? "흐림" : w == Weather.Rain ? "비" : "눈";

        public void Init(GameState s, Camera c, Light sunLight)
        {
            state = s; cam = c; sun = sunLight;
            // 가게 안 조명 둘 + 앞쪽 가로등 셋
            lamps = new[]
            {
                Lamp(new Vector3(1.4f, 3.1f, -1.6f), 10f, 2.1f, new Color(1f, .78f, .5f)), Lamp(new Vector3(-.6f, 3.4f, 1.9f), 9.5f, 1.8f, new Color(1f, .76f, .5f)),
                Lamp(new Vector3(-6.3f, 2.3f, 4.9f), 6.5f, 1.5f, new Color(1f, .8f, .52f)), Lamp(new Vector3(6.4f, 2.3f, 5.1f), 6.5f, 1.5f, new Color(1f, .8f, .52f)),
                Lamp(new Vector3(-6.4f, 2.3f, -4.2f), 6.5f, 1.4f, new Color(1f, .8f, .52f))
            };
            // 가게는 지붕이 열린 모형이라, 비와 눈은 가게 바닥을 피해 바깥 네 구역에만 내린다
            var areas = new[] { (new Vector3(0, 0, 7.4f), new Vector2(30, 5.6f)), (new Vector3(-10.6f, 0, -2f), new Vector2(10, 13)), (new Vector3(10.6f, 0, -2f), new Vector2(10, 13)), (new Vector3(0, 0, -10f), new Vector2(30, 10)) };
            rain = new ParticleSystem[areas.Length]; snow = new ParticleSystem[areas.Length];
            for (int i = 0; i < areas.Length; i++) { rain[i] = Fall("Rain", areas[i].Item1, areas[i].Item2, true); snow[i] = Fall("Snow", areas[i].Item1, areas[i].Item2, false); }
            Apply(true);
        }

        Light Lamp(Vector3 pos, float range, float power, Color c)
        {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point; l.range = range; l.color = c; l.intensity = power;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
            l.gameObject.AddComponent<LampPower>().Full = power;
            return l;
        }

        ParticleSystem Fall(string name, Vector3 center, Vector2 size, bool isRain)
        {
            bool front = center.z > 5f;                            // 카메라와 가게 사이. 높은 데서 내리면 가게를 가린다
            float top = front ? 3.4f : 11f, area = size.x * size.y;
            var ps = Fx.Make(name, transform, center + Vector3.up * top);
            var m = ps.main;
            m.loop = true; m.startSpeed = 0; m.maxParticles = 1500;
            m.startLifetime = (top + .3f) / (isRain ? 13.5f : 1.8f);
            m.startSize = isRain ? new ParticleSystem.MinMaxCurve(.022f, .034f) : new ParticleSystem.MinMaxCurve(.045f, .095f);
            m.startColor = isRain ? new Color(.86f, .93f, 1f, .5f) : new Color(1, 1, 1, .95f);
            var em = ps.emission; em.rateOverTime = area * (isRain ? 1.5f : .30f); em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(size.x, .2f, size.y);
            var v = ps.velocityOverLifetime;
            v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(isRain ? -.8f : -.35f, isRain ? -.8f : .35f);
            v.y = new ParticleSystem.MinMaxCurve(isRain ? -13.5f : -1.9f, isRain ? -13.5f : -1.7f);
            v.z = new ParticleSystem.MinMaxCurve(0f, isRain ? 0f : .25f);
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .22f), new GradientAlphaKey(1, .92f), new GradientAlphaKey(0, 1) });
            fade.color = grad;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.maxParticleSize = isRain ? .06f : .006f;             // 카메라 가까이 온 눈송이가 커다란 공처럼 보이지 않게
            if (isRain)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = .035f; r.lengthScale = 1f;
            }
            ps.Play();
            return ps;
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        Look Target()
        {
            bool paris = state.City.Key == "paris";
            Look k;
            switch (time)
            {
                case DayTime.Sunset:
                    k = new Look { Sun = C(1f, .66f, .40f), Intensity = 1.0f, Shadow = .5f, Sky = C(.66f, .56f, .70f), Equator = C(.70f, .53f, .52f), Ground = C(.44f, .33f, .34f), Back = paris ? C(.96f, .68f, .62f) : C(1f, .70f, .50f), Glow = .55f };
                    break;
                case DayTime.Night:
                    k = new Look { Sun = C(.55f, .66f, 1f), Intensity = .34f, Shadow = .45f, Sky = C(.24f, .28f, .50f), Equator = C(.22f, .23f, .40f), Ground = C(.15f, .14f, .25f), Back = paris ? C(.09f, .11f, .25f) : C(.10f, .11f, .24f), Glow = 1f };
                    break;
                default:
                    k = new Look { Sun = C(1f, .95f, .86f), Intensity = 1.0f, Shadow = .62f, Sky = C(.72f, .75f, .82f), Equator = C(.68f, .66f, .68f), Ground = C(.46f, .40f, .36f), Back = paris ? C(.66f, .80f, .93f) : C(.60f, .81f, .94f), Glow = 0f };
                    break;
            }
            float dull = weather == Weather.Cloudy ? .7f : weather == Weather.Rain ? 1f : weather == Weather.Snow ? .5f : 0f;
            if (dull <= 0) return k;
            Color Grey(Color c, float amount) { float g = c.grayscale; return Color.Lerp(c, new Color(g * .96f, g, g * 1.06f), amount); }
            k.Intensity *= 1f - .42f * dull;
            k.Shadow *= 1f - .55f * dull;
            k.Sun = Grey(k.Sun, .6f * dull);
            k.Back = Grey(k.Back, .75f * dull) * (time == DayTime.Night ? 1f : 1f - .1f * dull);
            k.Sky = Grey(k.Sky, .4f * dull) * (1f + .06f * dull);
            k.Glow = Mathf.Max(k.Glow, .4f * dull);                 // 흐린 낮에는 가게 불을 살짝 켠다
            return k;
        }

        /// <summary>설정을 다시 읽는다. now면 서서히 바뀌지 않고 바로 적용한다.</summary>
        public void Apply(bool now)
        {
            time = (DayTime)Mathf.Clamp(state.Save.timeMode, 1, 3);
            weather = (Weather)Mathf.Clamp(state.Save.weatherMode, 1, 4);
            foreach (var p in rain) { var e = p.emission; e.enabled = weather == Weather.Rain; }
            foreach (var p in snow) { var e = p.emission; e.enabled = weather == Weather.Snow; }
            if (now) ready = false;
        }

        void Update()
        {
            if (state == null) return;
            float k = ready ? 1f - Mathf.Exp(-2.2f * Time.unscaledDeltaTime) : 1f;
            look = Look.Lerp(look, Target(), k);
            wet = Mathf.Lerp(wet, weather == Weather.Rain ? 1 : 0, ready ? k * .6f : 1);
            white = Mathf.Lerp(white, weather == Weather.Snow ? 1 : 0, ready ? k * .5f : 1);
            ready = true;

            sun.color = look.Sun; sun.intensity = look.Intensity; sun.shadowStrength = look.Shadow;
            RenderSettings.ambientSkyColor = look.Sky;
            RenderSettings.ambientEquatorColor = look.Equator;
            RenderSettings.ambientGroundColor = look.Ground;
            cam.backgroundColor = look.Back;
            Shader.SetGlobalFloat(GlowId, look.Glow);
            Shader.SetGlobalFloat(WetId, wet);
            Shader.SetGlobalFloat(SnowId, white);
            float on = Mathf.InverseLerp(.2f, 1f, look.Glow);
            foreach (var l in lamps)
            {
                l.intensity = l.GetComponent<LampPower>().Full * on;
                l.enabled = on > .01f;
            }
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat(GlowId, 0); Shader.SetGlobalFloat(WetId, 0); Shader.SetGlobalFloat(SnowId, 0);
        }
    }

    /// <summary>등불이 다 켜졌을 때의 밝기</summary>
    public class LampPower : MonoBehaviour { public float Full; }
}
