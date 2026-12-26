using Unfinished.Logic;
using Unfinished.Presentation.Root;
using UnityEngine;

namespace Unfinished.Presentation.Actor
{
/// <summary>玩家场景根：出生与跨视角位置保留、输入映射、跳跃判定、出屏恢复、Door 换关编排</summary>
public sealed class PlayerController : MonoBehaviour, ISceneRoot, IPhysicsTicked
{
    public int Order => SceneOrder.Player;

    [Header("公鸡出生")]
    [Tooltip("运行时生成的公鸡预制体")]
    [SerializeField] private GameObject playerPre;
    [Tooltip("皮影出生点")]
    [SerializeField] private Transform birthPoint;
    [Tooltip("相对出生点的偏移（单位）")]
    [SerializeField] private Vector3 playerPosOffSet = Vector3.zero;
    [Tooltip("公鸡挂载父节点；空时挂在场景根")]
    [SerializeField] private Transform playerParent;

    [Header("出屏恢复")]
    [Tooltip("幕前相机；空时按名称 screenCamera 查找")]
    [SerializeField] private Camera screenCamera;
    [Tooltip("低于出生点该高度视为坠落（单位）")]
    [SerializeField] private float fallDistance = 8f;

    private GameRoot _root;
    private GameObject _player;
    private MoveMotor _motor;
    private AnimController _anim;
    private Vector3 _initPos;
    private bool _isJumping;
    private bool? _frontstageActive;

    private void OnEnable()
    {
        EventCenter.GameStateChanged += OnGameStateChanged;
        GameRoot.Instance.RegisterSceneRoot(this);
    }

    private void OnDisable()
    {
        EventCenter.GameStateChanged -= OnGameStateChanged;
        GameRoot.Instance.UnregisterSceneRoot(this);
        if (_motor != null) _motor.DoorReached -= OnDoorReached;
    }

    public void Attach()
    {
        if (_root != null) return;
        _root = GameRoot.Instance;
        if (screenCamera == null) screenCamera = ResolveScreenCamera();
        EnsurePlayer();
        ApplyViewState(_frontstageActive ?? (_root.GameManager.BaseState == GameState.Frontstage));
    }

    private void OnGameStateChanged(GameState state, EventCenter.GameStateFlags flags)
    {
        if (state != GameState.Frontstage && state != GameState.Backstage) return;
        _frontstageActive = state == GameState.Frontstage;
        ApplyViewState(_frontstageActive.Value);
    }

    private void EnsurePlayer()
    {
        if (_player != null) return;
        if (playerPre == null || birthPoint == null)
        {
            Debug.LogWarning("PlayerController: 公鸡预制体或出生点未设置，跳过生成");
            return;
        }

        _player = Instantiate(playerPre, birthPoint.position + playerPosOffSet, birthPoint.rotation);
        if (playerParent != null) _player.transform.SetParent(playerParent);
        _initPos = _player.transform.position;

        _motor = _player.GetComponent<MoveMotor>();
        _anim = _player.GetComponent<AnimController>();
        if (_motor == null || _anim == null)
        {
            Debug.LogError("PlayerController: 公鸡预制体缺少 MoveMotor 或 AnimController", _player);
            return;
        }
        _motor.Init();
        _anim.Init();
        _motor.DoorReached += OnDoorReached;
    }

    //位置跨视角保留：只切显隐与物理模拟，不销毁重建，因此 _initPos 始终是关卡出生点
    private void ApplyViewState(bool inFrontstage)
    {
        if (_player == null || _motor == null || _anim == null) return;
        _player.SetActive(inFrontstage);
        _motor.SetPhysicsEnabled(inFrontstage);
        _isJumping = false;
        _anim.Reset();
    }

    public void FixedTick(float deltaTime, in InputSnapshot input)
    {
        if (_player == null || _motor == null || _anim == null) return;
        if (!_frontstageActive.GetValueOrDefault()) return;

        bool grounded = _motor.SampleGround();
        if (grounded) _isJumping = false;
        _anim.SetJump(_isJumping);

        bool isLeft = input.Move.x < 0f;
        bool isRight = input.Move.x > 0f;
        //皮影戏：幕后操作方向与幕前屏幕显示相反（screenCamera 朝 -Z），保留源项目的镜像映射
        int facing = isLeft ? 1 : isRight ? -1 : 0;
        _anim.SetMove(isLeft || isRight);
        _anim.SetFacing(facing);
        _motor.Drive(facing);

        if (input.JumpPressed && !_isJumping && _motor.CanJump)
        {
            _isJumping = true;
            _motor.Jump();
            _anim.SetJump(true);
        }

        CheckOutOfScreen();
    }

    //完全离开屏幕或掉落过低则回到出生点
    private void CheckOutOfScreen()
    {
        if (screenCamera == null) return;

        Vector3 viewportPos = screenCamera.WorldToViewportPoint(_player.transform.position);
        bool outOfScreen =
            viewportPos.x < 0f || viewportPos.x > 1f ||
            viewportPos.y < 0f || viewportPos.y > 1f;
        bool falling = _player.transform.position.y < _initPos.y - fallDistance;

        if (!outOfScreen && !falling) return;

        _motor.Stop();
        _player.transform.position = _initPos;
        _isJumping = false;
        _anim.Reset();
    }

    private void OnDoorReached()
    {
        if (_root == null || !_root.RequestNextLevel()) return;
        _root.GameManager.ChangeState(GameState.Paused);
        if (_motor != null) _motor.Stop();
        _isJumping = false;
        if (_anim != null) _anim.Reset();
    }

    private Camera ResolveScreenCamera()
    {
        foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (cam.name == "screenCamera") return cam;
        }
        return null;
    }
}
}
