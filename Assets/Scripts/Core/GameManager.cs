using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoguelikeGame.Core
{
    public enum GameState { Menu, Playing, Paused, Dead, Victory }

    /// <summary>
    /// 游戏总控。持有单局数据、状态机、层数推进与通关/结算。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public RunStats Stats { get; private set; } = new RunStats();
        public GameState State { get; private set; } = GameState.Menu;
        public GameBootstrap Bootstrap { get; set; }

        [Header("通关配置")]
        [Tooltip("第几层是最终层。打完该层 Boss 即通关；0 表示无限层")]
        public int maxFloors = 6;

        [Header("调试")]
        public bool godMode;
        public bool showDebugInfo;

        public bool IsPlaying => State == GameState.Playing;
        public bool IsPaused => State == GameState.Paused;
        public bool IsFinished => State == GameState.Dead || State == GameState.Victory;
        public bool IsFinalFloor => maxFloors > 0 && Stats.Floor >= maxFloors;

        /// <summary>本局结算获得的魂晶（死亡或通关时写入）。</summary>
        public int LastShardReward { get; private set; }
        /// <summary>通关额外奖励。</summary>
        public int LastVictoryBonus { get; private set; }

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
            // 设置面板与图鉴自己也吃 Esc，这里让一下，否则关它们会顺带把关掉的暂停一起做掉
            if (GameInput.PausePressed && (State == GameState.Playing || State == GameState.Paused)
                && FindObjectOfType<SettingsPanel>() == null && FindObjectOfType<ItemCodex>() == null)
            {
                TogglePause();
            }

            if (State == GameState.Playing) Stats.RunTime += Time.deltaTime;
        }

        private void OnDestroy()
        {
            // 不清的话，重载场景后新实例的 Awake 会把一个"还指向已销毁对象"的静态实例当占用者，
            // 新实例直接 Destroy 自己，GameManager.Instance 就永远是空的。
            if (Instance == this) Instance = null;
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
            Music.SetPaused(true);

            // 暂停时也落一个检查点：这是玩家最可能直接关掉游戏的位置
            RunSave.Save();
        }

        public void Resume()
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
            EventManager.OnGameResumed.Invoke();
            Music.SetPaused(false);
        }

        public void StartRun(bool rebuildFloor = true)
        {
            // 单局数据已由 GameBootstrap.BeginRun 准备（含角色与升级），这里只切状态
            State = GameState.Playing;
            Time.timeScale = 1f;
            Music.SetMood(MusicMood.Explore);
            EventManager.OnRunStarted.Invoke();
            if (rebuildFloor) Bootstrap?.BuildFloor(1);
        }

        public void OnBossDefeated()
        {
            if (State != GameState.Playing) return;

            if (IsFinalFloor)
            {
                Victory();
                return;
            }

            int next = Stats.Floor + 1;
            Toast.Show($"Boss 已击败！2 秒后前往第 {next} / {maxFloors} 层", new Color(0.6f, 1f, 0.6f));
            Invoke(nameof(GoNextFloor), 2f);
        }

        private void GoNextFloor()
        {
            Stats.Floor++;
            Bootstrap?.BuildFloor(Stats.Floor);
        }

        /// <summary>通关：结算奖励、记录存档、冻结战场并交给 HUD 展示。</summary>
        private void Victory()
        {
            if (State == GameState.Victory) return;

            State = GameState.Victory;
            Time.timeScale = 0f;

            LastShardReward = MetaProgress.SettleRun(Stats);
            LastVictoryBonus = 40 + Stats.Floor * 10;
            if (LastVictoryBonus > 0) MetaProgress.AddShards(LastVictoryBonus);
            MetaProgress.RecordVictory();

            Music.SetMood(MusicMood.Victory);
            Sfx.Play(SfxType.Clear, 0.9f);
            RunSave.Clear();

            EventManager.OnRunVictory.Invoke();
        }

        public void GameOver()
        {
            if (State == GameState.Dead) return;
            State = GameState.Dead;
            Time.timeScale = 1f;
            Music.SetMood(MusicMood.Death);
            LastShardReward = MetaProgress.SettleRun(Stats);
            RunSave.Clear();
            EventManager.OnPlayerDied.Invoke();
        }

        /// <summary>重开：回到准备界面重新开一局（旧检查点作废）。</summary>
        public void RestartRun()
        {
            RunSave.Clear();
            ReloadScene();
        }

        /// <summary>回主菜单：本局算作放弃，存档一并清掉。</summary>
        public void ReturnToMenu()
        {
            RunSave.Clear();
            ReloadScene();
        }

        private void ReloadScene()
        {
            Time.timeScale = 1f;
            Music.Reset();
            ScreenFade.Transition(() =>
            {
                if (Bootstrap != null) Destroy(Bootstrap.gameObject);
                Instance = null;
                Destroy(gameObject);
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }, 0.12f, 0.22f);
        }
    }
}
