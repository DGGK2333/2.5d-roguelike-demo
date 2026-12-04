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

            var gm = new GameObject("GameManager").AddComponent<GameManager>();
            gm.Bootstrap = this;
            gm.maxFloors = maxFloors;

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

            if (AutoTour.Enabled)
            {
                AutoTour.Attach(this, transform);
            }
            else
            {
                MetaMenu.Show(transform, BeginRun);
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

            dungeon.Build(floor);
            GameManager.Instance.Stats.Floor = floor;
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
        }
    }
}
