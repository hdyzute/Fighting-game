using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GamePK.EditorTools
{
    public static class ArenaEnvironmentBuilder
    {
        private const string MaterialsFolder = "Assets/_Game/Art/Materials";
        private const string MeshesFolder = "Assets/_Game/Art/Meshes";
        private const string VolumeProfilePath = MaterialsFolder + "/ArenaVolumeProfile.asset";

        private const string SkyMatPath = MaterialsFolder + "/PhaCanhSky.mat";
        private const string FloorMatPath = MaterialsFolder + "/PhaCanhStoneFloor.mat";
        private const string StoneTrimMatPath = MaterialsFolder + "/PhaCanhStoneTrim.mat";
        private const string WhiteMarbleMatPath = MaterialsFolder + "/PhaCanhWhiteMarble.mat";
        private const string VermilionMatPath = MaterialsFolder + "/PhaCanhPaiLouRed.mat";
        private const string GlazedRoofMatPath = MaterialsFolder + "/PhaCanhGlazedRoof.mat";
        private const string GoldTrimMatPath = MaterialsFolder + "/PhaCanhGoldTrim.mat";

        public static void BuildEnvironment(Camera mainCamera)
        {
            ArenaAssetWiring.EnsureFolderExists(MaterialsFolder);
            ArenaAssetWiring.EnsureFolderExists(MeshesFolder);

            GameObject envRoot = new GameObject("PhaCanhDai_Environment");

            SetupSkyAndLighting(envRoot.transform);
            BuildStoneArena(envRoot.transform);
            BuildBackgroundProps(envRoot.transform);
            ArenaBackdropBuilder.BuildMountainLayers(envRoot.transform);
            ArenaBackdropBuilder.BuildSeaOfClouds(envRoot.transform);
            ArenaBackdropBuilder.BuildFloatingParticles(envRoot.transform);
            BuildPostProcessVolume(envRoot.transform, mainCamera);
        }

        public static Material CreateCelMaterial(
            string assetPath,
            Color baseColor,
            Color shadowColor,
            Color accentColor,
            Color rimColor,
            float outlineWidth,
            float accentAmount)
        {
            Shader shader = ArenaAssetWiring.RequireShader("GamePK/CelCharacter");
            Material mat = ArenaAssetWiring.LoadOrCreateMaterial(assetPath, shader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_ShadowColor", shadowColor);
            mat.SetColor("_AccentColor", accentColor);
            mat.SetColor("_RimColor", rimColor);
            mat.SetColor("_OutlineColor", new Color(0.06f, 0.06f, 0.09f, 1f));
            mat.SetFloat("_OutlineWidth", outlineWidth);
            mat.SetFloat("_ShadowThreshold", 0.08f);
            mat.SetFloat("_AccentAmount", accentAmount);
            mat.SetColor("_FlashColor", Color.white);
            mat.SetFloat("_FlashAmount", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material CreateSwordGlowMaterial(string assetPath, Color baseGlow, Color coreGlow)
        {
            Shader shader = ArenaAssetWiring.RequireShader("GamePK/IceSwordGlow");
            Material mat = ArenaAssetWiring.LoadOrCreateMaterial(assetPath, shader);
            mat.SetColor("_BaseColor", baseGlow);
            mat.SetColor("_CoreColor", coreGlow);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetupSkyAndLighting(Transform parent)
        {
            Shader skyShader = ArenaAssetWiring.RequireShader("GamePK/PhaCanhSky");
            Material skyMat = ArenaAssetWiring.LoadOrCreateMaterial(SkyMatPath, skyShader);
            skyMat.SetColor("_ZenithColor", new Color(0.169f, 0.176f, 0.361f, 1f));
            skyMat.SetColor("_MidColor", new Color(0.910f, 0.584f, 0.420f, 1f));
            skyMat.SetColor("_HorizonColor", new Color(0.965f, 0.843f, 0.627f, 1f));
            skyMat.SetColor("_GroundColor", new Color(0.26f, 0.21f, 0.34f, 1f));
            skyMat.SetColor("_SunColor", new Color(1.65f, 1.38f, 0.96f, 1f));
            skyMat.SetColor("_SunHaloColor", new Color(1.0f, 0.72f, 0.44f, 1f));
            skyMat.SetVector("_SunDirection", new Vector4(0.34f, 0.13f, 0.93f, 0f));
            skyMat.SetFloat("_SunRadius", 0.052f);
            EditorUtility.SetDirty(skyMat);

            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.39f, 0.62f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.84f, 0.62f, 0.48f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.24f, 0.30f, 1f);
            RenderSettings.fog = false;

            GameObject keyLightGo = new GameObject("SunKeyLight");
            keyLightGo.transform.SetParent(parent, false);
            Light keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.89f, 0.76f, 1f);
            keyLight.intensity = 1.35f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 0.62f;
            keyLightGo.transform.rotation = Quaternion.Euler(34f, -32f, 0f);
            RenderSettings.sun = keyLight;

            GameObject rimLightGo = new GameObject("IceRimLight");
            rimLightGo.transform.SetParent(parent, false);
            Light rimLight = rimLightGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(0.55f, 0.82f, 1.0f, 1f);
            rimLight.intensity = 0.75f;
            rimLight.shadows = LightShadows.None;
            rimLightGo.transform.rotation = Quaternion.Euler(22f, 152f, 0f);
        }

        private static void BuildStoneArena(Transform parent)
        {
            Shader floorShader = ArenaAssetWiring.RequireShader("GamePK/StoneArenaFloor");
            Material floorMat = ArenaAssetWiring.LoadOrCreateMaterial(FloorMatPath, floorShader);
            floorMat.SetColor("_StoneLight", new Color(0.59f, 0.55f, 0.50f, 1f));
            floorMat.SetColor("_StoneDark", new Color(0.42f, 0.39f, 0.37f, 1f));
            floorMat.SetColor("_GroutColor", new Color(0.29f, 0.26f, 0.26f, 1f));
            floorMat.SetColor("_RingColor", new Color(0.82f, 0.73f, 0.58f, 1f));
            floorMat.SetFloat("_TileSize", 1.65f);
            EditorUtility.SetDirty(floorMat);

            Material trimMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(StoneTrimMatPath, new Color(0.42f, 0.39f, 0.38f, 1f));
            Material marbleMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(WhiteMarbleMatPath, new Color(0.84f, 0.81f, 0.76f, 1f));

            GameObject arenaGroup = new GameObject("StonePlatform");
            arenaGroup.transform.SetParent(parent, false);

            CreatePrimitive("ArenaDeck", PrimitiveType.Cube, arenaGroup.transform, new Vector3(0f, -0.25f, 0.75f), new Vector3(18.6f, 0.5f, 5.6f), floorMat);
            CreatePrimitive("FrontLip", PrimitiveType.Cube, arenaGroup.transform, new Vector3(0f, -0.10f, -2.18f), new Vector3(18.8f, 0.22f, 0.34f), trimMat);
            CreatePrimitive("StepTier1", PrimitiveType.Cube, arenaGroup.transform, new Vector3(0f, -0.56f, 0.60f), new Vector3(19.4f, 0.42f, 6.4f), trimMat);
            CreatePrimitive("StepTier2", PrimitiveType.Cube, arenaGroup.transform, new Vector3(0f, -1.25f, 0.60f), new Vector3(20.6f, 0.96f, 7.4f), trimMat);
            CreatePrimitive("CliffBase", PrimitiveType.Cube, arenaGroup.transform, new Vector3(0f, -2.80f, 0.75f), new Vector3(17.8f, 2.2f, 5.8f), trimMat);

            BuildChineseBalustrade(arenaGroup.transform, marbleMat, trimMat);
        }

        private static void BuildChineseBalustrade(Transform parent, Material marbleMat, Material trimMat)
        {
            GameObject railRoot = new GameObject("WhiteStoneBalustrade");
            railRoot.transform.SetParent(parent, false);

            // Lan can đá trắng chạy liên tục dọc mép sau đài đấu, gồm trụ ngắn đầu cầu và tấm đá chạm nối liền.
            const float z = 3.32f;
            CreatePrimitive("BottomPlinth", PrimitiveType.Cube, railRoot.transform, new Vector3(0f, 0.08f, z), new Vector3(18.2f, 0.16f, 0.34f), marbleMat);
            CreatePrimitive("TopHandrail", PrimitiveType.Cube, railRoot.transform, new Vector3(0f, 0.56f, z), new Vector3(18.2f, 0.11f, 0.26f), marbleMat);
            CreatePrimitive("InnerSlabBand", PrimitiveType.Cube, railRoot.transform, new Vector3(0f, 0.33f, z), new Vector3(18.0f, 0.34f, 0.14f), trimMat);

            for (int i = -6; i <= 6; i++)
            {
                float x = i * 1.48f;
                if (Mathf.Abs(Mathf.Abs(x) - 4.65f) < 0.55f)
                {
                    continue;
                }

                CreatePrimitive($"Post_{i}", PrimitiveType.Cube, railRoot.transform, new Vector3(x, 0.35f, z), new Vector3(0.24f, 0.70f, 0.28f), marbleMat);
                CreatePrimitive($"PostCap_{i}", PrimitiveType.Cube, railRoot.transform, new Vector3(x, 0.72f, z), new Vector3(0.30f, 0.07f, 0.32f), marbleMat);
                CreatePrimitive($"PostFinial_{i}", PrimitiveType.Sphere, railRoot.transform, new Vector3(x, 0.85f, z), new Vector3(0.22f, 0.22f, 0.22f), marbleMat);
            }
        }

        private static void BuildBackgroundProps(Transform parent)
        {
            Material marbleMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(WhiteMarbleMatPath, new Color(0.84f, 0.81f, 0.76f, 1f));
            Material trimMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(StoneTrimMatPath, new Color(0.42f, 0.39f, 0.38f, 1f));
            Material redMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(VermilionMatPath, new Color(0.490f, 0.122f, 0.122f, 1f));
            Material roofMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(GlazedRoofMatPath, new Color(0.106f, 0.192f, 0.231f, 1f));
            Material goldMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(GoldTrimMatPath, new Color(0.76f, 0.59f, 0.28f, 1f));

            GameObject props = new GameObject("BackgroundProps");
            props.transform.SetParent(parent, false);

            Mesh cloudWingMesh = ChineseArchMeshFactory.CreateOrUpdateCloudWingMesh(
                MeshesFolder + "/HoaBieuCloudWing.asset", 0.76f, 0.34f, 0.09f);

            BuildCloudPillar(props.transform, "CloudPillar_Left", new Vector3(-4.65f, 0f, 3.38f), marbleMat, trimMat, cloudWingMesh);
            BuildCloudPillar(props.transform, "CloudPillar_Right", new Vector3(4.65f, 0f, 3.38f), marbleMat, trimMat, cloudWingMesh);
            BuildChinesePaiLou(props.transform, new Vector3(-0.20f, -0.35f, 13.8f), marbleMat, redMat, roofMat, goldMat);
        }

        private static void BuildCloudPillar(
            Transform parent,
            string name,
            Vector3 pos,
            Material marbleMat,
            Material trimMat,
            Mesh cloudWingMesh)
        {
            // Cột Hoa Biểu (华表) bằng đá trắng: bệ phân tầng, thân trụ tròn, cánh mây vân bản và đài sen trên đỉnh.
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            CreatePrimitive("PedestalLow", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.92f, 0.32f, 0.92f), trimMat);
            CreatePrimitive("PedestalHigh", PrimitiveType.Cube, root.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.68f, 0.26f, 0.68f), marbleMat);
            CreatePrimitive("Shaft", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 1.72f, 0f), new Vector3(0.32f, 1.18f, 0.32f), marbleMat);
            CreatePrimitive("CollarRing", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 2.48f, 0f), new Vector3(0.42f, 0.08f, 0.42f), marbleMat);

            CreateMeshObject("CloudWing", root.transform, new Vector3(0f, 2.52f, 0f), Vector3.one, cloudWingMesh, marbleMat);

            CreatePrimitive("LotusPlate", PrimitiveType.Cylinder, root.transform, new Vector3(0f, 2.94f, 0f), new Vector3(0.58f, 0.07f, 0.58f), marbleMat);
            CreatePrimitive("CrownOrb", PrimitiveType.Sphere, root.transform, new Vector3(0f, 3.16f, 0f), new Vector3(0.28f, 0.34f, 0.28f), marbleMat);
        }

        private static void BuildChinesePaiLou(
            Transform parent,
            Vector3 pos,
            Material marbleMat,
            Material redMat,
            Material roofMat,
            Material goldMat)
        {
            GameObject root = new GameObject("DistantPaiLou");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * 0.80f;

            // Bệ đá và 4 cột trụ tròn sơn son (#7D1F1F) đặt trên chân cột đá trắng.
            CreatePrimitive("Plinth", PrimitiveType.Cube, root.transform, new Vector3(0f, -0.70f, 0f), new Vector3(10.8f, 1.40f, 2.2f), marbleMat);
            float[] colX = { -4.05f, -1.75f, 1.75f, 4.05f };
            float[] colH = { 4.10f, 5.45f, 5.45f, 4.10f };
            float[] colD = { 0.42f, 0.52f, 0.52f, 0.42f };

            for (int i = 0; i < 4; i++)
            {
                CreatePrimitive($"ColBase_{i}", PrimitiveType.Cube, root.transform, new Vector3(colX[i], 0.25f, 0f), new Vector3(colD[i] * 1.65f, 0.52f, colD[i] * 1.65f), marbleMat);
                CreatePrimitive($"Col_{i}", PrimitiveType.Cylinder, root.transform, new Vector3(colX[i], colH[i] * 0.5f, 0f), new Vector3(colD[i], colH[i] * 0.5f, colD[i]), redMat);
            }

            // Đà ngang sơn son kết thúc gọn ngay tại cột (không nhô kiểu torii), mái ngói rộng nhất mỗi gian.
            CreatePrimitive("CenterBeamLow", PrimitiveType.Cube, root.transform, new Vector3(0f, 3.85f, 0f), new Vector3(3.60f, 0.32f, 0.40f), redMat);
            CreatePrimitive("CenterBeamMid", PrimitiveType.Cube, root.transform, new Vector3(0f, 4.92f, 0f), new Vector3(3.74f, 0.36f, 0.46f), redMat);
            CreatePrimitive("CenterGoldTrim", PrimitiveType.Cube, root.transform, new Vector3(0f, 5.14f, 0f), new Vector3(3.80f, 0.12f, 0.50f), goldMat);
            CreatePrimitive("PlaqueFrame", PrimitiveType.Cube, root.transform, new Vector3(0f, 4.40f, -0.06f), new Vector3(1.62f, 0.72f, 0.20f), redMat);
            CreatePrimitive("PlaquePanel", PrimitiveType.Cube, root.transform, new Vector3(0f, 4.40f, -0.10f), new Vector3(1.38f, 0.52f, 0.18f), goldMat);

            CreatePrimitive("SideBeamL", PrimitiveType.Cube, root.transform, new Vector3(-2.90f, 3.55f, 0f), new Vector3(2.44f, 0.28f, 0.36f), redMat);
            CreatePrimitive("SideBeamR", PrimitiveType.Cube, root.transform, new Vector3(2.90f, 3.55f, 0f), new Vector3(2.44f, 0.28f, 0.36f), redMat);
            CreatePrimitive("SideGoldL", PrimitiveType.Cube, root.transform, new Vector3(-2.90f, 3.74f, 0f), new Vector3(2.46f, 0.10f, 0.40f), goldMat);
            CreatePrimitive("SideGoldR", PrimitiveType.Cube, root.transform, new Vector3(2.90f, 3.74f, 0f), new Vector3(2.46f, 0.10f, 0.40f), goldMat);

            // 3 mái ngói lưu ly xanh đậm (#1B313B) tách rời với đầu mái cong hất lên hai bên.
            Mesh centerRoof = ChineseArchMeshFactory.CreateOrUpdateCurvedRoofMesh(
                MeshesFolder + "/PaiLouCenterRoof.asset", 5.60f, 1.95f, 0.86f, 0.52f, 0.16f);
            Mesh sideRoof = ChineseArchMeshFactory.CreateOrUpdateCurvedRoofMesh(
                MeshesFolder + "/PaiLouSideRoof.asset", 3.55f, 1.55f, 0.62f, 0.38f, 0.14f);

            CreateMeshObject("CenterRoof", root.transform, new Vector3(0f, 5.26f, 0f), Vector3.one, centerRoof, roofMat);
            CreatePrimitive("CenterRidge", PrimitiveType.Cube, root.transform, new Vector3(0f, 6.18f, 0f), new Vector3(3.60f, 0.16f, 0.24f), goldMat);
            CreateMeshObject("SideRoofLeft", root.transform, new Vector3(-3.00f, 3.88f, 0f), Vector3.one, sideRoof, roofMat);
            CreateMeshObject("SideRoofRight", root.transform, new Vector3(3.00f, 3.88f, 0f), Vector3.one, sideRoof, roofMat);
        }

        private static void BuildPostProcessVolume(Transform parent, Camera mainCamera)
        {
            if (mainCamera != null)
            {
                UniversalAdditionalCameraData camData = mainCamera.GetUniversalAdditionalCameraData();
                camData.renderPostProcessing = true;
                camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }

            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>(true);
            tone.active = true;
            tone.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.42f);
            bloom.scatter.Override(0.62f);

            if (!profile.TryGet(out ColorAdjustments adj)) adj = profile.Add<ColorAdjustments>(true);
            adj.active = true;
            adj.contrast.Override(6f);
            adj.saturation.Override(8f);

            if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
            vig.active = true;
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.40f);
            EditorUtility.SetDirty(profile);

            GameObject volGo = new GameObject("ArenaPostProcessVolume");
            volGo.transform.SetParent(parent, false);
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        private static GameObject CreatePrimitive(
            string name,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 localPos,
            Vector3 scale,
            Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = name;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateMeshObject(
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 scale,
            Mesh mesh,
            Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }
    }
}
