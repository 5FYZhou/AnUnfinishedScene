using Unfinished.Data;
using System.Numerics;

namespace Unfinished.Logic.CreatShadow
{
    /// <summary>单个皮影的投影输入，只含纯值与纯数据</summary>
    public readonly struct ShadowProjectionInput
    {
        public readonly int CasterKey;
        public readonly string CasterName;
        public readonly Vector3 LightPosition;
        public readonly Vector3 CurtainOrigin;
        public readonly Vector3 CurtainNormal;
        public readonly Vector3 Center;
        public readonly Vector3 BoundsMin;
        public readonly Vector3 BoundsMax;
        public readonly Vector3 Offset;
        public readonly ShadowMapping Mapping;

        public ShadowProjectionInput(int casterKey, string casterName, Vector3 lightPosition,
            Vector3 curtainOrigin, Vector3 curtainNormal, Vector3 center, Vector3 boundsMin,
            Vector3 boundsMax, Vector3 offset, in ShadowMapping mapping)
        {
            CasterKey = casterKey;
            CasterName = casterName;
            LightPosition = lightPosition;
            CurtainOrigin = curtainOrigin;
            CurtainNormal = curtainNormal;
            Center = center;
            BoundsMin = boundsMin;
            BoundsMax = boundsMax;
            Offset = offset;
            Mapping = mapping;
        }
    }

    /// <summary>单个皮影的投影输出：幕布世界位置与尺寸，不含旋转</summary>
    public readonly struct ShadowProjectionOutput
    {
        public readonly int CasterKey;
        public readonly string CasterName;
        public readonly bool Hit;
        public readonly Vector3 Position;
        public readonly Vector2 Size;
        public readonly ShadowMapping Mapping;

        public ShadowProjectionOutput(int casterKey, string casterName, bool hit,
            Vector3 position, Vector2 size, in ShadowMapping mapping)
        {
            CasterKey = casterKey;
            CasterName = casterName;
            Hit = hit;
            Position = position;
            Size = size;
            Mapping = mapping;
        }
    }
}
