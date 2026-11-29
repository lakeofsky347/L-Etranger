using System;
using System.Collections.Generic;
using UnityEngine;
using Outstander.Visuals;

namespace Outstander.Gameplay
{
    /// <summary>
    /// Theatrical Marionette Courtroom Rigging Stage: overhead wooden rigging beams, beveled cross-paddles,
    /// and taut silver HDR strings animating Judge, Prosecutor, Jurors, and Gallery in eerie stop-motion jerks.
    /// Meursault's foreground hands remain completely stringless unless AttachStringsToPlayerHands() is invoked (Ending 3C).
    /// </summary>
    public class MarionetteCourtStage : MonoBehaviour
    {
        [Serializable]
        private class PuppetLink
        {
            public LineRenderer line;
            public Transform topPaddlePoint;
            public Transform bodyAnchor;
        }

        [Serializable]
        private class PlayerWristLink
        {
            public LineRenderer line;
            public Transform handTarget;
            public Vector3 topOffset;
        }

        [SerializeField] private List<PuppetLink> links = new List<PuppetLink>();
        [SerializeField] private List<Transform> crossPaddles = new List<Transform>();
        [SerializeField] private List<MarionetteBindings> actors = new List<MarionetteBindings>();
        [SerializeField] private Transform stageRoot;
        [SerializeField] private GameObject normalDaySunbeams;
        [SerializeField] private Transform playerHandLeft;
        [SerializeField] private Transform playerHandRight;

        private readonly List<PlayerWristLink> _playerWristLinks = new List<PlayerWristLink>();
        private readonly List<Vector3> _paddleBaseLocalPos = new List<Vector3>();
        private GameObject _playerPaddleObj;
        private bool _theaterActive;
        private float _dramaIntensity = 1f;
        private Material _stringMat;

        // 2nd-order spring state for synchronized gavel puppet-yank & string tension spike
        private float _yankSpringPos;
        private float _yankSpringVel;
        private float _stringTensionSpike;

        public void Initialize(Transform courtRoot, Transform leftHand, Transform rightHand, GameObject daySunbeamsRoot = null)
        {
            stageRoot = new GameObject("MarionetteRigRoot").transform;
            stageRoot.SetParent(courtRoot, false);
            normalDaySunbeams = daySunbeamsRoot;
            playerHandLeft = leftHand;
            playerHandRight = rightHand;
            _stringMat = Palette.GetSignatureAccentMaterial("PuppetString", Palette.PuppetStringSilver, 1.42f);

            // Architectural dark mahogany rigging gantry beams + theatrical canopy & golden spotlights
            BuildOverheadRiggingGantry();
            BuildTheatricalSpotlightsAndCanopy();
            stageRoot.gameObject.SetActive(false);
        }

