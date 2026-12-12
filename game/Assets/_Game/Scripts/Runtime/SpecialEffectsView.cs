using System.Collections.Generic;
using GamePK.Combat;
using UnityEngine;
using UnityEngine.Rendering;

namespace GamePK.Runtime
{
    internal sealed class SpecialEffectsView
    {
        private const float UnitsToMeters = 1f / MatchState.UnitsPerMeter;
        private const int TrailCount = 5;
        private const int AfterimagePoolSize = 8;

        private struct ProjectileVisual
        {
            public GameObject Core;
            public GameObject Outer;
            public GameObject[] Trail;
            public Vector3[] History;
            public int HistoryCount;
            public bool WasActive;
        }

        private struct AfterimageSlot
        {
            public GameObject Obj;
            public MeshRenderer Renderer;
            public Material Mat;
            public Color BaseColor;
            public float Remaining;
            public float Duration;
        }

        private readonly GameObject _root;
        private readonly List<Material> _ownedMaterials = new List<Material>(16);

        private ProjectileVisual _p1Proj;
        private ProjectileVisual _p2Proj;
        private readonly GameObject _p1BeamOuter;
        private readonly GameObject _p1BeamCore;
        private readonly GameObject _p2BeamOuter;
        private readonly GameObject _p2BeamCore;
        private readonly GameObject _superBackdrop;
        private readonly Material _backdropMat;
        private readonly AfterimageSlot[] _afterimages = new AfterimageSlot[AfterimagePoolSize];
        private int _afterimageCursor;
        private float _p1GhostCooldown;
        private float _p2GhostCooldown;
        private int _warmupFramesRemaining;

        public SpecialEffectsView()
        {
            _root = new GameObject("SpecialEffectsView");

            _p1Proj = CreateProjectileVisual("P1_Proj", new Color(0.28f, 0.78f, 1.0f, 1f));
            _p2Proj = CreateProjectileVisual("P2_Proj", new Color(1.0f, 0.42f, 0.18f, 1f));

            Material whiteCoreMat = CreateUnlitMat(new Color(1f, 1f, 1f, 0.96f));
            Material p1BeamMat = CreateUnlitMat(new Color(0.22f, 0.72f, 1.0f, 0.78f));
            Material p2BeamMat = CreateUnlitMat(new Color(1.0f, 0.34f, 0.18f, 0.78f));

            _p1BeamOuter = CreateQuad("P1_SuperBeamOuter", p1BeamMat);
            _p1BeamCore = CreateQuad("P1_SuperBeamCore", whiteCoreMat);
            _p2BeamOuter = CreateQuad("P2_SuperBeamOuter", p2BeamMat);
            _p2BeamCore = CreateQuad("P2_SuperBeamCore", whiteCoreMat);

            _backdropMat = CreateUnlitMat(new Color(0.02f, 0.03f, 0.08f, 0.72f));
            _superBackdrop = CreateQuad("SuperFreezeBackdrop", _backdropMat);
            _superBackdrop.transform.localScale = new Vector3(40f, 22f, 1f);

            for (int i = 0; i < AfterimagePoolSize; i++)
            {
                Material ghostMat = CreateUnlitMat(new Color(0.5f, 0.8f, 1f, 0.45f));
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = $"RushGhost_{i}";
                go.transform.SetParent(_root.transform, false);
                RemoveCollider(go);
                MeshRenderer r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = ghostMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                go.SetActive(false);
                _afterimages[i] = new AfterimageSlot { Obj = go, Renderer = r, Mat = ghostMat };
            }
        }

        public void Warmup()
        {
            // Render một lượt siêu nhỏ trong khung nhìn ở đầu trận để GPU biên dịch trước shader hiệu ứng.
            _warmupFramesRemaining = 2;
            Vector3 p = new Vector3(0f, 1.2f, 2.0f);
            Vector3 tiny = Vector3.one * 0.002f;
            _p1Proj.Core.transform.position = p;
            _p1Proj.Core.transform.localScale = tiny;
            _p1Proj.Core.SetActive(true);
            _p1Proj.Outer.transform.position = p;
            _p1Proj.Outer.transform.localScale = tiny;
            _p1Proj.Outer.SetActive(true);
            _p1BeamOuter.transform.position = p;
            _p1BeamOuter.transform.localScale = tiny;
            _p1BeamOuter.SetActive(true);
            _p1BeamCore.transform.position = p;
            _p1BeamCore.transform.localScale = tiny;
            _p1BeamCore.SetActive(true);
            _superBackdrop.transform.position = p;
            _superBackdrop.transform.localScale = tiny;
            _superBackdrop.SetActive(true);
            _afterimages[0].Obj.transform.position = p;
            _afterimages[0].Obj.transform.localScale = tiny;
            _afterimages[0].Obj.SetActive(true);
        }

