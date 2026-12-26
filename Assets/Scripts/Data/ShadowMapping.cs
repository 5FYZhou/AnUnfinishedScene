namespace Unfinished.Data
{
    /// <summary>影子映射的纯数据：皮影 id、图片 id、层级顺序与碰撞参数</summary>
    public readonly struct ShadowMapping
    {
        public readonly string CasterId;
        public readonly string SpriteId;
        public readonly int OrderInLayer;
        public readonly bool IsTrigger;
        public readonly string Tag;

        public ShadowMapping(string casterId, string spriteId, int orderInLayer, bool isTrigger, string tag)
        {
            CasterId = casterId;
            SpriteId = spriteId;
            OrderInLayer = orderInLayer;
            IsTrigger = isTrigger;
            Tag = tag;
        }
    }

    /// <summary>按关卡写死的影子映射表；图片 id 暂对应 MatSprite_SO 的 pair.name</summary>
    public static class ShadowMappings
    {
        private static readonly ShadowMapping[] Level1 =
        {
            new ShadowMapping("01_Courtyard_Wall", "01_Courtyard_Wall", 0, true, "Untagged"),
            new ShadowMapping("02_Left_Ground", "02_Left_Ground", 1, false, "Untagged"),
            new ShadowMapping("03_Right_Ground", "03_Right_Ground", 1, false, "Untagged"),
            new ShadowMapping("04_High_Platform", "04_High_Platform", 1, false, "Untagged"),
            new ShadowMapping("05_Millet_Goal", "05_Millet_Goal", 1, true, "Door"),
            new ShadowMapping("06_Grass_Stones", "06_Grass_Stones", 1, true, "Untagged"),
            new ShadowMapping("Plank_Color", "Plank_Color", 5, false, "Untagged"),
            new ShadowMapping("Stone_Color", "Stone_Color", 5, false, "Untagged"),
            new ShadowMapping("05_Wall", "05_Wall", 0, true, "Untagged"),
        };

        private static readonly ShadowMapping[] Level2 =
        {
            new ShadowMapping("Plank_Color", "Plank_Color", 5, false, "Untagged"),
            new ShadowMapping("L2_Plank", "L2_Plank", 5, false, "Untagged"),
            new ShadowMapping("Rack_Color", "Rack_Color", 5, false, "Untagged"),
            new ShadowMapping("L2_Rack", "L2_Rack", 5, false, "Untagged"),
            new ShadowMapping("Vat_Color", "Vat_Color", 5, false, "Untagged"),
            new ShadowMapping("L2_Vat", "L2_Vat", 5, false, "Untagged"),
            new ShadowMapping("BG2_01_CloudFar", "BG2_01_CloudFar", 0, true, "Untagged"),
            new ShadowMapping("BG2_02_CloudWest", "BG2_02_CloudWest", 0, true, "Untagged"),
            new ShadowMapping("BG2_03_CloudEast", "BG2_03_CloudEast", 0, true, "Untagged"),
            new ShadowMapping("BG2_04_FarBamboo", "BG2_04_FarBamboo", 1, true, "Untagged"),
            new ShadowMapping("BG2_05_Wall", "BG2_05_Wall", 0, true, "Untagged"),
            new ShadowMapping("BG2_06_Bamboo", "BG2_06_Bamboo", 1, true, "Untagged"),
            new ShadowMapping("BG2_07_LeftBank", "BG2_07_LeftBank", 2, false, "Untagged"),
            new ShadowMapping("BG2_08_RightBank", "BG2_08_RightBank", 2, false, "Untagged"),
            new ShadowMapping("BG2_09_Grass", "BG2_09_Grass", 2, true, "Untagged"),
            new ShadowMapping("BG2_10_Goal", "BG2_10_Goal", 2, true, "Door"),
        };

        private static readonly ShadowMapping[] Level3 =
        {
            new ShadowMapping("Plank_Color", "Plank_Color", 5, false, "Untagged"),
            new ShadowMapping("L3_Plank", "L3_Plank", 5, false, "Untagged"),
            new ShadowMapping("BG3_01_Mountains", "BG3_01_Mountains", 0, true, "Untagged"),
            new ShadowMapping("BG3_02_Town", "BG3_02_Town", 1, true, "Untagged"),
            new ShadowMapping("BG3_03_Pine", "BG3_03_Pine", 2, true, "Untagged"),
            new ShadowMapping("BG3_04_Bank", "BG3_04_Bank", 3, false, "Untagged"),
            new ShadowMapping("BG3_05_Dais", "BG3_05_Dais", 3, false, "Untagged"),
            new ShadowMapping("BG3_06_Grass", "BG3_06_Grass", 3, true, "Untagged"),
            new ShadowMapping("BG3_07_Rooster", "BG3_07_Rooster", 4, true, "Untagged"),
        };

        /// <summary>按皮影物体名子串首匹配查映射；跳过空 id 条目</summary>
        public static bool TryResolve(int levelId, string casterName, out ShadowMapping mapping)
        {
            ShadowMapping[] table;
            switch (levelId)
            {
                case 1: table = Level1; break;
                case 2: table = Level2; break;
                case 3: table = Level3; break;
                default: mapping = default; return false;
            }

            if (!string.IsNullOrEmpty(casterName))
            {
                for (int i = 0; i < table.Length; i++)
                {
                    if (!string.IsNullOrEmpty(table[i].CasterId) &&
                        !string.IsNullOrEmpty(table[i].SpriteId) &&
                        casterName.Contains(table[i].CasterId))
                    {
                        mapping = table[i];
                        return true;
                    }
                }
            }

            mapping = default;
            return false;
        }
    }
}