        private void BuildTheatricalSpotlightsAndCanopy()
        {
            // Dark theatrical theater-fly canopy directly beneath courtroom ceiling when marionette stage activates
            var canopyMat = Palette.GetFacetedWorldMaterial(
                "MarionetteTheaterCanopy",
                new Color(0.05f, 0.08f, 0.18f),
                Palette.CellNightBlue,
                skewFactor: 0.2f,
                desatResistance: 0.0f,
                outlineWidth: 0f);
            var canopy = GameObject.CreatePrimitive(PrimitiveType.Cube);
            canopy.name = "TheatricalDarkCanopy";
            canopy.transform.SetParent(stageRoot, false);
            canopy.transform.localPosition = new Vector3(0f, 5.28f, 4.8f);
            canopy.transform.localScale = new Vector3(14.8f, 0.14f, 16.4f);
            canopy.GetComponent<MeshRenderer>().sharedMaterial = canopyMat;
            SafeDestroy(canopy.GetComponent<Collider>());

            // Conical blazing golden spotlight shafts over Prosecutor, Judge, and Jury Box (crisp translucent gold so crimson sash stays deep & vivid!)
            var beamMat = Palette.CreateVolumetricSunbeamMaterial("MarionetteSpotlightBeam", new Color(1.0f, 0.84f, 0.36f, 0.115f));
            Mesh coneMesh = FacetedMeshFactory.CreateTaperedPrism("MarionetteSpotCone", 10, 1.42f, 1.42f, 0.24f, 0.24f, 4.95f);

            AddTheatricalSpotCone("SpotCone_Prosecutor", new Vector3(1.05f, 2.55f, 4.35f), new Vector3(1.05f, 5.05f, 4.35f), new Vector3(0f, 0f, -6f), beamMat, coneMesh, 34f);
            AddTheatricalSpotCone("SpotCone_Judge", new Vector3(0.0f, 2.75f, 10.45f), new Vector3(0.0f, 5.05f, 10.45f), Vector3.zero, beamMat, coneMesh, 32f);
            AddTheatricalSpotCone("SpotCone_Jury", new Vector3(4.85f, 2.55f, 6.15f), new Vector3(4.85f, 5.05f, 6.15f), new Vector3(0f, 0f, 8f), beamMat, coneMesh, 28f);
            AddTheatricalSpotCone("SpotCone_Gallery", new Vector3(-3.65f, 2.55f, 5.45f), new Vector3(-3.65f, 5.05f, 5.45f), new Vector3(0f, 0f, -8f), beamMat, coneMesh, 24f);
        }

        private void AddTheatricalSpotCone(string name, Vector3 conePos, Vector3 lightPos, Vector3 euler, Material beamMat, Mesh coneMesh, float intensity)
        {
            var cone = new GameObject(name);
            cone.transform.SetParent(stageRoot, false);
            cone.transform.localPosition = conePos;
            cone.transform.localRotation = Quaternion.Euler(euler);
            cone.AddComponent<MeshFilter>().sharedMesh = coneMesh;
            var mr = cone.AddComponent<MeshRenderer>();
            mr.sharedMaterial = beamMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var spotGo = new GameObject($"{name}_Light");
            spotGo.transform.SetParent(stageRoot, false);
            spotGo.transform.localPosition = lightPos;
            spotGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 44f;
            spot.innerSpotAngle = 22f;
            spot.range = 10f;
            spot.color = new Color(1.0f, 0.86f, 0.44f);
            spot.intensity = intensity;
            spot.shadows = LightShadows.None;
        }

        private void BuildOverheadRiggingGantry()
        {
            var woodMat = Palette.GetFacetedWorldMaterial("PuppetGantryWood", Palette.MahoganyWood, skewFactor: 0.4f);
            Mesh beamMesh = FacetedMeshFactory.CreateTaperedPrism("PuppetGantryBeam", 4, 0.5f, 0.5f, 0.5f, 0.5f, 1f);

            float[] zBeams = { 3.8f, 6.2f, 8.8f, 10.6f };
            for (int i = 0; i < zBeams.Length; i++)
            {
                CreateMeshBar(stageRoot, $"RigBeam_Z_{i}", new Vector3(0f, 4.95f, zBeams[i]), new Vector3(13.6f, 0.16f, 0.18f), woodMat, beamMesh);
            }
            float[] xBeams = { -4.2f, 0f, 4.4f };
            for (int i = 0; i < xBeams.Length; i++)
            {
                CreateMeshBar(stageRoot, $"RigBeam_X_{i}", new Vector3(xBeams[i], 4.86f, 6.8f), new Vector3(0.16f, 0.14f, 10.2f), woodMat, beamMesh);
            }
        }

