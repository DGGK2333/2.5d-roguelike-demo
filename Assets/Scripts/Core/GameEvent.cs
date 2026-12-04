using UnityEngine;
using System.Collections.Generic;

namespace RoguelikeGame.Core
{
    public class GameEvent
    {
        private readonly List<System.Action> listeners = new List<System.Action>();
        public void AddListener(System.Action l) { if (!listeners.Contains(l)) listeners.Add(l); }
        public void RemoveListener(System.Action l) { listeners.Remove(l); }
        public void Clear() { listeners.Clear(); }
        public void Invoke()
        {
            for (int i = listeners.Count - 1; i >= 0; i--) listeners[i]?.Invoke();
        }
    }

    public class GameEvent<T>
    {
        private readonly List<System.Action<T>> listeners = new List<System.Action<T>>();
        public void AddListener(System.Action<T> l) { if (!listeners.Contains(l)) listeners.Add(l); }
        public void RemoveListener(System.Action<T> l) { listeners.Remove(l); }
        public void Clear() { listeners.Clear(); }
        public void Invoke(T p)
        {
            for (int i = listeners.Count - 1; i >= 0; i--) listeners[i]?.Invoke(p);
        }
    }

    /// <summary>全局事件总线。UI 与系统全部通过它解耦。</summary>
    public static class EventManager
    {
        public static readonly GameEvent<float> OnPlayerHealthChanged = new GameEvent<float>();
        public static readonly GameEvent OnPlayerDied = new GameEvent();
        public static readonly GameEvent<int> OnCoinsChanged = new GameEvent<int>();
        public static readonly GameEvent OnPlayerDamaged = new GameEvent();

        public static readonly GameEvent<GameObject> OnEnemySpawned = new GameEvent<GameObject>();
        public static readonly GameEvent<GameObject> OnEnemyDied = new GameEvent<GameObject>();

        public static readonly GameEvent OnRoomCleared = new GameEvent();
        public static readonly GameEvent<string> OnRoomEntered = new GameEvent<string>();

        public static readonly GameEvent<ItemData> OnItemPickedUp = new GameEvent<ItemData>();

        public static readonly GameEvent OnGamePaused = new GameEvent();
        public static readonly GameEvent OnGameResumed = new GameEvent();
        public static readonly GameEvent OnRunStarted = new GameEvent();
        public static readonly GameEvent OnRunVictory = new GameEvent();

        public static void ClearAll()
        {
            OnPlayerHealthChanged.Clear();
            OnPlayerDied.Clear();
            OnCoinsChanged.Clear();
            OnPlayerDamaged.Clear();
            OnEnemySpawned.Clear();
            OnEnemyDied.Clear();
            OnRoomCleared.Clear();
            OnRoomEntered.Clear();
            OnItemPickedUp.Clear();
            OnGamePaused.Clear();
            OnGameResumed.Clear();
            OnRunStarted.Clear();
            OnRunVictory.Clear();
        }
    }
}
