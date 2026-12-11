using System.IO;
using GamePK.Combat;
using GamePK.Runtime;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    public static class MoveAssetBuilder
    {
        public const string MovesFolder = "Assets/_Game/Data/Moves";
        public const string LightAssetPath = MovesFolder + "/Light.asset";
        public const string MediumAssetPath = MovesFolder + "/Medium.asset";
        public const string HeavyAssetPath = MovesFolder + "/Heavy.asset";
        public const string CrouchLightAssetPath = MovesFolder + "/CrouchLight.asset";
        public const string CrouchMediumAssetPath = MovesFolder + "/CrouchMedium.asset";
        public const string CrouchHeavyAssetPath = MovesFolder + "/CrouchHeavy.asset";
        public const string AirLightAssetPath = MovesFolder + "/AirLight.asset";
        public const string AirMediumAssetPath = MovesFolder + "/AirMedium.asset";
        public const string AirHeavyAssetPath = MovesFolder + "/AirHeavy.asset";
        public const string ProjectileAssetPath = MovesFolder + "/Projectile.asset";
        public const string RushAssetPath = MovesFolder + "/Rush.asset";
        public const string AntiAirAssetPath = MovesFolder + "/AntiAir.asset";
        public const string SuperAssetPath = MovesFolder + "/Super.asset";

        [MenuItem("GamePK/Build Move Assets")]
        public static void Build()
        {
            EnsureFolderExists(MovesFolder);

            bool dirty = false;
            // Đòn đứng (chỉ cập nhật Pushback khi vẫn là giá trị cũ 400 / 600)
            dirty |= CreateOrMigrateMove(
                LightAssetPath,
                startup: 4, active: 3, recovery: 7,
                damage: 300, hitstun: 13, hitstop: 7, pushback: 250,
                hitLevel: HitLevel.Mid, blockstun: 10, blockHitstop: 5, blockPushback: 500,
                hitboxX: 350, hitboxY: 1000, hitboxWidth: 500, hitboxHeight: 300, knockdown: false,
                migratePushbackFrom: 400);

            dirty |= CreateOrMigrateMove(
                MediumAssetPath,
                startup: 7, active: 3, recovery: 14,
                damage: 600, hitstun: 21, hitstop: 9, pushback: 350,
                hitLevel: HitLevel.Mid, blockstun: 14, blockHitstop: 7, blockPushback: 700,
                hitboxX: 450, hitboxY: 800, hitboxWidth: 600, hitboxHeight: 400, knockdown: false,
                migratePushbackFrom: 600);

            dirty |= CreateOrMigrateMove(
                HeavyAssetPath,
                startup: 11, active: 4, recovery: 20,
                damage: 900, hitstun: 25, hitstop: 11, pushback: 900,
                hitLevel: HitLevel.Mid, blockstun: 17, blockHitstop: 9, blockPushback: 300,
                hitboxX: 550, hitboxY: 900, hitboxWidth: 700, hitboxHeight: 400, knockdown: false,
                migrateBlockPushbackFrom: 1000);

            // Đòn ngồi (HitLevel.Low)
            dirty |= CreateOrMigrateMove(
                CrouchLightAssetPath,
                startup: 4, active: 2, recovery: 8,
                damage: 250, hitstun: 13, hitstop: 7, pushback: 250,
                hitLevel: HitLevel.Low, blockstun: 10, blockHitstop: 5, blockPushback: 450,
                hitboxX: 400, hitboxY: 100, hitboxWidth: 500, hitboxHeight: 300, knockdown: false);

            dirty |= CreateOrMigrateMove(
                CrouchMediumAssetPath,
                startup: 7, active: 3, recovery: 15,
                damage: 550, hitstun: 20, hitstop: 9, pushback: 350,
                hitLevel: HitLevel.Low, blockstun: 14, blockHitstop: 7, blockPushback: 650,
                hitboxX: 500, hitboxY: 50, hitboxWidth: 700, hitboxHeight: 250, knockdown: false);

            dirty |= CreateOrMigrateMove(
                CrouchHeavyAssetPath,
                startup: 10, active: 3, recovery: 24,
                damage: 900, hitstun: 0, hitstop: 11, pushback: 600,
                hitLevel: HitLevel.Low, blockstun: 18, blockHitstop: 9, blockPushback: 400,
                hitboxX: 550, hitboxY: 0, hitboxWidth: 800, hitboxHeight: 250, knockdown: true,
                migrateBlockPushbackFrom: 1000);

            // Đòn trên không (HitLevel.High)
            dirty |= CreateOrMigrateMove(
                AirLightAssetPath,
                startup: 4, active: 6, recovery: 8,
                damage: 300, hitstun: 14, hitstop: 7, pushback: 300,
                hitLevel: HitLevel.High, blockstun: 12, blockHitstop: 5, blockPushback: 400,
                hitboxX: 300, hitboxY: -100, hitboxWidth: 500, hitboxHeight: 400, knockdown: false);

            dirty |= CreateOrMigrateMove(
                AirMediumAssetPath,
                startup: 6, active: 5, recovery: 12,
                damage: 550, hitstun: 18, hitstop: 9, pushback: 350,
                hitLevel: HitLevel.High, blockstun: 15, blockHitstop: 7, blockPushback: 500,
                hitboxX: 150, hitboxY: -300, hitboxWidth: 700, hitboxHeight: 450, knockdown: false);

            dirty |= CreateOrMigrateMove(
                AirHeavyAssetPath,
                startup: 9, active: 5, recovery: 14,
                damage: 850, hitstun: 21, hitstop: 11, pushback: 400,
                hitLevel: HitLevel.High, blockstun: 18, blockHitstop: 9, blockPushback: 600,
                hitboxX: 450, hitboxY: -350, hitboxWidth: 700, hitboxHeight: 500, knockdown: false);

            // Chiêu đặc biệt và Tuyệt kỹ (chỉ tạo mới, không ghi đè file đã có)
            dirty |= CreateOrMigrateMove(
                ProjectileAssetPath,
                startup: 12, active: 1, recovery: 32,
                damage: 600, hitstun: 20, hitstop: 8, pushback: 400,
                hitLevel: HitLevel.Mid, blockstun: 18, blockHitstop: 6, blockPushback: 500,
                hitboxX: 500, hitboxY: 900, hitboxWidth: 400, hitboxHeight: 400, knockdown: false,
                projectileSpawnTick: 12, projectileSpawnOffsetX: 500, projectileSpawnY: 900,
                projectileWidth: 400, projectileHeight: 400, projectileSpeed: 90);

            dirty |= CreateOrMigrateMove(
                RushAssetPath,
                startup: 14, active: 4, recovery: 22,
                damage: 800, hitstun: 0, hitstop: 11, pushback: 700,
                hitLevel: HitLevel.Mid, blockstun: 16, blockHitstop: 9, blockPushback: 300,
                hitboxX: 400, hitboxY: 700, hitboxWidth: 600, hitboxHeight: 500, knockdown: true,
                migrateBlockPushbackFrom: 800,
                forwardSpeed: 100, forwardStartTick: 3, forwardEndTick: 17);

            dirty |= CreateOrMigrateMove(
                AntiAirAssetPath,
                startup: 4, active: 8, recovery: 30,
                damage: 1000, hitstun: 0, hitstop: 12, pushback: 500,
                hitLevel: HitLevel.Mid, blockstun: 15, blockHitstop: 8, blockPushback: 600,
                hitboxX: 300, hitboxY: 600, hitboxWidth: 500, hitboxHeight: 1400, knockdown: true,
                invulnerableTicks: 6);

            dirty |= CreateOrMigrateMove(
                SuperAssetPath,
                startup: 4, active: 12, recovery: 40,
                damage: 2500, hitstun: 0, hitstop: 20, pushback: 1000,
                hitLevel: HitLevel.Mid, blockstun: 30, blockHitstop: 12, blockPushback: 1200,
                hitboxX: 1650, hitboxY: 500, hitboxWidth: 2700, hitboxHeight: 900, knockdown: true,
                invulnerableTicks: 8);

            if (dirty)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log("[MoveAssetBuilder] Completed (existing files preserved).");
        }

        private static bool CreateOrMigrateMove(
            string assetPath,
            int startup,
            int active,
            int recovery,
            int damage,
            int hitstun,
            int hitstop,
            int pushback,
            HitLevel hitLevel,
            int blockstun,
            int blockHitstop,
            int blockPushback,
            int hitboxX,
            int hitboxY,
            int hitboxWidth,
            int hitboxHeight,
            bool knockdown,
            int migratePushbackFrom = -1,
            int migrateBlockPushbackFrom = -1,
            int invulnerableTicks = 0,
            int forwardSpeed = 0,
            int forwardStartTick = 0,
            int forwardEndTick = 0,
            int projectileSpawnTick = 0,
            int projectileSpawnOffsetX = 0,
            int projectileSpawnY = 0,
            int projectileWidth = 0,
            int projectileHeight = 0,
            int projectileSpeed = 0)
        {
            MoveAsset existing = AssetDatabase.LoadAssetAtPath<MoveAsset>(assetPath);
            if (existing != null)
            {
                bool modified = false;
                if (existing.Blockstun == 0 && existing.BlockHitstop == 0 && existing.BlockPushback == 0)
                {
                    existing.HitLevel = hitLevel;
                    existing.Blockstun = blockstun;
                    existing.BlockHitstop = blockHitstop;
                    existing.BlockPushback = blockPushback;
                    modified = true;
                }

                if (migratePushbackFrom > 0 && existing.Pushback == migratePushbackFrom)
                {
                    existing.Pushback = pushback;
                    modified = true;
                    Debug.Log($"[MoveAssetBuilder] Migrated Pushback {migratePushbackFrom} -> {pushback} on {assetPath}");
                }

                if (migrateBlockPushbackFrom > 0 && existing.BlockPushback == migrateBlockPushbackFrom)
                {
                    existing.BlockPushback = blockPushback;
                    modified = true;
                    Debug.Log($"[MoveAssetBuilder] Migrated BlockPushback {migrateBlockPushbackFrom} -> {blockPushback} on {assetPath}");
                }

                if (modified)
                {
                    EditorUtility.SetDirty(existing);
                    return true;
                }

                Debug.Log($"[MoveAssetBuilder] Skipped existing asset: {assetPath}");
                return false;
            }

            if (File.Exists(assetPath))
            {
                Debug.Log($"[MoveAssetBuilder] Skipped existing file: {assetPath}");
                return false;
            }

            MoveAsset asset = ScriptableObject.CreateInstance<MoveAsset>();
            asset.Startup = startup;
            asset.Active = active;
            asset.Recovery = recovery;
            asset.Damage = damage;
            asset.Hitstun = hitstun;
            asset.Hitstop = hitstop;
            asset.Pushback = pushback;
            asset.Knockdown = knockdown;
            asset.HitLevel = hitLevel;
            asset.Blockstun = blockstun;
            asset.BlockHitstop = blockHitstop;
            asset.BlockPushback = blockPushback;
            asset.HitboxX = hitboxX;
            asset.HitboxY = hitboxY;
            asset.HitboxWidth = hitboxWidth;
            asset.HitboxHeight = hitboxHeight;
            asset.InvulnerableTicks = invulnerableTicks;
            asset.ForwardSpeed = forwardSpeed;
            asset.ForwardStartTick = forwardStartTick;
            asset.ForwardEndTick = forwardEndTick;
            asset.ProjectileSpawnTick = projectileSpawnTick;
            asset.ProjectileSpawnOffsetX = projectileSpawnOffsetX;
            asset.ProjectileSpawnY = projectileSpawnY;
            asset.ProjectileWidth = projectileWidth;
            asset.ProjectileHeight = projectileHeight;
            asset.ProjectileSpeed = projectileSpeed;

            AssetDatabase.CreateAsset(asset, assetPath);
            Debug.Log($"[MoveAssetBuilder] Created {assetPath}");
            return true;
        }

        private static void EnsureFolderExists(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
            {
                return;
            }

            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
