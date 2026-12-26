using System;
using UnityEngine;

namespace Unfinished.Presentation.Actor
{
/// <summary>物理执行器：地面射线、刚体读写、Door 触发；玩法状态由 PlayerController 持有</summary>
public sealed class MoveMotor : MonoBehaviour
{
    [Tooltip("水平移动速度（单位/秒）")]
    public Vector2 moveV = new Vector2(1, 0);

    [Tooltip("跳跃初速度（单位/秒）")]
    public Vector2 jumpV = new Vector2(0, 4);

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

    public event Action DoorReached;

    private Rigidbody2D _rb;
    private bool _isGrounded;

    public bool IsGrounded => _isGrounded;
    public bool CanJump => _rb != null && _isGrounded;

    public void Init()
    {
        _rb = GetComponent<Rigidbody2D>();
        if (_rb == null)
        {
            Debug.LogError("MoveMotor: 未找到 Rigidbody2D", gameObject);
            enabled = false;
            return;
        }
        if (groundLayer == 0)
        {
            int index = LayerMask.NameToLayer("Ground");
            if (index != -1) groundLayer = 1 << index;
        }
        Stop();
    }

    /// <summary>采样起点状态；放在 Jump 之后会读到起跳后的竖直速度</summary>
    public bool SampleGround()
    {
        if (_rb == null) return false;

        //保留 transform.position.z，射线才能贴着公鸡所在平面，而不是画到 z=0
        Vector3 rayOrigin = transform.position + (Vector3)rayOffset;
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, rayDistance, groundLayer);
        _isGrounded = hit.collider != null && Mathf.Abs(_rb.linearVelocity.y) < groundedVelocityEpsilon;
        Debug.DrawLine(rayOrigin, rayOrigin + Vector3.down * rayDistance, Color.blue);
        return _isGrounded;
    }

    public void Drive(float horizontal)
    {
        if (_rb == null) return;
        _rb.linearVelocity = new Vector2(horizontal * moveV.x, _rb.linearVelocity.y);
    }

    public void Jump()
    {
        if (_rb == null) return;
        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpV.y);
    }

    public void Stop()
    {
        _isGrounded = false;
        if (_rb != null) _rb.linearVelocity = Vector2.zero;
    }

    public void SetPhysicsEnabled(bool active)
    {
        if (_rb == null) return;
        _rb.simulated = active;
        if (!active) Stop();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != null && other.CompareTag(doorTag)) DoorReached?.Invoke();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision != null && collision.collider.CompareTag(doorTag)) DoorReached?.Invoke();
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