        public void RegisterPuppetActor(MarionetteBindings bindings)
        {
            if (bindings == null || stageRoot == null) return;
            actors.Add(bindings);

            float paddleHeight = bindings.name.Contains("Judge") ? 4.35f : 3.95f;
            var paddle = new GameObject($"CrossPaddle_{bindings.name}");
            paddle.transform.SetParent(stageRoot, false);
            Vector3 localActorPos = stageRoot.InverseTransformPoint(bindings.transform.position);
            paddle.transform.localPosition = new Vector3(localActorPos.x, paddleHeight, localActorPos.z);
            paddle.transform.localRotation = Quaternion.Inverse(stageRoot.rotation) * bindings.transform.rotation;
            crossPaddles.Add(paddle.transform);

            var woodMat = Palette.GetFacetedWorldMaterial("PuppetPaddleWood", Palette.MahoganyWood, skewFactor: 0.5f);
            Mesh barMesh = FacetedMeshFactory.CreateTaperedPrism("PaddleBarPrism", 6, 0.5f, 0.5f, 0.45f, 0.45f, 1f);

            // Cross-paddle bars + center finial + vertical hoist cord up to ceiling gantry
            CreateMeshBar(paddle.transform, "BarMain", Vector3.zero, new Vector3(0.84f, 0.065f, 0.09f), woodMat, barMesh);
            CreateMeshBar(paddle.transform, "BarCross", Vector3.zero, new Vector3(0.09f, 0.065f, 0.72f), woodMat, barMesh);
            CreateMeshBar(paddle.transform, "CenterPeg", new Vector3(0f, 0.07f, 0f), new Vector3(0.06f, 0.14f, 0.06f), woodMat, barMesh);

            // Suspension cord up to rigging beam at y = 4.95 (in stageRoot local space)
            var ceilingAnchor = new GameObject($"CeilingTie_{bindings.name}").transform;
            ceilingAnchor.SetParent(stageRoot, false);
            ceilingAnchor.localPosition = new Vector3(localActorPos.x, 4.95f, localActorPos.z);
            AddString(paddle.transform, new Vector3(0f, 0.10f, 0f), ceilingAnchor, 0.015f, 0.015f);

            // Taut silver HDR strings to Head, Left Wrist, Right Wrist
            AddString(paddle.transform, new Vector3(0f, -0.02f, 0.28f), bindings.headAnchor, 0.012f, 0.008f);
            AddString(paddle.transform, new Vector3(-0.38f, -0.02f, 0.04f), bindings.leftWristAnchor, 0.010f, 0.007f);
            AddString(paddle.transform, new Vector3( 0.38f, -0.02f, 0.04f), bindings.rightWristAnchor, 0.010f, 0.007f);
        }

        public void SetTheaterActive(bool active, float dramaIntensity = 1f)
        {
            _theaterActive = active;
            _dramaIntensity = dramaIntensity;
            if (stageRoot != null) stageRoot.gameObject.SetActive(active);
            if (normalDaySunbeams != null) normalDaySunbeams.SetActive(!active);
        }

        /// <summary>
        /// Triggers a synchronized upward string-yank impulse (ActorImpulse.PuppetYank) on all bound
        /// courtroom puppets along with a temporary elastic tension spike on overhead paddles & silver strings.
        /// </summary>
        public void TriggerGavelPuppetYank(float intensity = 1.0f)
        {
            float k = Mathf.Clamp(intensity, 0.2f, 2.2f);
            _yankSpringVel += 16.5f * k;
            _stringTensionSpike = Mathf.Clamp01(_stringTensionSpike + 1.0f * k);

            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                if (actor == null || !actor.gameObject.activeInHierarchy) continue;
                var pose = actor.GetComponentInChildren<ActorPoseInitializer>(true);
                if (pose != null)
                {
                    pose.TriggerImpulse(ActorImpulse.PuppetYank, k);
                }
            }
        }

        public void AttachStringsToPlayerHands()
        {
            ClearPlayerStrings();
            if (_stringMat == null)
                _stringMat = Palette.GetSignatureAccentMaterial("PuppetString", Palette.PuppetStringSilver, 1.45f);

            AttachPlayerWristString(playerHandLeft, new Vector3(-0.22f, 2.8f, 0.1f));
            AttachPlayerWristString(playerHandRight, new Vector3(0.22f, 2.8f, 0.1f));
        }

