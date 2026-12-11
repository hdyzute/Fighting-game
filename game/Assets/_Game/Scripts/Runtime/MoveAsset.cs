using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    [CreateAssetMenu(fileName = "NewMove", menuName = "GamePK/Move Data")]
    public sealed class MoveAsset : ScriptableObject
    {
        [Header("Frame Data (ticks @ 60 Hz)")]
        public int Startup = 4;
        public int Active = 3;
        public int Recovery = 7;

        [Header("Hit Properties")]
        public int Damage = 300;
        public int Hitstun = 13;
        public int Hitstop = 7;
        public int Pushback = 400;
        public bool Knockdown;

        [Header("Block Properties")]
        public HitLevel HitLevel = HitLevel.Mid;
        public int Blockstun;
        public int BlockHitstop;
        public int BlockPushback;

        [Header("Hitbox (1000 units = 1 m; X = center forward, Y = bottom)")]
        public int HitboxX = 350;
        public int HitboxY = 1000;
        public int HitboxWidth = 500;
        public int HitboxHeight = 300;

        [Header("Special / Super Properties")]
        public int InvulnerableTicks;
        public int ForwardSpeed;
        public int ForwardStartTick;
        public int ForwardEndTick;

        [Header("Projectile Properties (SpawnTick > 0 enables projectile)")]
        public int ProjectileSpawnTick;
        public int ProjectileSpawnOffsetX;
        public int ProjectileSpawnY;
        public int ProjectileWidth;
        public int ProjectileHeight;
        public int ProjectileSpeed;

        public MoveData ToMoveData()
        {
            return new MoveData(
                Startup,
                Active,
                Recovery,
                Damage,
                Hitstun,
                Hitstop,
                Pushback,
                new Box(HitboxX, HitboxY, HitboxWidth, HitboxHeight),
                HitLevel,
                Blockstun,
                BlockHitstop,
                BlockPushback,
                Knockdown,
                InvulnerableTicks,
                ForwardSpeed,
                ForwardStartTick,
                ForwardEndTick,
                ProjectileSpawnTick,
                ProjectileSpawnOffsetX,
                ProjectileSpawnY,
                ProjectileWidth,
                ProjectileHeight,
                ProjectileSpeed);
        }
    }
}
