using UnityEngine;

namespace RoguelikeGame.Core
{
    public enum GameState { Menu, Playing, Paused, Dead, Victory }

    /// <summary>
    /// 游戏总控。持有单局数据、状态机、层数推进。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public RunStats Stats { get; private set; } = new RunStats();
        public GameState State { get; private set; } = GameState.Menu;
        public GameBootstrap Bootstrap { get; set; }

        [Header("调试")]
        public bool godMode;
        public bool showDebugInfo;

        public bool IsPlaying => State == GameState.Playing;
        public bool IsPaused => State == GameState.Paused;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && (State == GameState.Playing || State == GameState.Paused))
            {
                TogglePause();
            }

            if (State == GameState.Playing) Stats.RunTime += Time.deltaTime;
        }

        public void TogglePause()
        {
            if (State == GameState.Paused) Resume();
            else if (State == GameState.Playing) Pause();
        }

        public void Pause()
        {
            State = GameState.Paused;
            Time.timeScale = 0f;
            EventManager.OnGamePaused.Invoke();
        }

        public void Resume()
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
            EventManager.OnGameResumed.Invoke();
        }

        public void StartRun(bool rebuildFloor = true)
        {
            // 单局数据已由 GameBootstrap.BeginRun 准备（含角色与升级），这里只切状态
            State = GameState.Playing;
            Time.timeScale = 1f;
            EventManager.OnRunStarted.Invoke();
            if (rebuildFloor) Bootstrap?.BuildFloor(1);
        }

        public void OnBossDefeated()
        {
            if (State != GameState.Playing) return;
            Toast.Show("Boss 已击败！2 秒后前往下一层", new Color(0.6f, 1f, 0.6f));
            Invoke(nameof(GoNextFloor), 2f);
        }

        private void GoNextFloor()
        {
            Stats.Floor++;
            Bootstrap?.BuildFloor(Stats.Floor);
            Toast.Show($"第 {Stats.Floor} 层", new Color(1f, 0.9f, 0.5f));
        }

        public void GameOver()
        {
            if (State == GameState.Dead) return;
            State = GameState.Dead;
            Time.timeScale = 1f;
            LastShardReward = MetaProgress.SettleRun(Stats);
            EventManager.OnPlayerDied.Invoke();
        }

        /// <summary>本局结算获得的魂晶。</summary>
        public int LastShardReward { get; private set; }

        public void RestartRun()
        {
            if (Bootstrap == null) return;
            Destroy(Bootstrap.gameObject);
            Instance = null;
            Destroy(gameObject);
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }
}
