using System;
using System.Collections.Generic;
using Unfinished.Foundation;
using Unfinished.Logic;
using Unfinished.Presentation.Input;
using UnityEngine;

using Unfinished.Logic.Game;

namespace Unfinished.Presentation.Root
{
    /// <summary>场景根：全场唯一常驻对象，持有注册表；唯一 Update 在这里按 Order 驱动渲染帧</summary>
    /// <remarks>注册的根在下一个驱动帧才 Attach；Attach 里再注册的根顺延到下一帧</remarks>
    public sealed class GameRoot : Singleton<GameRoot>
    {
        private readonly List<ISceneRoot> _sceneRoots = new();
        private readonly List<ISceneRoot> _pendingAttach = new();

        private SceneTransition _sceneTransition;
        private InputProvider _inputProvider;
        private GameManager _gameManager;

        public GameManager GameManager => _gameManager;

        protected override void Awake()
        {
            base.Awake();

            // 重复实例要到帧末才销毁，Awake 仍会走完：必须原地退场
            if (Instance != this)
            {
                enabled = false;
                return;
            }

            _gameManager = new GameManager();
            _sceneTransition = SceneTransition.CreatePersistent();
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            EnsureInputProvider();
        }

        private void EnsureInputProvider()
        {
            if (_inputProvider != null) return;
            _inputProvider = new InputProvider();
            _inputProvider.Init();
        }

        public bool RequestNextLevel()
        {
            return _sceneTransition != null && _sceneTransition.RequestNextLevel();
        }

        private void OnDisable()
        {
            _sceneRoots.Clear();
            _pendingAttach.Clear();
            _inputProvider?.Dispose();
            _inputProvider = null;
            _gameManager = null;
        }

        /// <summary>注册场景根：重复是 no-op，真正的装配推到驱动帧统一做</summary>
        public void RegisterSceneRoot(ISceneRoot root)
        {
            if (root == null || _sceneRoots.Contains(root)) return;

            InsertByOrder(_sceneRoots, root);
            InsertByOrder(_pendingAttach, root);
        }

        public void UnregisterSceneRoot(ISceneRoot root)
        {
            if (root == null) return;

            _sceneRoots.Remove(root);
            _pendingAttach.Remove(root);
        }

        private void Update()
        {
            // 先装配再驱动
            AttachPending();

            _inputProvider?.Tick();
            InputSnapshot input = _inputProvider != null ? _inputProvider.RenderSnapshot : default;

            float renderDt = Time.unscaledDeltaTime;

            for (int i = 0; i < _sceneRoots.Count; i++)
            {
                if (_sceneRoots[i] is IRenderTicked ticked) ticked.RenderTick(renderDt, in input);
            }
        }

        private void FixedUpdate()
        {
            AttachPending();

            InputSnapshot input = default;
            if (_inputProvider != null)
            {
                _inputProvider.BeginStep();
                input = _inputProvider.Snapshot;
            }

            float fixedDt = Time.fixedDeltaTime;
            for (int i = 0; i < _sceneRoots.Count; i++)
            {
                if (_sceneRoots[i] is IPhysicsTicked ticked) ticked.FixedTick(fixedDt, in input);
            }

            _inputProvider?.EndStep();
        }

        private void AttachPending()
        {
            if (_pendingAttach.Count == 0) return;

            ISceneRoot[] batch = _pendingAttach.ToArray();
            _pendingAttach.Clear();

            for (int i = 0; i < batch.Length; i++)
            {
                // 注册后、Attach 前被销毁的根要跳过：接口的 == null 不走 Unity 的伪 null 重载
                if (batch[i] as UnityEngine.Object == null) continue;

                // 单个根装配失败不该拖累后面的根
                try
                {
                    batch[i].Attach();
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    UnregisterSceneRoot(batch[i]);
                }
            }
        }

        /// <summary>按 Order 升序插入：List.Sort 不稳定，同 Order 的根会被换位</summary>
        private static void InsertByOrder(List<ISceneRoot> list, ISceneRoot root)
        {
            int i = list.Count;
            while (i > 0 && list[i - 1].Order > root.Order) i--;

            list.Insert(i, root);
        }
    }
}
