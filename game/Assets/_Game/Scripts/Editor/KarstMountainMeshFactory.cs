using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GamePK.EditorTools
{
    internal readonly struct KarstPillarSpec
    {
        public float CenterX { get; }
        public float BaseY { get; }
        public float CloudLineY { get; }
        public float TopY { get; }
        public float BaseHalfWidth { get; }
        public float TopHalfWidth { get; }
        public float LeanX { get; }
        public float Seed { get; }
        public bool FlatCrown { get; }

        public KarstPillarSpec(
            float centerX,
            float baseY,
            float cloudLineY,
            float topY,
            float baseHalfWidth,
            float topHalfWidth,
            float leanX,
            float seed,
            bool flatCrown = false)
        {
            CenterX = centerX;
            BaseY = baseY;
            CloudLineY = cloudLineY;
            TopY = topY;
            BaseHalfWidth = baseHalfWidth;
            TopHalfWidth = topHalfWidth;
            LeanX = leanX;
            Seed = seed;
            FlatCrown = flatCrown;
        }

        public Vector2 EvaluateEdgePointAtWorldY(float worldY, float sideSign)
        {
            float clampedY = Mathf.Clamp(worldY, BaseY, TopY);
            EvaluateWorldYBounds(clampedY, out float leftX, out float rightX);
            return new Vector2(sideSign < 0f ? leftX : rightX, clampedY);
        }

        public void EvaluateWorldYBounds(float worldY, out float leftX, out float rightX)
        {
            float visSpan = Mathf.Max(0.5f, TopY - CloudLineY);
            float visT = Mathf.Clamp01((worldY - CloudLineY) / visSpan);
            float axisX = CenterX + LeanX * visT;
            float baseHalf = Mathf.Lerp(BaseHalfWidth, TopHalfWidth, Mathf.Pow(visT, 0.78f));

            // Vách đá dựng đứng có bậc gồ ghề góc cạnh kiểu Hoàng Sơn / Trương Gia Giới (nghiêng tổng thể < 15°).
            float cragMask = Mathf.Sin(visT * Mathf.PI);
            float rawL =
                Mathf.Sin(visT * Mathf.PI * 5.8f + Seed * 1.37f) * 0.16f +
                Mathf.Sin(visT * Mathf.PI * 13.2f + Seed * 2.91f) * 0.08f;
            float rawR =
                Mathf.Sin(visT * Mathf.PI * 5.1f + Seed * 2.19f + 1.5f) * 0.16f +
                Mathf.Sin(visT * Mathf.PI * 12.1f + Seed * 3.43f) * 0.08f;

            // Làm sắc nếp bậc đá bằng hàm lũy thừa để vách gãy khúc như đá tự nhiên thay vì trơn láng.
            float leftNotch = Mathf.Sign(rawL) * Mathf.Pow(Mathf.Abs(rawL), 0.78f) * 0.55f;
            float rightNotch = Mathf.Sign(rawR) * Mathf.Pow(Mathf.Abs(rawR), 0.78f) * 0.55f;

            float leftHalf = Mathf.Max(TopHalfWidth * 0.60f, baseHalf * (1f + leftNotch * cragMask));
            float rightHalf = Mathf.Max(TopHalfWidth * 0.60f, baseHalf * (1f + rightNotch * cragMask));
            leftX = axisX - leftHalf;
            rightX = axisX + rightHalf;
        }
    }

    internal static class KarstMountainMeshFactory
    {
        private const int VerticalSegments = 20;

        public static Mesh CreateOrUpdateKarstPillarsMesh(string assetPath, KarstPillarSpec[] pillars)
        {
            List<Vector3> verts = new List<Vector3>(pillars.Length * 56);
            List<Vector2> uvs = new List<Vector2>(pillars.Length * 56);
            List<int> tris = new List<int>(pillars.Length * 140);

            for (int p = 0; p < pillars.Length; p++)
            {
                AppendPillar(verts, uvs, tris, pillars[p]);
            }

            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
                AssetDatabase.CreateAsset(mesh, assetPath);
            }

            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void AppendPillar(
            List<Vector3> verts,
            List<Vector2> uvs,
            List<int> tris,
            KarstPillarSpec spec)
        {
            int startIndex = verts.Count;
            float visHeight = Mathf.Max(0.5f, spec.TopY - spec.CloudLineY);
            float shoulderY = spec.TopY - visHeight * (spec.FlatCrown ? 0.06f : 0.11f);

            // Chân ngầm sâu dưới biển mây để không bao giờ lộ đáy cắt ngang.
            spec.EvaluateWorldYBounds(spec.BaseY, out float baseL, out float baseR);
            verts.Add(new Vector3(baseL, spec.BaseY, 0f));
            verts.Add(new Vector3(baseR, spec.BaseY, 0f));
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));

            // Thân cột đá nhô khỏi biển mây chia 20 bậc vách gồ ghề.
            for (int i = 0; i <= VerticalSegments; i++)
            {
                float frac = (float)i / VerticalSegments;
                float y = Mathf.Lerp(spec.CloudLineY, shoulderY, frac);
                float uvY = Mathf.Lerp(0.05f, spec.FlatCrown ? 0.94f : 0.89f, frac);
                spec.EvaluateWorldYBounds(y, out float leftX, out float rightX);

                verts.Add(new Vector3(leftX, y, 0f));
                verts.Add(new Vector3(rightX, y, 0f));
                uvs.Add(new Vector2(0f, uvY));
                uvs.Add(new Vector2(1f, uvY));

                int prevRow = startIndex + i * 2;
                int curRow = prevRow + 2;
                AddQuad(tris, prevRow, curRow, curRow + 1, prevRow + 1);
            }

            // Chỏm đỉnh đá khía góc cạnh hoặc chỏm bằng bậc thang kiểu Trương Gia Giới.
            int shoulderLeft = startIndex + (VerticalSegments + 1) * 2;
            int shoulderRight = shoulderLeft + 1;
            Vector3 sL = verts[shoulderLeft];
            Vector3 sR = verts[shoulderRight];

            float peakOffset = Mathf.Sin(spec.Seed * 3.1f) * 0.22f;
            float topW = sR.x - sL.x;

            if (spec.FlatCrown)
            {
                float c1X = Mathf.Lerp(sL.x, sR.x, 0.20f);
                float c2X = Mathf.Lerp(sL.x, sR.x, 0.48f + peakOffset * 0.35f);
                float c3X = Mathf.Lerp(sL.x, sR.x, 0.82f);
                float c1Y = spec.TopY - visHeight * 0.025f;
                float c2Y = spec.TopY;
                float c3Y = spec.TopY - visHeight * 0.038f;

                int i1 = verts.Count;
                verts.Add(new Vector3(c1X, c1Y, 0f));
                uvs.Add(new Vector2(0.20f, 0.98f));
                int i2 = verts.Count;
                verts.Add(new Vector3(c2X, c2Y, 0f));
                uvs.Add(new Vector2(0.48f, 1.0f));
                int i3 = verts.Count;
                verts.Add(new Vector3(c3X, c3Y, 0f));
                uvs.Add(new Vector2(0.82f, 0.96f));

                AddTri(tris, shoulderLeft, i1, i2);
                AddTri(tris, shoulderLeft, i2, shoulderRight);
                AddTri(tris, i2, i3, shoulderRight);
            }
            else
            {
                float apexX = (sL.x + sR.x) * 0.5f + topW * peakOffset;
                float subX = Mathf.Lerp(sL.x, sR.x, peakOffset >= 0f ? 0.22f : 0.78f);
                float subY = spec.TopY - visHeight * 0.062f;

                int apexIdx = verts.Count;
                verts.Add(new Vector3(apexX, spec.TopY, 0f));
                uvs.Add(new Vector2(0.5f + peakOffset, 1.0f));
                int subIdx = verts.Count;
                verts.Add(new Vector3(subX, subY, 0f));
                uvs.Add(new Vector2(peakOffset >= 0f ? 0.22f : 0.78f, 0.94f));

                if (peakOffset >= 0f)
                {
                    AddTri(tris, shoulderLeft, subIdx, apexIdx);
                    AddTri(tris, shoulderLeft, apexIdx, shoulderRight);
                }
                else
                {
                    AddTri(tris, shoulderLeft, apexIdx, shoulderRight);
                    AddTri(tris, apexIdx, subIdx, shoulderRight);
                }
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

        private static void AddTri(List<int> tris, int a, int b, int c)
        {
            tris.Add(a);
            tris.Add(b);
            tris.Add(c);
        }
    }
}
