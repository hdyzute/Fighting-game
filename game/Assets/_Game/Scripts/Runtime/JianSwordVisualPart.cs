using UnityEngine;

namespace GamePK.Runtime
{
    /// <summary>
    /// Dựng các bộ phận kiếm thẳng Trung Hoa (Jian) kèm tua kiếm chuyển động theo quán tính + trọng lực,
    /// nháy sáng thuần bằng MaterialPropertyBlock.
    /// </summary>
    internal sealed class JianSwordVisualPart
    {
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

        private readonly Mesh[] _meshes = new Mesh[5];
        private readonly MeshRenderer[] _renderers = new MeshRenderer[5];
        private readonly MaterialPropertyBlock _flashBlock = new MaterialPropertyBlock();

        private Transform _tasselPivot;
        private Vector3 _tasselDirWS = Vector3.down;
        private Vector3 _lastPivotPos;
        private bool _hasLastPos;
        private float _lastFlashAmount = -1f;
        private Color _lastFlashColor;

        public void Build(
            Transform pivot,
            string label,
            Material bladeMat,
            Material guardMat,
            Material gripMat,
            Material tasselMat)
        {
            _meshes[0] = JianSwordMeshFactory.BuildBladeMesh();
            _meshes[1] = JianSwordMeshFactory.BuildGuardMesh();
            _meshes[2] = JianSwordMeshFactory.BuildGripMesh();
            _meshes[3] = JianSwordMeshFactory.BuildPommelMesh();
            _meshes[4] = JianSwordMeshFactory.BuildTasselMesh();

            _renderers[0] = CreateMeshPart(pivot, label + "_JianBlade", _meshes[0], bladeMat);
            _renderers[1] = CreateMeshPart(pivot, label + "_JianGuard", _meshes[1], guardMat);
            _renderers[2] = CreateMeshPart(pivot, label + "_JianGrip", _meshes[2], gripMat);
            _renderers[3] = CreateMeshPart(pivot, label + "_JianPommel", _meshes[3], guardMat);

            GameObject tasselGo = new GameObject(label + "_JianTasselPivot");
            _tasselPivot = tasselGo.transform;
            _tasselPivot.SetParent(pivot, false);
            _tasselPivot.localPosition = new Vector3(0f, 0.04f - JianSwordMeshFactory.GripLength - 0.030f, 0f);
            _renderers[4] = CreateMeshPart(_tasselPivot, label + "_JianTassel", _meshes[4], tasselMat);
        }

        public void ResetTassel()
        {
            _tasselDirWS = Vector3.down;
            _hasLastPos = false;
            if (_tasselPivot != null)
            {
                _tasselPivot.rotation = Quaternion.identity;
            }
        }

        public void UpdateTassel(bool inHitstop, float deltaTime)
        {
            if (_tasselPivot == null)
            {
                return;
            }

            Vector3 currentPos = _tasselPivot.position;
            if (!_hasLastPos)
            {
                _lastPivotPos = currentPos;
                _hasLastPos = true;
                _tasselDirWS = Vector3.down;
            }
            else if (!inHitstop && deltaTime > 0.0001f)
            {
                Vector3 vel = (currentPos - _lastPivotPos) / Mathf.Max(deltaTime, 0.004f);
                if (vel.sqrMagnitude > 400f)
                {
                    _tasselDirWS = Vector3.down;
                }
                else
                {
                    Vector3 targetDir = (Vector3.down * 9.8f - vel * 1.4f).normalized;
                    float t = 1f - Mathf.Exp(-14f * deltaTime);
                    _tasselDirWS = Vector3.Slerp(_tasselDirWS, targetDir, t).normalized;
                }

                _lastPivotPos = currentPos;
            }

            _tasselPivot.rotation = Quaternion.FromToRotation(Vector3.down, _tasselDirWS);
        }

        public void SetHitFlash(float amount, Color color)
        {
            float clamped = Mathf.Clamp01(amount);
            if (Mathf.Approximately(clamped, _lastFlashAmount) && color == _lastFlashColor)
            {
                return;
            }

            _lastFlashAmount = clamped;
            _lastFlashColor = color;
            _flashBlock.SetFloat(FlashAmountId, clamped);
            _flashBlock.SetColor(FlashColorId, color);

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].SetPropertyBlock(_flashBlock);
                }
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < _meshes.Length; i++)
            {
                if (_meshes[i] != null)
                {
                    Object.Destroy(_meshes[i]);
                    _meshes[i] = null;
                }
            }
        }

        private static MeshRenderer CreateMeshPart(Transform parent, string name, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            if (mat != null)
            {
                mr.sharedMaterial = mat;
            }

            return mr;
        }
    }
}
