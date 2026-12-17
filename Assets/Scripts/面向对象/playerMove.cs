using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class playerMove : MonoBehaviour
{
    private bool canMove = true;

    private Rigidbody2D rb;
    private Animator anm;

    public Vector2 moveV = new Vector2(7, 0); // 水平移动速度
    private bool movingR = false;
    private bool movingL = false;

    private bool isjumping = false;
    private bool jumpNow = false;
    public Vector2 jumpV = new Vector2(0, 7); // 跳跃速度
    private bool faceR = true;
    public bool isGrounded = false; // 落地标记

    public float rayDistance = 3f; // 地面射线长度
    public LayerMask groundLayer; // 地面图层（影子平台）
    public Vector2 rayOffset = new Vector2(0, -0.1f); // 射线起点偏移

    private Vector3 initPos;
    private Camera mainCam;

    public void EnableInput()
    {
        canMove = true;
    }

    public void DisableInput()
    {
        canMove = false;
        if (rb) rb.linearVelocity = Vector2.zero;
        if (anm) anm.SetBool("move", false);
    }

    void Start()
    {
        initPos = transform.position;

        mainCam = null;
        var cameras = FindObjectsOfType<Camera>();
        foreach (var cam in cameras)
        {
            if (cam.name == "screenCamera")
            {
                mainCam = cam;
                break;
            }
        }

        canMove = true;
        anm = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();

        int groundLayerIndex = LayerMask.NameToLayer("Ground");
        if (groundLayerIndex != -1)
            groundLayer = 1 << groundLayerIndex;

        if (anm == null) Debug.LogError("人物未添加Animator组件！");
        if (rb == null) Debug.LogError("人物未添加Rigidbody2D组件！");

        if (anm)
        {
            anm.applyRootMotion = false;
            anm.SetBool("move", false);
            anm.SetBool("jump", false);
        }
        if (rb) rb.linearVelocity = Vector2.zero;
        isjumping = false;
    }

    void Update()
    {
        if (!canMove) return;
        CheckGrounded();
        CheckInput();
        HandleFlip();
        HandleVelocity();
        CheckOutOfScreen();
    }

    void CheckGrounded()
    {
        if (rb == null) return;
        Vector2 rayOrigin = (Vector2)transform.position + rayOffset;
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, rayDistance, groundLayer);
        isGrounded = hit.collider != null && Mathf.Abs(rb.linearVelocity.y) < 0.15f;
        Debug.DrawLine(rayOrigin, rayOrigin + Vector2.down * rayDistance, Color.red);

        if (isGrounded)
        {
            isjumping = false;
            if (anm) anm.SetBool("jump", false);
        }
    }

    void CheckInput()
    {
        bool isRight = false;
        bool isLeft = false;
        bool jumpPressed = false;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            isLeft = kb.aKey.isPressed || kb.leftArrowKey.isPressed;
            isRight = kb.dKey.isPressed || kb.rightArrowKey.isPressed;
            jumpPressed = kb.spaceKey.wasPressedThisFrame;
        }
#else
        isLeft = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        isRight = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
        jumpPressed = Input.GetKeyDown(KeyCode.Space);
#endif
        // 皮影戏：幕后操作方向与幕前屏幕显示相反（screenCamera 朝 -Z），保留源项目的镜像映射
        movingR = isLeft;
        movingL = isRight;

        if (anm) anm.SetBool("move", isRight || isLeft);

        //三段动画没有下蹲事件，按下空格直接起跳
        if (jumpPressed && !isjumping)
        {
            isjumping = true;
            jumpNow = true;
            if (anm) anm.SetBool("jump", true);
        }
    }

    void HandleFlip()
    {
        if (movingR && !faceR)
        {
            Vector3 s = transform.localScale;
            s.x = Mathf.Abs(s.x);
            transform.localScale = s;
            faceR = true;
        }
        else if (movingL && faceR)
        {
            Vector3 s = transform.localScale;
            s.x = -Mathf.Abs(s.x);
            transform.localScale = s;
            faceR = false;
        }
    }

    void HandleVelocity()
    {
        if (rb == null) return;

        Vector2 v = new Vector2(0, rb.linearVelocity.y);
        if (movingR) v.x = moveV.x;
        else if (movingL) v.x = -moveV.x;

        if (jumpNow)
        {
            v.y = jumpV.y;
            jumpNow = false;
        }

        rb.linearVelocity = v;
    }

    // 完全离开屏幕或掉落过低则回到初始位置
    void CheckOutOfScreen()
    {
        if (mainCam == null) return;

        Vector3 viewportPos = mainCam.WorldToViewportPoint(transform.position);
        bool outOfScreen =
            viewportPos.x < 0f || viewportPos.x > 1f ||
            viewportPos.y < 0f || viewportPos.y > 1f;
        bool falling = transform.position.y < initPos.y - 8f;

        if (outOfScreen || falling)
        {
            rb.linearVelocity = Vector2.zero;
            transform.position = initPos;
            isjumping = false;
            if (anm)
            {
                anm.SetBool("jump", false);
                anm.SetBool("move", false);
            }
        }
    }

#if UNITY_EDITOR
    // 编辑器下画出地面检测射线：绿色=命中地面，红色=未命中
    private void OnDrawGizmos()
    {
        Vector2 rayOrigin = (Vector2)transform.position + rayOffset;
        Vector2 end = rayOrigin + Vector2.down * rayDistance;

        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, rayDistance, groundLayer);
        bool grounded = hit.collider != null;

        Gizmos.color = grounded ? Color.green : Color.red;
        Gizmos.DrawLine(rayOrigin, end);

        // 起点小方块
        Gizmos.DrawWireCube(rayOrigin, new Vector3(0.06f, 0.06f, 0f));

        // 命中点 / 射线末端
        Vector3 tip = grounded ? (Vector3)hit.point : (Vector3)end;
        Gizmos.DrawWireSphere(tip, 0.1f);

        // 射线端点十字
        Gizmos.DrawLine(tip + Vector3.left * 0.12f, tip + Vector3.right * 0.12f);
        Gizmos.DrawLine(tip + Vector3.down * 0.12f, tip + Vector3.up * 0.12f);

        UnityEditor.Handles.color = Gizmos.color;
        UnityEditor.Handles.Label(rayOrigin + Vector2.right * 0.15f,
            grounded ? $"Grounded ({hit.distance:0.00})" : "No Ground");
    }
#endif

}
