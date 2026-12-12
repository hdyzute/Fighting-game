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
        private const string PaiLouMatPath = MaterialsFolder + "/PhaCanhPaiLou.mat";
        private const string LanternGlowMatPath = MaterialsFolder + "/PhaCanhLanternGlow.mat";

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
            skyMat.SetColor("_GroundColor", new Color(0.28f, 0.23f, 0.36f, 1f));
            skyMat.SetColor("_SunColor", new Color(1.65f, 1.38f, 0.96f, 1f));
            skyMat.SetColor("_SunHaloColor", new Color(1.0f, 0.72f, 0.44f, 1f));
            skyMat.SetVector("_SunDirection", new Vector4(0.30f, 0.17f, 0.94f, 0f));
            skyMat.SetFloat("_SunRadius", 0.056f);
            EditorUtility.SetDirty(skyMat);

            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.35f, 0.38f, 0.60f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.84f, 0.62f, 0.48f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.23f, 0.29f, 1f);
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
            floorMat.SetColor("_StoneLight", new Color(0.58f, 0.54f, 0.50f, 1f));
            floorMat.SetColor("_StoneDark", new Color(0.39f, 0.36f, 0.35f, 1f));
            floorMat.SetColor("_GroutColor", new Color(0.22f, 0.20f, 0.22f, 1f));
            floorMat.SetColor("_RingColor", new Color(0.80f, 0.71f, 0.56f, 1f));
            floorMat.SetFloat("_TileSize", 1.55f);
            EditorUtility.SetDirty(floorMat);

            Material trimMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(StoneTrimMatPath, new Color(0.40f, 0.37f, 0.36f, 1f));

            GameObject arenaGroup = new GameObject("StonePlatform");
            arenaGroup.transform.SetParent(parent, false);

            CreateBox("ArenaDeck", arenaGroup.transform, new Vector3(0f, -0.25f, 0.75f), new Vector3(18.6f, 0.5f, 5.6f), floorMat);
            CreateBox("FrontLip", arenaGroup.transform, new Vector3(0f, -0.10f, -2.18f), new Vector3(18.8f, 0.22f, 0.34f), trimMat);
            CreateBox("StepTier1", arenaGroup.transform, new Vector3(0f, -0.56f, 0.60f), new Vector3(19.4f, 0.42f, 6.4f), trimMat);
            CreateBox("StepTier2", arenaGroup.transform, new Vector3(0f, -1.25f, 0.60f), new Vector3(20.6f, 0.96f, 7.4f), trimMat);
            CreateBox("CliffBase", arenaGroup.transform, new Vector3(0f, -2.80f, 0.75f), new Vector3(17.8f, 2.2f, 5.8f), trimMat);

            for (int i = -4; i <= 4; i++)
            {
                if (Mathf.Abs(i) == 3) continue;
                float x = i * 2.05f;
                CreateBox($"BackBalustrade_{i}", arenaGroup.transform, new Vector3(x, 0.20f, 3.45f), new Vector3(0.46f, 0.40f, 0.40f), trimMat);
            }
        }

        private static void BuildBackgroundProps(Transform parent)
        {
            Material trimMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(StoneTrimMatPath, new Color(0.40f, 0.37f, 0.36f, 1f));
            Material paiLouMat = ArenaAssetWiring.CreateOrUpdateLitMaterial(PaiLouMatPath, new Color(0.56f, 0.47f, 0.50f, 1f));
            Material lanternGlow = CreateSwordGlowMaterial(
                LanternGlowMatPath,
                new Color(1.45f, 0.92f, 0.42f, 1f),
                new Color(1.85f, 1.38f, 0.72f, 1f));

            GameObject props = new GameObject("BackgroundProps");
            props.transform.SetParent(parent, false);

            BuildStoneLantern(props.transform, "StoneLantern_Left", new Vector3(-5.85f, 0f, 3.45f), trimMat, lanternGlow);
            BuildStoneLantern(props.transform, "StoneLantern_Right", new Vector3(5.85f, 0f, 3.45f), trimMat, lanternGlow);
            BuildPaiLou(props.transform, new Vector3(-0.8f, -0.55f, 15.5f), paiLouMat);
        }

        private static void BuildStoneLantern(Transform parent, string name, Vector3 pos, Material stoneMat, Material glowMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            CreateBox("Base", root.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.85f, 0.50f, 0.85f), stoneMat);
            CreateBox("Pillar", root.transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.42f, 1.75f, 0.42f), stoneMat);
            CreateBox("Tray", root.transform, new Vector3(0f, 2.28f, 0f), new Vector3(0.76f, 0.16f, 0.76f), stoneMat);
            CreateBox("LanternCore", root.transform, new Vector3(0f, 2.62f, 0f), new Vector3(0.40f, 0.52f, 0.40f), glowMat);
            CreateBox("RoofLower", root.transform, new Vector3(0f, 2.98f, 0f), new Vector3(1.06f, 0.18f, 1.06f), stoneMat);
            CreateBox("RoofTop", root.transform, new Vector3(0f, 3.16f, 0f), new Vector3(0.64f, 0.20f, 0.64f), stoneMat);
        }

        private static void BuildPaiLou(Transform parent, Vector3 pos, Material mat)
        {
            GameObject root = new GameObject("DistantPaiLou");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.localScale = Vector3.one * 0.76f;

            CreateBox("PaiLouBase", root.transform, new Vector3(0f, -1.2f, 0f), new Vector3(10.8f, 2.4f, 2.2f), mat);
            CreateBox("ColOuterL", root.transform, new Vector3(-4.2f, 2.1f, 0f), new Vector3(0.46f, 4.2f, 0.46f), mat);
            CreateBox("ColInnerL", root.transform, new Vector3(-1.8f, 2.8f, 0f), new Vector3(0.56f, 5.6f, 0.56f), mat);
            CreateBox("ColInnerR", root.transform, new Vector3(1.8f, 2.8f, 0f), new Vector3(0.56f, 5.6f, 0.56f), mat);
            CreateBox("ColOuterR", root.transform, new Vector3(4.2f, 2.1f, 0f), new Vector3(0.46f, 4.2f, 0.46f), mat);

            CreateBox("BeamMainLow", root.transform, new Vector3(0f, 4.15f, 0f), new Vector3(4.6f, 0.34f, 0.42f), mat);
            CreateBox("BeamMainTop", root.transform, new Vector3(0f, 5.10f, 0f), new Vector3(4.8f, 0.38f, 0.48f), mat);
            CreateBox("CenterPlaque", root.transform, new Vector3(0f, 4.62f, 0f), new Vector3(1.55f, 0.68f, 0.28f), mat);
            CreateBox("BeamSideL", root.transform, new Vector3(-3.0f, 3.65f, 0f), new Vector3(2.8f, 0.28f, 0.38f), mat);
            CreateBox("BeamSideR", root.transform, new Vector3(3.0f, 3.65f, 0f), new Vector3(2.8f, 0.28f, 0.38f), mat);

            CreateBox("EaveCenter1", root.transform, new Vector3(0f, 5.48f, 0f), new Vector3(5.6f, 0.28f, 1.35f), mat);
            CreateBox("EaveCenter2", root.transform, new Vector3(0f, 5.82f, 0f), new Vector3(4.5f, 0.30f, 0.92f), mat);
            CreateBox("EaveSideL", root.transform, new Vector3(-3.1f, 4.02f, 0f), new Vector3(3.4f, 0.24f, 1.15f), mat);
            CreateBox("EaveSideR", root.transform, new Vector3(3.1f, 4.02f, 0f), new Vector3(3.4f, 0.24f, 1.15f), mat);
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
            vig.intensity.Override(0.25f);
            vig.smoothness.Override(0.40f);
            EditorUtility.SetDirty(profile);

            GameObject volGo = new GameObject("ArenaPostProcessVolume");
            volGo.transform.SetParent(parent, false);
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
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
    }
}
