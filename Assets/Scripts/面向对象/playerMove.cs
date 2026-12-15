using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;


public class playerMove : MonoBehaviour
{
    private bool canMove = true;

    //public bool getKey = false;


    private Rigidbody2D rb;
    private Animator anm;

    public Vector2 moveV = new Vector2(7, 0); // 水平移动速度
    private bool movingR = false;
    private bool movingL = false;




    private bool isjumping = false;
    private bool jumpDown = false;//下蹲标记
    private bool jumpUp = false; // 起跳标记
    public Vector2 jumpV = new Vector2(0, 7); // 跳跃速度
    private bool faceR = true;
    public bool isGrounded = false; // 落地标记


    private bool isPlayingFallSound = false;

    public float checkrayDistance = 2f;
    public float rayDistance = 3f; // 射线长度
    public LayerMask groundLayer; // 地面图层（只检测该图层的物体，避免检测自身）
    public Vector2 rayOffset = new Vector2(0, -0.1f); // 射线起点偏移（避免检测到自身碰撞体）
                                                      //public float fallTriggerDistance = 0.1f; // 下落触发的近距离阈值


    private Vector2 _lastFramePosition; // 缓存上一帧角色的位置
    public float jitterThreshold = 0.01f; // 抖动阈值（两帧位置差值小于此值，视为无明显抖动）
    public float yVelocityThreshold = 0.15f; // 垂直速度阈值


    private Vector3 initPos;
    private Camera mainCam;


    public void EnableInput()
    {
        canMove = true;
    }

    public void DisableInput()
    {
        canMove = false;
        // 停止移动
        rb.linearVelocity = Vector2.zero;
        anm.SetBool("move", false);
    }

    void Start()
    {
        _lastFramePosition = transform.position;

        initPos = transform.position;
        mainCam = null;
        var cameras = FindObjectsOfType<Camera>();
        foreach (var cam in cameras)
        {
            if(cam.name == "screenCamera")
            {
                mainCam = cam;
                break;
            }
        }
        if(mainCam == null)
        {
            Debug.Log("未找到名为screenCamera的相机，请检查！");
            return;
        }
        canMove = true;
        //getKey = false;

        // 初始化组件
        anm = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();

        int groundLayerIndex = LayerMask.NameToLayer("Ground");
        if (groundLayerIndex != -1)
        {
            groundLayer = 1 << groundLayerIndex; // 左移运算生成正确的图层掩码
            Debug.Log("groundLayer" + groundLayer);
        }
        else
        {
            Debug.LogError("未找到名为Ground的图层，请创建并命名正确！");
        }


        if (anm == null) Debug.LogError("人物未添加Animator组件！");
        if (rb == null) Debug.LogError("人物未添加Rigidbody2D组件！");

        rb.linearVelocity = Vector2.zero;
        // 初始化动画参数
        anm.SetBool("move", false);
        anm.SetBool("jump", false);
        anm.SetBool("fall", false);
        isjumping = false;

        // 额外：确保Animator不干扰物理移动（兜底）
        if (anm != null)
        {
            anm.applyRootMotion = false; // 代码中强制关闭根运动，避免手动操作遗漏
        }
    }

    void Update()
    {
        if(!canMove) return;
        CheckGrounded();
        CheckInput();
        HandleFlip();
        HandleVelocity();
        CheckOutOfScreen();
        soundPlay();

    }

    void CheckGrounded()
    {
        Vector2 rayOrigin = (Vector2)transform.position + rayOffset;
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, Vector2.down, rayDistance, groundLayer);
        bool basicGroundCondition = hit.collider != null && Mathf.Abs(rb.linearVelocity.y) < yVelocityThreshold;

        Vector2 currentPosition = transform.position;
        // 计算当前帧与上一帧的位置差值（重点关注Y轴，也可兼顾X轴）
        float positionDeltaY = Mathf.Abs(currentPosition.y - _lastFramePosition.y);
        bool isNoObviousJitter = positionDeltaY < jitterThreshold;

        isGrounded = basicGroundCondition && isNoObviousJitter;

        _lastFramePosition = currentPosition;
        Debug.DrawLine(rayOrigin, rayOrigin + Vector2.down * rayDistance, Color.red);

        if (isjumping)
        {
            isGrounded = false;
            isjumping = false;
        }


