using System.Collections.Generic;
using UnityEngine;

namespace GamePK.Runtime
{
    /// <summary>
    /// Dựng mesh kiếm thẳng Trung Hoa (Jian) cho Lăng Sương:
    /// lưỡi hai cạnh mặt cắt hình thoi có gờ sống giữa, chắn kiếm bông tuyết/thoi nhỏ, chuôi 20cm và núm tròn.
    /// </summary>
    public static class JianSwordMeshFactory
    {
        public const float BladeLength = SwordVisual.BladeLength; // 0.92 m giữ đúng độ dài kiếm hiện tại
        public const float GripLength = 0.20f;
        public const float BladeWidth = 0.036f;   // 3.6 cm
        public const float BladeDepth = 0.009f;   // 0.9 cm ở sống giữa
        public const float GuardWidth = 0.086f;   // 8.6 cm (<= 9 cm)

        public static Mesh BuildBladeMesh()
        {
            // Lưỡi bắt đầu từ y = 0.04 tới mũi y = 0.04 + 0.92 = 0.96 (mặt cắt hình thoi 4 đỉnh).
            float y0 = 0.04f;
            float yMid = y0 + BladeLength * 0.78f;
            float yShoulder = y0 + BladeLength - 0.08f;
            float yTip = y0 + BladeLength;

            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            Vector3[] r0 = DiamondRing(y0, BladeWidth * 0.5f, BladeDepth * 0.5f);
            Vector3[] r1 = DiamondRing(yMid, BladeWidth * 0.44f, BladeDepth * 0.44f);
            Vector3[] r2 = DiamondRing(yShoulder, BladeWidth * 0.36f, BladeDepth * 0.36f);
            Vector3 tip = new Vector3(0f, yTip, 0f);

            AddFlatRingBand(verts, tris, r0, r1);
            AddFlatRingBand(verts, tris, r1, r2);
            AddFlatTip(verts, tris, r2, tip);
            AddFlatCap(verts, tris, r0, flip: true);

            return FinalizeMesh("JianBladeMesh", verts, tris);
        }

        public static Mesh BuildGuardMesh()
        {
            // Chắn kiếm hình bông tuyết 6 cánh cách điệu + lõi thoi trung tâm, rộng <= 8.6 cm.
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            float cy = 0.042f;
            // Lõi thoi ôm sát gốc lưỡi.
            AddOctaPrism(verts, tris, new Vector3(0f, cy, 0f), 0.028f, 0.014f, 0.016f);

            // 6 cánh bông tuyết đối xứng quanh mặt phẳng XY (lưỡi nằm trong XY, sống theo Z).
            for (int i = 0; i < 6; i++)
            {
                float angleRad = (i * 60f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad) * 0.72f, 0f);
                float armLen = (i == 0 || i == 3) ? GuardWidth * 0.5f : GuardWidth * 0.38f;
                AddCrystalSpike(verts, tris, new Vector3(0f, cy, 0f), dir.normalized, armLen, 0.0085f, 0.0065f);
            }

            return FinalizeMesh("JianGuardMesh", verts, tris);
        }

        public static Mesh BuildGripMesh()
        {
            // Chuôi dài 20 cm (y = -0.16 đến y = +0.04), mặt cắt bát giác dẹt dễ cầm.
            float yBot = 0.04f - GripLength;
            float yTop = 0.04f;
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            Vector3[] rBot = OctagonRing(yBot, 0.013f, 0.010f);
            Vector3[] rMid = OctagonRing((yBot + yTop) * 0.5f, 0.0145f, 0.0115f);
            Vector3[] rTop = OctagonRing(yTop, 0.0135f, 0.0105f);

            AddFlatRingBand(verts, tris, rBot, rMid);
            AddFlatRingBand(verts, tris, rMid, rTop);
            AddFlatCap(verts, tris, rBot, flip: true);
            AddFlatCap(verts, tris, rTop, flip: false);

            return FinalizeMesh("JianGripMesh", verts, tris);
        }

        public static Mesh BuildPommelMesh()
        {
            // Núm chuôi tròn nhỏ màu bạc ở đuôi chuôi (y = -0.174).
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            AddOctaPrism(verts, tris, new Vector3(0f, 0.04f - GripLength - 0.014f, 0f), 0.018f, 0.017f, 0.016f);
            return FinalizeMesh("JianPommelMesh", verts, tris);
        }

