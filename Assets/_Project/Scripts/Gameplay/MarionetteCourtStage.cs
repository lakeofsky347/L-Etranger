using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Outstander.Visuals;

namespace Outstander.Gameplay
{
    /// <summary>
    /// V3 Marionette Courtroom Rigging Stage (STRICT STRINGS-ONLY LOCK):
    /// - ZERO overhead wooden cross-paddles, cross-bars, or wooden rigging gantry beams anywhere in Act 4 or Ending 3C.
    /// - Renders ONLY ultra-thin, taut, subtly glowing cold silver-white vertical marionette strings descending
    ///   straight down from dark ceiling shadows (y + 9.5f) to wrists, shoulders, and crown of judicial officials
    ///   & jurors ONLY (Judge, 2 Assessors, Clerk, Prosecutor, and 2-row Jury Box Jurors).
    /// - ABSOLUTE FRIEND/GALLERY EXCLUSION: Public Gallery friends & witnesses (Marie, Celeste, Nurse, Salamano,
    ///   Automaton Woman, Raymond, etc.) NEVER receive strings.
    /// - Meursault remains completely stringless unless SetPlayerMarionetteMode(true) / AttachStringsToPlayerHands()
    ///   is invoked in Ending 3C, which drops ONLY vertical cold silver-white strings straight down onto his wrists
    ///   and shoulders with ZERO cross-paddles.
    /// </summary>
    public class MarionetteCourtStage : MonoBehaviour
    {
        private const float CeilingStringDropHeight = 9.5f;

        private static readonly Color ColdSilverStringColor = new Color(0.84f, 0.90f, 0.99f);

        // Absolute exclusion list: friends, gallery, witnesses, and non-judicial civilians NEVER get strings.
        private static readonly string[] ExcludedNonJudicialTokens =
        {
            "Marie",
            "Celeste",
            "Céleste",
            "Nurse",
            "Salamano",
            "Automaton",
            "Robot",
            "Raymond",
            "Gallery",
            "Spectator",
            "Friend",
            "Witness",
            "Public",
            "Perez",
            "Caretaker",
            "Masson",
            "Chaplain",
            "Meursault",
            "Player",
            "Dog"
        };

        // Strict judicial allowlist: Judge, Assessors, Clerk, Prosecutor, and Jurors ONLY.
        private static readonly string[] AllowedJudicialTokens =
        {
            "Judge",
            "Assessor",
            "Clerk",
            "Prosecutor",
            "Juror",
            "Jury",
            "Magistrate",
            "Bailiff",
            "President",
            "Tribunal"
        };

        [Serializable]
        private class VerticalStringLink
        {
            public LineRenderer line;
            public Transform bodyAnchor;
            public float baseStartWidth;
            public float baseEndWidth;
        }

        [Serializable]
        private class PlayerVerticalStringLink
        {
            public LineRenderer line;
            public Transform targetTransform;
            public Vector3 localOffset;
            public float baseStartWidth;
            public float baseEndWidth;
        }

        [SerializeField] private List<VerticalStringLink> links = new List<VerticalStringLink>();
        [SerializeField] private List<MarionetteBindings> actors = new List<MarionetteBindings>();
        [SerializeField] private Transform stageRoot;
        [SerializeField] private GameObject normalDaySunbeams;
        [SerializeField] private Transform playerHandLeft;
        [SerializeField] private Transform playerHandRight;

        private readonly List<PlayerVerticalStringLink> _playerVerticalLinks = new List<PlayerVerticalStringLink>();
        private bool _theaterActive;
        private bool _playerMarionetteActive;
        private float _dramaIntensity = 1f;
        private Material _stringMat;

        // 2nd-order spring state for synchronized gavel puppet-yank & string tension spike
        private float _yankSpringPos;
        private float _yankSpringVel;
        private float _stringTensionSpike;

        private void Awake()
        {
            PurgeLegacyCrossPaddlesAndExcludedLinks();
        }

