using System.Numerics;
using Unfinished.Data;
using Unfinished.Logic.Game;

namespace Unfinished.Logic.CameraMotion
{
    public sealed class CameraLogic
    {
        private readonly CameraFlightConfig _config;
        private readonly GameManager _gameManager;

        private bool _inScreenView;
        private bool _flying;
        private bool _targetScreenView;
        private float _flightElapsed;
        private CameraPose _flightStart;
        private CameraPose _backstage;
        private CameraPose _frontstage;
        private CameraPose _current;

        public CameraLogic(in CameraFlightConfig config, GameManager gameManager)
        {
            _config = config;
            _gameManager = gameManager ?? throw new ArgumentNullException(nameof(gameManager));
            _backstage = config.Backstage;
            _frontstage = config.Frontstage;
            _current = config.Backstage;
        }

        public CameraFrame Tick(float deltaTime, in InputSnapshot input)
        {
            GameState state = _gameManager.CurrentState;
            if (!_flying && input.TabPressed &&
                (state == GameState.Backstage || state == GameState.Frontstage))
            {
                return BeginFlight();
            }

            if (!_flying) return default;

            _flightElapsed += deltaTime;
            float t = _config.Duration > 0f
                ? Clamp01(_flightElapsed / _config.Duration)
                : 1f;
            if (t < 1f)
            {
                float k = _config.Evaluate(t);
                CameraPose end = _targetScreenView ? _frontstage : _backstage;
                CameraPose pose = Interpolate(in _flightStart, in end, k);
                _current = pose;
                return new CameraFrame(true, in pose, false, false);
            }

            CameraPose finalPose = _targetScreenView ? _frontstage : _backstage;
            CameraFrame frame = new CameraFrame(true, in finalPose, _targetScreenView, true);
            _current = finalPose;
            _inScreenView = _targetScreenView;
            _flying = false;
            _gameManager.ChangeState(_inScreenView ? GameState.Frontstage : GameState.Backstage);
            return frame;
        }

        private CameraFrame BeginFlight()
        {
            _flying = true;
            _targetScreenView = !_inScreenView;
            _flightElapsed = 0f;
            _flightStart = _current;
            if (!_inScreenView) _backstage = _flightStart;
            bool switchCamera = !_targetScreenView;
            _gameManager.ChangeState(GameState.CameraSwitching);
            return new CameraFrame(false, default, switchCamera, false);
        }

        private static float Clamp01(float value) =>
            value < 0f ? 0f : (value > 1f ? 1f : value);

        private static CameraPose Interpolate(in CameraPose from, in CameraPose to, float k)
        {
            Vector3 pos = Vector3.Lerp(from.Position, to.Position, k);
            Quaternion rot = Quaternion.Slerp(from.Rotation, to.Rotation, k);
            return new CameraPose(pos, rot);
        }
    }
}
