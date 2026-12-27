using UnityEngine.InputSystem;

namespace Unfinished.Presentation.Input
{
    public sealed class InputKeyMap
    {
        public Key[] MoveLeft = { Key.A, Key.LeftArrow };
        public Key[] MoveRight = { Key.D, Key.RightArrow };
        public Key[] MoveDown = { Key.S, Key.DownArrow };
        public Key[] MoveUp = { Key.W, Key.UpArrow };
        public Key Forward = Key.E;
        public Key Back = Key.Q;
        public Key SwitchView = Key.Tab;
        public Key Jump = Key.Space;
        public Key Submit = Key.Space;
    }
}
