using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 诅咒房：两件高价值道具，每件都附带一条持续若干房间的诅咒。
    /// 拿走全部道具才算清房。
    /// </summary>
    public static class CurseRoom
    {
        public static void Build(DungeonRoom room)
        {
            Vector3 center = room.Center;
            Vector3 left = center + new Vector3(-3.2f, 0f, 0f);
            Vector3 right = center + new Vector3(3.2f, 0f, 0f);

            SpawnCursed(room, left, CurseType.Weakness);
            SpawnCursed(room, right, Random.value < 0.5f ? CurseType.Frenzy : CurseType.Poverty);

            // 房间中央的意识提示（纯视觉）
            var pillar = VisualFactory.CreatePrimitive(PrimitiveType.Cube,
                new Color(0.42f, 0.18f, 0.5f), room.transform,
                center - room.Center + new Vector3(0f, 0.1f, 0f), new Vector3(1.2f, 0.1f, 1.2f));
            pillar.name = "CurseRune";
            Object.Destroy(pillar.GetComponent<Collider>());
        }

        private static void SpawnCursed(DungeonRoom room, Vector3 pos, CurseType curse)
        {
            var item = GameDatabase.RollItemAtLeast(ItemRarity.Uncommon);
            var pedestal = ItemPedestal.Create(pos, room.transform, false, 0, item);
            pedestal.CurseToApply = curse;
            room.RegisterPedestal(pedestal);
        }
    }
}
