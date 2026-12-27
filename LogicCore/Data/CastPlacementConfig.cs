using System.Numerics;

namespace Unfinished.Data
{
    /// <summary>皮影放置配置</summary>
    public readonly struct CastPlacementEntry
    {
        public readonly string CastId;
        public readonly Vector3 LocalScale;
        public readonly Vector3 LocalPosition;
        public readonly string Tag;

        public CastPlacementEntry(string castId, in Vector3 localScale,
            in Vector3 localPosition, string tag)
        {
            CastId = castId;
            LocalScale = localScale;
            LocalPosition = localPosition;
            Tag = tag;
        }
    }

    /// <summary>按关卡写死的皮影表</summary>
    public static class CastPlacementTable
    {
        private const string DefaultTag = "Untagged";
        private static readonly CastPlacementEntry[] Empty = new CastPlacementEntry[0];

        private static readonly CastPlacementEntry[] Level1 =
        {
            new CastPlacementEntry("Plank_Color",
                new Vector3(0.20000002f, 0.7863707f, 0.024902003f),
                new Vector3(12.391f, -3.491f, 4.249f), DefaultTag),
            new CastPlacementEntry("Stone_Color",
                new Vector3(0.1f, 0.5199316f, 0.044540986f),
                new Vector3(10.915f, -3.176f, 4.408f), DefaultTag),
        };

        private static readonly CastPlacementEntry[] Level2 =
        {
            new CastPlacementEntry("L2_Plank",
                new Vector3(0.25966668f, 0.7863707f, 0.037f),
                new Vector3(12.391f, -3.491f, 4.249f), DefaultTag),
            new CastPlacementEntry("L2_Rack",
                new Vector3(0.16366667f, 0.7863707f, 0.17866667f),
                new Vector3(10.5f, -3.05f, 4.4f), DefaultTag),
            new CastPlacementEntry("L2_Vat",
                new Vector3(0.186f, 0.7863707f, 0.15466666f),
                new Vector3(14.05f, -3.15f, 4.4f), DefaultTag),
        };

        private static readonly CastPlacementEntry[] Level3 =
        {
            new CastPlacementEntry("L3_Plank",
                new Vector3(0.25966668f, 0.7863707f, 0.037f),
                new Vector3(12.391f, -3.491f, 4.249f), DefaultTag),
        };

        public static CastPlacementEntry[] Get(int levelId)
        {
            switch (levelId)
            {
                case 1: return Level1;
                case 2: return Level2;
                case 3: return Level3;
                default: return Empty;
            }
        }
    }
}
