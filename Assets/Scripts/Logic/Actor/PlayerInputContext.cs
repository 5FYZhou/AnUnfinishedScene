namespace Unfinished.Logic.Actor
{
    /// <summary>单步上下文：时间、状态、输入与观测事实</summary>
    public readonly struct PlayerInputContext
    {
        public readonly float DeltaTime;
        public readonly GameState State;
        public readonly InputSnapshot Input;
        public readonly bool IsGrounded;
        public readonly bool OutOfScreen;
        public readonly bool DoorTouched;

        public PlayerInputContext(
            float deltaTime,
            GameState state,
            in InputSnapshot input,
            bool isGrounded,
            bool outOfScreen,
            bool doorTouched)
        {
            DeltaTime = deltaTime;
            State = state;
            Input = input;
            IsGrounded = isGrounded;
            OutOfScreen = outOfScreen;
            DoorTouched = doorTouched;
        }
    }
}
