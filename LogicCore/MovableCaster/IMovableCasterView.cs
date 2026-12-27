using System.Numerics;

namespace Unfinished.Logic.MovableCaster
{
    public interface IMovableCasterView
    {
        bool TryPickCaster(in Vector2 pointerPosition, out CasterPick pick);
        void ApplySelection(in CasterSelection selection);
        void ApplyMove(in CasterMove move);
    }
}
