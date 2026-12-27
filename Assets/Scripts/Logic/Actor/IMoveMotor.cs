using System.Numerics;

namespace Unfinished.Logic.Actor
{
    /// <summary>物理能力接口：写速度与读取物理事实</summary>
    public interface IMoveMotor
    {
        bool SampleGround();
        void SetVelocityX(float vx);
        void SetVelocityY(float vy);
        void SetVelocity(Vector2 velocity);
        void SetPhysicsEnabled(bool active);
    }
}
