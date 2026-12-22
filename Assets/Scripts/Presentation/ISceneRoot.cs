using Unfinished.Logic;
using UnityEngine;

namespace Unfinished.Presentation
{
    public static class SceneOrder
    {
        /// <summary>最先装配</summary>
        public const int Entry = int.MinValue;

        /// <summary>玩家先于世界：判定用本帧站位</summary>
        public const int Player = -100;

        public const int World = 0;

        /// <summary>相机垫底：要读本帧站位</summary>
        public const int Camera = 100;
    }

    /// <summary>场景级组合根：自己注册与注销，Attach 由驱动帧统一调用</summary>
    public interface ISceneRoot
    {
        /// <summary>装配顺序，小者先；同序按注册先后</summary>
        int Order { get; }

        /// <summary>装配入口，必须幂等：再调一次不许重建或叠加订阅</summary>
        void Attach();
    }

    /// <summary>渲染帧驱动：只许更新表现，deltaTime 为本帧渲染间隔</summary>
    public interface IRenderTicked
    {
        void RenderTick(float deltaTime, in InputSnapshot input);
    }

    public interface IPhysicsTicked
    {
        void FixedTick(float deltaTime, in InputSnapshot input);
    }
}
