using UnityEngine;
using Unfinished.Logic;
using Unfinished.Presentation.Root;

namespace Unfinished.Presentation
{
/// <summary>
/// 幕后皮影选取与移动：点击选中并高亮，WASD 平移、Q/E 推拉、R/T 旋转，受 Movable 边界限制。
/// </summary>
public class MoveController : MonoBehaviour, ISceneRoot, IRenderTicked
{
    public int Order => SceneOrder.World;

    private void OnEnable() => GameRoot.Instance.RegisterSceneRoot(this);
    private void OnDisable() => GameRoot.Instance.UnregisterSceneRoot(this);

    public void Attach() { }

    [Tooltip("幕后主相机；留空则使用 Camera.main")]
    public Camera mainCam;
    [Tooltip("移动速度（世界单位/秒）")]
    public float speed = 3f;
    [Tooltip("旋转速度（度/秒）")]
    public float rotateSpeed = 60f;

    private Transform selected;
    private Movable movable;

    public void RenderTick(float deltaTime, in InputSnapshot input)
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null || !mainCam.enabled) return;

        HandlePick(in input);

        if (selected == null || movable == null || !movable.MOVABLE) return;

        HandleMove(deltaTime, in input);
        HandleRotate(deltaTime, in input);
    }

    private void HandlePick(in InputSnapshot input)
    {
        if (!input.PointerPressed) return;

        if (movable != null)
            movable.ClearHighlight();
        selected = null;
        movable = null;

        Ray ray = mainCam.ScreenPointToRay(input.PointerPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 1000f)) return;

        Movable hitMovable = hit.transform.GetComponentInParent<Movable>();
        if (hitMovable == null || !hitMovable.MOVABLE) return;

        movable = hitMovable;
        selected = hitMovable.transform;
        movable.Highlight();
    }

    private void HandleMove(float deltaTime, in InputSnapshot input)
    {
        Vector3 offset = selected.position - movable.InitPos;
        Vector3 move = new Vector3(input.Move.x, input.Move.y, 0f);

        if (move.y > 0f && offset.y >= movable.maxUp) move.y = 0f;
        if (move.y < 0f && offset.y <= -movable.maxDown) move.y = 0f;
        if (move.x > 0f && offset.x >= movable.maxRight) move.x = 0f;
        if (move.x < 0f && offset.x <= -movable.maxLeft) move.x = 0f;

        if (input.ForwardHeld && offset.z < movable.maxForward) move.z += 1f;
        if (input.BackHeld && offset.z > -movable.maxBackward) move.z -= 1f;

        if (move.sqrMagnitude > 0f)
            selected.Translate(move.normalized * speed * deltaTime, Space.World);
    }

    private void HandleRotate(float deltaTime, in InputSnapshot input)
    {
        float angle = 0f;
        if (input.RotateLeftHeld) angle -= rotateSpeed * deltaTime;
        if (input.RotateRightHeld) angle += rotateSpeed * deltaTime;

        if (Mathf.Abs(angle) > 0.0001f)
            selected.Rotate(Vector3.forward, angle, Space.World);
    }
}
}
