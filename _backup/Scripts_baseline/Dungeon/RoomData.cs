using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 房间数据 - ScriptableObject
    /// </summary>
    [CreateAssetMenu(fileName = "RoomData", menuName = "Roguelike/Room Data")]
    public class RoomData : ScriptableObject
    {
        [Header("房间基本信息")]
        public string roomName = "普通房间";
        public RoomType roomType = RoomType.Normal;
        public Vector2Int roomSize = new Vector2Int(20, 20);

        [Header("敌人配置")]
        public EnemySpawnConfig[] enemySpawns;
        public int minEnemies = 3;
        public int maxEnemies = 8;

        [Header("道具配置")]
        public bool canDropItems = true;
        public float itemDropChance = 0.3f;

        [Header("房间模板")]
        public GameObject roomPrefab;
    }

    public enum RoomType
    {
        Normal,
        Treasure,
        Shop,
        Boss,
        Start,
        Trap,
        Altar,
        Curse,
        Gamble,
        Trial
    }

    [System.Serializable]
    public class EnemySpawnConfig
    {
        public EnemyData enemyData;
        public int weight = 1;
    }
}
