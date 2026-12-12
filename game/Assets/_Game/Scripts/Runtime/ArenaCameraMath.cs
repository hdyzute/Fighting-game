using UnityEngine;

namespace GamePK.Runtime
{
    public readonly struct ArenaCameraPose
    {
        public Vector3 Position { get; }
        public Vector3 LookAt { get; }

        public ArenaCameraPose(Vector3 position, Vector3 lookAt)
        {
            Position = position;
            LookAt = lookAt;
        }
    }

    public static class ArenaCameraMath
    {
        public const float DefaultFovDeg = 30f;
        public const float DefaultAspect = 16f / 9f;
        public const float FighterHeightMeters = 1.80f;
        public const float TargetCharacterHeightFraction = 0.43f;
        public const float FighterHalfWidthMeters = 0.45f;
        public const float HorizontalMarginMeters = 0.50f;
        public const float TopHeadMarginMeters = 0.30f;
        public const float CameraBaseY = 1.18f;
        public const float LookAtBaseY = 1.48f;
        public const float StageVisualHalfWidth = 9.30f;

        public static ArenaCameraPose ComputePose(
            float p1X,
            float p1Y,
            float p2X,
            float p2Y,
            float stageEdgeHalfWidth = StageVisualHalfWidth,
            float verticalFovDeg = DefaultFovDeg,
            float aspect = DefaultAspect)
        {
            float safeAspect = Mathf.Max(0.5f, aspect);
            float halfFovRad = Mathf.Clamp(verticalFovDeg, 10f, 80f) * 0.5f * Mathf.Deg2Rad;
            float tanHalfFov = Mathf.Tan(halfFovRad);

            // Cự ly mặc định sao cho nhân vật cao ~43% chiều cao màn hình (trong khoảng 40-45%).
            float baseVisibleHeight = FighterHeightMeters / TargetCharacterHeightFraction;
            float baseDist = (baseVisibleHeight * 0.5f) / tanHalfFov;

            // Lùi camera khi hai người tách xa để luôn thấy đủ cả hai kèm 0,5 m dư mỗi bên.
            float halfSeparation = Mathf.Abs(p2X - p1X) * 0.5f;
            float requiredHalfWidth = halfSeparation + FighterHalfWidthMeters + HorizontalMarginMeters;
            float widthDist = requiredHalfWidth / (tanHalfFov * safeAspect);

            // Bảo đảm đầu nhân vật lúc nhảy cao nhất không bị cắt khỏi mép trên.
            float maxY = Mathf.Max(0f, Mathf.Max(p1Y, p2Y));
            float camY = CameraBaseY + maxY * 0.32f;
            float lookY = LookAtBaseY + maxY * 0.42f;
            float requiredTopY = maxY + FighterHeightMeters + TopHeadMarginMeters;

            float dist = Mathf.Max(baseDist, widthDist);
            float pitchRad = Mathf.Atan2(lookY - camY, dist);
            float tanTopAngle = Mathf.Tan(halfFovRad + pitchRad);
            float topNeededSpan = requiredTopY - camY;
            if (tanTopAngle > 0.01f && topNeededSpan > 0f)
            {
                float heightDist = topNeededSpan / tanTopAngle;
                if (heightDist > dist)
                {
                    dist = heightDist;
                }
            }

            // Giới hạn ngang để mép khung hình không bao giờ lộ khoảng trống ngoài đài đá.
            float visibleHalfWidth = dist * tanHalfFov * safeAspect;
            float maxCamX = Mathf.Max(0f, stageEdgeHalfWidth - visibleHalfWidth);
            float midpointX = (p1X + p2X) * 0.5f;
            float camX = Mathf.Clamp(midpointX, -maxCamX, maxCamX);

            Vector3 pos = new Vector3(camX, camY, -dist);
            Vector3 target = new Vector3(camX, lookY, 0f);
            return new ArenaCameraPose(pos, target);
        }

        public static void GetFrustumBoundsAtZ0(
            ArenaCameraPose pose,
            float verticalFovDeg,
            float aspect,
            out float minX,
            out float maxX,
            out float minY,
            out float maxY)
        {
            float dist = Mathf.Max(0.1f, -pose.Position.z);
            float halfFovRad = verticalFovDeg * 0.5f * Mathf.Deg2Rad;
            float pitchRad = Mathf.Atan2(pose.LookAt.y - pose.Position.y, dist);

            float halfWidth = dist * Mathf.Tan(halfFovRad) * aspect;
            minX = pose.Position.x - halfWidth;
            maxX = pose.Position.x + halfWidth;
            minY = pose.Position.y - dist * Mathf.Tan(halfFovRad - pitchRad);
            maxY = pose.Position.y + dist * Mathf.Tan(halfFovRad + pitchRad);
        }
    }
}
