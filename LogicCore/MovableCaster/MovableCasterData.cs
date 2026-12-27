using Unfinished.Data;
using System.Numerics;

namespace Unfinished.Logic.MovableCaster
{
    /// <summary>点击拾取结果</summary>
    public readonly struct CasterPick
    {
        public readonly bool Hit;
        public readonly int CasterKey;
        public readonly string CasterId;

        public CasterPick(int casterKey, string casterId)
        {
            Hit = true;
            CasterKey = casterKey;
            CasterId = casterId;
        }
    }

    /// <summary>选中高亮数据</summary>
    public readonly struct CasterSelection
    {
        public readonly bool HasSelection;
        public readonly int CasterKey;
        public readonly Vector4 HighlightColor;

        public CasterSelection(int casterKey, in Vector4 highlightColor)
        {
            HasSelection = true;
            CasterKey = casterKey;
            HighlightColor = highlightColor;
        }
    }

    /// <summary>单帧位移指令</summary>
    public readonly struct CasterMove
    {
        public readonly int CasterKey;
        public readonly Vector3 Delta;

        public CasterMove(int casterKey, Vector3 delta)
        {
            CasterKey = casterKey;
            Delta = delta;
        }
    }
}
