using System;

namespace Unfinished.Logic
{
    /// <summary>关卡场景命名约定 Level_正整数：拼接、校验、取关卡 id 统一走这里</summary>
    public static class SceneName
    {
        private const string LevelPrefix = "Level_";

        public static string GetLevelName(int id)
        {
            return LevelPrefix + id.ToString();
        }

        /// <summary>场景名是否符合 Level_正整数命名约定</summary>
        public static bool CheckLevelName(string levelName)
        {
            return TryGetLevelId(levelName, out _);
        }

        /// <summary>从场景名解析关卡 id：合法返回 true 并写回 id，非法返回 false 且 id 为 0</summary>
        public static bool TryGetLevelId(string levelName, out int id)
        {
            id = 0;

            if (string.IsNullOrEmpty(levelName)) return false;
            if (!levelName.StartsWith(LevelPrefix, StringComparison.Ordinal)) return false;

            string digits = levelName.Substring(LevelPrefix.Length);

            // 只认 ASCII 数字：int.TryParse 会放过 "+1"、" 1"、全角数字，它们和 GetLevelName 生成的规范名不是同一个场景
            for (int i = 0; i < digits.Length; i++)
            {
                char c = digits[i];
                if (c < '0' || c > '9') return false;
            }

            return int.TryParse(digits, out id) && id > 0;
        }
    }
}