        public static Mesh BuildTasselMesh()
        {
            // Tua kiếm thuôn dài 15 cm rủ theo -Y từ gốc (0, 0, 0).
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();

            Vector3[] r0 = OctagonRing(-0.015f, 0.006f, 0.006f);
            Vector3[] r1 = OctagonRing(-0.055f, 0.011f, 0.011f);
            Vector3[] r2 = OctagonRing(-0.145f, 0.016f, 0.016f);
            Vector3 top = Vector3.zero;
            Vector3 bot = new Vector3(0f, -0.16f, 0f);

            AddFlatTip(verts, tris, r0, top, flipWinding: true);
            AddFlatRingBand(verts, tris, r1, r0);
            AddFlatRingBand(verts, tris, r2, r1);
            AddFlatTip(verts, tris, r2, bot, flipWinding: false);

            return FinalizeMesh("JianTasselMesh", verts, tris);
        }

        private static Vector3[] DiamondRing(float y, float halfW, float halfD)
        {
            return new[]
            {
                new Vector3(halfW, y, 0f),
                new Vector3(0f, y, halfD),
                new Vector3(-halfW, y, 0f),
                new Vector3(0f, y, -halfD)
            };
        }

        private static Vector3[] OctagonRing(float y, float rx, float rz)
        {
            Vector3[] ring = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float a = i * (Mathf.PI * 0.25f);
                ring[i] = new Vector3(Mathf.Cos(a) * rx, y, Mathf.Sin(a) * rz);
            }

            return ring;
        }

        private static void AddOctaPrism(List<Vector3> verts, List<int> tris, Vector3 center, float rx, float ry, float rz)
        {
            Vector3[] mid = OctagonRing(center.y, rx, rz);
            for (int i = 0; i < mid.Length; i++) mid[i].x += center.x;
            for (int i = 0; i < mid.Length; i++) mid[i].z += center.z;
            Vector3 top = center + new Vector3(0f, ry, 0f);
            Vector3 bot = center - new Vector3(0f, ry, 0f);
            AddFlatTip(verts, tris, mid, top, flipWinding: false);
            AddFlatTip(verts, tris, mid, bot, flipWinding: true);
        }

        private static void AddCrystalSpike(
            List<Vector3> verts,
            List<int> tris,
            Vector3 origin,
            Vector3 dir,
            float length,
            float halfW,
            float halfZ)
        {
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;
            Vector3 fwd = Vector3.forward;
            Vector3 baseC = origin + dir * (length * 0.22f);
            Vector3 tip = origin + dir * length;

            Vector3[] ring =
            {
                baseC + perp * halfW,
                baseC + fwd * halfZ,
                baseC - perp * halfW,
                baseC - fwd * halfZ
            };

            AddFlatTip(verts, tris, ring, tip, flipWinding: false);
            AddFlatTip(verts, tris, ring, origin, flipWinding: true);
        }

        private static void AddFlatRingBand(List<Vector3> verts, List<int> tris, Vector3[] lower, Vector3[] upper)
        {
            int n = lower.Length;
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                AddQuad(verts, tris, lower[i], upper[i], upper[next], lower[next]);
            }
        }

        private static void AddFlatTip(List<Vector3> verts, List<int> tris, Vector3[] ring, Vector3 apex, bool flipWinding = false)
        {
            int n = ring.Length;
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                if (flipWinding)
                {
                    AddTri(verts, tris, ring[next], apex, ring[i]);
                }
                else
                {
                    AddTri(verts, tris, ring[i], apex, ring[next]);
                }
            }
        }

        private static void AddFlatCap(List<Vector3> verts, List<int> tris, Vector3[] ring, bool flip)
        {
            Vector3 center = Vector3.zero;
            for (int i = 0; i < ring.Length; i++) center += ring[i];
            center /= ring.Length;
            AddFlatTip(verts, tris, ring, center, flipWinding: flip);
        }

        private static void AddQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int start = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            verts.Add(d);
            tris.Add(start);
            tris.Add(start + 1);
            tris.Add(start + 2);
            tris.Add(start);
            tris.Add(start + 2);
            tris.Add(start + 3);
        }

        private static void AddTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            tris.Add(start);
            tris.Add(start + 1);
            tris.Add(start + 2);
        }

        private static Mesh FinalizeMesh(string name, List<Vector3> verts, List<int> tris)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
