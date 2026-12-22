using UnityEngine;
using Unfinished.Presentation.Root;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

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

    public void RenderTick(float deltaTime)
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null || !mainCam.enabled) return;

        HandlePick();

        if (selected == null || movable == null || !movable.MOVABLE) return;

        HandleMove(deltaTime);
        HandleRotate(deltaTime);
    }

    private void HandlePick()
    {
        if (!PointerDown(out Vector2 screenPos)) return;

        if (movable != null)
            movable.ClearHighlight();
        selected = null;
        movable = null;

        Ray ray = mainCam.ScreenPointToRay(screenPos);
        if (!Physics.Raycast(ray, out RaycastHit hit, 1000f)) return;

        Movable hitMovable = hit.transform.GetComponentInParent<Movable>();
        if (hitMovable == null || !hitMovable.MOVABLE) return;

        movable = hitMovable;
        selected = hitMovable.transform;
        movable.Highlight();
    }

    private void HandleMove(float deltaTime)
    {
        Vector3 offset = selected.position - movable.InitPos;
        Vector3 move = Vector3.zero;

        if (KeyHeld(MoveKey.Up) && offset.y < movable.maxUp) move += Vector3.up;
        if (KeyHeld(MoveKey.Down) && offset.y > -movable.maxDown) move -= Vector3.up;
        if (KeyHeld(MoveKey.Right) && offset.x < movable.maxRight) move += Vector3.right;
        if (KeyHeld(MoveKey.Left) && offset.x > -movable.maxLeft) move -= Vector3.right;
        if (KeyHeld(MoveKey.Back) && offset.z > -movable.maxBackward) move -= Vector3.forward;
        if (KeyHeld(MoveKey.Forward) && offset.z < movable.maxForward) move += Vector3.forward;

        if (move.sqrMagnitude > 0f)
            selected.Translate(move.normalized * speed * deltaTime, Space.World);
    }

    private void HandleRotate(float deltaTime)
    {
        float angle = 0f;
        if (KeyHeld(MoveKey.RotateLeft)) angle -= rotateSpeed * deltaTime;
        if (KeyHeld(MoveKey.RotateRight)) angle += rotateSpeed * deltaTime;

        if (Mathf.Abs(angle) > 0.0001f)
            selected.Rotate(Vector3.forward, angle, Space.World);
    }

    private enum MoveKey { Up, Down, Left, Right, Forward, Back, RotateLeft, RotateRight }

    private static bool PointerDown(out Vector2 screenPos)
    {
#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            screenPos = default;
            return false;
        }
        screenPos = mouse.position.ReadValue();
        return mouse.leftButton.wasPressedThisFrame;
#else
        screenPos = Input.mousePosition;
        return Input.GetMouseButtonDown(0);
#endif
    }

    private static bool KeyHeld(MoveKey key)
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null) return false;
        switch (key)
        {
            case MoveKey.Up: return kb.wKey.isPressed;
            case MoveKey.Down: return kb.sKey.isPressed;
            case MoveKey.Left: return kb.aKey.isPressed;
            case MoveKey.Right: return kb.dKey.isPressed;
            case MoveKey.Forward: return kb.eKey.isPressed;
            case MoveKey.Back: return kb.qKey.isPressed;
            case MoveKey.RotateLeft: return kb.rKey.isPressed;
            case MoveKey.RotateRight: return kb.tKey.isPressed;
        }
        return false;
#else
        switch (key)
        {
            case MoveKey.Up: return Input.GetKey(KeyCode.W);
            case MoveKey.Down: return Input.GetKey(KeyCode.S);
            case MoveKey.Left: return Input.GetKey(KeyCode.A);
            case MoveKey.Right: return Input.GetKey(KeyCode.D);
            case MoveKey.Forward: return Input.GetKey(KeyCode.E);
            case MoveKey.Back: return Input.GetKey(KeyCode.Q);
            case MoveKey.RotateLeft: return Input.GetKey(KeyCode.R);
            case MoveKey.RotateRight: return Input.GetKey(KeyCode.T);
        }
        return false;
#endif
    }
}
}
