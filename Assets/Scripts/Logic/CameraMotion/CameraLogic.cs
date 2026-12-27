using System;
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
            Vec3 a = from.Position;
            Vec3 b = to.Position;
            Vec3 pos = new Vec3(
                a.X + (b.X - a.X) * k,
                a.Y + (b.Y - a.Y) * k,
                a.Z + (b.Z - a.Z) * k);
            return new CameraPose(pos, Slerp(in from.Rotation, in to.Rotation, k));
        }

        private static Quat Slerp(in Quat a, in Quat b, float t)
        {
            float dot = a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W;
            float bx = b.X;
            float by = b.Y;
            float bz = b.Z;
            float bw = b.W;

            if (dot < 0f)
            {
                dot = -dot;
                bx = -bx;
                by = -by;
                bz = -bz;
                bw = -bw;
            }

            if (dot > 0.9995f)
            {
                float x = a.X + (bx - a.X) * t;
                float y = a.Y + (by - a.Y) * t;
                float z = a.Z + (bz - a.Z) * t;
                float w = a.W + (bw - a.W) * t;
                float inv = 1f / (float)Math.Sqrt(x * x + y * y + z * z + w * w);
                return new Quat(x * inv, y * inv, z * inv, w * inv);
            }

            double theta = Math.Acos(dot);
            double sinTheta = Math.Sin(theta);
            float w1 = (float)(Math.Sin((1.0 - t) * theta) / sinTheta);
            float w2 = (float)(Math.Sin(t * theta) / sinTheta);
            return new Quat(
                a.X * w1 + bx * w2,
                a.Y * w1 + by * w2,
                a.Z * w1 + bz * w2,
                a.W * w1 + bw * w2);
        }
    }
}
