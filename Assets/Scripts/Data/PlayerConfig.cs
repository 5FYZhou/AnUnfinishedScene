namespace Unfinished.Data
{
    public readonly struct PlayerConfig
    {
        public readonly float MoveSpeed;
        public readonly float JumpSpeed;

        public PlayerConfig(float moveSpeed, float jumpSpeed)
        {
            MoveSpeed = moveSpeed;
            JumpSpeed = jumpSpeed;
        }
    }
}
