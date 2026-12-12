using System.IO;
using GamePK.Runtime;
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
        private const string CloudNearMatPath = MaterialsFolder + "/PhaCanhCloudsNear.mat";
        private const string PineMatPath = MaterialsFolder + "/PhaCanhInkPine.mat";
        private const string MoteMatPath = MaterialsFolder + "/PhaCanhDustMote.mat";

        public static void BuildMountainLayers(Transform parent)
        {
            Shader mtnShader = ArenaAssetWiring.RequireShader("GamePK/InkMountain");
            GameObject group = new GameObject("MountainRanges");
            group.transform.SetParent(parent, false);

            Transform[] layers = new Transform[4];

            // 4 lớp núi đá dựng đứng kiểu Hoàng Sơn / Trương Gia Giới, xa dần thì nhạt dần về màu sương hoàng hôn.
            layers[0] = BuildMountainLayer(group.transform, mtnShader, 0, z: 25f, width: 86f, baseY: -4.5f, minH: -0.4f, maxH: 6.8f, seed: 11f,
                peakColor: new Color(0.20f, 0.21f, 0.36f, 1f), mistColor: new Color(0.95f, 0.77f, 0.59f, 1f));
            layers[1] = BuildMountainLayer(group.transform, mtnShader, 1, z: 45f, width: 142f, baseY: -5.5f, minH: 0.4f, maxH: 10.6f, seed: 31f,
                peakColor: new Color(0.35f, 0.31f, 0.49f, 1f), mistColor: new Color(0.96f, 0.80f, 0.61f, 1f));
            layers[2] = BuildMountainLayer(group.transform, mtnShader, 2, z: 74f, width: 215f, baseY: -7.5f, minH: 1.8f, maxH: 15.0f, seed: 59f,
                peakColor: new Color(0.55f, 0.45f, 0.58f, 1f), mistColor: new Color(0.96f, 0.83f, 0.63f, 1f));
            layers[3] = BuildMountainLayer(group.transform, mtnShader, 3, z: 112f, width: 295f, baseY: -9.5f, minH: 3.2f, maxH: 19.2f, seed: 89f,
                peakColor: new Color(0.76f, 0.61f, 0.63f, 1f), mistColor: new Color(0.96f, 0.85f, 0.64f, 1f));

            // Cây tùng dáng uốn nét mực tối mọc bám sát trên các đỉnh vách đá gần nhất.
            AddPerchedPines(layers[0]);

            // Gắn parallax đa lớp theo di chuyển ngang của camera chính.
            ArenaParallaxController parallax = group.AddComponent<ArenaParallaxController>();
            SerializedObject so = new SerializedObject(parallax);
            SerializedProperty layersProp = so.FindProperty("layers");
            SerializedProperty factorsProp = so.FindProperty("horizontalFactors");
            float[] factors = { -0.06f, 0.12f, 0.30f, 0.52f };
            layersProp.arraySize = layers.Length;
            factorsProp.arraySize = layers.Length;
            for (int i = 0; i < layers.Length; i++)
            {
                layersProp.GetArrayElementAtIndex(i).objectReferenceValue = layers[i];
                factorsProp.GetArrayElementAtIndex(i).floatValue = factors[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void BuildSeaOfClouds(Transform parent)
        {
            Shader cloudShader = ArenaAssetWiring.RequireShader("GamePK/SeaOfClouds");

            Material farCloudMat = ArenaAssetWiring.LoadOrCreateMaterial(CloudMatPath, cloudShader);
            farCloudMat.SetColor("_HighlightColor", new Color(1.0f, 0.90f, 0.74f, 1f));
            farCloudMat.SetColor("_ShadowColor", new Color(0.50f, 0.42f, 0.58f, 1f));
            farCloudMat.SetVector("_ScrollSpeed", new Vector4(0.014f, 0.004f, 0f, 0f));
            farCloudMat.SetFloat("_NoiseScale", 0.068f);
            farCloudMat.SetFloat("_Alpha", 0.94f);
            EditorUtility.SetDirty(farCloudMat);

            Material nearCloudMat = ArenaAssetWiring.LoadOrCreateMaterial(CloudNearMatPath, cloudShader);
            nearCloudMat.SetColor("_HighlightColor", new Color(1.0f, 0.92f, 0.78f, 1f));
            nearCloudMat.SetColor("_ShadowColor", new Color(0.56f, 0.48f, 0.64f, 1f));
            nearCloudMat.SetVector("_ScrollSpeed", new Vector4(0.022f, 0.005f, 0f, 0f));
            nearCloudMat.SetFloat("_NoiseScale", 0.105f);
            nearCloudMat.SetFloat("_Alpha", 0.88f);
            EditorUtility.SetDirty(nearCloudMat);

            // 3 lớp biển mây sáng nâng cao trong tầm nhìn camera giữa mép sau đài đá và chân các cột núi.
            CreateCloudSheet(parent, "SeaOfClouds_ValleyNear", new Vector3(0f, -0.08f, 19f), new Vector3(88f, 22f, 1f), 82f, nearCloudMat);
            CreateCloudSheet(parent, "SeaOfClouds_ValleyMid", new Vector3(0f, 0.75f, 40f), new Vector3(155f, 42f, 1f), 84f, farCloudMat);
            CreateCloudSheet(parent, "SeaOfClouds_Horizon", new Vector3(0f, 2.05f, 78f), new Vector3(240f, 76f, 1f), 86f, farCloudMat);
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

        private static void AddPerchedPines(Transform nearMountainLayer)
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material pineMat = ArenaAssetWiring.LoadOrCreateMaterial(PineMatPath, unlit);
            ArenaAssetWiring.ApplyColor(pineMat, new Color(0.11f, 0.12f, 0.21f, 1f));
            EditorUtility.SetDirty(pineMat);

            Mesh pineRightMesh = ChineseArchMeshFactory.CreateOrUpdatePineSilhouetteMesh(MeshesFolder + "/InkPine_R.asset", 1f);
            Mesh pineLeftMesh = ChineseArchMeshFactory.CreateOrUpdatePineSilhouetteMesh(MeshesFolder + "/InkPine_L.asset", -1f);

            Mesh nearMesh = nearMountainLayer.GetComponent<MeshFilter>()?.sharedMesh;
            PlacePineOnPeak(nearMountainLayer, nearMesh, "InkPine_LeftCliff", -10.8f, -7.2f, 1.00f, pineRightMesh, pineMat);
            PlacePineOnPeak(nearMountainLayer, nearMesh, "InkPine_RightCliff", 7.2f, 10.8f, 0.96f, pineLeftMesh, pineMat);
            PlacePineOnPeak(nearMountainLayer, nearMesh, "InkPine_FarLeft", -17.5f, -13.0f, 1.12f, pineRightMesh, pineMat);
        }

        private static void PlacePineOnPeak(
            Transform parent,
            Mesh mountainMesh,
            string name,
            float minX,
            float maxX,
            float scale,
            Mesh pineMesh,
            Material pineMat)
        {
            float bestX = (minX + maxX) * 0.5f;
            float bestY = 2.8f;
            if (mountainMesh != null)
            {
                Vector3[] verts = mountainMesh.vertices;
                float highest = float.MinValue;
                for (int i = 1; i < verts.Length; i += 2)
                {
                    if (verts[i].x >= minX && verts[i].x <= maxX && verts[i].y > highest)
                    {
                        highest = verts[i].y;
                        bestX = verts[i].x;
                    }
                }

                if (highest > float.MinValue)
                {
                    bestY = highest - 0.14f;
                }
            }

            CreatePine(parent, name, new Vector3(bestX, bestY, -0.35f), new Vector3(scale, scale, 1f), pineMesh, pineMat);
        }

        private static void CreatePine(Transform parent, string name, Vector3 localPos, Vector3 scale, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static Transform BuildMountainLayer(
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
            Mesh mesh = CreateOrUpdateKarstMountainMesh(meshPath, width, baseY, minH, maxH, seed, index);

            string matPath = $"{MaterialsFolder}/MountainLayer_{index}.mat";
            Material mat = ArenaAssetWiring.LoadOrCreateMaterial(matPath, shader);
            mat.SetColor("_BaseColor", peakColor);
            mat.SetColor("_MistColor", mistColor);
            mat.SetColor("_RimColor", new Color(1.0f, 0.80f, 0.56f, 1f));
            mat.SetFloat("_MistHeight", (maxH - baseY) * 0.72f);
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
            return go.transform;
        }

        private static Mesh CreateOrUpdateKarstMountainMesh(
            string assetPath,
            float width,
            float baseY,
            float minH,
            float maxH,
            float seed,
            int layerIndex)
        {
            const int segments = 144;
            Vector3[] verts = new Vector3[(segments + 1) * 2];
            Vector2[] uvs = new Vector2[(segments + 1) * 2];
            int[] tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments;
                float x = (u - 0.5f) * width;

                // Dáng trụ đá dựng đứng dốc sắc kiểu Hoàng Sơn / Trương Gia Giới: vách thẳng đứng, khe vực sâu.
                float waveA = Mathf.Sin((u * 9.5f + seed * 0.13f) * Mathf.PI);
                float waveB = Mathf.Sin((u * 17.0f + seed * 0.37f) * Mathf.PI);
                float spireA = Mathf.SmoothStep(0.15f, 0.42f, Mathf.Abs(waveA)) * Mathf.Pow(Mathf.Abs(waveA), 0.28f);
                float spireB = Mathf.SmoothStep(0.32f, 0.58f, Mathf.Abs(waveB)) * Mathf.Pow(Mathf.Abs(waveB), 0.35f);
                float crag = Mathf.PerlinNoise(u * 34f + seed * 1.7f, seed * 0.73f);
                float macro = Mathf.PerlinNoise(u * 6.0f + seed * 0.41f, seed * 0.29f);

                float karst = Mathf.Clamp01(spireA * 0.56f + spireB * 0.28f + macro * 0.20f + (crag - 0.5f) * 0.18f);

                // Hạ thung lũng giữa ngay sau cổng bài lâu, hai bên vách trụ vút cao rõ nét.
                float distFromCenter = Mathf.Abs(u * 2f - 1f);
                float valleyMask = layerIndex <= 1 ? Mathf.Lerp(0.18f, 1.0f, Mathf.SmoothStep(0.05f, 0.15f, distFromCenter)) : 1.0f;
                float topY = Mathf.Lerp(minH, maxH, Mathf.Clamp01(karst * valleyMask));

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

        private static void CreateCloudSheet(
            Transform parent,
            string name,
            Vector3 pos,
            Vector3 scale,
            float tiltXDeg,
            Material mat)
        {
            GameObject cloudPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            cloudPlane.name = name;
            Collider col = cloudPlane.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            cloudPlane.transform.SetParent(parent, false);
            cloudPlane.transform.position = pos;
            cloudPlane.transform.rotation = Quaternion.Euler(tiltXDeg, 0f, 0f);
            cloudPlane.transform.localScale = scale;

            MeshRenderer mr = cloudPlane.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
    }
}
