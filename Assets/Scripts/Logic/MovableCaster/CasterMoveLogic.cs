using System;
using System.Collections.Generic;
using Unfinished.Data;
using UnityEngine;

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

            Vector3 move = new Vector3(input.Move.x, input.Move.y, 0f);
            if (move.y > 0f && _offset.y >= _config.MaxOffset.Y) move.y = 0f;
            if (move.y < 0f && _offset.y <= _config.MinOffset.Y) move.y = 0f;
            if (move.x > 0f && _offset.x >= _config.MaxOffset.X) move.x = 0f;
            if (move.x < 0f && _offset.x <= _config.MinOffset.X) move.x = 0f;

            if (input.ForwardHeld && _offset.z < _config.MaxOffset.Z) move.z += 1f;
            if (input.BackHeld && _offset.z > _config.MinOffset.Z) move.z -= 1f;

            Vector3 delta = move.sqrMagnitude > 0f
                ? move.normalized * (_config.Speed * deltaTime)
                : Vector3.zero;
            if (delta.sqrMagnitude == 0f) return;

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
                _offset = Vector3.zero;
                _view.ApplySelection(default);
                return;
            }

            if (!_offsets.TryGetValue(nextKey, out _offset))
            {
                _offset = Vector3.zero;
                _offsets.Add(nextKey, _offset);
            }

            _view.ApplySelection(new CasterSelection(nextKey, in nextConfig.HighlightColor));
        }
    }
}
