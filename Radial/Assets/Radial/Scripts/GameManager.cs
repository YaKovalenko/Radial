using System;
using System.Collections.Generic;
using UnityEngine;

namespace Radial
{
    public enum GameState { Playing, Won, Lost }

    /// <summary>Owns the attempt lifecycle: win, lose and in-place Retry (no scene reload).</summary>
    [DefaultExecutionOrder(-50)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Playing;
        public int Attempt { get; private set; } = 1;
        public event Action<GameState> StateChanged;

        readonly List<IResettable> _resettables = new List<IResettable>();

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Start() => CollectResettables();

        public void CollectResettables()
        {
            _resettables.Clear();
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (mb is IResettable r) _resettables.Add(r);
            // the camera follows the restored balloon, and the hole is placed relative to the restored camera
            _resettables.Sort((a, b) => ResetOrder(a).CompareTo(ResetOrder(b)));
        }

        static int ResetOrder(IResettable r) => r is CameraFollow ? 1 : r is Vortex ? 2 : 0;

        public void Lose() => Finish(GameState.Lost);
        public void Win() => Finish(GameState.Won);

        void Finish(GameState result)
        {
            if (State != GameState.Playing) return;
            State = result;
            Time.timeScale = 0f; // freeze the world under the result panel
            StateChanged?.Invoke(State);
        }

        public void Retry()
        {
            foreach (var r in _resettables) r.ResetState();
            Physics.SyncTransforms();
            Time.timeScale = 1f;
            State = GameState.Playing;
            Attempt++;
            StateChanged?.Invoke(State);
        }
    }
}
