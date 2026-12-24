using UnityEngine;

namespace Unfinished.Logic
{
    public readonly struct InputSnapshot
    {
        public readonly Vector2 Move;
        public readonly bool JumpPressed;
        public readonly bool TabPressed;
        public readonly bool PointerPressed;
        public readonly Vector2 PointerPosition;
        public readonly bool ForwardHeld;
        public readonly bool BackHeld;
        public readonly bool RotateLeftHeld;
        public readonly bool RotateRightHeld;
        public readonly bool SubmitPressed;

        public InputSnapshot(
            Vector2 move,
            bool jumpPressed,
            bool tabPressed,
            bool pointerPressed,
            Vector2 pointerPosition,
            bool forwardHeld,
            bool backHeld,
            bool rotateLeftHeld,
            bool rotateRightHeld,
            bool submitPressed)
        {
            Move = move;
            JumpPressed = jumpPressed;
            TabPressed = tabPressed;
            PointerPressed = pointerPressed;
            PointerPosition = pointerPosition;
            ForwardHeld = forwardHeld;
            BackHeld = backHeld;
            RotateLeftHeld = rotateLeftHeld;
            RotateRightHeld = rotateRightHeld;
            SubmitPressed = submitPressed;
        }
    }
}