        public void ResetAll()
        {
            _warmupFramesRemaining = 0;
            HideProjectile(ref _p1Proj);
            HideProjectile(ref _p2Proj);
            _p1BeamOuter.SetActive(false);
            _p1BeamCore.SetActive(false);
            _p2BeamOuter.SetActive(false);
            _p2BeamCore.SetActive(false);
            _superBackdrop.transform.localScale = new Vector3(40f, 22f, 1f);
            _superBackdrop.SetActive(false);
            _p1GhostCooldown = 0f;
            _p2GhostCooldown = 0f;
            for (int i = 0; i < _afterimages.Length; i++)
            {
                _afterimages[i].Remaining = 0f;
                _afterimages[i].Obj.SetActive(false);
            }
        }

        public void UpdateEffects(MatchState state, Transform cameraTransform, float deltaTime)
        {
            if (_warmupFramesRemaining > 0)
            {
                _warmupFramesRemaining--;
                if (_warmupFramesRemaining == 0)
                {
                    ResetAll();
                }
                return;
            }

            bool frozen = state.SuperFreezeTicks > 0;
            UpdateProjectile(ref _p1Proj, state.P1Projectile, frozen);
            UpdateProjectile(ref _p2Proj, state.P2Projectile, frozen);
            UpdateSuperBeam(_p1BeamOuter, _p1BeamCore, state.P1);
            UpdateSuperBeam(_p2BeamOuter, _p2BeamCore, state.P2);
            UpdateSuperBackdrop(state, cameraTransform);
            UpdateRushAfterimages(state, deltaTime);
        }

        public void Dispose()
        {
            if (_root != null) Object.Destroy(_root);
            for (int i = 0; i < _ownedMaterials.Count; i++)
            {
                if (_ownedMaterials[i] != null) Object.Destroy(_ownedMaterials[i]);
            }
            _ownedMaterials.Clear();
        }

        private void UpdateProjectile(ref ProjectileVisual vis, ProjectileState proj, bool frozen)
        {
            if (!proj.Active)
            {
                if (vis.WasActive) HideProjectile(ref vis);
                return;
            }

            Vector3 pos = new Vector3(
                proj.X * UnitsToMeters,
                (proj.Y + proj.Height * 0.5f) * UnitsToMeters,
                -0.18f);

            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 34f);
            float diam = proj.Width * UnitsToMeters;
            vis.Core.SetActive(true);
            vis.Outer.SetActive(true);
            vis.Core.transform.position = pos;
            vis.Outer.transform.position = pos;
            vis.Core.transform.localScale = Vector3.one * (diam * 0.62f * pulse);
            vis.Outer.transform.localScale = Vector3.one * (diam * 1.15f * pulse);

            if (!vis.WasActive)
            {
                vis.WasActive = true;
                vis.HistoryCount = 0;
                for (int i = 0; i < vis.History.Length; i++) vis.History[i] = pos;
            }
            else if (!frozen && (vis.HistoryCount == 0 || (pos - vis.History[0]).sqrMagnitude > 0.002f))
            {
                for (int i = vis.History.Length - 1; i > 0; i--) vis.History[i] = vis.History[i - 1];
                vis.History[0] = pos;
                if (vis.HistoryCount < vis.History.Length) vis.HistoryCount++;
            }

            float dir = proj.FacingRight ? 1f : -1f;
            for (int i = 0; i < vis.Trail.Length; i++)
            {
                float frac = (i + 1) / (float)(vis.Trail.Length + 1);
                Vector3 trailPos = pos - new Vector3(dir * (0.24f * (i + 1)), 0f, -0.01f * (i + 1));
                if (i < vis.HistoryCount) trailPos = Vector3.Lerp(vis.History[i], trailPos, 0.35f);
                vis.Trail[i].SetActive(true);
                vis.Trail[i].transform.position = trailPos;
                vis.Trail[i].transform.localScale = Vector3.one * (diam * (1f - frac * 0.72f));
            }
        }

        private static void HideProjectile(ref ProjectileVisual vis)
        {
            vis.WasActive = false;
            vis.HistoryCount = 0;
            vis.Core.SetActive(false);
            vis.Outer.SetActive(false);
            for (int i = 0; i < vis.Trail.Length; i++) vis.Trail[i].SetActive(false);
        }

        private static void UpdateSuperBeam(GameObject outer, GameObject core, FighterState fighter)
        {
            bool show = fighter.Action == FighterAction.Attacking &&
                        fighter.CurrentMoveKind == MoveKind.Super &&
                        fighter.CurrentMove != null &&
                        AttackSystem.GetPhase(fighter) == AttackPhase.Active;
            outer.SetActive(show);
            core.SetActive(show);
            if (!show) return;

            Box hb = fighter.CurrentMove.Hitbox.ToWorld(fighter.X, fighter.Y, fighter.FacingRight);
            float cx = hb.X * UnitsToMeters;
            float cy = (hb.Bottom + hb.Height * 0.5f) * UnitsToMeters;
            float w = hb.Width * UnitsToMeters;
            float h = hb.Height * UnitsToMeters;
            float pulse = 1f + 0.14f * Mathf.Sin(Time.unscaledTime * 48f);

            outer.transform.position = new Vector3(cx, cy, -0.24f);
            outer.transform.localScale = new Vector3(w, h * 1.12f * pulse, 1f);
            core.transform.position = new Vector3(cx, cy, -0.28f);
            core.transform.localScale = new Vector3(w, h * 0.48f * pulse, 1f);
        }

