using System.Collections;
using System.Collections.Generic;
using KFood.Core;
using KFood.Data;
using UnityEngine;

namespace KFood.View
{
    /// <summary>
    /// 3D 매장 화면. ShopSim의 상태를 읽어 손님·음식·시설을 배치한다. 게임 규칙은 여기에 없다.
    /// 업그레이드하면 화구·테이블·장식 모델이 실제로 늘어난다.
    /// </summary>
    public class WorldView : MonoBehaviour
    {
        class GuestActor
        {
            public CharacterView View;
            public Vector3 From;
            public GuestState State;
            public GameObject Plate;
        }

        GameState state;
        ShopSim sim;
        public ShopLayout Layout { get; private set; }
        public Camera Cam { get; private set; }

        public Atmosphere Sky { get; private set; }
        Light sun;
        Transform cityRoot;
        readonly List<GameObject> stoves = new List<GameObject>(), tables = new List<GameObject>();
        readonly List<ParticleSystem> steam = new List<ParticleSystem>();
        readonly GameObject[] decor = new GameObject[4];
        readonly Dictionary<Guest, GuestActor> actors = new Dictionary<Guest, GuestActor>();
        readonly List<GameObject> stoveFood = new List<GameObject>();
        readonly List<MenuData> stoveMenu = new List<MenuData>();
        readonly GameObject[] passFood = new GameObject[ShopSim.MaxReady];
        readonly MenuData[] passMenu = new MenuData[ShopSim.MaxReady];
        class ServerActor { public CharacterView View; public GameObject Plate; public Guest For; public Vector3 Home; }
        CharacterView cook;
        readonly List<ServerActor> servers = new List<ServerActor>();
        ParticleSystem confetti;
        bool facilitiesReady;

        /// <summary>오른쪽 패널이 열린 정도(0~1). 가게가 패널에 가리지 않게 시점을 옮긴다.</summary>
        public float PanelShift;
        float shift;

        public void Init(GameState s, ShopSim sm)
        {
            state = s; sim = sm;
            Layout = ShopLayout.Load();
            SetupRendering();
            Sky = new GameObject("Atmosphere").AddComponent<Atmosphere>();
            Sky.transform.SetParent(transform, false);
            Sky.Init(state, Cam, sun);
            BuildCity();

            state.Upgraded += (u, lv) => SyncFacilities(true);
            state.CityChanged += c => BuildCity();
            sim.Left += g => RemoveActor(g);
            sim.Paid += (g, e) => { if (g.Grade == Grade.Good && actors.TryGetValue(g, out var a)) a.View.Hop(); };
            sim.ViralStarted += () => { confetti.Play(); foreach (var a in actors.Values) a.View.Hop(); };
            state.MenuUnlocked += m => confetti.Play();
            state.CityGoalCleared += c => confetti.Play();
        }

