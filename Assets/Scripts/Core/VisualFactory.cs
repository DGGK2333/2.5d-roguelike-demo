using System.Collections.Generic;
using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 运行时视觉工厂：统一的材质与占位几何体创建，全部美术走这里以便日后整体替换。
    /// </summary>
    public static class VisualFactory
    {
        private static Shader cachedShader;

        // 颜色 → 材质缓存。原先每个 CreatePrimitive 都 new 一个 Standard 材质，
        // 一间房几十个几何体、一层十几间房，材质总数很快破千；材质不同就无法合批，
        // PerfProbe 的 materials_delta=168/8s 就是这条路径在漏。
        // 颜色按 1/64 量化后查表，视觉上分辨不出差别，但材质数被压到几十。
        private static readonly Dictionary<int, Material> materialCache = new Dictionary<int, Material>();
        private const float ColorQuantize = 64f;

        private static int MaterialKey(Color color, float smoothness)
        {
            int r = Mathf.RoundToInt(Mathf.Clamp01(color.r) * ColorQuantize);
            int g = Mathf.RoundToInt(Mathf.Clamp01(color.g) * ColorQuantize);
            int b = Mathf.RoundToInt(Mathf.Clamp01(color.b) * ColorQuantize);
            int a = Mathf.RoundToInt(Mathf.Clamp01(color.a) * ColorQuantize);
            int s = Mathf.RoundToInt(Mathf.Clamp01(smoothness) * 16f);
            return (((((r * 65 + g) * 65 + b) * 65 + a) * 17) + s);
        }

        /// <summary>共享材质（同色同光泽返回同一份），调用方只能读，要改色走 SetColor / Tint。</summary>
        public static Material CreateMaterial(Color color, float smoothness = 0.15f)
        {
            int key = MaterialKey(color, smoothness);

            if (materialCache.TryGetValue(key, out var cached) && cached != null) return cached;

            var mat = new Material(LitShader);
            mat.color = color;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;
            materialCache[key] = mat;
            return mat;
        }

        /// <summary>换场景/重开一局时清缓存（材质本身随场景卸载，这里只丢掉失效引用）。</summary>
        public static void ClearMaterialCache()
        {
            materialCache.Clear();
        }

        private static Shader LitShader
        {
            get
            {
                if (cachedShader != null) return cachedShader;
                cachedShader = Shader.Find("Standard");
                if (cachedShader == null) cachedShader = Shader.Find("Universal Render Pipeline/Lit");
                if (cachedShader == null) cachedShader = Shader.Find("Sprites/Default");
                return cachedShader;
            }
        }

        public static GameObject CreatePrimitive(PrimitiveType type, Color color, Transform parent,
            Vector3 localPos, Vector3 localScale)
        {
            var go = GameObject.CreatePrimitive(type);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;

            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                var mat = CreateMaterial(color);
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            return go;
        }

        private static MaterialPropertyBlock block;
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>
        /// 改自身渲染体颜色。走 MaterialPropertyBlock，不再每次新建材质
        /// （子弹变色、地刺每帧变色这类高频调用原先会持续泄漏材质）。
        /// </summary>
        public static void SetColor(GameObject go, Color color)
        {
            if (go == null) return;
            TintRenderer(go.GetComponent<Renderer>(), color);
        }

        /// <summary>取第一个渲染体（自身或子级），容器节点没有渲染体时也不会空手而归。</summary>
        public static Renderer FirstRenderer(GameObject go)
        {
            if (go == null) return null;
            return go.GetComponentInChildren<Renderer>(true);
        }

        /// <summary>
        /// 给自身及全部子级渲染体上色。外观挂在 Visual 容器下（模型或占位块）时必须用这个，
        /// GetComponent 在容器本身上取不到渲染体。
        /// </summary>
        public static void Tint(GameObject go, Color color)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) TintRenderer(r, color);
        }

        /// <summary>给一批已缓存的渲染体上色（每帧刷色时用，避免反复 GetComponentsInChildren）。</summary>
        public static void Tint(Renderer[] renderers, Color color)
        {
            if (renderers == null) return;
            foreach (var r in renderers) TintRenderer(r, color);
        }

        private static void TintRenderer(Renderer r, Color color)
        {
            if (r == null) return;

            block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(block);

            var mat = r.sharedMaterial;
            // Standard 用 _Color，URP Lit 用 _BaseColor；两个都写，缺哪个都无害
            if (mat != null && mat.HasProperty(BaseColorId)) block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            r.SetPropertyBlock(block);
        }

        // ---------- 加色发光 ----------

        // 共享的加色材质：原先每次 CreateGlow 都 new 一个 Standard 材质，
        // 子弹 / 命中闪光 / 敌人弹幕累计下来是几千个永不回收的材质实例。
        private static Material glowMat;
        private static Texture2D glowTex;
        private static Mesh glowQuad;

        private static void EnsureGlow()
        {
            if (glowMat != null) return;

            const int size = 64;
            glowTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            glowTex.wrapMode = TextureWrapMode.Clamp;
            glowTex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny));
                    // 中心实、边缘虚；外圈直接归零，避免球体贴图接缝出现硬边
                    float a = Mathf.Pow(1f - d, 2f);
                    glowTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            glowTex.Apply();

            var shader = Resources.Load<Shader>("Shaders/AdditiveGlow");
            if (shader == null) shader = Shader.Find("Roguelike/AdditiveGlow");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            glowMat = new Material(shader) { mainTexture = glowTex };
            glowMat.enableInstancing = true;
        }

        /// <summary>共享的加色材质（特效池复用，避免每次命中新建材质）。</summary>
        public static Material GlowMaterial
        {
            get
            {
                EnsureGlow();
                return glowMat;
            }
        }

        /// <summary>
        /// 创建一个发光体（无碰撞、加色混合）。size 是世界直径。
        /// 母体传 null 时调用方自己摆位置（一次性特效）。
        /// </summary>
        public static GameObject CreateGlow(Color color, Transform parent, float size)
        {
            EnsureGlow();

            var go = new GameObject("Glow");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * size;

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = GlowSphere();

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glowMat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            TintRenderer(renderer, color);
            return go;
        }

        /// <summary>
        /// 贴地的柔光环（加色、扁平方片）。用来做精英标记 / 台座光晕：
        /// 平铺在脚下就不会挡住角色本体，比原先那种实心发光球「变成光球」好认。
        /// </summary>
        public static GameObject CreateAura(Color color, Transform parent, float radius, float yOffset = 0.02f)
        {
            EnsureGlow();

            var go = new GameObject("Aura");
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = Vector3.one * (radius * 2f);
            go.transform.localPosition = new Vector3(0f, yOffset, 0f);

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = GlowQuad();

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = glowMat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            TintRenderer(renderer, color);
            return go;
        }

        private static Mesh GlowQuad()
        {
            if (glowQuad != null) return glowQuad;

            glowQuad = new Mesh { name = "GlowQuad" };
            glowQuad.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f)
            };
            glowQuad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            glowQuad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            glowQuad.RecalculateBounds();
            return glowQuad;
        }

        private static Mesh glowSphere;

        private static Mesh GlowSphere()
        {
            if (glowSphere != null) return glowSphere;
            var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glowSphere = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(temp);
            return glowSphere;
        }

        // ---------- 脚下投影 ----------

        private static Texture2D blobTex;
        private static Material blobMat;
        private static Mesh blobMesh;

        private static void EnsureBlob()
        {
            if (blobTex != null) return;

            const int size = 64;
            blobTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            blobTex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;                       // 中心更实，边缘更虚
                    blobTex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
                }
            }
            blobTex.Apply();

            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            blobMat = new Material(shader) { mainTexture = blobTex };
        }

        /// <summary>
        /// 脚下软投影：让角色和地板分离，暗背景下也能看出站位。
        /// 用自建网格而不是 CreatePrimitive(Quad)，避免 MeshCollider 挂在刚体下报错。
        /// yOffset 传角色原点相对地面的高度（取负数）。
        /// </summary>
        public static GameObject CreateBlobShadow(Transform parent, float radius, float yOffset)
        {
            EnsureBlob();

            var go = new GameObject("BlobShadow");
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = Vector3.one * (radius * 2f);
            go.transform.localPosition = new Vector3(0f, yOffset + 0.02f, 0f);

            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = BlobQuad();

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = blobMat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return go;
        }

        private static Mesh BlobQuad()
        {
            if (blobMesh != null) return blobMesh;

            blobMesh = new Mesh { name = "BlobQuad" };
            blobMesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f)
            };
            blobMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            blobMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            blobMesh.RecalculateBounds();
            return blobMesh;
        }
    }
}
