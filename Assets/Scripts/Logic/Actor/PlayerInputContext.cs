namespace Unfinished.Logic.Actor
{
    /// <summary>单步上下文：时间、输入与观测事实</summary>
    public readonly struct PlayerInputContext
    {
        public readonly float DeltaTime;
        public readonly InputSnapshot Input;
        public readonly bool IsGrounded;
        public readonly bool OutOfScreen;
        public readonly bool DoorTouched;

        public PlayerInputContext(
            float deltaTime,
            in InputSnapshot input,
            bool isGrounded,
            bool outOfScreen,
            bool doorTouched)
        {
            DeltaTime = deltaTime;
            Input = input;
            IsGrounded = isGrounded;
            OutOfScreen = outOfScreen;
            DoorTouched = doorTouched;
        }
    }
}
