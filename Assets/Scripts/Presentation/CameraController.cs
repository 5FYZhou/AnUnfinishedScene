using UnityEngine;
using UnityEngine.Device;
using Unfinished.Logic;
using Unfinished.Presentation.Root;

namespace Unfinished.Presentation
{
    public class CameraController : MonoBehaviour, ISceneRoot, IRenderTicked
    {
        public int Order => SceneOrder.Camera;

        private GameRoot _root;

        private void OnEnable() => GameRoot.Instance.RegisterSceneRoot(this);
        private void OnDisable() => GameRoot.Instance.UnregisterSceneRoot(this);

        public void Attach() => _root = GameRoot.Instance;

        public Camera mainCam;
        public Camera screenCam;

        public RenderTexture screenRT;

        public Transform screenViewPoint;

        public float flyTime = 0.6f;
        public AnimationCurve flyCurve;

        bool inScreenView = false;
        bool _flying = false;
        bool _targetScreenView = false;
        float _flightElapsed = 0f;

        Vector3 _flightStartPos;
        Quaternion _flightStartRot;
        Vector3 _backstagePos;
        Quaternion _backstageRot;

        void Start()
        {
            // 初始状态
            mainCam.enabled = true;
            screenCam.enabled = false;
        }

        public void RenderTick(float deltaTime, in InputSnapshot input)
        {
            GameState state = _root.GameManager.CurrentState;

            if (!_flying && input.TabPressed &&
                (state == GameState.Backstage || state == GameState.Frontstage))
            {
                _flying = true;
                _targetScreenView = !inScreenView;
                _flightElapsed = 0f;
                _flightStartPos = mainCam.transform.position;
                _flightStartRot = mainCam.transform.rotation;
                if (!inScreenView)
                {
                    _backstagePos = _flightStartPos;
                    _backstageRot = _flightStartRot;
                }

                if (!_targetScreenView)
                {
                    // 切回 Main Camera
                    screenCam.enabled = false;
                    screenCam.targetTexture = screenRT;
                    mainCam.enabled = true;
                }

                _root.GameManager.ChangeState(GameState.CameraSwitching);
                return;
            }

            if (!_flying || state != GameState.CameraSwitching) return;

            _flightElapsed += deltaTime;
            float t = Mathf.Clamp01(_flightElapsed / flyTime);
            float k = flyCurve.Evaluate(t);

            Vector3 endPos = _targetScreenView ? screenViewPoint.position : _backstagePos;
            Quaternion endRot = _targetScreenView ? screenViewPoint.rotation : _backstageRot;
            mainCam.transform.position = Vector3.Lerp(_flightStartPos, endPos, k);
            mainCam.transform.rotation = Quaternion.Slerp(_flightStartRot, endRot, k);

            if (t < 1f) return;

            mainCam.transform.position = endPos;
            mainCam.transform.rotation = endRot;

            if (_targetScreenView)
            {
                // 切到 Screen Camera
                mainCam.enabled = false;
                screenCam.targetTexture = null;
                screenCam.enabled = true;
            }

            inScreenView = _targetScreenView;
            _flying = false;

            _root.GameManager.ChangeState(inScreenView ? GameState.Frontstage : GameState.Backstage);
        }
    }
}