        if (isGrounded)
        {
            jumpDown = false;
            jumpUp = false;
            anm.SetBool("jump", false);
            anm.SetBool("fall", false);
            isPlayingFallSound = false;
        }



    }

    /// <summary>
    /// 优化：移动输入逻辑，确保move参数实时更新，不被动画卡顿影响
    /// </summary>
    void CheckInput()
    {
        // 右移
        bool isRight = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
        // 左移
        bool isLeft = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);

        movingR = isLeft;
        movingL = isRight;

        // 实时更新move动画参数，避免每帧重复设置（优化性能，避免冲突）
        anm.SetBool("move", isRight || isLeft);


        //Debug.Log("isGrounded"+isGrounded);
        // 跳跃触发
        if (Input.GetKeyDown(KeyCode.Space)&& !jumpDown && !jumpUp&&!isjumping)
        {
            jumpDown = true;
            anm.SetBool("jump", true);
            //Debug.Log("触发下蹲动画");
        }
    }

    void HandleFlip()
    {
        if (movingR && !faceR)
        {
            Vector3 currentScale = transform.localScale;
            currentScale.x = Mathf.Abs(currentScale.x);
            transform.localScale = currentScale;
  
            faceR = true;
        }
        else if (movingL && faceR)
        {
            Vector3 currentScale = transform.localScale;
            currentScale.x = -Mathf.Abs(currentScale.x);
            transform.localScale = currentScale;

            faceR = false;
        }
    }

    /// <summary>
    /// 优化：确保水平速度赋值不被动画干扰，实时生效
    /// </summary>
    void HandleVelocity()
    {
        if (rb == null) return;

        Vector2 targetVelocity = new Vector2(0, rb.linearVelocity.y);

        // 水平速度赋值（实时生效，不受动画影响）
        if (movingR)
        {
            targetVelocity.x = moveV.x;
        }
        else if (movingL)
        {
            targetVelocity.x = -moveV.x;
        }
        else
        {
            targetVelocity.x = 0;
        }




        // 起跳逻辑
        if (jumpUp)
        { 
            Debug.Log($"【起跳成功】Y轴速度赋值为：{jumpV.y}，当前刚体Y轴速度：{targetVelocity.y}");
            targetVelocity.y = jumpV.y;
            jumpUp = false;
        }



        Vector2 rayOrigin = (Vector2)transform.position + rayOffset;
        // 2. 射线方向（2D正下方）
        Vector2 rayDirection = Vector2.down;
        // 3. 执行2D射线检测
        RaycastHit2D hit = Physics2D.Raycast(rayOrigin, rayDirection, rayDistance, groundLayer);


        // 下落逻辑：仅接近地面（≤checkrayDistance）且正在下落时，触发fall动画
        if (rb.linearVelocity.y < 0 && hit.collider != null && hit.distance <= checkrayDistance&& hit.distance >= 0.01f && !anm.GetBool("fall"))
        {
          
            anm.SetBool("fall", true);
            anm.SetBool("jump", false);
            anm.SetBool("fly", false);
            Debug.Log($"接近地面下落：触发fall动画，距离{hit.distance}f");

            if (MusicMgr.Instance != null &&!isPlayingFallSound)
            { MusicMgr.Instance.PlaySound("落地", false, 1f, 1.58f);
                isPlayingFallSound = true;
            }
        }

        if(anm.GetBool("fly")&&isGrounded)
        {
            anm.SetBool("fall", true);
            anm.SetBool("jump", false);
            anm.SetBool("fly", false);

        }


        rb.linearVelocity = targetVelocity;
    }

    public void OnJumpDownAnimationEnd()
    {   
        Debug.Log("下蹲结束，触发起跳");
        jumpDown = false;
        jumpUp = true;
        isjumping = true;
        anm.SetBool("fall", false);
        anm.SetBool("jump", false);


    }

    public void Onfly()
    {
        anm.SetBool("fly", true);


    }

    // 检测人物是否完全离开屏幕，若离开则重置位置和状态
    void CheckOutOfScreen()
    {
        if (mainCam == null) return;

        // 世界坐标 → 视口坐标
        Vector3 viewportPos = mainCam.WorldToViewportPoint(transform.position);

        bool outOfScreen =
            viewportPos.x < 0f || viewportPos.x > 1f ||
            viewportPos.y < 0f || viewportPos.y > 1f;

        bool falling = transform.position.y < -5;

        // 完全离开屏幕 或下落过低，重置位置和状态
        if (outOfScreen || falling)
        {
            Debug.Log("人物离开屏幕，回到初始位置");

            rb.linearVelocity = Vector2.zero;
            transform.position = initPos;

            // 状态复位，防止动画/逻辑卡死
            isjumping = false;
            jumpDown = false;
            jumpUp = false;
            anm.SetBool("jump", false);
            anm.SetBool("fall", false);
            anm.SetBool("move", false);
            anm.SetBool("fly", false);

        }
    }

    private void soundPlay()
    {

        if ((movingR || movingL)&&isGrounded)
        {
            MusicMgr.Instance.PlaySound("行走", true, 0.632f, 1.36f);
        }
        else
        {
            MusicMgr.Instance.StopSound("行走");
        }
    }


}