        public void Initialize(Transform courtRoot, Transform leftHand, Transform rightHand, GameObject daySunbeamsRoot = null)
        {
            if (stageRoot != null)
            {
                SafeDestroy(stageRoot.gameObject);
            }

            ClearJudicialPuppets();
            ClearPlayerStrings();

            stageRoot = new GameObject("MarionetteRigRoot").transform;
            stageRoot.SetParent(courtRoot, false);
            normalDaySunbeams = daySunbeamsRoot;
            playerHandLeft = leftHand;
            playerHandRight = rightHand;
            EnsureStringMaterial();

            // Dark ceiling shadow veil + judicial spotlights ONLY (ZERO wooden gantry beams or cross-paddles!)
            BuildCeilingShadowAndJudicialSpotlights();
            stageRoot.gameObject.SetActive(false);
        }

        private void EnsureStringMaterial()
        {
            if (_stringMat == null)
            {
                _stringMat = Palette.GetSignatureAccentMaterial("PuppetStringColdSilver", ColdSilverStringColor, 1.40f);
            }
        }

        private void BuildCeilingShadowAndJudicialSpotlights()
        {
            if (stageRoot == null) return;

            // High dark ceiling shadow canopy so vertical silver strings vanish naturally into darkness above
            var canopyMat = Palette.GetFacetedWorldMaterial(
                "MarionetteTheaterCanopy",
                new Color(0.04f, 0.06f, 0.14f),
                Palette.CellNightBlue,
                skewFactor: 0.15f,
                desatResistance: 0.0f,
                outlineWidth: 0f);
            var canopy = GameObject.CreatePrimitive(PrimitiveType.Cube);
            canopy.name = "TheatricalDarkCanopy";
            canopy.transform.SetParent(stageRoot, false);
            canopy.transform.localPosition = new Vector3(0f, 8.8f, 5.2f);
            canopy.transform.localScale = new Vector3(18.0f, 0.16f, 20.0f);
            var canopyMr = canopy.GetComponent<MeshRenderer>();
            canopyMr.sharedMaterial = canopyMat;
            canopyMr.shadowCastingMode = ShadowCastingMode.Off;
            canopyMr.receiveShadows = false;
            SafeDestroy(canopy.GetComponent<Collider>());

            // Judicial spotlights illuminating Judge, Prosecutor, and 2-row Jury Box ONLY (gallery friends remain unpuppetized)
            var beamMat = Palette.CreateVolumetricSunbeamMaterial("MarionetteSpotlightBeam", new Color(1.0f, 0.86f, 0.42f, 0.105f));
            Mesh coneMesh = FacetedMeshFactory.CreateTaperedPrism("MarionetteSpotCone", 10, 1.42f, 1.42f, 0.24f, 0.24f, 4.95f);

            AddTheatricalSpotCone("SpotCone_Prosecutor", new Vector3(1.05f, 2.55f, 4.35f), new Vector3(1.05f, 5.05f, 4.35f), new Vector3(0f, 0f, -6f), beamMat, coneMesh, 34f);
            AddTheatricalSpotCone("SpotCone_Judge", new Vector3(0.0f, 2.75f, 10.45f), new Vector3(0.0f, 5.05f, 10.45f), Vector3.zero, beamMat, coneMesh, 32f);
            AddTheatricalSpotCone("SpotCone_Jury", new Vector3(4.85f, 2.55f, 6.15f), new Vector3(4.85f, 5.05f, 6.15f), new Vector3(0f, 0f, 8f), beamMat, coneMesh, 28f);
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
            mr.shadowCastingMode = ShadowCastingMode.Off;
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

        /// <summary>
        /// V3 Public API: Registers a judicial official or juror (Judge, Assessor, Clerk, Prosecutor, Juror)
        /// for vertical cold silver-white marionette strings descending straight down from ceiling shadows (y + 9.5f)
        /// to crown, left/right shoulders, and left/right wrists. Public Gallery friends & witnesses are strictly excluded.
        /// </summary>
        public void RegisterJudicialPuppet(Transform actor)
        {
            if (actor == null) return;
            if (!IsAllowedJudicialPuppet(actor)) return;

            EnsureStageRootExists();
            EnsureStringMaterial();

            var bindings = actor.GetComponent<MarionetteBindings>();
            if (bindings == null)
            {
                bindings = actor.gameObject.AddComponent<MarionetteBindings>();
            }
            EnsureBindingsAnchors(bindings);
            RegisterBindingsInternal(bindings);
        }

        /// <summary>
        /// V3 Public API: Clears all registered judicial puppets and destroys their vertical silver strings.
        /// </summary>
        public void ClearJudicialPuppets()
        {
            for (int i = 0; i < links.Count; i++)
            {
                if (links[i] != null && links[i].line != null)
                {
                    SafeDestroy(links[i].line.gameObject);
                }
            }
            links.Clear();
            actors.Clear();
            PurgeLegacyCrossPaddlesFromHierarchy();
        }

        /// <summary>
        /// Backward-compatible registration entry point used by scene builders.
        /// Strictly enforces judicial-only filtering (rejects all gallery friends/witnesses) and builds
        /// vertical cold silver-white strings ONLY with ZERO cross-paddles.
        /// </summary>
        public void RegisterPuppetActor(MarionetteBindings bindings)
        {
            if (bindings == null) return;
            if (!IsAllowedJudicialPuppet(bindings.transform)) return;

            EnsureStageRootExists();
            EnsureStringMaterial();
            EnsureBindingsAnchors(bindings);
            RegisterBindingsInternal(bindings);
        }

        private void RegisterBindingsInternal(MarionetteBindings bindings)
        {
            if (bindings == null || stageRoot == null) return;
            if (actors.Contains(bindings)) return;
            actors.Add(bindings);

            // Silky continuous razor-thin vertical silver-white strings (0.011–0.014m, ~1.5px continuous at 720p):
            // Crown (head), Left/Right Shoulders, Left/Right Wrists — ZERO wooden cross-paddles!
            AddVerticalString(bindings.headAnchor, $"{bindings.name}_Crown", 0.014f, 0.0125f);
            AddVerticalString(bindings.leftShoulderAnchor, $"{bindings.name}_LShoulder", 0.012f, 0.011f);
            AddVerticalString(bindings.rightShoulderAnchor, $"{bindings.name}_RShoulder", 0.012f, 0.011f);
            AddVerticalString(bindings.leftWristAnchor, $"{bindings.name}_LWrist", 0.0135f, 0.012f);
            AddVerticalString(bindings.rightWristAnchor, $"{bindings.name}_RWrist", 0.0135f, 0.012f);
        }

        /// <summary>
        /// V3 Public API: Activates or deactivates the courtroom vertical-strings marionette stage.
        /// </summary>
        public void SetActive(bool active)
        {
            SetTheaterActive(active, _dramaIntensity);
        }

        public void SetTheaterActive(bool active, float dramaIntensity = 1f)
        {
            PurgeLegacyCrossPaddlesAndExcludedLinks();
            _theaterActive = active;
            _dramaIntensity = dramaIntensity;
            if (stageRoot != null) stageRoot.gameObject.SetActive(active);
            if (normalDaySunbeams != null) normalDaySunbeams.SetActive(!active);
        }

        /// <summary>
        /// V3 Public API (Ending 3C): Drops ONLY ultra-thin vertical cold silver-white strings straight down
        /// from ceiling shadows (y + 9.5f) onto Meursault's wrists & shoulders when active == true,
        /// with ZERO overhead wooden cross-paddles. Clears them when active == false.
        /// </summary>
        public void SetPlayerMarionetteMode(bool active)
        {
            _playerMarionetteActive = active;
            if (active)
            {
                AttachStringsToPlayerHands();
            }
            else
            {
                ClearPlayerStrings();
            }
        }

        /// <summary>
        /// Triggers a synchronized upward string-yank impulse (ActorImpulse.PuppetYank) on all bound
        /// judicial puppets along with a temporary elastic tension pulse on the vertical silver strings.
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

        /// <summary>
        /// Ending 3C: Attaches ONLY ultra-thin vertical cold silver-white strings straight down from
        /// dark ceiling shadows (y + 9.5f) onto Meursault's wrists & shoulders. ZERO cross-paddles!
        /// </summary>
        public void AttachStringsToPlayerHands()
        {
            ClearPlayerStrings();
            EnsureStringMaterial();
            _playerMarionetteActive = true;

            ResolvePlayerHandsIfMissing();

            if (playerHandLeft != null)
            {
                AttachPlayerVerticalString(playerHandLeft, Vector3.zero, "PlayerMarionetteString_LWrist", 0.014f, 0.012f);
                AttachPlayerVerticalString(playerHandLeft, new Vector3(-0.14f, 0.12f, -0.22f), "PlayerMarionetteString_LShoulder", 0.012f, 0.011f);
            }
            if (playerHandRight != null)
            {
                AttachPlayerVerticalString(playerHandRight, Vector3.zero, "PlayerMarionetteString_RWrist", 0.014f, 0.012f);
                AttachPlayerVerticalString(playerHandRight, new Vector3(0.14f, 0.12f, -0.22f), "PlayerMarionetteString_RShoulder", 0.012f, 0.011f);
            }
        }

        public void ClearPlayerStrings()
        {
            _playerMarionetteActive = false;
            for (int i = 0; i < _playerVerticalLinks.Count; i++)
            {
                if (_playerVerticalLinks[i] != null && _playerVerticalLinks[i].line != null)
                {
                    SafeDestroy(_playerVerticalLinks[i].line.gameObject);
                }
            }
            _playerVerticalLinks.Clear();
        }

        private void AttachPlayerVerticalString(Transform target, Vector3 localOffset, string lineName, float startWidth, float endWidth)
        {
            if (target == null) return;
            var go = new GameObject(lineName);
            // Parent under the active player root so Ending 3C vertical strings remain visible even if courtRoot toggles
            go.transform.SetParent(target.root, false);
            var lr = go.AddComponent<LineRenderer>();
            ConfigureVerticalLineRenderer(lr, startWidth, endWidth);

            Vector3 anchorWorld = target.TransformPoint(localOffset);
            lr.SetPosition(0, anchorWorld + Vector3.up * CeilingStringDropHeight);
            lr.SetPosition(1, anchorWorld);

            _playerVerticalLinks.Add(new PlayerVerticalStringLink
            {
                line = lr,
                targetTransform = target,
                localOffset = localOffset,
                baseStartWidth = startWidth,
                baseEndWidth = endWidth
            });
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(0.04f, Time.deltaTime);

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

            float tensionWidthMult = 1f + _stringTensionSpike * 0.45f + Mathf.Abs(_yankSpringPos) * 0.25f;

            // Always live-track Ending 3C player vertical strings (strictly vertical from y + 9.5f, ZERO cross-paddles)
            for (int i = 0; i < _playerVerticalLinks.Count; i++)
            {
                var pLink = _playerVerticalLinks[i];
                if (pLink == null || pLink.line == null || pLink.targetTransform == null) continue;
                bool visible = _playerMarionetteActive && pLink.targetTransform.gameObject.activeInHierarchy;
                pLink.line.enabled = visible;
                if (!visible) continue;

                Vector3 anchorPos = pLink.targetTransform.TransformPoint(pLink.localOffset);
                pLink.line.startWidth = pLink.baseStartWidth * tensionWidthMult;
                pLink.line.endWidth = pLink.baseEndWidth * tensionWidthMult;
                pLink.line.SetPosition(0, anchorPos + Vector3.up * CeilingStringDropHeight);
                pLink.line.SetPosition(1, anchorPos);
            }

            if (!_theaterActive) return;

            // Eerie stop-motion stepped marionette cadence (~3.8 FPS quantized jerks) for judicial actors ONLY
            // Runs in LateUpdate() so overrides layer cleanly on top of Unity Humanoid Animator evaluation.
            float stepped = Mathf.Floor(Time.time * 3.8f) / 3.8f;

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
                    if (actor.name.IndexOf("Prosecutor", StringComparison.OrdinalIgnoreCase) >= 0)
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
                    else if (actor.name.IndexOf("Judge", StringComparison.OrdinalIgnoreCase) >= 0)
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

            // Update taut vertical cold silver-white strings descending straight down from dark ceiling shadows (y + 9.5f)
            for (int i = 0; i < links.Count; i++)
            {
                var link = links[i];
                if (link == null || link.line == null || link.bodyAnchor == null) continue;
                bool visible = link.bodyAnchor.gameObject.activeInHierarchy;
                link.line.enabled = visible;
                if (!visible) continue;

                Vector3 anchorPos = link.bodyAnchor.position;
                link.line.startWidth = link.baseStartWidth * tensionWidthMult;
                link.line.endWidth = link.baseEndWidth * tensionWidthMult;
                link.line.SetPosition(0, anchorPos + Vector3.up * CeilingStringDropHeight);
                link.line.SetPosition(1, anchorPos);
            }
        }

        private void AddVerticalString(Transform bodyAnchor, string tag, float startWidth, float endWidth)
        {
            if (bodyAnchor == null || stageRoot == null) return;

            var lineGo = new GameObject($"SilverString_{tag}");
            lineGo.transform.SetParent(stageRoot, false);
            var lr = lineGo.AddComponent<LineRenderer>();
            ConfigureVerticalLineRenderer(lr, startWidth, endWidth);

            Vector3 anchorPos = bodyAnchor.position;
            lr.SetPosition(0, anchorPos + Vector3.up * CeilingStringDropHeight);
            lr.SetPosition(1, anchorPos);

            links.Add(new VerticalStringLink
            {
                line = lr,
                bodyAnchor = bodyAnchor,
                baseStartWidth = startWidth,
                baseEndWidth = endWidth
            });
        }

        private void ConfigureVerticalLineRenderer(LineRenderer lr, float startWidth, float endWidth)
        {
            EnsureStringMaterial();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = startWidth;
            lr.endWidth = endWidth;
            lr.widthMultiplier = 1f;
            lr.sharedMaterial = _stringMat;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 2;
            lr.startColor = new Color(ColdSilverStringColor.r, ColdSilverStringColor.g, ColdSilverStringColor.b, 0.72f);
            lr.endColor = new Color(ColdSilverStringColor.r, ColdSilverStringColor.g, ColdSilverStringColor.b, 0.96f);
        }

        private void EnsureStageRootExists()
        {
            if (stageRoot != null) return;
            Transform existing = transform.Find("MarionetteRigRoot");
            if (existing != null)
            {
                stageRoot = existing;
            }
            else
            {
                stageRoot = new GameObject("MarionetteRigRoot").transform;
                stageRoot.SetParent(transform, false);
            }
        }

        private void ResolvePlayerHandsIfMissing()
        {
            if (playerHandLeft != null && playerHandRight != null) return;
            var handsAnim = FindAnyObjectByType<FirstPersonHandsAnimator>(FindObjectsInactive.Include);
            if (handsAnim == null) return;

            var all = handsAnim.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name;
                if (playerHandLeft == null && n.IndexOf("LeftHand", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    playerHandLeft = all[i];
                }
                else if (playerHandRight == null && n.IndexOf("RightHand", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    playerHandRight = all[i];
                }
            }
        }

        private static bool IsAllowedJudicialPuppet(Transform actor)
        {
            if (actor == null) return false;

            // Check actor and immediate grouping parents for explicit friend/gallery exclusion first
            Transform cur = actor;
            int depth = 0;
            while (cur != null && depth < 3)
            {
                if (ContainsAnyToken(cur.name, ExcludedNonJudicialTokens))
                {
                    return false;
                }
                cur = cur.parent;
                depth++;
            }

            // Must explicitly belong to the judicial apparatus (Judge, Assessor, Clerk, Prosecutor, Juror)
            return ContainsAnyToken(actor.name, AllowedJudicialTokens);
        }

        private static bool ContainsAnyToken(string text, string[] tokens)
        {
            if (string.IsNullOrEmpty(text) || tokens == null) return false;
            for (int i = 0; i < tokens.Length; i++)
            {
                if (text.IndexOf(tokens[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static void EnsureBindingsAnchors(MarionetteBindings bindings)
        {
            if (bindings == null) return;
            Transform root = bindings.transform;
            var anim = root.GetComponentInChildren<Animator>(true);
            bool humanoid = anim != null && anim.isHuman;
            if (humanoid) bindings.isHumanoidRig = true;

            if (bindings.headAnchor == null)
            {
                bindings.headAnchor = ResolveBoneOrCreateAnchor(
                    root, anim, humanoid, HumanBodyBones.Head,
                    new[] { "Head", "Crown" },
                    "PuppetAnchor_Crown", new Vector3(0f, 1.64f, 0f));
            }
            if (bindings.leftShoulderAnchor == null)
            {
                bindings.leftShoulderAnchor = ResolveBoneOrCreateAnchor(
                    root, anim, humanoid, HumanBodyBones.LeftUpperArm,
                    new[] { "LeftShoulder", "LShoulder", "LeftUpperArm" },
                    "PuppetAnchor_LShoulder", new Vector3(-0.21f, 1.38f, 0f));
            }
            if (bindings.rightShoulderAnchor == null)
            {
                bindings.rightShoulderAnchor = ResolveBoneOrCreateAnchor(
                    root, anim, humanoid, HumanBodyBones.RightUpperArm,
                    new[] { "RightShoulder", "RShoulder", "RightUpperArm" },
                    "PuppetAnchor_RShoulder", new Vector3(0.21f, 1.38f, 0f));
            }
            if (bindings.leftWristAnchor == null)
            {
                bindings.leftWristAnchor = ResolveBoneOrCreateAnchor(
                    root, anim, humanoid, HumanBodyBones.LeftHand,
                    new[] { "LeftWrist", "LeftHand", "LWrist" },
                    "PuppetAnchor_LWrist", new Vector3(-0.30f, 0.98f, 0.14f));
            }
            if (bindings.rightWristAnchor == null)
            {
                bindings.rightWristAnchor = ResolveBoneOrCreateAnchor(
                    root, anim, humanoid, HumanBodyBones.RightHand,
                    new[] { "RightWrist", "RightHand", "RWrist" },
                    "PuppetAnchor_RWrist", new Vector3(0.30f, 0.98f, 0.14f));
            }
        }

        private static Transform ResolveBoneOrCreateAnchor(
            Transform root,
            Animator anim,
            bool humanoid,
            HumanBodyBones bone,
            string[] nameHints,
            string fallbackAnchorName,
            Vector3 fallbackLocalPos)
        {
            if (humanoid && anim != null)
            {
                Transform b = anim.GetBoneTransform(bone);
                if (b != null) return b;
            }

            var children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] == root) continue;
                for (int h = 0; h < nameHints.Length; h++)
                {
                    if (children[i].name.IndexOf(nameHints[h], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return children[i];
                    }
                }
            }

            Transform existing = root.Find(fallbackAnchorName);
            if (existing != null) return existing;

            var anchorGo = new GameObject(fallbackAnchorName);
            anchorGo.transform.SetParent(root, false);
            anchorGo.transform.localPosition = fallbackLocalPos;
            return anchorGo.transform;
        }

        /// <summary>
        /// Defensive guard: purges any legacy serialized wooden cross-paddles/beams AND strips
        /// any non-judicial gallery/friend actors or strings from pre-V3 scenes.
        /// </summary>
        private void PurgeLegacyCrossPaddlesAndExcludedLinks()
        {
            PurgeLegacyCrossPaddlesFromHierarchy();

            for (int i = actors.Count - 1; i >= 0; i--)
            {
                var actor = actors[i];
                if (actor == null || !IsAllowedJudicialPuppet(actor.transform))
                {
                    actors.RemoveAt(i);
                }
            }

            for (int i = links.Count - 1; i >= 0; i--)
            {
                var link = links[i];
                if (link == null || link.line == null || link.bodyAnchor == null || !IsAnchorAllowedJudicial(link.bodyAnchor))
                {
                    if (link != null && link.line != null)
                    {
                        SafeDestroy(link.line.gameObject);
                    }
                    links.RemoveAt(i);
                }
            }
        }

        private void PurgeLegacyCrossPaddlesFromHierarchy()
        {
            Transform searchRoot = stageRoot != null ? stageRoot : transform.Find("MarionetteRigRoot");
            if (searchRoot == null) return;

            var children = searchRoot.GetComponentsInChildren<Transform>(true);
            for (int i = children.Length - 1; i >= 0; i--)
            {
                Transform child = children[i];
                if (child == null || child == searchRoot) continue;
                string n = child.name;
                bool forbiddenLegacy =
                    n.IndexOf("CrossPaddle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("CrossBar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("CrossBeam", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("BarMain", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("BarCross", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("CenterPeg", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("RigBeam", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("CeilingTie", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("SpotCone_Gallery", StringComparison.OrdinalIgnoreCase) >= 0;

                if (forbiddenLegacy)
                {
                    SafeDestroy(child.gameObject);
                }
            }
        }

        private static bool IsAnchorAllowedJudicial(Transform bodyAnchor)
        {
            if (bodyAnchor == null) return false;
            var bindings = bodyAnchor.GetComponentInParent<MarionetteBindings>(true);
            if (bindings != null)
            {
                return IsAllowedJudicialPuppet(bindings.transform);
            }
            return IsAllowedJudicialPuppet(bodyAnchor);
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
