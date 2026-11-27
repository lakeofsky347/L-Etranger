using System;
using System.Collections.Generic;
using UnityEngine;
using Outstander.Visuals;

namespace Outstander.Gameplay
{
    public class MarionetteCourtStage : MonoBehaviour
    {
        [Serializable]
        private class PuppetLink
        {
            public LineRenderer line;
            public Transform topPaddlePoint;
            public Transform bodyAnchor;
        }

        [SerializeField] private List<PuppetLink> links = new List<PuppetLink>();
        [SerializeField] private List<Transform> crossPaddles = new List<Transform>();
        [SerializeField] private List<MarionetteBindings> actors = new List<MarionetteBindings>();
        [SerializeField] private Transform stageRoot;
        [SerializeField] private Transform playerHandLeft;
        [SerializeField] private Transform playerHandRight;

        private readonly List<GameObject> _playerWristStrings = new List<GameObject>();
        private bool _theaterActive;
        private float _dramaIntensity;
        private Material _stringMat;

        public void Initialize(Transform courtRoot, Transform leftHand, Transform rightHand)
        {
            stageRoot = new GameObject("MarionetteRigRoot").transform;
            stageRoot.SetParent(courtRoot, false);
            playerHandLeft = leftHand;
            playerHandRight = rightHand;
            _stringMat = Palette.GetSignatureAccentMaterial("PuppetString", Palette.PuppetStringSilver, 1.35f);
            stageRoot.gameObject.SetActive(false);
        }

        public void RegisterPuppetActor(MarionetteBindings bindings)
        {
            if (bindings == null || stageRoot == null) return;
            actors.Add(bindings);

            var paddle = new GameObject($"CrossPaddle_{bindings.name}");
            paddle.transform.SetParent(stageRoot, false);
            paddle.transform.position = bindings.transform.position + new Vector3(0f, 3.85f, 0f);
            crossPaddles.Add(paddle.transform);

            var woodMat = Palette.GetFacetedWorldMaterial("PuppetPaddleWood", Palette.MahoganyWood);
            CreatePaddleBar(paddle.transform, new Vector3(0.75f, 0.06f, 0.08f), Vector3.zero, woodMat);
            CreatePaddleBar(paddle.transform, new Vector3(0.08f, 0.06f, 0.65f), Vector3.zero, woodMat);

            AddString(paddle.transform, new Vector3(0f, 0f, 0.25f), bindings.headAnchor);
            AddString(paddle.transform, new Vector3(-0.34f, 0f, 0f), bindings.leftWristAnchor);
            AddString(paddle.transform, new Vector3(0.34f, 0f, 0f), bindings.rightWristAnchor);
        }

        public void SetTheaterActive(bool active, float dramaIntensity = 1f)
        {
            _theaterActive = active;
            _dramaIntensity = dramaIntensity;
            if (stageRoot != null) stageRoot.gameObject.SetActive(active);
        }

        public void AttachStringsToPlayerHands()
        {
            ClearPlayerStrings();
            if (stageRoot == null) return;
            stageRoot.gameObject.SetActive(true);
            _theaterActive = true;
            if (_stringMat == null) _stringMat = Palette.GetSignatureAccentMaterial("PuppetString", Palette.PuppetStringSilver, 1.35f);

            AttachPlayerWristString(playerHandLeft);
            AttachPlayerWristString(playerHandRight);
        }

        public void ClearPlayerStrings()
        {
            for (int i = 0; i < _playerWristStrings.Count; i++)
            {
                if (_playerWristStrings[i] != null) SafeDestroy(_playerWristStrings[i]);
            }
            _playerWristStrings.Clear();
        }

        private void AttachPlayerWristString(Transform hand)
        {
            if (hand == null) return;
            var go = new GameObject("PlayerMarionetteString");
            go.transform.SetParent(stageRoot, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.008f;
            lr.endWidth = 0.006f;
            lr.sharedMaterial = _stringMat;
            lr.SetPosition(0, hand.position + new Vector3(0f, 3.2f, 0f));
            lr.SetPosition(1, hand.position);
            _playerWristStrings.Add(go);
        }

        private void Update()
        {
            if (!_theaterActive) return;

            float stepped = Mathf.Floor(Time.time * 3.5f) / 3.5f;
            for (int i = 0; i < crossPaddles.Count; i++)
            {
                if (crossPaddles[i] == null) continue;
                float tilt = Mathf.Sin(stepped * 2.4f + i * 0.7f) * 14f * _dramaIntensity;
                crossPaddles[i].localRotation = Quaternion.Euler(tilt * 0.4f, 0f, tilt);
            }

            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                if (actor == null) continue;
                if (actor.headAnchor != null)
                {
                    float headTilt = Mathf.Sin(stepped * 2.8f + i * 0.4f) * 18f * _dramaIntensity;
                    actor.headAnchor.localRotation = Quaternion.Euler(10f, 0f, headTilt);
                }
                if (actor.rightArmPivot != null && actor.name.Contains("Prosecutor"))
                {
                    float jab = Mathf.Sin(stepped * 4.0f) * 18f * _dramaIntensity;
                    actor.rightArmPivot.localRotation = Quaternion.Euler(-115f + jab, -14f, -8f);
                }
            }

            for (int i = 0; i < links.Count; i++)
            {
                var link = links[i];
                if (link.line == null || link.topPaddlePoint == null || link.bodyAnchor == null) continue;
                link.line.SetPosition(0, link.topPaddlePoint.position);
                link.line.SetPosition(1, link.bodyAnchor.position);
            }
        }

        private void CreatePaddleBar(Transform parent, Vector3 scale, Vector3 offset, Material woodMat)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(bar.GetComponent<Collider>());
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = offset;
            bar.transform.localScale = scale;
            bar.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void AddString(Transform paddle, Vector3 localAttach, Transform bodyAnchor)
        {
            if (bodyAnchor == null) return;
            var attachPt = new GameObject("StringTop").transform;
            attachPt.SetParent(paddle, false);
            attachPt.localPosition = localAttach;

            var lineGo = new GameObject("SilverString");
            lineGo.transform.SetParent(stageRoot, false);
            var lr = lineGo.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.011f;
            lr.endWidth = 0.008f;
            lr.sharedMaterial = _stringMat;
            lr.SetPosition(0, attachPt.position);
            lr.SetPosition(1, bodyAnchor.position);

            links.Add(new PuppetLink { line = lr, topPaddlePoint = attachPt, bodyAnchor = bodyAnchor });
        }
    }
}