        private void UpdateSuperBackdrop(MatchState state, Transform cameraTransform)
        {
            bool show = state.SuperFreezeTicks > 0;
            _superBackdrop.SetActive(show);
            if (show && cameraTransform != null)
            {
                _superBackdrop.transform.localScale = new Vector3(40f, 22f, 1f);
                _superBackdrop.transform.position = new Vector3(cameraTransform.position.x, cameraTransform.position.y, 1.8f);
            }
        }

        private void UpdateRushAfterimages(MatchState state, float deltaTime)
        {
            _p1GhostCooldown = Mathf.Max(0f, _p1GhostCooldown - deltaTime);
            _p2GhostCooldown = Mathf.Max(0f, _p2GhostCooldown - deltaTime);

            if (state.HitstopTicks == 0 && state.SuperFreezeTicks == 0)
            {
                TrySpawnRushGhost(state.P1, ref _p1GhostCooldown, new Color(0.28f, 0.74f, 1.0f, 0.48f));
                TrySpawnRushGhost(state.P2, ref _p2GhostCooldown, new Color(1.0f, 0.40f, 0.25f, 0.48f));
            }

            for (int i = 0; i < _afterimages.Length; i++)
            {
                if (_afterimages[i].Remaining <= 0f) continue;
                _afterimages[i].Remaining -= deltaTime;
                if (_afterimages[i].Remaining <= 0f)
                {
                    _afterimages[i].Obj.SetActive(false);
                    continue;
                }

                float alpha = (_afterimages[i].Remaining / _afterimages[i].Duration) * _afterimages[i].BaseColor.a;
                Color c = _afterimages[i].BaseColor;
                c.a = alpha;
                SetMatColor(_afterimages[i].Mat, c);
            }
        }

        private void TrySpawnRushGhost(FighterState fighter, ref float cooldown, Color color)
        {
            if (cooldown > 0f ||
                fighter.Action != FighterAction.Attacking ||
                fighter.CurrentMoveKind != MoveKind.SpecialRush ||
                fighter.CurrentMove == null ||
                fighter.ActionTick < fighter.CurrentMove.ForwardStartTick ||
                fighter.ActionTick > fighter.CurrentMove.ForwardEndTick)
            {
                return;
            }

            cooldown = 0.038f;
            int idx = _afterimageCursor;
            _afterimageCursor = (_afterimageCursor + 1) % _afterimages.Length;

            float dir = fighter.FacingRight ? 1f : -1f;
            ref AfterimageSlot slot = ref _afterimages[idx];
            slot.BaseColor = color;
            slot.Duration = 0.18f;
            slot.Remaining = 0.18f;
            SetMatColor(slot.Mat, color);
            slot.Obj.transform.position = new Vector3(fighter.X * UnitsToMeters, fighter.Y * UnitsToMeters + 0.9f, 0.08f);
            slot.Obj.transform.localScale = new Vector3(0.72f, 0.9f, 0.72f);
            slot.Obj.transform.rotation = Quaternion.Euler(0f, 0f, -dir * 22f);
            slot.Obj.SetActive(true);
        }

        private ProjectileVisual CreateProjectileVisual(string prefix, Color outerColor)
        {
            Material coreMat = CreateUnlitMat(new Color(1f, 1f, 1f, 0.98f));
            Material outerMat = CreateUnlitMat(new Color(outerColor.r, outerColor.g, outerColor.b, 0.76f));
            GameObject[] trail = new GameObject[TrailCount];
            for (int i = 0; i < TrailCount; i++)
            {
                float alpha = 0.55f * (1f - (i + 1) / (float)(TrailCount + 1));
                Material tm = CreateUnlitMat(new Color(outerColor.r, outerColor.g, outerColor.b, alpha));
                trail[i] = CreateSphere($"{prefix}_Trail_{i}", tm);
            }

            return new ProjectileVisual
            {
                Core = CreateSphere($"{prefix}_Core", coreMat),
                Outer = CreateSphere($"{prefix}_Outer", outerMat),
                Trail = trail,
                History = new Vector3[TrailCount]
            };
        }

        private GameObject CreateSphere(string name, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(_root.transform, false);
            RemoveCollider(go);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return go;
        }

        private GameObject CreateQuad(string name, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(_root.transform, false);
            RemoveCollider(go);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return go;
        }

        private Material CreateUnlitMat(Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = new Material(shader);
            SetMatColor(mat, color);
            _ownedMaterials.Add(mat);
            return mat;
        }

        private static void SetMatColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
        }
    }
}
