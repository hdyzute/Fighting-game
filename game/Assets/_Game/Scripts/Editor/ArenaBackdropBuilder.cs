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

            // 4 lớp núi cột đá dựng đứng kiểu Hoàng Sơn / Trương Gia Giới, chân hòa tan mềm vào biển mây.
            KarstPillarSpec[] nearPillars = BuildNearPillarSpecs();
            layers[0] = BuildMountainLayer(group.transform, mtnShader, 0, z: 25f, nearPillars,
                mistBaseY: 0.05f, mistHeight: 2.35f,
                peakColor: new Color(0.275f, 0.245f, 0.368f, 1f),
                mistColor: new Color(0.95f, 0.78f, 0.61f, 1f));

            layers[1] = BuildMountainLayer(group.transform, mtnShader, 1, z: 48f, BuildMidPillarSpecs(),
                mistBaseY: 0.65f, mistHeight: 3.40f,
                peakColor: new Color(0.45f, 0.38f, 0.52f, 1f),
                mistColor: new Color(0.96f, 0.81f, 0.63f, 1f));

            layers[2] = BuildMountainLayer(group.transform, mtnShader, 2, z: 82f, BuildFarPillarSpecs(),
                mistBaseY: 1.35f, mistHeight: 4.90f,
                peakColor: new Color(0.65f, 0.52f, 0.60f, 1f),
                mistColor: new Color(0.96f, 0.84f, 0.65f, 1f));

            layers[3] = BuildMountainLayer(group.transform, mtnShader, 3, z: 122f, BuildDistantPillarSpecs(),
                mistBaseY: 2.10f, mistHeight: 6.80f,
                peakColor: new Color(0.82f, 0.67f, 0.64f, 1f),
                mistColor: new Color(0.96f, 0.86f, 0.66f, 1f));

            // 3 cây tùng nhỏ bám trực tiếp mép vách đá của các ngọn núi lớp gần, cành vươn ngang ra ngoài vực.
            AddPerchedPines(layers[0], nearPillars);

            // Gắn parallax đa lớp theo di chuyển ngang của camera chính (lớp gần trôi nhanh hơn lớp xa).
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

        private static void AddPerchedPines(Transform nearMountainLayer, KarstPillarSpec[] nearPillars)
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material pineMat = ArenaAssetWiring.LoadOrCreateMaterial(PineMatPath, unlit);
            // Màu bóng đen tím #1C1F36.
            ArenaAssetWiring.ApplyColor(pineMat, new Color(0.11f, 0.122f, 0.212f, 1f));
            EditorUtility.SetDirty(pineMat);

            Mesh pineRightMesh = ChineseArchMeshFactory.CreateOrUpdatePineSilhouetteMesh(MeshesFolder + "/InkPine_R.asset", 1f);
            Mesh pineLeftMesh = ChineseArchMeshFactory.CreateOrUpdatePineSilhouetteMesh(MeshesFolder + "/InkPine_L.asset", -1f);

            // Gắn 3 cây tùng nhỏ (cao ~1/5 chiều cao ngọn) vào mép vách các trụ đá gần: gốc cắm vào đá, cành vươn ra vực.
            PlacePineOnPillarEdge(nearMountainLayer, nearPillars[2], "InkPine_FarLeftCliff", 5.55f, 1f, 0.56f, pineRightMesh, pineMat);
            PlacePineOnPillarEdge(nearMountainLayer, nearPillars[4], "InkPine_InnerLeftCliff", 5.20f, -1f, 0.58f, pineLeftMesh, pineMat);
            PlacePineOnPillarEdge(nearMountainLayer, nearPillars[7], "InkPine_InnerRightCliff", 5.75f, 1f, 0.56f, pineRightMesh, pineMat);
        }

        private static void PlacePineOnPillarEdge(
            Transform parent,
            KarstPillarSpec pillar,
            string name,
            float worldY,
            float leanSign,
            float scale,
            Mesh pineMesh,
            Material pineMat)
        {
            Vector2 edge = pillar.EvaluateEdgePointAtWorldY(worldY, leanSign);
            // Dịch gốc cây vào trong vách đá 0.16 m để thân cây bám liền hoàn toàn vào đá, không bao giờ lơ lửng.
            float rootX = edge.x - leanSign * 0.16f;
            float rootY = edge.y - 0.08f;
            CreatePine(parent, name, new Vector3(rootX, rootY, -0.08f), new Vector3(scale, scale, 1f), pineMesh, pineMat);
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
            KarstPillarSpec[] pillars,
            float mistBaseY,
            float mistHeight,
            Color peakColor,
            Color mistColor)
        {
            string meshPath = $"{MeshesFolder}/MountainLayer_{index}.asset";
            Mesh mesh = KarstMountainMeshFactory.CreateOrUpdateKarstPillarsMesh(meshPath, pillars);

            string matPath = $"{MaterialsFolder}/MountainLayer_{index}.mat";
            Material mat = ArenaAssetWiring.LoadOrCreateMaterial(matPath, shader);
            mat.SetColor("_BaseColor", peakColor);
            mat.SetColor("_MistColor", mistColor);
            mat.SetColor("_RimColor", new Color(1.0f, 0.80f, 0.56f, 1f));
            mat.SetFloat("_MistHeight", mistHeight);
            mat.SetFloat("_BaseY", mistBaseY);
            // Xếp thứ tự render cố định từ xa đến gần (2930..2933) trước lớp biển mây (2950).
            mat.renderQueue = 2930 + (3 - index);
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

        private static KarstPillarSpec[] BuildNearPillarSpecs()
        {
            // Giữ khoảng trống rõ sau hoành phi cổng ([-4.0..+3.8]) và sau đầu P1/P2 lúc đứng xuất phát (±8.4 m ở Z=25).
            // Chân kéo sâu xuống -6.0 m dưới mặt biển mây (cloudLine = 0.0 m) để hòa tan mềm vào mây, không lộ đáy phẳng.
            const float b = -6.00f;
            const float c = 0.00f;
            return new[]
            {
                // Cụm mép trái (hiện khi đánh dồn góc trái)
                new KarstPillarSpec(-21.8f, b, c, 6.50f, 0.96f, 0.44f, -0.15f, 1.3f, false),
                new KarstPillarSpec(-19.8f, b, c, 5.10f, 0.78f, 0.34f, 0.10f, 2.7f, true),
                // Cụm trái ngoài (index 2: gắn tùng #1)
                new KarstPillarSpec(-14.8f, b, c, 6.85f, 0.98f, 0.46f, 0.12f, 4.1f, true),
                new KarstPillarSpec(-12.7f, b, c, 5.30f, 0.78f, 0.32f, -0.10f, 5.8f, false),
                // Cụm trái trong giữa cột Hoa Biểu và cổng bài lâu (index 4: gắn tùng #2)
                new KarstPillarSpec(-6.05f, b, c, 6.60f, 0.90f, 0.38f, -0.14f, 7.2f, false),
                new KarstPillarSpec(-4.65f, b, c, 4.70f, 0.68f, 0.30f, 0.08f, 8.9f, true),
                // Cụm phải trong giữa cổng bài lâu và P2/mặt trời (index 7: gắn tùng #3)
                new KarstPillarSpec(4.45f, b, c, 4.85f, 0.70f, 0.32f, -0.08f, 10.4f, true),
                new KarstPillarSpec(5.85f, b, c, 6.95f, 0.94f, 0.42f, 0.14f, 12.1f, false),
                // Cụm phải ngoài (phía ngoài mặt trời hoàng hôn)
                new KarstPillarSpec(12.3f, b, c, 6.35f, 0.92f, 0.40f, -0.12f, 14.3f, true),
                new KarstPillarSpec(14.1f, b, c, 5.00f, 0.76f, 0.32f, 0.10f, 16.0f, false),
                // Cụm mép phải (hiện khi đánh dồn góc phải)
                new KarstPillarSpec(19.5f, b, c, 5.40f, 0.82f, 0.36f, -0.10f, 18.2f, false),
                new KarstPillarSpec(21.6f, b, c, 6.70f, 0.98f, 0.44f, 0.15f, 20.5f, true)
            };
        }

        private static KarstPillarSpec[] BuildMidPillarSpecs()
        {
            // Lớp giữa (Z=48): thấp hơn lớp gần trong ảnh, lấp vào các khe trời giữa cụm gần để tạo chiều sâu.
            const float b = -8.50f;
            const float c = 0.60f;
            return new[]
            {
                new KarstPillarSpec(-34.0f, b, c, 7.60f, 1.48f, 0.64f, -0.20f, 31.1f, false),
                new KarstPillarSpec(-26.5f, b, c, 6.20f, 1.28f, 0.54f, 0.16f, 32.4f, true),
                new KarstPillarSpec(-17.8f, b, c, 7.20f, 1.42f, 0.60f, -0.18f, 34.0f, false),
                new KarstPillarSpec(-15.0f, b, c, 5.40f, 1.18f, 0.48f, 0.14f, 35.6f, true),
                new KarstPillarSpec(-7.6f, b, c, 5.80f, 1.20f, 0.50f, -0.12f, 37.2f, false),
                new KarstPillarSpec(8.2f, b, c, 5.95f, 1.22f, 0.52f, 0.15f, 39.1f, true),
                new KarstPillarSpec(15.6f, b, c, 7.10f, 1.40f, 0.58f, -0.16f, 41.3f, false),
                new KarstPillarSpec(18.5f, b, c, 5.50f, 1.18f, 0.50f, 0.18f, 43.0f, true),
                new KarstPillarSpec(27.5f, b, c, 6.80f, 1.38f, 0.60f, -0.15f, 45.2f, false),
                new KarstPillarSpec(35.0f, b, c, 7.80f, 1.50f, 0.66f, 0.20f, 47.8f, true)
            };
        }

        private static KarstPillarSpec[] BuildFarPillarSpecs()
        {
            // Lớp xa (Z=82): cột đá mờ pha sương hoàng hôn rải thưa qua các khe núi.
            const float b = -11.5f;
            const float c = 1.20f;
            return new[]
            {
                new KarstPillarSpec(-46.0f, b, c, 9.60f, 2.08f, 0.90f, -0.25f, 51.2f, true),
                new KarstPillarSpec(-32.0f, b, c, 8.80f, 1.92f, 0.82f, 0.22f, 53.7f, false),
                new KarstPillarSpec(-20.5f, b, c, 7.40f, 1.78f, 0.74f, -0.18f, 56.1f, true),
                new KarstPillarSpec(-11.0f, b, c, 6.40f, 1.62f, 0.68f, 0.16f, 58.4f, false),
                new KarstPillarSpec(12.0f, b, c, 6.80f, 1.68f, 0.70f, -0.16f, 61.2f, true),
                new KarstPillarSpec(22.5f, b, c, 8.20f, 1.88f, 0.80f, 0.20f, 63.9f, false),
                new KarstPillarSpec(34.5f, b, c, 9.20f, 2.02f, 0.86f, -0.22f, 66.5f, true),
                new KarstPillarSpec(47.0f, b, c, 9.80f, 2.12f, 0.92f, 0.24f, 69.1f, false)
            };
        }

        private static KarstPillarSpec[] BuildDistantPillarSpecs()
        {
            // Lớp xa nhất (Z=122): bóng mờ cột núi ẩn hiện ở đường chân trời.
            const float b = -14.5f;
            const float c = 2.00f;
            return new[]
            {
                new KarstPillarSpec(-58.0f, b, c, 11.4f, 2.72f, 1.16f, -0.30f, 72.3f, false),
                new KarstPillarSpec(-39.0f, b, c, 10.2f, 2.52f, 1.06f, 0.25f, 75.1f, true),
                new KarstPillarSpec(-16.5f, b, c, 8.2f, 2.22f, 0.94f, -0.20f, 78.6f, false),
                new KarstPillarSpec(17.5f, b, c, 8.6f, 2.28f, 0.96f, 0.22f, 81.4f, true),
                new KarstPillarSpec(40.0f, b, c, 10.6f, 2.58f, 1.10f, -0.26f, 84.9f, false),
                new KarstPillarSpec(59.0f, b, c, 11.8f, 2.78f, 1.20f, 0.28f, 88.2f, true)
            };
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
