namespace Unfinished.Data
{
    /// <summary>单关对话配置：句子与逐字速度</summary>
    public readonly struct DialogueConfig
    {
        public readonly string[] Sentences;
        public readonly float CharsPerSecond;

        public DialogueConfig(string[] sentences, float charsPerSecond)
        {
            Sentences = sentences;
            CharsPerSecond = charsPerSecond;
        }
    }

    public static class DialogueTable
    {
        private const float DefaultSpeed = 30f;

        private static readonly string[] LevelSentences =
        {
            "123",
            "1233333333333"
        };

        private static readonly DialogueConfig Empty = new DialogueConfig(null, DefaultSpeed);

        public static DialogueConfig Get(int levelId)
        {
            switch (levelId)
            {
                case 1:
                case 2:
                case 3:
                    return new DialogueConfig(LevelSentences, DefaultSpeed);
                default:
                    return Empty;
            }
        }
    }
}