        // ── 렌더링 설정 ───────────────────────────────────
        void SetupRendering()
        {
            // 이 프로젝트는 Built-in 파이프라인으로 그린다. 끊긴 URP 에셋 참조가 남아 있어도 영향받지 않게 비운다.
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 60f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.pixelLightCount = 6;
            QualitySettings.globalTextureMipmapLimit = 0;       // 낮은 품질 단계에서 아이콘이 반 해상도로 뭉개지는 것을 막는다
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            QualitySettings.antiAliasing = 4;

            Cam = Camera.main;
            if (Cam == null)
            {
                Cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
                Cam.tag = "MainCamera";
            }
            if (FindAnyObjectByType<AudioListener>() == null) Cam.gameObject.AddComponent<AudioListener>();
            Cam.orthographic = false;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.nearClipPlane = 1f;
            Cam.farClipPlane = 120f;
            Cam.allowMSAA = true;
            Cam.renderingPath = RenderingPath.Forward;

            foreach (var l in FindObjectsByType<Light>()) l.enabled = false;
            sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .95f, .86f);
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .62f;
            sun.shadowBias = .03f;
            sun.shadowNormalBias = .25f;
            // Blender 미리보기와 같은 방향에서 비춘다
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(.567f, -.695f, -.443f));

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.72f, .75f, .82f);
            RenderSettings.ambientEquatorColor = new Color(.68f, .66f, .68f);
            RenderSettings.ambientGroundColor = new Color(.46f, .40f, .36f);
            RenderSettings.fog = false;
            RenderSettings.skybox = null;

            confetti = MakeConfetti();
        }

        // ── 도시·시설 ─────────────────────────────────────
        void BuildCity()
        {
            if (cityRoot != null) Destroy(cityRoot.gameObject);
            foreach (var a in actors.Values) Destroy(a.View.gameObject);
            actors.Clear(); stoves.Clear(); tables.Clear(); steam.Clear(); stoveFood.Clear(); stoveMenu.Clear();
            for (int i = 0; i < decor.Length; i++) decor[i] = null;
            for (int i = 0; i < passFood.Length; i++) { passFood[i] = null; passMenu[i] = null; }
            servers.Clear();

            cityRoot = new GameObject("City").transform;
            cityRoot.SetParent(transform, false);
            string key = state.City.Key;
            Assets3D.Spawn("World/env_" + key, cityRoot);
            Assets3D.Spawn("World/shop_" + key, cityRoot);
            Sky.Apply(true);

            cook = CharacterView.Create("staff_tiger", cityRoot);
            cook.transform.localPosition = Layout.cook;
            cook.Pose = Pose.Idle;

            facilitiesReady = false;
            SyncFacilities(false);
            facilitiesReady = true;
        }

        void SyncFacilities(bool pop)
        {
            pop &= facilitiesReady;
            while (stoves.Count < state.StoveCount)
            {
                int i = stoves.Count;
                var g = Place("World/stove", Layout.stoves[i] + Vector3.up * .88f, pop);
                stoves.Add(g);
                stoveFood.Add(null); stoveMenu.Add(null);
                steam.Add(MakeSteam(Layout.stoves[i] + Vector3.up * 1.3f));
            }
            while (tables.Count < state.TableCount)
                tables.Add(Place("World/table_" + (tables.Count + 1), Layout.tables[tables.Count], pop));
            for (int i = 1; i <= 3; i++)
                if (state.Decor >= i && decor[i] == null) decor[i] = Place("World/decor_" + i, Vector3.zero, false);
            while (servers.Count < Mathf.Max(1, state.StaffCount)) servers.Add(new ServerActor());
            for (int i = 0; i < state.StaffCount; i++)
            {
                if (servers[i].View != null) continue;
                var a = servers[i];
                a.Home = Layout.server + new Vector3(i * .95f, 0, i == 1 ? .12f : 0);      // 카운터 앞에 나란히 선다
                a.View = CharacterView.Create(i == 0 ? "staff_bunny" : "staff_bunny_" + (i + 1), cityRoot);
                a.View.transform.localPosition = a.Home;
                if (pop) StartCoroutine(PopIn(a.View.transform));
            }
            if (pop) Fx.Burst(cityRoot, Layout.camTarget + Vector3.up * 1.5f);
        }

        GameObject Place(string path, Vector3 pos, bool pop)
        {
            var g = Assets3D.Spawn(path, cityRoot);
            g.transform.localPosition = pos;
            if (pop) StartCoroutine(PopIn(g.transform));
            return g;
        }

        static IEnumerator PopIn(Transform t)
        {
            Vector3 full = t.localScale;
            for (float k = 0; k < 1f; k += Time.deltaTime * 2.6f)
            {
                if (t == null) yield break;
                float e = 1f + 2.2f * Mathf.Pow(k - 1f, 3) + 1.2f * Mathf.Pow(k - 1f, 2);   // 살짝 튀어나왔다 돌아온다
                t.localScale = full * Mathf.Max(.01f, e);
                yield return null;
            }
            if (t != null) t.localScale = full;
        }

        // ── 매 프레임 ─────────────────────────────────────
        void LateUpdate()
        {
            if (state == null) return;
            foreach (var g in sim.Guests) UpdateGuest(g);
            UpdateKitchen();
            UpdateServers();
            UpdateCamera();
            UpdateReel();
        }

        void UpdateCamera()
        {
            shift = Mathf.Lerp(shift, PanelShift, 1f - Mathf.Exp(-9f * Time.deltaTime));
            // 16:9보다 좁은 화면에서도 가게 좌우가 잘리지 않게 화각을 넓힌다
            float fit = Mathf.Max(1f, (16f / 9f) / Mathf.Max(.5f, Cam.aspect));
            Cam.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(Layout.fov * .5f * Mathf.Deg2Rad) * fit) * Mathf.Rad2Deg;
            Cam.transform.position = Layout.camPos;
            Cam.transform.rotation = Quaternion.LookRotation(Layout.camTarget - Layout.camPos);
            Cam.transform.position += Cam.transform.right * (shift * 4.1f) - Cam.transform.forward * (shift * 2.5f)
                                      + Cam.transform.up * (Mathf.Sin(Time.time * .4f) * .04f);
        }

        GuestActor ActorOf(Guest g)
        {
            if (actors.TryGetValue(g, out var a)) return a;
            a = new GuestActor { View = CharacterView.Create(g.ModelKey(state.City.Key), cityRoot), State = g.State };
            a.View.transform.localPosition = a.From = Layout.spawn;
            actors[g] = a;
            return a;
        }

        void RemoveActor(Guest g)
        {
            if (!actors.TryGetValue(g, out var a)) return;
            if (a.Plate != null) Destroy(a.Plate);
            Destroy(a.View.gameObject);
            actors.Remove(g);
        }

        void UpdateGuest(Guest g)
        {
            var a = ActorOf(g);
            var t = a.View.transform;
            if (a.State != g.State)
            {
                a.State = g.State;
                a.From = t.localPosition; a.From.y = 0;
                if (g.State == GuestState.Eating && a.Plate == null)
                {
                    a.Plate = Assets3D.Spawn("Food/" + g.Menu.Id, cityRoot);
                    a.Plate.transform.localPosition = Layout.Plate(g.Seat);
                    if (state.StaffCount == 0) StartCoroutine(PopIn(a.Plate.transform));   // 알바생이 직접 놓은 접시는 그대로 이어 받는다
                }
                if (g.State == GuestState.Leaving && a.Plate != null) { Destroy(a.Plate); a.Plate = null; }
            }

            switch (g.State)
            {
                case GuestState.Entering:
                    MoveAlong(a, g.T / ShopSim.EnterTime, Layout.spawn, Layout.queue[Mathf.Clamp(g.Slot, 0, Layout.queue.Length - 1)]);
                    break;
                case GuestState.Queued:
                    var target = Layout.queue[Mathf.Clamp(g.Slot, 0, Layout.queue.Length - 1)];
                    var next = Vector3.MoveTowards(t.localPosition, target, Time.deltaTime * 2.4f);
                    bool moving = (next - t.localPosition).sqrMagnitude > 1e-7f;
                    if (moving) Face(t, target - t.localPosition); else Face(t, new Vector3(.35f, 0, -1f));
                    t.localPosition = next;
                    a.View.Pose = moving ? Pose.Walk : Pose.Idle;
                    break;
                case GuestState.ToSeat:
                    var seat = Layout.Seat(g.Seat);
                    MoveAlong(a, g.T / ShopSim.SeatTime, a.From, Layout.aisle, new Vector3(seat.x, 0, Layout.aisle.z), seat);
                    break;
                case GuestState.Waiting:
                case GuestState.Eating:
                    t.localPosition = Layout.Seat(g.Seat) + Vector3.up * .17f;
                    Face(t, new Vector3(-ShopLayout.SeatSide(g.Seat), 0, 0));
                    a.View.Pose = g.State == GuestState.Eating ? Pose.Eat : Pose.Sit;
                    if (a.Plate != null) a.Plate.transform.localScale = Vector3.one * Mathf.Lerp(1f, .72f, g.T / 3f);
                    break;
                case GuestState.Leaving:
                    if (g.GaveUp) MoveAlong(a, g.T / ShopSim.LeaveTime, a.From, Layout.door, Layout.exit);
                    else MoveAlong(a, g.T / ShopSim.LeaveTime, a.From, new Vector3(a.From.x, 0, Layout.aisle.z), Layout.aisle, Layout.door, Layout.exit);
                    break;
            }
        }

        static void Face(Transform t, Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 1e-5f) return;
            t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-12f * Time.deltaTime));
        }

        static void MoveAlong(GuestActor a, float k, params Vector3[] pts)
        {
            a.View.Pose = Pose.Walk;
            a.View.transform.localPosition = PointOn(pts, Mathf.Clamp01(k), out var dir);
            Face(a.View.transform, dir);
        }

        static Vector3 PointOn(Vector3[] p, float k, out Vector3 dir)
        {
            float len = 0;
            for (int i = 1; i < p.Length; i++) len += Vector3.Distance(p[i - 1], p[i]);
            float d = k * len;
            for (int i = 1; i < p.Length; i++)
            {
                float s = Vector3.Distance(p[i - 1], p[i]);
                if (d <= s || i == p.Length - 1)
                {
                    dir = p[i] - p[i - 1];
                    return Vector3.Lerp(p[i - 1], p[i], s < 1e-4f ? 1 : d / s);
                }
                d -= s;
            }
            dir = Vector3.zero;
            return p[p.Length - 1];
        }

        void UpdateKitchen()
        {
            bool busy = false;
            for (int i = 0; i < stoves.Count && i < sim.Stoves.Count; i++)
            {
                var slot = sim.Stoves[i];
                var menu = slot.Guest?.Menu;
                if (menu != stoveMenu[i])
                {
                    if (stoveFood[i] != null) Destroy(stoveFood[i]);
                    stoveFood[i] = menu == null ? null : Assets3D.Spawn("Food/" + menu.Id, cityRoot);
                    stoveMenu[i] = menu;
                }
                if (menu != null)
                {
                    busy = true;
                    float bounce = Mathf.Abs(Mathf.Sin(Time.time * 9f + i)) * .035f;
                    stoveFood[i].transform.localPosition = Layout.stoves[i] + Vector3.up * (1.05f + bounce);
                    stoveFood[i].transform.localScale = Vector3.one * Mathf.Lerp(.55f, 1.15f, slot.Progress);
                }
                var em = steam[i].emission;
                em.enabled = menu != null;
            }
            cook.Pose = busy ? Pose.Cook : Pose.Idle;
            Face(cook.transform, new Vector3(-.18f, 0, 1));

            for (int i = 0; i < passFood.Length; i++)
            {
                var m = i < sim.Ready.Count ? sim.Ready[i].Menu : null;
                if (m == passMenu[i]) continue;
                if (passFood[i] != null) Destroy(passFood[i]);
                passMenu[i] = m;
                passFood[i] = m == null ? null : Assets3D.Spawn("Food/" + m.Id, cityRoot);
                if (m != null) passFood[i].transform.localPosition = Layout.passes[i] + Vector3.up * Layout.counterH;
            }
        }

        void UpdateServers()
        {
            for (int i = 0; i < servers.Count && i < sim.Servers.Count; i++) UpdateServer(servers[i], sim.Servers[i], i);
        }

        void UpdateServer(ServerActor a, Server v, int index)
        {
            if (v.Carry != a.For)
            {
                if (a.Plate != null) Destroy(a.Plate);
                a.Plate = v.Carry == null ? null : Assets3D.Spawn("Food/" + v.Carry.Menu.Id, cityRoot);
                a.For = v.Carry;
            }

            Vector3 pass = Layout.passes[0] + Vector3.up * Layout.counterH;
            float k = Mathf.Clamp01(v.PhaseT), ease = k * k * (3 - 2 * k);
            Vector3 plate = Layout.Plate(v.Seat);
            if (a.View == null)
            {
                // 알바생이 없을 땐 호랑이 사장님이 접시를 휙 던져 준다
                if (a.Plate == null) return;
                float f = v.Phase == ServePhase.Go ? k : v.Phase == ServePhase.Place ? 1 : 0;
                a.Plate.transform.localPosition = Vector3.Lerp(pass, plate, f) + Vector3.up * (Mathf.Sin(f * Mathf.PI) * 1.1f);
                a.Plate.transform.localRotation = Quaternion.Euler(0, f * 360f, 0);
                return;
            }

            var st = a.View.transform;
            var path = ServePath(a.Home, v.Seat, index);
            switch (v.Phase)
            {
                case ServePhase.Pickup:     // 카운터 쪽으로 돌아 접시를 손으로 옮긴다
                    st.localPosition = Vector3.MoveTowards(st.localPosition, a.Home, Time.deltaTime * 3f);
                    Face(st, pass - a.Home);
                    a.View.Pose = Pose.Place;
                    a.Plate.transform.position = Vector3.Lerp(pass, a.View.Hand.position, ease);
                    break;
                case ServePhase.Go:
                    Walk(a.View, path, ease, Pose.Carry);
                    a.Plate.transform.position = a.View.Hand.position;
                    a.Plate.transform.rotation = st.rotation;
                    break;
                case ServePhase.Place:      // 테이블을 보고 몸을 숙이며 천천히 내려놓는다
                    st.localPosition = path[path.Length - 1];
                    Face(st, plate - st.localPosition);
                    a.View.Pose = k < .75f ? Pose.Place : Pose.Idle;
                    float down = Mathf.Clamp01(k / .7f); down = down * down * (3 - 2 * down);
                    a.Plate.transform.position = Vector3.Lerp(a.View.Hand.position, plate, down) + Vector3.up * (Mathf.Sin(down * Mathf.PI) * .1f);
                    a.Plate.transform.rotation = Quaternion.Slerp(st.rotation, Quaternion.identity, down);
                    break;
                case ServePhase.Return:
                    System.Array.Reverse(path);
                    Walk(a.View, path, ease, Pose.Walk);
                    break;
                default:
                    st.localPosition = Vector3.MoveTowards(st.localPosition, a.Home, Time.deltaTime * 3f);
                    Face(st, new Vector3(-.3f, 0, 1));
                    a.View.Pose = Pose.Idle;
                    break;
            }
        }

        /// <summary>경로를 따라 걷는다. 실제로 움직인 거리로 걸음 속도를 정해 발이 미끄러지지 않는다.</summary>
        void Walk(CharacterView view, Vector3[] path, float k, Pose pose)
        {
            var st = view.transform;
            Vector3 before = st.localPosition;
            st.localPosition = PointOn(path, k, out var dir);
            float speed = Vector3.Distance(before, st.localPosition) / Mathf.Max(.001f, Time.deltaTime);
            view.Stride = Mathf.Lerp(view.Stride, Mathf.Clamp(speed / 2.6f, .35f, 1.7f), 1f - Mathf.Exp(-10f * Time.deltaTime));
            view.Pose = pose;
            Face(st, dir);
        }

        Vector3[] ServePath(Vector3 home, int seat, int index)
        {
            // 손님이 앉은 쪽 가까이까지 가서 선다. 알바생끼리 겹치지 않게 길을 조금씩 비켜 간다
            float x = Mathf.Lerp(Layout.tables[seat / 2].x, Layout.Seat(seat).x, .3f), lane = (index - 1) * .22f;
            float z = Layout.aisle.z + (Layout.tables[seat / 2].z > Layout.aisle.z ? .22f : -.22f);
            return new[] { home, new Vector3(Layout.aisle.x + lane, 0, home.z + .9f), new Vector3(Layout.aisle.x + lane, 0, Layout.aisle.z + lane), new Vector3(x, 0, z) };
        }

        // ── 첫 바이럴 화면(릴스)용 카메라 ──────────────────
        Camera reelCam;
        RenderTexture reelTex;
        /// <summary>가게 안을 가까이서 도는 세로 영상을 실시간으로 그려 준다.</summary>
        public RenderTexture StartReel()
        {
            StopReel();
            reelTex = new RenderTexture(720, 1280, 24) { antiAliasing = 4 };
            reelCam = new GameObject("ReelCam").AddComponent<Camera>();
            reelCam.CopyFrom(Cam);
            reelCam.targetTexture = reelTex;
            reelCam.fieldOfView = 46;
            reelCam.nearClipPlane = .3f;
            reelCam.depth = Cam.depth - 1;
            UpdateReel();
            return reelTex;
        }

        public void StopReel()
        {
            if (reelCam != null) Destroy(reelCam.gameObject);
            if (reelTex != null) { reelTex.Release(); Destroy(reelTex); }
            reelCam = null; reelTex = null;
        }

        void UpdateReel()
        {
            if (reelCam == null) return;
            // 요리하는 사장님 → 음식 → 손님들을 천천히 훑는다
            float a = Mathf.Sin(Time.unscaledTime * .55f);
            Vector3 focus = Vector3.Lerp(Layout.stoves[0], Layout.tables[0], .32f) + new Vector3(-a * .7f, 1.15f, 0);
            reelCam.transform.position = focus + new Vector3(-1.2f - a * 1.5f, 1.55f, 5.0f);
            reelCam.transform.rotation = Quaternion.LookRotation(focus - reelCam.transform.position);
            reelCam.backgroundColor = Cam.backgroundColor;
        }

        // ── UI가 쓰는 좌표 ─────────────────────────────────
        public bool HeadPoint(Guest g, out Vector3 screen)
        {
            screen = default;
            if (!actors.TryGetValue(g, out var a)) return false;
            screen = Cam.WorldToScreenPoint(a.View.transform.position + Vector3.up * 1.72f);
            return screen.z > 0;
        }

        public Vector3 StovePoint(int i) => Cam.WorldToScreenPoint(Layout.stoves[i] + Vector3.up * 1.75f);

        // ── 파티클 ────────────────────────────────────────
        ParticleSystem MakeSteam(Vector3 pos)
        {
            var ps = Fx.Make("Steam", cityRoot, pos);
            var m = ps.main;
            m.startLifetime = 1.3f; m.startSpeed = .55f; m.startSize = new ParticleSystem.MinMaxCurve(.14f, .3f);
            m.startColor = new Color(1, 1, 1, .55f); m.maxParticles = 30;
            var em = ps.emission; em.rateOverTime = 9; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 9; sh.radius = .16f; sh.rotation = new Vector3(-90, 0, 0);
            Fx.FadeOut(ps);
            ps.Play();
            return ps;
        }

        ParticleSystem MakeConfetti()
        {
            var ps = Fx.Make("Confetti", transform, Layout.camTarget + new Vector3(0, 6.5f, 0));
            var m = ps.main;
            m.loop = false; m.duration = 2.2f; m.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f); m.startSpeed = .6f;
            m.startSize = new ParticleSystem.MinMaxCurve(.09f, .19f); m.gravityModifier = .16f; m.maxParticles = 260;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, .42f, .29f), 0), new GradientColorKey(new Color(1f, .78f, .24f), .35f), new GradientColorKey(new Color(.45f, .76f, .56f), .7f), new GradientColorKey(new Color(.36f, .7f, .88f), 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            m.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
            var em = ps.emission; em.rateOverTime = 90;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(11, .2f, 9);
            return ps;
        }
    }

    public static class Fx
    {
        static Material mat;
        static Material Mat
        {
            get
            {
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Sprites/Default"));
                    mat.mainTexture = KFood.UI.UITheme.CircleTexture;
                }
                return mat;
            }
        }

        public static ParticleSystem Make(string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(true);
            return ps;
        }

        public static void FadeOut(ParticleSystem ps)
        {
            var c = ps.colorOverLifetime;
            c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(0, 1) });
            c.color = g;
            var s = ps.sizeOverLifetime;
            s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, .6f, 1, 1.6f));
        }

        public static void Burst(Transform parent, Vector3 pos)
        {
            var ps = Make("Burst", parent, pos);
            var m = ps.main;
            m.loop = false; m.startLifetime = .7f; m.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f); m.startSize = new ParticleSystem.MinMaxCurve(.1f, .22f);
            m.startColor = new Color(1f, .84f, .35f); m.gravityModifier = .5f; m.stopAction = ParticleSystemStopAction.Destroy;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0, 36) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .4f;
            ps.Play();
        }
    }
}
