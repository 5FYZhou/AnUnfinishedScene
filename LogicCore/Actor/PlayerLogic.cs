using System.Numerics;
using Unfinished.Data;

namespace Unfinished.Logic.Actor
{
    /// <summary>玩家状态与业务规则所有者：每步由输入快照算出输出快照</summary>
    public sealed class PlayerLogic
    {
        private readonly PlayerConfig _config;
        private readonly IMoveMotor _motor;
        private readonly IPlayerView _view;
        private bool _isJumping;
        private bool _isMoving;
        private int _facing;
        private bool _doorTouched;
        private bool _subscribed;
        private GameState _state;
        private bool _active;

        public PlayerLogic(in PlayerConfig config, IMoveMotor motor, IPlayerView view)
        {
            _config = config;
            _motor = motor;
            _view = view;
        }

        public void Subscribe(GameState initialState)
        {
            if (_subscribed) return;
            _subscribed = true;
            EventCenter.GameStateChanged += OnGameStateChanged;
            _state = initialState;
            _active = initialState == GameState.Frontstage;
            _view.SetActive(_active);
        }

        public void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            EventCenter.GameStateChanged -= OnGameStateChanged;
            _active = false;
            _view.SetActive(false);
        }

        private void OnGameStateChanged(GameState state, EventCenter.GameStateFlags flags)
        {
            _state = state;
            bool active = state == GameState.Frontstage;
            if (_active == active) return;
            _active = active;
            _view.SetActive(active);
        }

        public PlayerOutput Tick(in PlayerInputContext ctx)
        {
            _doorTouched = ctx.DoorTouched;

            if (_state != GameState.Frontstage)
            {
                ResetMotion();
                return new PlayerOutput(false, false, 0, false, _doorTouched);
            }

            if (ctx.OutOfScreen)
            {
                ResetMotion();
                return new PlayerOutput(false, false, 0, true, _doorTouched);
            }

            if (ctx.IsGrounded) _isJumping = false;

            bool isLeft = ctx.Input.Move.X < 0f;
            bool isRight = ctx.Input.Move.X > 0f;
            // 幕前屏幕方向与幕后操作方向相反，保留源项目镜像映射
            _facing = isLeft ? 1 : isRight ? -1 : 0;
            _isMoving = isLeft || isRight;
            _motor.SetVelocityX(_facing * _config.MoveSpeed);

            if (ctx.Input.JumpPressed && !_isJumping && ctx.IsGrounded)
            {
                _isJumping = true;
                _motor.SetVelocityY(_config.JumpSpeed);
            }

            return new PlayerOutput(_isJumping, _isMoving, _facing, false, _doorTouched);
        }

        private void ResetMotion()
        {
            _isJumping = false;
            _isMoving = false;
            _facing = 0;
            _motor.SetVelocity(Vector2.Zero);
        }
    }
}
