using Numerics = System.Numerics;
using Unfinished.Logic.Actor;
using UnityEngine;

namespace Unfinished.Presentation.Actor
{
    /// <summary>物理执行器：地面射线、刚体读写、Door 触发；不持有玩法状态与调参 SO</summary>
    public sealed class MoveMotor : MonoBehaviour, IMoveMotor
    {
        [Tooltip("地面射线长度（单位）")]
        public float rayDistance = 0.1f;

        [Tooltip("地面检测图层；0 表示按 Ground 图层名自动取")]
        public LayerMask groundLayer;

        [Tooltip("射线起点相对偏移（单位）")]
        public Vector2 rayOffset = new Vector2(0, -0.35f);

        [Tooltip("落地判定的竖直速度阈值（单位/秒）")]
        public float groundedVelocityEpsilon = 0.15f;

        [Tooltip("触发换关的碰撞标签")]
        [SerializeField] private string doorTag = "Door";

        private Rigidbody2D _rb;
        private bool _doorTouched;

        public bool Init()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (_rb == null)
            {
                Debug.LogError("MoveMotor: 未找到 Rigidbody2D", gameObject);
                enabled = false;
                return false;
            }
            if (groundLayer == 0)
            {
                int index = LayerMask.NameToLayer("Ground");
                if (index != -1) groundLayer = 1 << index;
            }
            _doorTouched = false;
            SetVelocity(default);
            return true;
        }

        public bool ConsumeDoorTouched()
        {
            bool touched = _doorTouched;
            _doorTouched = false;
            return touched;
        }

        /// <summary>采样起点状态；放在写竖直速度之后会读到起跳后的竖直速度</summary>
        public bool SampleGround()
        {
            if (_rb == null) return false;

            //保留 transform.position.z，射线才能贴着公鸡所在平面，而不是画到 z=0
            Vector3 rayOrigin = transform.position + (Vector3)rayOffset;
            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, rayDistance, groundLayer);
            Debug.DrawLine(rayOrigin, rayOrigin + Vector3.down * rayDistance, Color.blue);
            return hit.collider != null && Mathf.Abs(_rb.linearVelocity.y) < groundedVelocityEpsilon;
        }

        public void SetVelocityX(float vx)
        {
            if (_rb == null) return;
            _rb.linearVelocity = new Vector2(vx, _rb.linearVelocity.y);
        }

        public void SetVelocityY(float vy)
        {
            if (_rb == null) return;
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, vy);
        }

        public void SetVelocity(Numerics.Vector2 velocity)
        {
            if (_rb != null) _rb.linearVelocity = new Vector2(velocity.X, velocity.Y);
        }

        public void SetPhysicsEnabled(bool active)
        {
            if (_rb == null) return;
            _rb.simulated = active;
            if (!active)
            {
                _doorTouched = false;
                SetVelocity(default);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other != null && other.CompareTag(doorTag)) _doorTouched = true;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision != null && collision.collider.CompareTag(doorTag)) _doorTouched = true;
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Vector3 rayOrigin = transform.position + (Vector3)rayOffset;
            Vector3 end = rayOrigin + Vector3.down * rayDistance;

            RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, rayDistance, groundLayer);
            bool grounded = hit.collider != null;

            Color blue = grounded ? new Color(0.2f, 0.6f, 1f, 1f) : new Color(0.1f, 0.25f, 0.5f, 1f);
            Gizmos.color = blue;
            UnityEditor.Handles.color = blue;

            UnityEditor.Handles.DrawAAPolyLine(4f, rayOrigin, end);
            Gizmos.DrawWireCube(rayOrigin, new Vector3(0.06f, 0.06f, 0f));

            Vector3 tip = grounded ? new Vector3(hit.point.x, hit.point.y, rayOrigin.z) : end;
            Gizmos.DrawWireSphere(tip, 0.1f);

            UnityEditor.Handles.DrawAAPolyLine(3f, tip + Vector3.left * 0.12f, tip + Vector3.right * 0.12f);
            UnityEditor.Handles.DrawAAPolyLine(3f, tip + Vector3.down * 0.12f, tip + Vector3.up * 0.12f);

            UnityEditor.Handles.Label(rayOrigin + Vector3.right * 0.15f,
                grounded ? $"Grounded ({hit.distance:0.00})" : "No Ground");
        }
#endif
    }
}
