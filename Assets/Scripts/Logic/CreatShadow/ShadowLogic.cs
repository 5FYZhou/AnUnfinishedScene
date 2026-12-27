using System;
using System.Numerics;

namespace Unfinished.Logic.CreatShadow
{
    public sealed class ShadowLogic
    {
        private readonly IShadowView _view;
        private bool _subscribed;
        private bool _shown;

        public ShadowLogic(IShadowView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            EventCenter.GameStateChanged += OnGameStateChanged;
        }

        // 退订即收尾，防止静态事件持有已卸载场景的视图
        public void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            EventCenter.GameStateChanged -= OnGameStateChanged;
            _shown = false;
            _view.Hide();
        }

        private void OnGameStateChanged(GameState state, EventCenter.GameStateFlags flags)
        {
            if (state != GameState.Frontstage && state != GameState.Backstage) return;

            bool shouldShow = state == GameState.Frontstage;
            if (_shown == shouldShow) return;
            _shown = shouldShow;

            if (!shouldShow)
            {
                _view.Hide();
                return;
            }

            _view.Show();
            while (_view.TryGetNextProjectionInput(out ShadowProjectionInput input))
            {
                ProjectAndApply(in input);
            }
        }

        private void ProjectAndApply(in ShadowProjectionInput input)
        {
            var plane = new CurtainPlane(input.CurtainOrigin, input.CurtainNormal, Vector3.UnitY);
            ProjectionResult res = ShadowProjectionMath.Project(input.LightPosition,
                input.Center, input.BoundsMin, input.BoundsMax, in plane);
            Vector3 pos = res.Hit ? plane.ToWorld(res.Center) + input.Offset : default;
            _view.ApplyProjection(new ShadowProjectionOutput(
                input.CasterKey, input.CasterName, res.Hit, pos, res.Size, in input.Mapping));
        }
    }
}
