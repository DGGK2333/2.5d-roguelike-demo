using UnityEngine;

namespace RoguelikeGame.Core
{
    /// <summary>
    /// 运行时视觉工厂：统一的材质与占位几何体创建，全部美术走这里以便日后整体替换。
    /// </summary>
    public static class VisualFactory
    {
        private static Shader cachedShader;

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

        public static Material CreateMaterial(Color color, float smoothness = 0.15f)
        {
            var mat = new Material(LitShader);
            mat.color = color;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            mat.enableInstancing = true;
            return mat;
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

        public static void SetColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            var mat = CreateMaterial(color);
            r.sharedMaterial = mat;
        }

        /// <summary>创建一个发光小体，用于子弹/特效（无碰撞）。</summary>
        public static GameObject CreateGlow(Color color, Transform parent, float size)
        {
            var go = CreatePrimitive(PrimitiveType.Sphere, color, parent, Vector3.zero, Vector3.one * size);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            var r = go.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial.HasProperty("_EmissionColor"))
            {
                r.sharedMaterial.EnableKeyword("_EMISSION");
                r.sharedMaterial.SetColor("_EmissionColor", color * 2f);
            }
            return go;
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
