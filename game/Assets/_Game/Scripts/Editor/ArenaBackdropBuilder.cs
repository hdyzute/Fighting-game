using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GamePK.EditorTools
{
    internal static class ArenaBackdropBuilder
    {
        private const string MaterialsFolder = "Assets/_Game/Art/Materials";
        private const string MeshesFolder = "Assets/_Game/Art/Meshes";
        private const string CloudMatPath = MaterialsFolder + "/PhaCanhClouds.mat";
        private const string MoteMatPath = MaterialsFolder + "/PhaCanhDustMote.mat";

        public static void BuildMountainLayers(Transform parent)
        {
            Shader mtnShader = ArenaAssetWiring.RequireShader("GamePK/InkMountain");
            GameObject group = new GameObject("MountainRanges");
            group.transform.SetParent(parent, false);

            BuildMountainLayer(group.transform, mtnShader, 0, z: 28f, width: 92f, baseY: -5f, minH: 0.4f, maxH: 4.4f, seed: 11f,
                peakColor: new Color(0.28f, 0.27f, 0.43f, 1f), mistColor: new Color(0.88f, 0.64f, 0.50f, 1f));
            BuildMountainLayer(group.transform, mtnShader, 1, z: 48f, width: 145f, baseY: -6f, minH: 1.6f, maxH: 7.4f, seed: 29f,
                peakColor: new Color(0.44f, 0.37f, 0.53f, 1f), mistColor: new Color(0.92f, 0.72f, 0.56f, 1f));
            BuildMountainLayer(group.transform, mtnShader, 2, z: 76f, width: 210f, baseY: -8f, minH: 3.2f, maxH: 11.4f, seed: 53f,
                peakColor: new Color(0.62f, 0.49f, 0.58f, 1f), mistColor: new Color(0.95f, 0.79f, 0.60f, 1f));
            BuildMountainLayer(group.transform, mtnShader, 3, z: 114f, width: 290f, baseY: -10f, minH: 4.8f, maxH: 16.0f, seed: 89f,
                peakColor: new Color(0.78f, 0.62f, 0.62f, 1f), mistColor: new Color(0.96f, 0.84f, 0.63f, 1f));
        }

        public static void BuildSeaOfClouds(Transform parent)
        {
            Shader cloudShader = ArenaAssetWiring.RequireShader("GamePK/SeaOfClouds");
            Material cloudMat = ArenaAssetWiring.LoadOrCreateMaterial(CloudMatPath, cloudShader);
            cloudMat.SetColor("_HighlightColor", new Color(0.98f, 0.82f, 0.64f, 1f));
            cloudMat.SetColor("_ShadowColor", new Color(0.46f, 0.39f, 0.54f, 1f));
            cloudMat.SetVector("_ScrollSpeed", new Vector4(0.015f, 0.004f, 0f, 0f));
            cloudMat.SetFloat("_NoiseScale", 0.065f);
            cloudMat.SetFloat("_Alpha", 0.90f);
            EditorUtility.SetDirty(cloudMat);

            CreateCloudSheet(parent, "SeaOfClouds_Lower", new Vector3(0f, -3.2f, 60f), new Vector3(260f, 160f, 1f), cloudMat);
            CreateCloudSheet(parent, "SeaOfClouds_UpperMist", new Vector3(0f, -0.85f, 32f), new Vector3(140f, 54f, 1f), cloudMat);
        }

        public static void BuildFloatingParticles(Transform parent)
        {
            GameObject go = new GameObject("AmbientDustMotes");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 2.2f, 2.0f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.036f);
            main.startColor = new Color(1.0f, 0.94f, 0.82f, 0.30f);
            main.maxParticles = 36;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 5.5f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(16f, 4.5f, 6f);

            ParticleSystem.VelocityOverLifetimeModule vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.04f, 0.06f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            Shader moteShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            Material moteMat = ArenaAssetWiring.LoadOrCreateMaterial(MoteMatPath, moteShader);
            ArenaAssetWiring.ApplyColor(moteMat, new Color(1f, 0.95f, 0.85f, 0.45f));
            if (moteMat.HasProperty("_Surface")) moteMat.SetFloat("_Surface", 1f);
            EditorUtility.SetDirty(moteMat);

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = moteMat;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
        }

        private static void BuildMountainLayer(
            Transform parent,
            Shader shader,
            int index,
            float z,
            float width,
            float baseY,
            float minH,
            float maxH,
            float seed,
            Color peakColor,
            Color mistColor)
        {
            string meshPath = $"{MeshesFolder}/MountainLayer_{index}.asset";
            Mesh mesh = CreateOrUpdateMountainMesh(meshPath, width, baseY, minH, maxH, seed);

            string matPath = $"{MaterialsFolder}/MountainLayer_{index}.mat";
            Material mat = ArenaAssetWiring.LoadOrCreateMaterial(matPath, shader);
            mat.SetColor("_BaseColor", peakColor);
            mat.SetColor("_MistColor", mistColor);
            mat.SetColor("_RimColor", new Color(0.98f, 0.78f, 0.56f, 1f));
            mat.SetFloat("_MistHeight", (maxH - baseY) * 0.82f);
            mat.SetFloat("_BaseY", baseY);
            EditorUtility.SetDirty(mat);

            GameObject go = new GameObject($"MountainLayer_{index}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, 0f, z);

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static Mesh CreateOrUpdateMountainMesh(
            string assetPath,
            float width,
            float baseY,
            float minH,
            float maxH,
            float seed)
        {
            const int segments = 96;
            Vector3[] verts = new Vector3[(segments + 1) * 2];
            Vector2[] uvs = new Vector2[(segments + 1) * 2];
            int[] tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float x = (u - 0.5f) * width;

                float n1 = 1f - Mathf.Abs(Mathf.PerlinNoise(u * 4.5f + seed, seed * 0.37f) * 2f - 1f);
                float n2 = 1f - Mathf.Abs(Mathf.PerlinNoise(u * 10.5f + seed * 1.9f, seed * 0.73f) * 2f - 1f);
                float n3 = Mathf.PerlinNoise(u * 23f + seed * 3.1f, seed * 1.13f);
                float ridge = Mathf.Pow(n1, 1.55f) * 0.62f + Mathf.Pow(n2, 1.85f) * 0.28f + n3 * 0.10f;

                float centerDip = 0.76f + 0.24f * Mathf.Abs(u * 2f - 1f);
                float topY = Mathf.Lerp(minH, maxH, Mathf.Clamp01(ridge * centerDip));

                int v = i * 2;
                verts[v] = new Vector3(x, baseY, 0f);
                verts[v + 1] = new Vector3(x, topY, 0f);
                uvs[v] = new Vector2(u, 0f);
                uvs[v + 1] = new Vector2(u, 1f);

                if (i < segments)
                {
                    int t = i * 6;
                    tris[t] = v;
                    tris[t + 1] = v + 1;
                    tris[t + 2] = v + 2;
                    tris[t + 3] = v + 2;
                    tris[t + 4] = v + 1;
                    tris[t + 5] = v + 3;
                }
            }

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
                AssetDatabase.CreateAsset(mesh, assetPath);
            }

            mesh.Clear();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void CreateCloudSheet(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject cloudPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            cloudPlane.name = name;
            Collider col = cloudPlane.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            cloudPlane.transform.SetParent(parent, false);
            cloudPlane.transform.position = pos;
            cloudPlane.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            cloudPlane.transform.localScale = scale;

            MeshRenderer mr = cloudPlane.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }
}
