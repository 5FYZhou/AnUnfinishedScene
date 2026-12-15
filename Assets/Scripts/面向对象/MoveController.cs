using UnityEngine;

public class MoveController : MonoBehaviour
{
    public float speed = 3f;
    public float rotateSpeed = 60f;
    public Vector3 startPos=new Vector3 (0,0,0);

    private Transform selected;
    private Movable movable;
    private Camera mainCam;
    public AudioSource soundMove;
    public AudioSource soundRotate;
    public AudioSource click;
    public AudioSource clickOut;


    private void Start()
    {
        mainCam = Camera.main;
    }
    void Update()
    {
        if (mainCam.enabled)
        {
        HandleMousePick();

        if (selected == null || movable == null)
            return;
        if (!movable.MOVABLE) return;
        HandleMove();
        HandleRotate();   // ← 新增
        }
       
    }

    // ================= 鼠标点击选中 =================
    void HandleMousePick()
    {
        if (!Input.GetMouseButtonDown(0))
            return;

        // 取消旧选中
        if (movable != null)
            movable.ClearHighlight();

        selected = null;
        movable = null;

        if (!Camera.main) return;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            movable = hit.transform.GetComponent<Movable>();
            if (movable != null && movable.MOVABLE)
            {
                selected = hit.transform;
                movable.Highlight();
                //音效
                click.Play();
            }
            else
            {
                clickOut.Play();
            }
        }
    }

    // ================= WASDQE 移动 =================
    void HandleMove()
    {
        Vector3 right = Vector3.right;
        Vector3 up = Vector3.up;
        Vector3 forward = Vector3.forward;

        Vector3 offset = selected.localPosition - startPos;
        Vector3 move = Vector3.zero;
        if (Input.GetKey(KeyCode.W) && offset.y < movable.maxUp)
            move += up;
        if (Input.GetKey(KeyCode.S) && offset.y > -movable.maxDown)
            move -= up;

        if (Input.GetKey(KeyCode.D) && offset.x < movable.maxRight)
            move += right;
        if (Input.GetKey(KeyCode.A) && offset.x > -movable.maxLeft)
            move -= right;

        if (Input.GetKey(KeyCode.Q) && -offset.z < movable.maxBackward)
            move -= forward;
        if (Input.GetKey(KeyCode.E) && -offset.z > movable.maxForward)
            move += forward;

        selected.Translate(
            move.normalized * speed * Time.deltaTime,
            Space.World
        );

        //音效
        if(Input.GetKey(KeyCode.W)|| Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.D)|| Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.E))
        {
            if (soundMove == null)
            {
                Debug.LogError(" sound_move 未初始化！");
                return;
            }
            if (!soundMove.isPlaying)
            {
                soundMove.loop = true;
                soundMove.Play(); }
        }
        else if(soundMove.isPlaying)
        {
            if (soundMove != null && soundMove.isPlaying)
                soundMove.Stop();
        }

    }
    // ================= RT 旋转 =================
    void HandleRotate()
    {
        Vector3 axis = Vector3.forward; // 世界 Z 轴
        float angle = 0f;

        // 顺时针（右手系）
        if (Input.GetKey(KeyCode.R))
            angle -= rotateSpeed * Time.deltaTime;

        if (Input.GetKey(KeyCode.T))
            angle += rotateSpeed * Time.deltaTime;

        if (Mathf.Abs(angle) > 0.0001f)
        {
            selected.Rotate(axis, angle, Space.World);
        }

        //音效
        if (Input.GetKey(KeyCode.R) || Input.GetKey(KeyCode.T))
        {
            if (soundRotate == null)
            {
                Debug.LogError("AudioSource 或 旋转音效 sound_rotate 未初始化！");
                return;
            }
            if (!soundRotate.isPlaying)
            {
                soundRotate.loop = true;
                soundRotate.Play();
                //Debug.Log("开始播放旋转音效");
            }
        }
        else if (soundRotate.isPlaying)
        {
            if (soundRotate != null && soundRotate.isPlaying)
            {
                soundRotate.Stop();
                //Debug.Log("停止播放旋转音效");
            }
        }

    }
}
