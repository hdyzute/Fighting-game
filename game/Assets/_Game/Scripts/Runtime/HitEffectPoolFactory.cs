using UnityEngine;
using UnityEngine.Rendering;

namespace GamePK.Runtime
{
    internal static class HitEffectPoolFactory
    {
        public static Material ResolveSparkMaterial(Material serialized, out Material ownedMat)
        {
            ownedMat = null;
            if (serialized != null)
            {
                return serialized;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            ownedMat = new Material(shader);
            ConfigureAdditive(ownedMat);
            return ownedMat;
        }

        public static Material ResolveRingMaterial(Material serialized, Texture2D ringTexture, out Material ownedMat)
        {
            if (serialized != null)
            {
                ownedMat = new Material(serialized);
                ownedMat.mainTexture = ringTexture;
                return ownedMat;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            ownedMat = new Material(shader);
            ConfigureAdditive(ownedMat);
            ownedMat.mainTexture = ringTexture;
            return ownedMat;
        }

        public static Material ResolveDustMaterial(Material serialized, Texture2D softCircleTexture, out Material ownedMat)
        {
            if (serialized != null)
            {
                ownedMat = new Material(serialized);
                ownedMat.mainTexture = softCircleTexture;
                return ownedMat;
            }

            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            ownedMat = new Material(shader);
            ownedMat.mainTexture = softCircleTexture;
            return ownedMat;
        }

        public static GameObject CreateQuad(string name, Transform parent, Material mat, out MeshRenderer renderer)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.Destroy(col);
            }

            renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            go.SetActive(false);
            return go;
        }

        public static Texture2D GenerateRingTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    float distFromRing = Mathf.Abs(r - 0.78f);
                    float alpha = Mathf.Clamp01(1f - distFromRing / 0.16f);
                    alpha = alpha * alpha;
                    if (r > 1f) alpha = 0f;

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateSoftCircleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - r);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return tex;
        }

        private static void ConfigureAdditive(Material mat)
        {
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 2f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.One);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
    }
}
