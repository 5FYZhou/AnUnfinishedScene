using Unfinished.Data;
using UnityEngine;

namespace Unfinished.Logic.UI
{
    public readonly struct DialogueFrame
    {
        public readonly bool HasText;
        public readonly string Text;
        public readonly bool Finished;

        public DialogueFrame(string text, bool finished)
        {
            HasText = text != null;
            Text = text;
            Finished = finished;
        }
    }

    public sealed class DialogueLogic
    {
        private readonly string[] _sentences;
        private readonly float _speed;
        private int _sentenceIndex;
        private string _current = string.Empty;
        private float _visibleChars;
        private int _shownChars;
        private bool _finished;

        public bool Finished => _finished;

        public DialogueLogic(in DialogueConfig config)
        {
            _sentences = config.Sentences;
            _speed = Mathf.Max(0f, config.CharsPerSecond);

            int first = NextNonEmpty(0);
            if (first >= Length) _finished = true;
            else StartSentence(first);
        }

        public DialogueFrame Tick(float deltaTime, in InputSnapshot input)
        {
            if (_finished) return default;

            string text = null;
            if (_shownChars < _current.Length)
            {
                _visibleChars += _speed * deltaTime;
                int count = Mathf.Min(_current.Length, Mathf.FloorToInt(_visibleChars));
                if (count != _shownChars)
                {
                    _shownChars = count;
                    text = _current.Substring(0, count);
                }
            }

            if (input.SubmitPressed)
            {
                if (_shownChars < _current.Length)
                {
                    _shownChars = _current.Length;
                    _visibleChars = _current.Length;
                    text = _current;
                }
                else
                {
                    int next = NextNonEmpty(_sentenceIndex + 1);
                    if (next >= Length) _finished = true;
                    else
                    {
                        StartSentence(next);
                        text = string.Empty;
                    }
                }
            }

            return new DialogueFrame(text, _finished);
        }

        private int Length => _sentences == null ? 0 : _sentences.Length;

        private void StartSentence(int index)
        {
            _sentenceIndex = index;
            _current = _sentences[index] ?? string.Empty;
            _visibleChars = 0f;
            _shownChars = 0;
        }

        private int NextNonEmpty(int start)
        {
            int i = start;
            while (i < Length && string.IsNullOrEmpty(_sentences[i])) i++;
            return i;
        }
    }
}