        public void ClearPlayerStrings()
        {
            for (int i = 0; i < _playerWristLinks.Count; i++)
            {
                if (_playerWristLinks[i] != null && _playerWristLinks[i].line != null)
                {
                    SafeDestroy(_playerWristLinks[i].line.gameObject);
                }
            }
            _playerWristLinks.Clear();
            if (_playerPaddleObj != null)
            {
                SafeDestroy(_playerPaddleObj);
                _playerPaddleObj = null;
            }
        }

        private void AttachPlayerWristString(Transform hand, Vector3 topOffset)
        {
            if (hand == null) return;
            var go = new GameObject("PlayerMarionetteString");
            // Parent under the active player root so Ending 3C strings remain visible even when courtRoot is deactivated (e.g., in Prison Cell)
            go.transform.SetParent(hand.root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = 0.011f;
            lr.endWidth = 0.007f;
            lr.sharedMaterial = _stringMat;
            lr.SetPosition(0, hand.position + topOffset);
            lr.SetPosition(1, hand.position);
            _playerWristLinks.Add(new PlayerWristLink { line = lr, handTarget = hand, topOffset = topOffset });
        }

        private void LateUpdate()
        {
            // Always live-track player wrist strings during Ending 3C even if courtroom stageRoot is inactive
            for (int i = 0; i < _playerWristLinks.Count; i++)
            {
                var pLink = _playerWristLinks[i];
                if (pLink.line == null || pLink.handTarget == null) continue;
                pLink.line.SetPosition(0, pLink.handTarget.position + pLink.topOffset);
                pLink.line.SetPosition(1, pLink.handTarget.position);
            }

            if (!_theaterActive) return;

            float dt = Mathf.Min(0.04f, Time.deltaTime);

            // Lazily capture serialized paddle rest positions so gavel yank lift returns cleanly
            while (_paddleBaseLocalPos.Count < crossPaddles.Count)
            {
                Transform p = crossPaddles[_paddleBaseLocalPos.Count];
                _paddleBaseLocalPos.Add(p != null ? p.localPosition : Vector3.zero);
            }

            // Integrate underdamped string-yank spring & tension spike decay
            if (Mathf.Abs(_yankSpringPos) > 0.0005f || Mathf.Abs(_yankSpringVel) > 0.001f)
            {
                const float omega = 18.0f;
                const float zeta = 0.34f;
                float acc = -(omega * omega) * _yankSpringPos - (2f * zeta * omega) * _yankSpringVel;
                _yankSpringVel += acc * dt;
                _yankSpringPos = Mathf.Clamp(_yankSpringPos + _yankSpringVel * dt, -0.45f, 1.35f);
            }
            else
            {
                _yankSpringPos = 0f;
                _yankSpringVel = 0f;
            }
            if (_stringTensionSpike > 0.001f)
            {
                _stringTensionSpike = Mathf.MoveTowards(_stringTensionSpike, 0f, dt * 2.4f);
            }

            // Eerie stop-motion stepped marionette cadence (~3.8 FPS quantized jerks)
            // Runs in LateUpdate() so overrides layer cleanly on top of Unity Humanoid Animator evaluation!
            float stepped = Mathf.Floor(Time.time * 3.8f) / 3.8f;

            for (int i = 0; i < crossPaddles.Count; i++)
            {
                if (crossPaddles[i] == null) continue;
                float phase = i * 0.75f;
                float roll = Mathf.Sin(stepped * 2.6f + phase) * 16f * _dramaIntensity + _yankSpringPos * 12f * ((i % 2 == 0) ? 1f : -1f);
                float pitch = Mathf.Cos(stepped * 1.9f + phase) * 8f * _dramaIntensity - _yankSpringPos * 9f;
                crossPaddles[i].localRotation = Quaternion.Euler(pitch, crossPaddles[i].localEulerAngles.y, roll);
                Vector3 basePos = _paddleBaseLocalPos[i];
                crossPaddles[i].localPosition = new Vector3(basePos.x, basePos.y + _yankSpringPos * 0.14f, basePos.z);
            }

            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                if (actor == null || !actor.gameObject.activeInHierarchy) continue;
                float phase = i * 0.55f;

                if (actor.headAnchor != null)
                {
                    float headRoll = Mathf.Sin(stepped * 2.9f + phase) * 11f * _dramaIntensity;
                    float headYaw = Mathf.Cos(stepped * 1.7f + phase) * 9f * _dramaIntensity;
                    if (actor.isHumanoidRig)
                    {
                        // Constrained additive offset harmonizes cleanly with Judge_Sit_WipeBrow & Prosecutor_Accuse_Point
                        actor.headAnchor.localRotation *= Quaternion.Euler(
                            Mathf.Clamp(3f * _dramaIntensity, -6f, 6f),
                            Mathf.Clamp(headYaw, -10f, 10f),
                            Mathf.Clamp(headRoll, -12f, 12f));
                    }
                    else
                    {
                        actor.headAnchor.localRotation = Quaternion.Euler(6f, headYaw, headRoll);
                    }
                }

                if (actor.rightArmPivot != null)
                {
                    if (actor.name.Contains("Prosecutor"))
                    {
                        float jab = Mathf.Clamp(Mathf.Sin(stepped * 4.4f) * 12f * _dramaIntensity, -12f, 12f);
                        if (actor.isHumanoidRig)
                        {
                            actor.rightArmPivot.localRotation *= Quaternion.Euler(jab, 0f, 0f);
                        }
                        else
                        {
                            actor.rightArmPivot.localRotation = Quaternion.Euler(-110f + jab, -14f, -8f);
                        }
                    }
                    else if (actor.name.Contains("Judge"))
                    {
                        float gavel = Mathf.Clamp(Mathf.Abs(Mathf.Sin(stepped * 2.2f)) * 14f * _dramaIntensity, 0f, 14f);
                        if (actor.isHumanoidRig)
                        {
                            actor.rightArmPivot.localRotation *= Quaternion.Euler(-gavel, 0f, 0f);
                        }
                        else
                        {
                            actor.rightArmPivot.localRotation = Quaternion.Euler(-38f - gavel, 0f, -6f);
                        }
                    }
                }
            }

            float tensionWidthMult = 1f + _stringTensionSpike * 0.55f + Mathf.Abs(_yankSpringPos) * 0.35f;
            for (int i = 0; i < links.Count; i++)
            {
                var link = links[i];
                if (link.line == null || link.topPaddlePoint == null || link.bodyAnchor == null) continue;
                bool visible = link.bodyAnchor.gameObject.activeInHierarchy;
                link.line.enabled = visible;
                if (!visible) continue;
                link.line.widthMultiplier = tensionWidthMult;
                link.line.SetPosition(0, link.topPaddlePoint.position);
                link.line.SetPosition(1, link.bodyAnchor.position);
            }
        }

        private static void CreateMeshBar(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat, Mesh mesh)
        {
            var bar = new GameObject(name);
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = localPos;
            bar.transform.localScale = scale;
            bar.AddComponent<MeshFilter>().sharedMesh = mesh;
            bar.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void AddString(Transform paddle, Vector3 localAttach, Transform bodyAnchor, float startWidth, float endWidth)
        {
            if (bodyAnchor == null) return;
            var attachPt = new GameObject("StringTop").transform;
            attachPt.SetParent(paddle, false);
            attachPt.localPosition = localAttach;

            var lineGo = new GameObject("SilverString");
            lineGo.transform.SetParent(stageRoot, false);
            var lr = lineGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = startWidth;
            lr.endWidth = endWidth;
            lr.sharedMaterial = _stringMat;
            lr.SetPosition(0, attachPt.position);
            lr.SetPosition(1, bodyAnchor.position);

            links.Add(new PuppetLink { line = lr, topPaddlePoint = attachPt, bodyAnchor = bodyAnchor });
        }
    }
}
