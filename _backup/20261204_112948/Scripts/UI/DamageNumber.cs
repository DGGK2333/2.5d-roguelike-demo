using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>飘字伤害数字（使用 TextMesh，3D 世界空间）。</summary>
    public class DamageNumber : MonoBehaviour
    {
        private TextMesh label;
        private float life = 0.75f;
        private Vector3 velocity;
        private Color baseColor;

        public static void Spawn(Vector3 worldPos, float amount, bool critical)
        {
            var go = new GameObject("DamageNumber");
            go.transform.position = worldPos + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f);

            var tm = go.AddComponent<TextMesh>();
            tm.font = UIFactory.Font;
            tm.fontSize = critical ? 72 : 52;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.text = critical ? $"{Mathf.RoundToInt(amount)}!" : Mathf.RoundToInt(amount).ToString();

            var color = critical ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.95f, 0.9f);
            tm.color = color;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && tm.font != null) mr.sharedMaterial = tm.font.material;

            var dn = go.AddComponent<DamageNumber>();
            dn.label = tm;
            dn.baseColor = color;
            dn.velocity = new Vector3(Random.Range(-0.6f, 0.6f), 2.6f, Random.Range(-0.6f, 0.6f));
        }

        private void Update()
        {
            life -= Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            velocity.y -= 6f * Time.deltaTime;

            if (label != null)
            {
                var c = baseColor;
                c.a = Mathf.Clamp01(life / 0.5f);
                label.color = c;
            }

            // 始终面向相机
            var cam = Camera.main;
            if (cam != null)
            {
                transform.rotation = cam.transform.rotation;
            }

            if (life <= 0f) Destroy(gameObject);
        }
    }
}
