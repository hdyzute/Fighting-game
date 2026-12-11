using System;
using GamePK.Combat;
using UnityEngine;

namespace GamePK.Runtime
{
    [Serializable]
    public struct StrengthFeelProfile
    {
        public float CameraShakeAmplitude;
        public int SparkCount;
        [Range(0f, 0.6f)] public float SquashPercent;
        public float FlashRingDiameter;
        public float TrailWidthScale;
    }

    [CreateAssetMenu(fileName = "FeelSettings", menuName = "GamePK/Feel Settings")]
    public sealed class FeelSettings : ScriptableObject
    {
        [Header("Strength Profiles (HIEU_UNG.md)")]
        public StrengthFeelProfile Light = new StrengthFeelProfile
        {
            CameraShakeAmplitude = 0.03f,
            SparkCount = 6,
            SquashPercent = 0.10f,
            FlashRingDiameter = 0.5f,
            TrailWidthScale = 1.0f
        };

        public StrengthFeelProfile Medium = new StrengthFeelProfile
        {
            CameraShakeAmplitude = 0.06f,
            SparkCount = 12,
            SquashPercent = 0.18f,
            FlashRingDiameter = 0.8f,
            TrailWidthScale = 1.3f
        };

        public StrengthFeelProfile Heavy = new StrengthFeelProfile
        {
            CameraShakeAmplitude = 0.12f,
            SparkCount = 24,
            SquashPercent = 0.28f,
            FlashRingDiameter = 1.2f,
            TrailWidthScale = 1.7f
        };

        public StrengthFeelProfile Ko = new StrengthFeelProfile
        {
            CameraShakeAmplitude = 0.25f,
            SparkCount = 40,
            SquashPercent = 0.35f,
            FlashRingDiameter = 1.8f,
            TrailWidthScale = 1.7f
        };

        [Header("Sparks & Flash Ring")]
        public float SparkMinLife = 0.15f;
        public float SparkMaxLife = 0.30f;
        public float SparkMinSpeed = 4.0f;
        public float SparkMaxSpeed = 9.0f;
        public float SparkConeDegrees = 60f;
        public float FlashRingDuration = 0.08f;

        [Header("Squash & Stretch")]
        public float SquashRecoverSeconds = 0.10f;
        public float ActiveStretchPercent = 0.12f;

        [Header("Slow Motion")]
        public float KoSlowMoScale = 0.3f;
        public float KoSlowMoDuration = 1.0f;
        public float DebugSlowMoScale = 0.25f;

        [Header("Block Feel")]
        public float BlockSparkRatio;
        public float BlockShakeRatio;
        public float BlockShieldWidth;
        public float BlockShieldHeight;

        public StrengthFeelProfile GetProfile(AttackStrength strength, bool isKo = false)
        {
            if (isKo)
            {
                return Ko;
            }

            switch (strength)
            {
                case AttackStrength.Heavy:
                    return Heavy;
                case AttackStrength.Medium:
                    return Medium;
                case AttackStrength.Light:
                default:
                    return Light;
            }
        }
    }
}
