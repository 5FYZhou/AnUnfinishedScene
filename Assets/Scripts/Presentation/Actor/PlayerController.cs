using Unfinished.Data;
using Unfinished.Logic;
using Unfinished.Logic.Actor;
using Unfinished.Presentation.Root;
using UnityEngine;

namespace Unfinished.Presentation.Actor
{
/// <summary>玩家场景根：采集表现层事实、装配 logic、按输出快照执行表现与流程</summary>
public sealed class PlayerController : MonoBehaviour, ISceneRoot, IPhysicsTicked
{
    public int Order => SceneOrder.Player;

    [Header("玩家参数")]
    [Tooltip("唯一一份玩家调参 SO；留空时运行时造默认值")]
    [SerializeField] private PlayerConfig_SO config;

    [Header("公鸡出生")]
    [Tooltip("运行时生成的公鸡预制体")]
    [SerializeField] private GameObject playerPre;
    [Tooltip("皮影出生点")]
    [SerializeField] private Transform birthPoint;

    [Header("出屏恢复")]
    [Tooltip("幕前相机；空时按名称 screenCamera 查找")]
    [SerializeField] private Camera screenCamera;
    [Tooltip("低于出生点该高度视为坠落（单位）")]
    [SerializeField] private float fallDistance = 8f;

    private GameRoot _root;
    private GameObject _player;
    private MoveMotor _motor;
    private ActorView _anim;
    private PlayerLogic _logic;
    private PlayerOutput _lastOutput;
    private Vector3 _initPos;

    private void OnEnable()
    {
        GameRoot.Instance.RegisterSceneRoot(this);
    }

    private void OnDisable()
    {
        GameRoot.Instance.UnregisterSceneRoot(this);
    }

    public void Attach()
    {
        if (_root != null) return;
        _root = GameRoot.Instance;
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<PlayerConfig_SO>();
            Debug.LogWarning("PlayerController: 未指定玩家调参 SO，已使用默认值", this);
        }
        if (screenCamera == null) screenCamera = ResolveScreenCamera();
        EnsurePlayer();
        if (_player != null)
        {
            _player.SetActive(false);
            _motor.SetPhysicsEnabled(false);
        }
    }

    private void EnsurePlayer()
    {
        if (_player != null) return;
        if (playerPre == null || birthPoint == null)
        {
            Debug.LogWarning("PlayerController: 公鸡预制体或出生点未设置，跳过生成");
            return;
        }

        _player = Instantiate(playerPre, birthPoint.position, birthPoint.rotation, transform);
        _initPos = _player.transform.position;

        _motor = _player.GetComponent<MoveMotor>();
        _anim = _player.GetComponent<ActorView>();
        if (_motor == null || _anim == null)
        {
            Debug.LogError("PlayerController: 公鸡预制体缺少 MoveMotor 或 AnimController", _player);
            return;
        }
        _motor.Init();
        _anim.Init();
        _logic = new PlayerLogic(config, _motor);
    }

    public void FixedTick(float deltaTime, in InputSnapshot input)
    {
        if (_player == null || _motor == null || _anim == null || _logic == null) return;

        bool grounded = _motor.SampleGround();
        PlayerInputContext ctx = new PlayerInputContext(
            deltaTime,
            _root.GameManager.CurrentState,
            input,
            grounded,
            CheckOutOfScreen(),
            _motor.ConsumeDoorTouched());

        PlayerOutput output = _logic.Tick(in ctx);

        if (_lastOutput.IsActive != output.IsActive) ApplyActive(output.IsActive);
        if (_lastOutput.IsJumping != output.IsJumping) _anim.SetJump(output.IsJumping);
        if (_lastOutput.IsMoving != output.IsMoving) _anim.SetMove(output.IsMoving);
        if (_lastOutput.Facing != output.Facing) _anim.SetFacing(output.Facing);

        if (output.ResetRequested) _player.transform.position = _initPos;
        if (output.DoorTouched) HandleDoorReached();

        _lastOutput = output;
    }

    //检测只产出事实；出屏后的复位行为由 PlayerLogic 决定
    private bool CheckOutOfScreen()
    {
        if (screenCamera == null) return false;

        Vector3 viewportPos = screenCamera.WorldToViewportPoint(_player.transform.position);
        bool outOfScreen =
            viewportPos.x < 0f || viewportPos.x > 1f ||
            viewportPos.y < 0f || viewportPos.y > 1f;
        bool falling = _player.transform.position.y < _initPos.y - fallDistance;

        return outOfScreen || falling;
    }

    private void ApplyActive(bool active)
    {
        _player.SetActive(active);
        _motor.SetPhysicsEnabled(active);
    }

    private void HandleDoorReached()
    {
        if (_root == null || !_root.RequestNextLevel()) return;
        _root.GameManager.ChangeState(GameState.Paused);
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
