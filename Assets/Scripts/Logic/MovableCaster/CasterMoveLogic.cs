using System;
using System.Collections.Generic;
using System.Numerics;
using Unfinished.Data;

namespace Unfinished.Logic.MovableCaster
{
    /// <summary>选中状态与按实例维护的位移账本的唯一所有者</summary>
    public sealed class CasterMoveLogic
    {
        private readonly IMovableCasterView _view;
        private readonly Dictionary<int, Vector3> _offsets = new();
        private int _selectedKey;
        private CasterMoveConfig _config;
        private Vector3 _offset;

        public CasterMoveLogic(IMovableCasterView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public void Tick(float deltaTime, in InputSnapshot input)
        {
            if (input.PointerPressed)
            {
                HandlePick(in input.PointerPosition);
                return;
            }

            if (_selectedKey == 0) return;

            Vector3 move = new Vector3(input.Move.X, input.Move.Y, 0f);
            if (move.Y > 0f && _offset.Y >= _config.MaxOffset.Y) move.Y = 0f;
            if (move.Y < 0f && _offset.Y <= _config.MinOffset.Y) move.Y = 0f;
            if (move.X > 0f && _offset.X >= _config.MaxOffset.X) move.X = 0f;
            if (move.X < 0f && _offset.X <= _config.MinOffset.X) move.X = 0f;

            if (input.ForwardHeld && _offset.Z < _config.MaxOffset.Z) move.Z += 1f;
            if (input.BackHeld && _offset.Z > _config.MinOffset.Z) move.Z -= 1f;

            Vector3 delta = move.LengthSquared() > 0f
                ? Vector3.Normalize(move) * (_config.Speed * deltaTime)
                : Vector3.Zero;
            if (delta.LengthSquared() == 0f) return;

            _offset += delta;
            _offsets[_selectedKey] = _offset;
            _view.ApplyMove(new CasterMove(_selectedKey, delta));
        }

        private void HandlePick(in Vector2 pointerPosition)
        {
            int nextKey = 0;
            CasterMoveConfig nextConfig = default;
            if (_view.TryPickCaster(in pointerPosition, out CasterPick pick) &&
                CasterMoveTable.TryGet(pick.CasterId, out nextConfig))
            {
                nextKey = pick.CasterKey;
            }

            if (nextKey == _selectedKey) return;

            _selectedKey = nextKey;
            _config = nextConfig;

            if (nextKey == 0)
            {
                _offset = Vector3.Zero;
                _view.ApplySelection(default);
                return;
            }

            if (!_offsets.TryGetValue(nextKey, out _offset))
            {
                _offset = Vector3.Zero;
                _offsets.Add(nextKey, _offset);
            }

            _view.ApplySelection(new CasterSelection(nextKey, in nextConfig.HighlightColor));
        }
    }
}
