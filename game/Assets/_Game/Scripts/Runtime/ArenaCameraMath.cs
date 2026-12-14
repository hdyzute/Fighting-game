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
        public const float TargetCharacterHeightFraction = 0.45f;
        public const float FighterHalfWidthMeters = 0.45f;
        public const float HorizontalMarginMeters = 0.50f;
        public const float TopHeadMarginMeters = 0.30f;
        public const float CameraBaseY = 1.18f;
        public const float LookAtBaseY = 1.48f;
        public const float StageVisualHalfWidth = 9.30f;

        // Vùng an toàn HUD cho camera (chừa thanh máu trên, thanh nộ dưới và mép khung hình).
        public const float TopHudMarginFraction = 0.13f;
        public const float BottomHudMarginFraction = 0.11f;
        public const float NormalBottomExtraMarginFraction = 0.03f;
        public const float EdgeSafeMarginFraction = 0.05f;
        public const float SuperCasterHalfWidthMeters = 0.55f;
        public const float SuperCasterHeightMeters = 2.25f;
        public const float SuperPitchRad = 0.025f;
        public const int SuperReturnTicks = 12;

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

            // Khi cả hai đứng đất giữ nguyên vị trí camera của TASK-018; khi có người nhảy giữ chân người thấp trên thanh nộ + 3% và đầu người nhảy dưới thanh máu.
            float maxY = Mathf.Max(0f, Mathf.Max(p1Y, p2Y));
            float minY = Mathf.Max(0f, Mathf.Min(p1Y, p2Y));
            float camY = CameraBaseY + maxY * 0.32f;
            float lookY = LookAtBaseY + maxY * 0.42f;
            float dist = Mathf.Max(baseDist, widthDist);

            if (maxY > 0.0001f)
            {
                const float bottomSafe = BottomHudMarginFraction + NormalBottomExtraMarginFraction + 0.005f;
                const float topSafe = TopHudMarginFraction + 0.01f;
                float usableVertical = Mathf.Max(0.25f, 1f - bottomSafe - topSafe);
                float lookOffset = LookAtBaseY - CameraBaseY;
                float upperHeadY = maxY + FighterHeightMeters;
                float requiredVisibleHeight = (upperHeadY - minY) / usableVertical;

                float pitchRad = Mathf.Atan2(lookOffset, dist);
                float tanDown = Mathf.Tan(halfFovRad - pitchRad);
                float tanUp = Mathf.Tan(halfFovRad + pitchRad);
                float verticalDist = requiredVisibleHeight / Mathf.Max(0.1f, tanDown + tanUp);
                if (verticalDist > dist)
                {
                    dist = verticalDist;
                }

                pitchRad = Mathf.Atan2(lookOffset, dist);
                tanDown = Mathf.Tan(halfFovRad - pitchRad);
                tanUp = Mathf.Tan(halfFovRad + pitchRad);
                float visibleHeight = dist * (tanDown + tanUp);
                float camYMax = minY + dist * tanDown - bottomSafe * visibleHeight;
                float camYMin = upperHeadY - dist * tanUp + topSafe * visibleHeight;

                if (camYMin > camYMax)
                {
                    dist = requiredVisibleHeight / Mathf.Max(0.1f, tanDown + tanUp);
                    pitchRad = Mathf.Atan2(lookOffset, dist);
                    tanDown = Mathf.Tan(halfFovRad - pitchRad);
                    tanUp = Mathf.Tan(halfFovRad + pitchRad);
                    visibleHeight = dist * (tanDown + tanUp);
                    camYMax = minY + dist * tanDown - bottomSafe * visibleHeight;
                    camYMin = upperHeadY - dist * tanUp + topSafe * visibleHeight;
                }

                camY = Mathf.Clamp(camY, camYMin, camYMax);
                lookY = camY + lookOffset;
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

        public static ArenaCameraPose ComputeSuperPose(
            float casterX,
            float casterY,
            float opponentX,
            float opponentY,
            float stageEdgeHalfWidth = StageVisualHalfWidth,
            float verticalFovDeg = DefaultFovDeg,
            float aspect = DefaultAspect)
        {
            float safeAspect = Mathf.Max(0.5f, aspect);
            float halfFovRad = Mathf.Clamp(verticalFovDeg, 10f, 80f) * 0.5f * Mathf.Deg2Rad;
            float tanHalfFov = Mathf.Tan(halfFovRad);
            float pitchRad = SuperPitchRad;
            float tanDown = Mathf.Tan(halfFovRad - pitchRad);
            float tanUp = Mathf.Tan(halfFovRad + pitchRad);
            float verticalFactor = tanDown + tanUp;

            float bottomSafe = BottomHudMarginFraction + EdgeSafeMarginFraction;
            float topSafe = TopHudMarginFraction + EdgeSafeMarginFraction;
            float usableVerticalFraction = Mathf.Max(0.25f, 1f - bottomSafe - topSafe);

            // Cự ly zoom đủ gần để tạo kịch tính nhưng vẫn giữ trọn người tung chiêu + kiếm trong vùng an toàn.
            float requiredVisibleHeight = (SuperCasterHeightMeters / usableVerticalFraction) * 1.03f;
            float vertDist = requiredVisibleHeight / Mathf.Max(0.1f, verticalFactor);

            // Đồng thời giữ đối thủ ít nhất một phần trong khung hình và chừa 5% mép hai bên.
            float leftMost = Mathf.Min(casterX - SuperCasterHalfWidthMeters, opponentX - 0.15f);
            float rightMost = Mathf.Max(casterX + SuperCasterHalfWidthMeters, opponentX + 0.15f);
            float horizontalSpan = rightMost - leftMost;
            float usableWidthFraction = 1f - 2f * EdgeSafeMarginFraction;
            float horizDist = (horizontalSpan / usableWidthFraction) / (2f * tanHalfFov * safeAspect);

            float maxStageDist = (stageEdgeHalfWidth / (tanHalfFov * safeAspect)) * 0.99f;
            float dist = Mathf.Clamp(Mathf.Max(vertDist, horizDist), vertDist, Mathf.Max(vertDist, maxStageDist));

            float visibleHalfWidth = dist * tanHalfFov * safeAspect;
            float visibleWidth = visibleHalfWidth * 2f;
            float sidePad = visibleWidth * EdgeSafeMarginFraction;

            // Đặt trọng tâm nghiêng về người tung tuyệt kỹ (65% caster, 35% đối thủ), rồi kẹp trong giới hạn an toàn.
            float desiredCamX = Mathf.Lerp(casterX, opponentX, 0.35f);

            float casterMinCamX = (casterX + SuperCasterHalfWidthMeters) - (visibleHalfWidth - sidePad);
            float casterMaxCamX = (casterX - SuperCasterHalfWidthMeters) + (visibleHalfWidth - sidePad);
            if (casterMinCamX <= casterMaxCamX)
            {
                desiredCamX = Mathf.Clamp(desiredCamX, casterMinCamX, casterMaxCamX);
            }

            // Bảo đảm đối thủ nằm ít nhất một phần trong khung hình.
            float oppMinCamX = opponentX - (visibleHalfWidth - 0.15f);
            float oppMaxCamX = opponentX + (visibleHalfWidth - 0.15f);
            float combinedMin = Mathf.Max(casterMinCamX, oppMinCamX);
            float combinedMax = Mathf.Min(casterMaxCamX, oppMaxCamX);
            if (combinedMin <= combinedMax)
            {
                desiredCamX = Mathf.Clamp(desiredCamX, combinedMin, combinedMax);
            }

            float maxCamX = Mathf.Max(0f, stageEdgeHalfWidth - visibleHalfWidth);
            float camX = Mathf.Clamp(desiredCamX, -maxCamX, maxCamX);

            // Căn giữa dọc người tung chiêu vào đúng giữa vùng an toàn (trên thanh nộ, dưới thanh máu).
            float downSpan = dist * tanDown;
            float upSpan = dist * tanUp;
            float visibleHeight = downSpan + upSpan;
            float casterBottom = Mathf.Max(0f, casterY);
            float casterTop = casterBottom + SuperCasterHeightMeters;

            float camYLow = casterTop - upSpan + topSafe * visibleHeight;
            float camYHigh = casterBottom + downSpan - bottomSafe * visibleHeight;
            float camY = (camYLow + camYHigh) * 0.5f;
            float lookY = camY + dist * Mathf.Tan(pitchRad);

            return new ArenaCameraPose(new Vector3(camX, camY, -dist), new Vector3(camX, lookY, 0f));
        }

        public static ArenaCameraPose AdvanceSuperReturn(
            ref ArenaCameraPose lastSuperPose,
            ArenaCameraPose normalPose,
            bool inSuperFreeze,
            ArenaCameraPose currentSuperPose,
            ref int returnTicksRemaining)
        {
            if (inSuperFreeze)
            {
                lastSuperPose = currentSuperPose;
                returnTicksRemaining = SuperReturnTicks;
                return currentSuperPose;
            }

            if (returnTicksRemaining <= 0)
            {
                return normalPose;
            }

            returnTicksRemaining--;
            float linearT = 1f - (returnTicksRemaining / (float)SuperReturnTicks);
            float smoothT = linearT * linearT * (3f - 2f * linearT);
            Vector3 pos = Vector3.Lerp(lastSuperPose.Position, normalPose.Position, smoothT);
            Vector3 look = Vector3.Lerp(lastSuperPose.LookAt, normalPose.LookAt, smoothT);
            return new ArenaCameraPose(pos, look);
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
