using KFood.Data;
using KFood.UI;
using KFood.View;
using UnityEngine;

namespace KFood.Core
{
    /// <summary>씬 세팅 없이 Play만 누르면 게임이 만들어지는 진입점.</summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            GameData.Load();
            new GameObject("KFood").AddComponent<Game>();
        }
    }

    /// <summary>상태·시뮬·화면을 묶어 매 프레임 굴린다.</summary>
    public class Game : MonoBehaviour
    {
        public GameState State { get; private set; }
        public ShopSim Sim { get; private set; }
        float saveTimer;

        void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;           // 브라우저가 화면 주사율에 맞춰 준다
#else
            Application.targetFrameRate = 60;
#endif
            Application.runInBackground = true;

            State = new GameState();
            var data = SaveSystem.Load();
            if (data != null) State.LoadFrom(data); else State.NewGame();
            Sim = new ShopSim(State);
            State.CityChanged += c => Sim.ResetShop();

            // 자리를 비운 동안의 수익은 lastSeen을 덮어쓰기 전에 계산해 둔다
            double offline = State.OfflineIncome(out double away);
            State.Save.lastSeen = State.Clock();

            Sfx.Create(transform, State);
            var world = new GameObject("World").AddComponent<WorldView>();
            world.transform.SetParent(transform, false);
            world.Init(State, Sim);

            var ui = new GameObject("UI").AddComponent<GameUI>();
            ui.transform.SetParent(transform, false);
            ui.Init(State, Sim, world, offline, away);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            State.Tick(dt);
            Sim.Tick(dt);
            saveTimer += Time.unscaledDeltaTime;
            if (saveTimer > 5f) SaveNow();
        }

        void SaveNow()
        {
            saveTimer = 0;
            State.Save.lastSeen = State.Clock();
            SaveSystem.Write(State.Save);
        }

        void OnApplicationPause(bool paused) { if (paused && State != null) SaveNow(); }
        void OnApplicationQuit() => SaveNow();
    }
}
