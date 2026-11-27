using UnityEngine;

namespace Outstander.Gameplay
{
    public class OrdealController : MonoBehaviour
    {
        public float MoveSpeedMultiplier { get; private set; } = 1f;
        public float LookViscosity { get; private set; } = 0f;
        public float StepSinkDepth { get; private set; } = 0f;
        public float HoldActionDuration { get; private set; } = 0.25f;

        private bool _inOrdeal;
        private float _targetMoveMult = 1f;
        private float _targetLookViscosity = 0f;
        private float _targetSink = 0f;
        private float _catharsisFlash = 0f;

        public void SetOrdealState(bool active, float moveMultiplier = 0.42f, float lookViscosity = 0.72f, float sinkDepth = 0.07f, float holdSeconds = 1.4f)
        {
            _inOrdeal = active;
            _targetMoveMult = active ? Mathf.Clamp(moveMultiplier, 0.25f, 1f) : 1f;
            _targetLookViscosity = active ? Mathf.Clamp(lookViscosity, 0f, 0.9f) : 0f;
            _targetSink = active ? sinkDepth : 0f;
            HoldActionDuration = active ? holdSeconds : 0.2f;
        }

        public void TriggerCatharsisBreak()
        {
            _inOrdeal = false;
            _targetMoveMult = 1.2f;
            _targetLookViscosity = 0f;
            _targetSink = 0f;
            HoldActionDuration = 0.1f;
            _catharsisFlash = 1f;
        }

        private void Update()
        {
            float rate = _catharsisFlash > 0f ? 14f : 4f;
            MoveSpeedMultiplier = Mathf.Lerp(MoveSpeedMultiplier, _targetMoveMult, Time.deltaTime * rate);
            LookViscosity = Mathf.Lerp(LookViscosity, _targetLookViscosity, Time.deltaTime * rate);
            StepSinkDepth = Mathf.Lerp(StepSinkDepth, _targetSink, Time.deltaTime * rate);
            if (_catharsisFlash > 0f) _catharsisFlash = Mathf.Max(0f, _catharsisFlash - Time.deltaTime);
        }

        public bool IsInOrdeal => _inOrdeal;
    }
}
