using KFood.Data;
using KFood.View;
using UnityEngine;

namespace KFood.Core
{
    /// <summary>씬 세팅 없이 Play만 누르면 게임이 만들어지도록 하는 진입점.</summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            GameData.Load();

            var state = new GameState();
            state.Init();

            var go = new GameObject("KFood");

            var loop = go.AddComponent<RestaurantLoop>();
            loop.Init(state);

            var research = go.AddComponent<ResearchManager>();
            research.Init(state);

            var ui = go.AddComponent<DebugUI>();
            ui.Init(state, loop, research);

            var cardPopup = go.AddComponent<MenuCardPopupUI>();
            cardPopup.Init(state);
        }
    }
}
