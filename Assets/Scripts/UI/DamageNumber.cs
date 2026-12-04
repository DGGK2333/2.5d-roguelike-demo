using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>飘字伤害数字（使用 TextMesh，3D 世界空间）。池化复用，连打时不再每次新建对象。</summary>
    public class DamageNumber : MonoBehaviour
    {
        private const int PoolSize = 40;

        private static readonly List<DamageNumber> pool = new List<DamageNumber>(PoolSize);
        private static Transform poolRoot;
        private static int cursor;
        private static Camera cachedCamera;

        private TextMesh label;
        private float life;
        private Vector3 velocity;
        private Color baseColor;

        public static void Spawn(Vector3 worldPos, float amount, bool critical)
        {
            if (!GameSettings.DamageNumbers) return;

            var dn = Take();
            if (dn == null) return;

            dn.transform.position = worldPos + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f);
            dn.transform.rotation = CurrentCamera() != null ? CurrentCamera().transform.rotation : Quaternion.identity;

            dn.label.fontSize = critical ? 72 : 52;
            dn.label.text = critical
                ? $"{Mathf.RoundToInt(amount)}!"
                : Mathf.RoundToInt(amount).ToString();

            var color = critical ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.95f, 0.9f);
            dn.label.color = color;
            dn.baseColor = color;
            dn.velocity = new Vector3(Random.Range(-0.6f, 0.6f), 2.6f, Random.Range(-0.6f, 0.6f));
            dn.life = 0.75f;

            dn.gameObject.SetActive(true);
            dn.enabled = true;
        }

        private static Camera CurrentCamera()
        {
            if (cachedCamera != null) return cachedCamera;
            cachedCamera = Camera.main;
            return cachedCamera;
        }

        private static DamageNumber Take()
        {
            EnsureRoot();

            for (int i = pool.Count - 1; i >= 0; i--) if (pool[i] == null) pool.RemoveAt(i);

            DamageNumber picked;
            if (pool.Count < PoolSize)
            {
                picked = Create();
                if (picked == null) return null;
                pool.Add(picked);
            }
            else
            {
                picked = pool[cursor];
                cursor = (cursor + 1) % pool.Count;
            }
            return picked;
        }

        private static void EnsureRoot()
        {
            if (poolRoot != null) return;
            poolRoot = new GameObject("~DamageNumbers").transform;
            Object.DontDestroyOnLoad(poolRoot.gameObject);
        }

        private static DamageNumber Create()
        {
            var go = new GameObject("DamageNumber");
            go.transform.SetParent(poolRoot, false);

            var tm = go.AddComponent<TextMesh>();
            tm.font = UIFactory.Font;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = tm.font != null ? tm.font.material : mr.sharedMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            var dn = go.AddComponent<DamageNumber>();
            dn.label = tm;
            go.SetActive(false);
            return dn;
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
            var cam = CurrentCamera();
            if (cam != null) transform.rotation = cam.transform.rotation;

            if (life > 0f) return;

            enabled = false;
            gameObject.SetActive(false);
        }
    }
}
