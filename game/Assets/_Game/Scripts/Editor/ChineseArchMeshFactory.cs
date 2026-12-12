using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    internal static class ChineseArchMeshFactory
    {
        public static Mesh CreateOrUpdateCurvedRoofMesh(
            string assetPath,
            float spanX,
            float depthZ,
            float ridgeHeight,
            float eaveLift,
            float thickness)
        {
            const int segX = 24;
            const int segZ = 8;

            List<Vector3> verts = new List<Vector3>(512);
            List<int> tris = new List<int>(1024);

            int cols = segX + 1;

            // Mặt trên mái cong: dốc lõm từ sống mái ra hiên, hai đầu hất vểnh kiểu mái cổ Trung Hoa.
            for (int iz = 0; iz <= segZ; iz++)
            {
                float vz = (iz / (float)segZ) * 2f - 1f;
                float absZ = Mathf.Abs(vz);
                for (int ix = 0; ix <= segX; ix++)
                {
                    float ux = (ix / (float)segX) * 2f - 1f;
                    float absX = Mathf.Abs(ux);

                    float flare = 1f + 0.14f * absZ * Mathf.Pow(absX, 1.8f);
                    float x = ux * (spanX * 0.5f) * flare;
                    float z = vz * (depthZ * 0.5f) * (1f + 0.08f * Mathf.Pow(absX, 2.0f));
                    float slopeY = ridgeHeight * Mathf.Pow(1f - absZ, 1.42f);
                    float endUpY = eaveLift * Mathf.Pow(absX, 2.35f) * (0.55f + 0.45f * absZ);
                    verts.Add(new Vector3(x, slopeY + endUpY, z));
                }
            }

            // Mặt dưới mái (dịch xuống theo độ dày mái).
            int bottomOffset = verts.Count;
            for (int i = 0; i < bottomOffset; i++)
            {
                Vector3 v = verts[i];
                verts.Add(new Vector3(v.x, v.y - thickness, v.z));
            }

            // Nối tam giác mặt trên và mặt dưới.
            for (int iz = 0; iz < segZ; iz++)
            {
                for (int ix = 0; ix < segX; ix++)
                {
                    int a = iz * cols + ix;
                    int b = a + 1;
                    int c = a + cols;
                    int d = c + 1;
                    AddQuad(tris, a, c, d, b);

                    int ba = bottomOffset + a;
                    int bb = bottomOffset + b;
                    int bc = bottomOffset + c;
                    int bd = bottomOffset + d;
                    AddQuad(tris, ba, bb, bd, bc);
                }
            }

            // Bịt 4 viền xung quanh mái (hiên trước, hiên sau, đầu trái, đầu phải).
            for (int ix = 0; ix < segX; ix++)
            {
                int frontA = ix;
                int frontB = ix + 1;
                AddQuad(tris, frontA, frontB, bottomOffset + frontB, bottomOffset + frontA);

                int backA = segZ * cols + ix;
                int backB = backA + 1;
                AddQuad(tris, backB, backA, bottomOffset + backA, bottomOffset + backB);
            }

            for (int iz = 0; iz < segZ; iz++)
            {
                int leftA = iz * cols;
                int leftB = (iz + 1) * cols;
                AddQuad(tris, leftB, leftA, bottomOffset + leftA, bottomOffset + leftB);

                int rightA = iz * cols + segX;
                int rightB = (iz + 1) * cols + segX;
                AddQuad(tris, rightA, rightB, bottomOffset + rightB, bottomOffset + rightA);
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, tris);
        }

        public static Mesh CreateOrUpdateCloudWingMesh(
            string assetPath,
            float halfSpanX,
            float heightY,
            float thicknessZ)
        {
            const int segX = 20;
            List<Vector3> verts = new List<Vector3>(128);
            List<int> tris = new List<int>(256);

            int cols = segX + 1;
            float halfZ = thicknessZ * 0.5f;

            // Tạo tấm vân bản (cánh mây) có viền lượn sóng mây hai đầu cho cột Hoa Biểu.
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? -halfZ : halfZ;
                for (int ix = 0; ix <= segX; ix++)
                {
                    float u = (ix / (float)segX) * 2f - 1f;
                    float absU = Mathf.Abs(u);
                    float x = u * halfSpanX;
                    float taper = 1f - 0.52f * Mathf.Pow(absU, 1.6f);
                    float wave = 0.22f * Mathf.Sin(absU * Mathf.PI * 3.0f) * (1f - absU * 0.4f);
                    float topY = heightY * (0.5f * taper + wave * 0.35f + 0.14f * Mathf.Pow(absU, 2.2f));
                    float botY = -heightY * (0.45f * taper - wave * 0.28f - 0.08f * Mathf.Pow(absU, 2.0f));
                    verts.Add(new Vector3(x, botY, z));
                    verts.Add(new Vector3(x, topY, z));
                }
            }

            int backBase = cols * 2;
            for (int ix = 0; ix < segX; ix++)
            {
                int f0 = ix * 2;
                int f1 = f0 + 1;
                int f2 = f0 + 2;
                int f3 = f0 + 3;
                AddQuad(tris, f0, f1, f3, f2);

                int b0 = backBase + f0;
                int b1 = backBase + f1;
                int b2 = backBase + f2;
                int b3 = backBase + f3;
                AddQuad(tris, b0, b2, b3, b1);

                AddQuad(tris, f1, b1, b3, f3);
                AddQuad(tris, f0, f2, b2, b0);
            }

            AddQuad(tris, 0, backBase, backBase + 1, 1);
            int last = (cols - 1) * 2;
            AddQuad(tris, last, last + 1, backBase + last + 1, backBase + last);

            return SaveOrUpdateMeshAsset(assetPath, verts, tris);
        }

        public static Mesh CreateOrUpdatePineSilhouetteMesh(string assetPath, float leanSign)
        {
            List<Vector3> verts = new List<Vector3>(160);
            List<int> tris = new List<int>(240);

            // Gốc rễ cắm sâu vào vách đá (-0.24..0), thân tùng uốn vươn ngang ra ngoài vực kiểu Nghênh Khách Tùng Hoàng Sơn.
            AddTaperedBar(verts, tris, new Vector2(-leanSign * 0.22f, -0.18f), new Vector2(leanSign * 0.24f, 0.52f), 0.16f, 0.11f);
            AddTaperedBar(verts, tris, new Vector2(leanSign * 0.22f, 0.50f), new Vector2(leanSign * 0.92f, 1.12f), 0.11f, 0.075f);
            AddTaperedBar(verts, tris, new Vector2(leanSign * 0.88f, 1.08f), new Vector2(leanSign * 0.68f, 1.78f), 0.075f, 0.045f);
            AddTaperedBar(verts, tris, new Vector2(leanSign * 0.66f, 0.92f), new Vector2(leanSign * 1.76f, 1.04f), 0.075f, 0.038f);
            AddTaperedBar(verts, tris, new Vector2(leanSign * 0.52f, 1.24f), new Vector2(-leanSign * 0.26f, 1.48f), 0.065f, 0.032f);

            // 4 tán lá tùng dẹt ngang xếp tầng vươn ra ngoài vách đá.
            AddPineCanopy(verts, tris, new Vector2(leanSign * 1.82f, 1.08f), 0.96f, 0.26f);
            AddPineCanopy(verts, tris, new Vector2(-leanSign * 0.28f, 1.52f), 0.72f, 0.22f);
            AddPineCanopy(verts, tris, new Vector2(leanSign * 0.72f, 1.84f), 1.02f, 0.28f);
            AddPineCanopy(verts, tris, new Vector2(leanSign * 1.32f, 1.48f), 0.74f, 0.22f);

            return SaveOrUpdateMeshAsset(assetPath, verts, tris);
        }

        private static void AddTaperedBar(
            List<Vector3> verts,
            List<int> tris,
            Vector2 start,
            Vector2 end,
            float wStart,
            float wEnd)
        {
            Vector2 dir = (end - start).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            int baseIdx = verts.Count;

            verts.Add(new Vector3(start.x - perp.x * wStart, start.y - perp.y * wStart, 0f));
            verts.Add(new Vector3(start.x + perp.x * wStart, start.y + perp.y * wStart, 0f));
            verts.Add(new Vector3(end.x + perp.x * wEnd, end.y + perp.y * wEnd, 0f));
            verts.Add(new Vector3(end.x - perp.x * wEnd, end.y - perp.y * wEnd, 0f));
            AddQuad(tris, baseIdx, baseIdx + 1, baseIdx + 2, baseIdx + 3);
        }

        private static void AddPineCanopy(
            List<Vector3> verts,
            List<int> tris,
            Vector2 center,
            float halfW,
            float height)
        {
            const int lobes = 10;
            int centerIdx = verts.Count;
            verts.Add(new Vector3(center.x, center.y + height * 0.20f, 0f));

            for (int i = 0; i <= lobes; i++)
            {
                float t = i / (float)lobes;
                float angle = t * Mathf.PI * 2f;
                float rx = halfW * (0.86f + 0.18f * Mathf.Sin(angle * 3f + 0.6f));
                float ry = height * (Mathf.Sin(angle) > 0f ? 0.95f : 0.36f);
                verts.Add(new Vector3(center.x + Mathf.Cos(angle) * rx, center.y + Mathf.Sin(angle) * ry, 0f));
            }

            for (int i = 0; i < lobes; i++)
            {
                // Xoay thuận chiều kim đồng hồ hướng về camera (-Z) để không bị back-face cull.
                tris.Add(centerIdx);
                tris.Add(centerIdx + 2 + i);
                tris.Add(centerIdx + 1 + i);
            }
        }

        private static void AddQuad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a);
            tris.Add(b);
            tris.Add(c);
            tris.Add(a);
            tris.Add(c);
            tris.Add(d);
        }

        private static Mesh SaveOrUpdateMeshAsset(string assetPath, List<Vector3> verts, List<int> tris)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
                AssetDatabase.CreateAsset(mesh, assetPath);
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }
    }
}
