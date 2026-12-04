using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 游戏入口：从空场景一键构建全部对象（相机、玩家、地牢、UI）。
    /// 整个 Demo 只需要这一个组件挂在场景里。
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("配置")]
        public int seed = 0;
        public bool randomSeed = true;
        public float cameraSize = 11f;
        [Tooltip("最终层数，打完该层 Boss 通关；0 = 无限")]
        public int maxFloors = 6;

        private PlayerStats playerStats;
        private PlayerInventory inventory;
        private DungeonManager dungeon;
        private Camera gameCamera;

        private void Awake()
        {
            if (randomSeed) seed = Random.Range(1, 999999);

            EventManager.ClearAll();
            ChallengeHud.Hide();
            GameAudioSettings.Apply();
            Sfx.Init();
            ScreenFade.Ensure();

            // 场景重载时 GameManager 常驻（DontDestroyOnLoad），新实例会自杀；
            // 所以这里优先复用已有实例并重新绑定，否则 Bootstrap 会指向已销毁的旧对象。
            if (GameManager.Instance != null)
            {
                GameManager.Instance.Bootstrap = this;
                GameManager.Instance.maxFloors = maxFloors;
            }
            else
            {
                var gm = new GameObject("GameManager").AddComponent<GameManager>();
                gm.Bootstrap = this;
                gm.maxFloors = maxFloors;
            }

            var debug = new GameObject("DebugPanel").AddComponent<DebugPanel>();
            debug.transform.SetParent(transform, false);

            CreateCamera();
            CreatePlayer();
            CreateDungeon();
            CreateUI();

            new GameObject("CurseSystem").AddComponent<CurseSystem>();
        }

        private void Start()
        {
            // 准备界面背后先摊一层地牢，别让人对着纯黑
            BuildFloor(1);

            MusicProbe.Run(transform);
            Music.SetMood(MusicMood.Menu);

            // 准备界面里把战斗曲先合成好，别等第一次进 Boss 房才在主线程现算
            StartCoroutine(WarmMusic());

            if (AutoTour.Enabled)
            {
                AutoTour.Attach(this, transform);
            }
            else
            {
                MetaMenu.Show(transform, BeginRun, ResumeFromSave);
            }
        }

        /// <summary>局外菜单确认后：套用角色、永久升级并开始一局。</summary>
        public void BeginRun()
        {
            if (runStarted) return;
            runStarted = true;

            foreach (var menu in Object.FindObjectsOfType<MetaMenu>()) Destroy(menu.gameObject);

            GameManager.Instance.Stats.Reset();

            var character = CharacterDatabase.Get(MetaProgress.SelectedCharacter);
            playerStats.ApplyCharacter(character);

            if (!string.IsNullOrEmpty(character.startingItemName))
            {
                var item = GameDatabase.FindItemByName(character.startingItemName);
                if (item != null) inventory.AddItem(item);
            }

            // 角色专属主动：先塞进实例字段，再走 AddItem，保证进的是主动槽而不是别的分支
            if (!string.IsNullOrEmpty(character.startingActiveName))
            {
                var active = GameDatabase.FindItemByName(character.startingActiveName);
                if (active != null) inventory.AddItem(active);
            }

            MetaProgress.ApplyTo(playerStats);

            var perks = playerStats.gameObject.AddComponent<CharacterPerks>();
            perks.Configure(character);

            var body = playerStats.GetComponent<Rigidbody>();
            if (body != null) body.useGravity = true;

            // 背景层已建好第 1 层，直接开局，避免重复重建
            GameManager.Instance.StartRun(rebuildFloor: false);

            Toast.Show($"第 1 / {maxFloors} 层　找到 Boss 房 → 击败首领", new Color(0.8f, 0.92f, 1f));
        }

        private bool runStarted;
        private RunSaveData pendingRestore;

        /// <summary>
        /// 从检查点续玩：局外升级与角色照常套用，随后用存档快照整体覆盖当前值，
        /// 再重建该层并回填房间标志位。
        /// </summary>
        public void ResumeFromSave()
        {
            var data = RunSave.Pending;
            if (data == null)
            {
                Toast.Show("没有可续玩的进度", new Color(1f, 0.6f, 0.5f));
                return;
            }

            if (runStarted) return;
            runStarted = true;
            pendingRestore = data;

            foreach (var menu in Object.FindObjectsOfType<MetaMenu>()) Destroy(menu.gameObject);

            GameManager.Instance.Stats.Reset();

            var character = CharacterDatabase.Get(data.characterId);
            playerStats.ApplyCharacter(character);
            MetaProgress.ApplyTo(playerStats);

            var perks = playerStats.gameObject.AddComponent<CharacterPerks>();
            perks.Configure(character);

            var body = playerStats.GetComponent<Rigidbody>();
            if (body != null) body.useGravity = true;

            GameManager.Instance.Stats.Restore(data.floor, data.coins, data.kills,
                data.roomsCleared, data.roomsDiscovered, data.runTime, data.luck);

            // 关键：房间图由 seed 决定，不把种子改回去就是在另一张图上回填标志位。
            // DungeonManager 每层用 nextSeed + floor*7919 派生子种子，这里换回存档的根种子。
            seed = data.seed;
            randomSeed = false;
            dungeon?.Initialize(playerStats.transform, data.seed);

            // 背包与属性：先按名字重建背包（会被 ApplyPassive 改属性），再整体覆盖快照
            inventory.RestoreItems(data.passives, data.actives, data.cooldowns);
            playerStats.ApplySnapshot(data.currentHealth, data.maxHealth, data.moveSpeed, data.damage,
                data.fireRate, data.bulletSpeed, data.attackRange, data.pierce,
                data.damageMultiplier, data.fireRateMultiplier, data.incomingMultiplier,
                data.buffDamage, data.buffFireRate, data.buffIncoming, data.buffMove);

            CurseSystem.Instance?.Restore(
                data.curseType >= 0 ? (CurseType)data.curseType : (CurseType?)null, data.curseRooms);

            GameManager.Instance.StartRun(rebuildFloor: false);
            BuildFloor(data.floor);

            Toast.Show($"已续玩：第 {data.floor} 层（含背包与房间进度）", new Color(0.75f, 0.95f, 1f));
        }

        /// <summary>层重建完成后回填存档里的房间状态。</summary>
        private void RestorePendingFloorState()
        {
            if (pendingRestore == null) return;

            var data = pendingRestore;
            pendingRestore = null;

            var dungeon = DungeonManager.Instance;
            if (dungeon == null) return;

            var cleared = ToSet(data.clearedX, data.clearedY);
            var visited = ToSet(data.visitedX, data.visitedY);

            foreach (var kv in dungeon.Rooms)
            {
                bool isCleared = cleared.Contains(kv.Key);
                bool isVisited = visited.Contains(kv.Key);
                if (isCleared || isVisited) kv.Value.RestoreFlags(isCleared, isVisited);
            }

            // 玩家放到存档所在房间的中心（存档只记房间，不记层内精确坐标：
            // 精确坐标可能落在重建后已变化的摆设上，直接落中心更稳）
            if (data.hasCurrent) dungeon.TeleportTo(new Vector2Int(data.currentX, data.currentY));

            MinimapUI.Instance?.Refresh();
        }

        private static System.Collections.Generic.HashSet<Vector2Int> ToSet(int[] xs, int[] ys)
        {
            var set = new System.Collections.Generic.HashSet<Vector2Int>();
            if (xs == null || ys == null) return set;
            int count = Mathf.Min(xs.Length, ys.Length);
            for (int i = 0; i < count; i++) set.Add(new Vector2Int(xs[i], ys[i]));
            return set;
        }

        /// <summary>一帧合成一首，摊开首次合成的开销（准备界面看不出掉帧）。</summary>
        private System.Collections.IEnumerator WarmMusic()
        {
            yield return null;
            Music.Warm(MusicMood.Explore);
            yield return null;
            Music.Warm(MusicMood.Boss);
        }

        private void CreateCamera()
        {
            var existing = Camera.main;
            if (existing != null)
            {
                gameCamera = existing;
            }
            else
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                gameCamera = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            gameCamera.orthographic = true;
            gameCamera.orthographicSize = cameraSize;
            gameCamera.transform.rotation = Quaternion.Euler(58f, 0f, 0f);
            gameCamera.backgroundColor = new Color(0.05f, 0.05f, 0.07f);
            gameCamera.clearFlags = CameraClearFlags.SolidColor;

            if (gameCamera.GetComponent<CameraFollower>() == null)
                gameCamera.gameObject.AddComponent<CameraFollower>();

            // 主光源
            if (Object.FindObjectOfType<Light>() == null)
            {
                var lightGo = new GameObject("Directional Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1f, 0.96f, 0.9f);
                light.intensity = 1.35f;
                lightGo.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.54f, 0.62f);
        }

        private void CreatePlayer()
        {
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.tag = "Player";
            player.transform.position = Vector3.zero;
            player.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            VisualFactory.SetColor(player, new Color(0.35f, 0.65f, 0.95f));

            // 有正式模型就用模型，胶囊体只留碰撞（模型正面朝 +Z，与角色前向一致）
            var playerModel = ArtLibrary.Spawn(ArtLibrary.Category.Player, "Player",
                player.transform, 1.7f, Vector3.zero, 0f, "PlayerModel");

            if (playerModel != null)
            {
                var capsuleRenderer = player.GetComponent<Renderer>();
                if (capsuleRenderer != null) capsuleRenderer.enabled = false;
            }
            else
            {
                // 占位朝向指示
                var nose = VisualFactory.CreatePrimitive(PrimitiveType.Cube, new Color(0.95f, 0.95f, 0.6f),
                    player.transform, new Vector3(0f, 0.2f, 0.65f), new Vector3(0.3f, 0.2f, 0.4f));
                nose.name = "Nose";
                Object.Destroy(nose.GetComponent<Collider>());
            }

            var rb = player.AddComponent<Rigidbody>();
            rb.freezeRotation = true;
            rb.mass = 1f;
            rb.drag = 0f;
            rb.useGravity = false;      // 准备界面还没地板，先关重力，开局再打开
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var statsData = ScriptableObject.CreateInstance<PlayerStatsData>();
            statsData.maxHealth = 100f;
            statsData.moveSpeed = 6.5f;
            statsData.damage = 10f;
            statsData.fireRate = 0.3f;
            statsData.bulletSpeed = 20f;
            statsData.attackRange = 20f;
            statsData.pierce = 0;
            statsData.invulnDuration = 0.85f;

            playerStats = player.AddComponent<PlayerStats>();
            playerStats.SetBaseStats(statsData);

            player.AddComponent<PlayerController>();

            var combat = player.AddComponent<PlayerCombat>();
            combat.Configure(CreateBulletPrefab(), player.transform);

            // 先挂 TempBuffs，再挂 PlayerInventory：否则后者的 Awake 取不到增益组件
            player.AddComponent<TempBuffs>();
            inventory = player.AddComponent<PlayerInventory>();

            // 脚下投影，暗背景下也能看清站位
            VisualFactory.CreateBlobShadow(player.transform, 0.55f, -0.78f);

            // 小范围点光，让玩家在暗色场景中可辨
            var glow = new GameObject("PlayerGlow");
            glow.transform.SetParent(player.transform, false);
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 7f;
            light.intensity = 1.4f;
            light.color = new Color(0.6f, 0.8f, 1f);

            gameCamera.GetComponent<CameraFollower>()?.SetTarget(player.transform);
        }

        private GameObject CreateBulletPrefab()
        {
            var bullet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bullet.name = "Bullet";
            bullet.transform.localScale = Vector3.one * 0.28f;
            VisualFactory.SetColor(bullet, new Color(0.55f, 0.92f, 1f));

            // 有正式子弹模型就换掉球体外观
            var bulletModel = ArtLibrary.Spawn(ArtLibrary.Category.Projectiles, "Bullet",
                bullet.transform, 0.3f, Vector3.zero, 180f, "BulletModel");
            if (bulletModel != null)
            {
                var r = bullet.GetComponent<Renderer>();
                if (r != null) r.enabled = false;
            }

            var col = bullet.GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.4f;

            var rb = bullet.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;           // 位置由 Bullet.Update 直接推进
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            bullet.AddComponent<Bullet>();
            bullet.SetActive(false);
            return bullet;
        }

        private void CreateDungeon()
        {
            var go = new GameObject("DungeonManager");
            dungeon = go.AddComponent<DungeonManager>();
            dungeon.Initialize(playerStats.transform, seed);
        }

        private void CreateUI()
        {
            var uiRoot = new GameObject("UI");
            HUD.Create(uiRoot.transform, playerStats, inventory);

            var minimap = MinimapUI.Create(uiRoot.transform);
            minimap.Refresh();
        }

        /// <summary>由 GameManager 调用：重建某一层。</summary>
        public void BuildFloor(int floor)
        {
            ScreenFade.Transition(() => RebuildFloor(floor), 0.14f, 0.26f);
        }

        private void RebuildFloor(int floor)
        {
            dungeon.Clear();

            foreach (var drop in Object.FindObjectsOfType<ItemPickup>()) Destroy(drop.gameObject);
            foreach (var coin in Object.FindObjectsOfType<CoinPickup>()) Destroy(coin.gameObject);
            // 上一层留下的飞行物、跳字、无主基座一并清掉，避免追到新层
            foreach (var shot in Object.FindObjectsOfType<EnemyProjectile>()) Destroy(shot.gameObject);
            foreach (var number in Object.FindObjectsOfType<DamageNumber>()) Destroy(number.gameObject);
            foreach (var pedestal in Object.FindObjectsOfType<ItemPedestal>()) Destroy(pedestal.gameObject);

            // 先落定层数再建：房间刷怪与 Boss 数值都读 Stats.Floor，
            // 之前放在 Build 之后会让新层按上一层结算（调试跳层时最明显）。
            GameManager.Instance.Stats.Floor = floor;
            dungeon.Build(floor);

            // 续玩：先把存档里的房间标志位补回去，再刷小地图
            RestorePendingFloorState();

            MinimapUI.Instance?.Refresh();

            string theme = FloorTheme.For(floor).label;
            if (GameManager.Instance.IsFinalFloor)
            {
                Toast.Show($"第 {floor} / {maxFloors} 层 · {theme}　最终层：终焉守卫在等你",
                    new Color(1f, 0.55f, 0.45f));
            }
            else
            {
                Toast.Show($"第 {floor} / {maxFloors} 层 · {theme}", new Color(0.72f, 0.86f, 1f));
            }

            // 新层落地即写检查点：中途关掉游戏也不会把整局扔掉
            if (runStarted && GameManager.Instance.State == GameState.Playing) RunSave.Save();
        }
    }
}
