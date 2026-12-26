namespace Unfinished.Logic.Actor
{
    public readonly struct PlayerOutput
    {
        public readonly bool IsActive;
        public readonly bool IsJumping;
        public readonly bool IsMoving;
        public readonly int Facing;
        public readonly bool ResetRequested;
        public readonly bool DoorTouched;

        public PlayerOutput(
            bool isActive,
            bool isJumping,
            bool isMoving,
            int facing,
            bool resetRequested,
            bool doorTouched)
        {
            IsActive = isActive;
            IsJumping = isJumping;
            IsMoving = isMoving;
            Facing = facing;
            ResetRequested = resetRequested;
            DoorTouched = doorTouched;
        }
    }
}
