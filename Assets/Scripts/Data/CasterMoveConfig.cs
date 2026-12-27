namespace Unfinished.Data
{
    /// <summary>纯 C# 颜色，四通道取值 0~1</summary>
    public readonly struct Rgba
    {
        public readonly float R;
        public readonly float G;
        public readonly float B;
        public readonly float A;

        public Rgba(float r, float g, float b, float a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }

    /// <summary>单个可移动皮影相对初始位置的位移边界、速度与高亮颜色</summary>
    public readonly struct CasterMoveConfig
    {
        public static readonly Rgba DefaultHighlight = new Rgba(0f, 0.09524608f, 0.8553459f, 0f);

        public readonly string CasterId;
        public readonly Vec3 MinOffset;
        public readonly Vec3 MaxOffset;
        public readonly float Speed;
        public readonly Rgba HighlightColor;

        public CasterMoveConfig(string casterId, float maxLeft, float maxRight,
            float maxDown, float maxUp, float maxBackward, float maxForward, float speed)
            : this(casterId, maxLeft, maxRight, maxDown, maxUp, maxBackward, maxForward,
                speed, DefaultHighlight)
        {
        }

        public CasterMoveConfig(string casterId, float maxLeft, float maxRight,
            float maxDown, float maxUp, float maxBackward, float maxForward, float speed,
            in Rgba highlightColor)
        {
            CasterId = casterId;
            MinOffset = new Vec3(-maxLeft, -maxDown, -maxBackward);
            MaxOffset = new Vec3(maxRight, maxUp, maxForward);
            Speed = speed;
            HighlightColor = highlightColor;
        }
    }

    /// <summary>按皮影 id 写死的可移动带杆皮影表；表中不存在即不可选中</summary>
    public static class CasterMoveTable
    {
        private static readonly CasterMoveConfig[] Entries =
        {
            new CasterMoveConfig("Plank_Color", 4f, 4f, 2.2f, 2.2f, 2f, 0.6f, 3f),
            new CasterMoveConfig("Stone_Color", 4f, 4f, 2.2f, 2.2f, 3f, 1.5f, 3f),
            new CasterMoveConfig("Rack_Color", 4f, 4f, 2.2f, 2.2f, 2f, 0.6f, 3f),
            new CasterMoveConfig("Vat_Color", 4f, 4f, 2.2f, 2.2f, 2f, 0.6f, 3f),
            new CasterMoveConfig("L2_Plank", 4f, 4f, 2.2f, 2.2f, 2f, 0.6f, 3f),
            new CasterMoveConfig("L2_Rack", 4f, 4f, 2.2f, 2.2f, 2f, 0.6f, 3f),
            new CasterMoveConfig("L2_Vat", 4f, 4f, 2.2f, 2.2f, 2f, 0.6f, 3f),
            new CasterMoveConfig("L3_Plank", 4f, 4f, 2.2f, 2.2f, 2f, 0.6f, 3f),
        };

        public static bool TryGet(string casterId, out CasterMoveConfig config)
        {
            if (!string.IsNullOrEmpty(casterId))
            {
                for (int i = 0; i < Entries.Length; i++)
                {
                    if (Entries[i].CasterId == casterId)
                    {
                        config = Entries[i];
                        return true;
                    }
                }
            }

            config = default;
            return false;
        }
    }
}
