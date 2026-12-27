using UnityEngine;

namespace Unfinished.Presentation.Actor
{
    /// <summary>公鸡表现：动画参数与朝向翻转；只提供公开函数由 PlayerController 调用</summary>
    public sealed class ActorView : MonoBehaviour
    {
        [Tooltip("动画组件；空时自动取自身")]
        [SerializeField] private Animator animator;

        [Tooltip("移动布尔参数名")]
        [SerializeField] private string moveParam = "move";

        [Tooltip("跳跃布尔参数名")]
        [SerializeField] private string jumpParam = "jump";

        public bool Init()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (animator == null)
            {
                Debug.LogError("AnimController: 未找到 Animator 组件", gameObject);
                enabled = false;
                return false;
            }
            animator.applyRootMotion = false;
            Reset();
            return true;
        }

        public void SetMove(bool moving)
        {
            if (animator != null) animator.SetBool(moveParam, moving);
        }

        public void SetJump(bool jumping)
        {
            if (animator != null) animator.SetBool(jumpParam, jumping);
        }

        /// <summary>direction 为 +1 朝右、-1 朝左、0 不动；沿用出生时的自身缩放绝对值</summary>
        public void SetFacing(int direction)
        {
            if (direction == 0) return;
            bool wantRight = direction > 0;

            Vector3 s = transform.localScale;
            if (wantRight == (s.x >= 0f)) return;

            s.x = wantRight ? Mathf.Abs(s.x) : -Mathf.Abs(s.x);
            transform.localScale = s;
        }

        public void Reset()
        {
            SetMove(false);
            SetJump(false);
        }
    }
}
