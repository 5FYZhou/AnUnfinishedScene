using Unfinished.Logic;
using Unfinished.Presentation.Root;
using UnityEngine;

namespace Unfinished.Presentation
{
/// <summary>
/// 黑公鸡敌人：巡逻遇悬崖调头；公鸡进入世界触发区后追击；进入 AttackBound 发起攻击并打开 AttackTrigger；
/// 击中公鸡重载本关；离开幕布范围销毁；切视角时冻结自身（保留位置与动画），切回继续。
/// </summary>
public class BlackRooster : MonoBehaviour, ISceneRoot, IPhysicsTicked
{
    public int Order => SceneOrder.World;

    [Header("巡逻")]
    [Tooltip("巡逻速度（世界单位/秒）")]
    [Min(0f)]
    public float patrolSpeed = 1.2f;

    [Tooltip("追击速度（世界单位/秒）")]
    [Min(0f)]
    public float chaseSpeed = 2.8f;

    [Tooltip("初始巡逻朝向是否向右；勾选时向右为 +x")]
    public bool startFacingRight = true;

    [Header("地面检测")]
    [Tooltip("地面圆形扫掠起点相对自身位置的偏移（世界单位）")]
    public Vector2 groundRayOffset = new Vector2(0f, -0.1f);

    [Tooltip("地面圆形扫掠半径（世界单位）")]
    [Min(0.01f)]
    public float groundRadius = 0.15f;

    [Tooltip("地面圆形扫掠距离（世界单位）")]
    [Min(0.05f)]
    public float groundRayDistance = 1.0f;

    [Header("悬崖检测")]
    [Tooltip("悬崖圆形扫掠起点固定偏移（世界单位；另加朝向 x cliffLookAhead）")]
    public Vector2 cliffOffset = new Vector2(0f, -0.1f);

    [Tooltip("悬崖检测脚前方探空点距自身的水平距离（世界单位）")]
    [Min(0.05f)]
    public float cliffLookAhead = 0.45f;

    [Tooltip("悬崖圆形扫掠半径（世界单位）")]
    [Min(0.01f)]
    public float cliffRadius = 0.15f;

    [Tooltip("悬崖圆形扫掠距离（世界单位）")]
    [Min(0.05f)]
    public float cliffDistance = 1.0f;

    [Header("台阶跨越")]
    [Tooltip("可忽略的最大 BoxCollider2D 台阶高度（世界单位）")]
    [Min(0f)]
    public float stepHeight = 0.12f;

    [Tooltip("台阶前方探测距离（世界单位）")]
    [Min(0.01f)]
    public float stepProbeDistance = 0.12f;

    [Header("墙面检测")]
    [Tooltip("墙面胶囊扫掠起点相对自身位置的偏移（世界单位）")]
    public Vector2 wallOffset = new Vector2(0f, 0.1f);

    [Tooltip("墙面胶囊尺寸（宽 x 高，世界单位；底部须高于可跨越台阶）")]
    public Vector2 wallCapsuleSize = new Vector2(0.3f, 0.7f);

    [Tooltip("墙面胶囊前方扫掠距离（世界单位）")]
    [Min(0.01f)]
    public float wallProbeDistance = 0.4f;

    [Header("防卡死")]
    [Tooltip("有移动意图但位移不足时判为卡死的时长（秒）")]
    [Min(0.1f)]
    public float stuckDetectTime = 0.45f;

    [Tooltip("卡死判定的最小位移（世界单位）")]
    [Min(0.001f)]
    public float stuckMoveThreshold = 0.04f;

    [Tooltip("脱困抬升高度（世界单位，须大于可跨越台阶）")]
    [Min(0f)]
    public float unstuckLift = 0.28f;

    [Tooltip("脱困前移距离（世界单位）")]
    [Min(0f)]
    public float unstuckStep = 0.25f;

    [Tooltip("连续脱困失败后强制调头的次数")]
    [Min(1)]
    public int maxUnstuckTries = 2;

    [Tooltip("悬崖边调头停顿时间（秒）")]
    [Min(0f)]
    public float turnPause = 0.2f;

    [Tooltip("地面图层；留空自动取 Ground 层")]
    public LayerMask groundLayer;

    [Header("追击触发区（世界坐标）")]
    [Tooltip("追击触发区中心的世界坐标 x,y（公鸡进入后开始追击）")]
    public Vector2 chaseTriggerCenter = new Vector2(-3.5f, 5.2f);

    [Tooltip("追击触发区尺寸（世界单位 x,y）")]
    public Vector2 chaseTriggerSize = new Vector2(4f, 3f);

    [Tooltip("可选：场景中的触发器对象；赋值后优先用其 bounds 判断，不使用上面的矩形")]
    public Collider2D chaseTrigger;

    [Header("攻击")]
    [Tooltip("公鸡进入该触发器范围时发起攻击；留空自动查找子物体 AttackBound")]
    public Collider2D attackBound;

    [Tooltip("攻击时打开的子物体；留空自动查找子物体 AttackTrigger")]
    public GameObject attackTrigger;

    [Header("外观")]
    [Tooltip("精灵原图是否朝左；朝左时向右移动会翻转 localScale.x")]
    public bool spriteFacesLeft = true;

    private enum AiState
    {
        Patrol,
        TurnPause,
        Chase,
        Attack
    }

    private const string AnimIdle = "BlackIdle";
    private const string AnimWalk = "walk";
    private const string AnimChase = "chase";
    private const string AnimFall = "fall";
    private const string AnimAttack = "yell_attack";

    private Rigidbody2D _rb;
    private Collider2D _bodyCollider;
    private Animator _anim;
    private SpriteRenderer _sr;
    private GameRoot _root;

    private Collider2D _attackBound;
    private GameObject _attackTrigger;
    private Collider2D _attackTriggerCollider;
    private playerMove _player;
    private Collider2D _playerCollider;
    private Renderer _curtainRenderer;
    private Camera _screenCamera;
    private bool _curtainResolved;

    private AiState _state = AiState.Patrol;
    private AiState _lastStuckState = AiState.Patrol;
    private Vector2 _stuckSamplePos;
    private Vector2 _safePos;
    private float _stuckTimer;
    private int _unstuckTries;
    private bool _safePosValid;
    private float _turnCooldown;
    private int _moveDir = 1;
    private int _facing;
    private float _stateTimer;
    private string _currentAnim;
    private bool _attached;
    private bool _paused;
    private bool _reloadRequested;

    private void OnEnable()
    {
        EventCenter.GameStateChanged += OnGameStateChanged;
        GameRoot.Instance.RegisterSceneRoot(this);
    }

    private void OnDisable()
    {
        EventCenter.GameStateChanged -= OnGameStateChanged;
        GameRoot.Instance.UnregisterSceneRoot(this);
    }

    public void Attach()
    {
        if (_attached) return;
        _attached = true;

        _root = GameRoot.Instance;
        _rb = GetComponent<Rigidbody2D>();
        _bodyCollider = GetComponent<Collider2D>();
        _anim = GetComponent<Animator>();
        _sr = GetComponent<SpriteRenderer>();

        //2D 鸡不需要翻滚，保持直立
        if (_rb != null) _rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        if (groundLayer == 0)
        {
            int layer = LayerMask.NameToLayer("Ground");
            if (layer >= 0) groundLayer = 1 << layer;
        }

        if (attackBound == null)
        {
            Transform bound = transform.Find("AttackBound");
            if (bound != null) attackBound = bound.GetComponent<Collider2D>();
        }
        _attackBound = attackBound;
        if (_attackBound == null)
            Debug.LogWarning("BlackRooster: 未找到 AttackBound 触发器");

        if (attackTrigger == null)
        {
            Transform trigger = transform.Find("AttackTrigger");
            if (trigger != null) attackTrigger = trigger.gameObject;
        }
        _attackTrigger = attackTrigger;
        if (_attackTrigger != null)
        {
            _attackTriggerCollider = _attackTrigger.GetComponent<Collider2D>();
            _attackTrigger.SetActive(false);
        }
        else
        {
            Debug.LogWarning("BlackRooster: 未找到 AttackTrigger 子物体");
        }

        _currentAnim = AnimIdle;
        _moveDir = startFacingRight ? 1 : -1;
        _facing = spriteFacesLeft ? -1 : 1;

        _stuckSamplePos = _rb != null ? _rb.position : (Vector2)transform.position;
        _safePos = _stuckSamplePos;
        _safePosValid = true;

        bool run = _root.GameManager.CurrentState == GameState.Frontstage;
        ApplyPaused(!run);
    }

    private void OnGameStateChanged(GameState state, EventCenter.GameStateFlags flags)
    {
        if (!_attached) return;
        if (state == GameState.CameraSwitching || state == GameState.None) return;

        ApplyPaused(state != GameState.Frontstage);
    }

    private void ApplyPaused(bool paused)
    {
        _paused = paused;

        if (_rb != null)
        {
            if (paused) _rb.linearVelocity = Vector2.zero;
            _rb.simulated = !paused;
        }
        if (_anim != null) _anim.speed = paused ? 0f : 1f;
        if (_sr != null) _sr.enabled = !paused;
    }

    public void FixedTick(float deltaTime, in InputSnapshot input)
    {
        if (!_attached || _paused || _reloadRequested) return;

        if (!CheckInsideCurtain())
        {
            Destroy(gameObject);
            return;
        }

        ResolvePlayer();

        switch (_state)
        {
            case AiState.Patrol:
                TickPatrol(deltaTime);
                break;
            case AiState.TurnPause:
                TickTurnPause(deltaTime);
                break;
            case AiState.Chase:
                TickChase();
                break;
            case AiState.Attack:
                TickAttack();
                break;
        }

        _turnCooldown = Mathf.Max(0f, _turnCooldown - deltaTime);
        TickAntiStuck(deltaTime);
    }

    private void TickPatrol(float deltaTime)
    {
        if (IsPlayerInChaseTrigger())
        {
            EnterChase();
            return;
        }

        if (!IsGrounded())
        {
            SetVelocityX(0f);
            PlayAnim(AnimFall);
            return;
        }

        if (_turnCooldown <= 0f && (!HasGroundAhead() || HasWallAhead()))
        {
            _moveDir = -_moveDir;
            _state = AiState.TurnPause;
            _stateTimer = turnPause;
            _turnCooldown = turnPause + 0.2f;
            ResetStuck();
            SetVelocityX(0f);
            SetFacing(_moveDir);
            PlayAnim(AnimIdle);
            if (_stateTimer <= 0f) _state = AiState.Patrol;
            return;
        }

        SetFacing(_moveDir);
        PlayAnim(AnimWalk);
        TryStepUp();
        SetVelocityX(_moveDir * patrolSpeed);
    }

    private void TickTurnPause(float deltaTime)
    {
        if (IsPlayerInChaseTrigger())
        {
            EnterChase();
            return;
        }

        SetVelocityX(0f);
        _stateTimer -= deltaTime;
        if (_stateTimer > 0f)
        {
            if (!IsGrounded()) PlayAnim(AnimFall);
            return;
        }

        _state = AiState.Patrol;
    }

    private void EnterChase()
    {
        _state = AiState.Chase;
    }

    private void TickChase()
    {
        if (_player == null)
        {
            _state = AiState.Patrol;
            return;
        }

        if (IsPlayerInAttackBound())
        {
            EnterAttack();
            return;
        }

        float dx = _player.transform.position.x - transform.position.x;
        int dir = Mathf.Abs(dx) < 0.05f ? _moveDir : (dx > 0f ? 1 : -1);
        _moveDir = dir;
        SetFacing(dir);

        if (!IsGrounded())
        {
            SetVelocityX(0f);
            PlayAnim(AnimFall);
            return;
        }

        if (HasWallAhead())
        {
            SetVelocityX(0f);
            PlayAnim(AnimIdle);
            return;
        }

        PlayAnim(AnimChase);
        TryStepUp();
        SetVelocityX(dir * chaseSpeed);
    }

    private void EnterAttack()
    {
        _state = AiState.Attack;
        SetVelocityX(0f);
        if (_attackTrigger != null) _attackTrigger.SetActive(true);
        PlayAnim(AnimAttack, true);
    }

    private void TickAttack()
    {
        SetVelocityX(0f);

        if (_attackTrigger != null && _attackTrigger.activeSelf && PlayerOverlaps(_attackTriggerCollider))
        {
            HitPlayer();
            return;
        }

        if (AttackAnimFinished())
        {
            if (_attackTrigger != null) _attackTrigger.SetActive(false);
            _state = AiState.Chase;
        }
    }

    private bool AttackAnimFinished()
    {
        if (_anim == null) return true;
        AnimatorStateInfo info = _anim.GetCurrentAnimatorStateInfo(0);
        return info.IsName(AnimAttack) && info.normalizedTime >= 1f;
    }

    private void HitPlayer()
    {
        if (_attackTrigger != null) _attackTrigger.SetActive(false);
        SetVelocityX(0f);
        _reloadRequested = _root.RequestReloadLevel();
    }

    private bool IsGrounded()
    {
        Vector2 origin = (Vector2)transform.position + groundRayOffset;
        RaycastHit2D hit = Physics2D.CircleCast(origin, groundRadius, Vector2.down, groundRayDistance, groundLayer);
        if (hit.collider == null) return false;
        return _rb == null || Mathf.Abs(_rb.linearVelocity.y) < 0.15f;
    }

    private bool HasGroundAhead()
    {
        Vector2 origin = (Vector2)transform.position + cliffOffset + new Vector2(_moveDir * cliffLookAhead, 0f);
        return Physics2D.CircleCast(origin, cliffRadius, Vector2.down, cliffDistance, groundLayer).collider != null;
    }

    private bool HasWallAhead()
    {
        Vector2 origin = (Vector2)transform.position + wallOffset;
        Vector2 size = ResolveWallCapsuleSize();
        return Physics2D.CapsuleCast(origin, size, CapsuleDirection2D.Vertical, 0f,
            new Vector2(_moveDir, 0f), wallProbeDistance, groundLayer).collider != null;
    }

    private Vector2 ResolveWallCapsuleSize()
    {
        float width = Mathf.Max(0.01f, wallCapsuleSize.x);
        return new Vector2(width, Mathf.Max(width, wallCapsuleSize.y));
    }

    private void TickAntiStuck(float deltaTime)
    {
        if (_state != AiState.Patrol && _state != AiState.Chase)
        {
            _lastStuckState = _state;
            ResetStuck();
            return;
        }

        if (_state != _lastStuckState)
        {
            _lastStuckState = _state;
            ResetStuck();
            return;
        }

        Vector2 pos = _rb != null ? _rb.position : (Vector2)transform.position;
        if (Vector2.Distance(pos, _stuckSamplePos) >= stuckMoveThreshold)
        {
            _stuckSamplePos = pos;
            _stuckTimer = 0f;
            _unstuckTries = 0;
            _safePos = pos;
            _safePosValid = true;
            return;
        }

        _stuckTimer += deltaTime;
        if (_stuckTimer < stuckDetectTime) return;

        _stuckTimer = 0f;
        _unstuckTries++;
        if (_unstuckTries <= maxUnstuckTries)
        {
            if (_rb != null)
            {
                _rb.position = new Vector2(pos.x + _moveDir * unstuckStep, pos.y + unstuckLift);
                _rb.linearVelocity = new Vector2(_moveDir * patrolSpeed, 0f);
            }
            return;
        }

        _unstuckTries = 0;
        _moveDir = -_moveDir;
        _state = AiState.TurnPause;
        _stateTimer = turnPause;
        _turnCooldown = turnPause + 0.2f;
        SetVelocityX(0f);
        SetFacing(_moveDir);
        PlayAnim(AnimIdle);
        if (_rb != null && _safePosValid) _rb.position = _safePos;
    }

    private void ResetStuck()
    {
        _stuckTimer = 0f;
        _unstuckTries = 0;
        _stuckSamplePos = _rb != null ? _rb.position : (Vector2)transform.position;
    }

    private bool TryStepUp()
    {
        if (_rb == null || _bodyCollider == null || stepHeight <= 0f || !IsGrounded()) return false;

        Bounds b = _bodyCollider.bounds;
        Vector2 dir = new Vector2(_moveDir, 0f);
        float inset = Mathf.Min(0.02f, b.size.y * 0.1f);
        Vector2 boxSize = new Vector2(b.size.x, b.size.y - inset * 2f);
        Vector2 origin = new Vector2(b.center.x - _moveDir * inset, b.center.y);

        if (Physics2D.BoxCast(origin, boxSize, 0f, dir, stepProbeDistance, groundLayer).collider == null)
            return false;

        Vector2 raised = origin + new Vector2(0f, stepHeight + inset);
        if (Physics2D.BoxCast(raised, boxSize, 0f, dir, stepProbeDistance, groundLayer).collider != null)
            return false;

        Vector2 topOrigin = new Vector2(
            b.center.x + _moveDir * (b.size.x * 0.5f + stepProbeDistance * 0.5f),
            b.min.y + stepHeight + inset);
        RaycastHit2D top = Physics2D.Raycast(topOrigin, Vector2.down, stepHeight + inset * 2f, groundLayer);
        if (top.collider == null) return false;

        float rise = top.point.y - b.min.y;
        if (rise <= 0f || rise > stepHeight) return false;

        _rb.position = new Vector2(_rb.position.x, _rb.position.y + rise + 0.01f);
        return true;
    }

    private bool IsPlayerInChaseTrigger()
    {
        if (_player == null) return false;

        Vector3 p = _player.transform.position;
        if (chaseTrigger != null) return ContainsXY(chaseTrigger, p);

        if (chaseTriggerSize.x <= 0f || chaseTriggerSize.y <= 0f) return false;

        return Mathf.Abs(p.x - chaseTriggerCenter.x) <= chaseTriggerSize.x * 0.5f
            && Mathf.Abs(p.y - chaseTriggerCenter.y) <= chaseTriggerSize.y * 0.5f;
    }

    private bool IsPlayerInAttackBound()
    {
        if (_attackBound == null || _player == null) return false;
        if (PlayerOverlaps(_attackBound)) return true;
        return _playerCollider == null && ContainsXY(_attackBound, _player.transform.position);
    }

    private bool PlayerOverlaps(Collider2D area)
    {
        if (area == null || _playerCollider == null) return false;

        Bounds a = area.bounds;
        Bounds b = _playerCollider.bounds;
        return a.min.x <= b.max.x && a.max.x >= b.min.x
            && a.min.y <= b.max.y && a.max.y >= b.min.y;
    }

    private static bool ContainsXY(Collider2D area, Vector3 worldPos)
    {
        Bounds b = area.bounds;
        return worldPos.x >= b.min.x && worldPos.x <= b.max.x
            && worldPos.y >= b.min.y && worldPos.y <= b.max.y;
    }

    private void ResolvePlayer()
    {
        if (_player != null) return;
        _player = FindFirstObjectByType<playerMove>();
        _playerCollider = _player != null ? _player.GetComponent<Collider2D>() : null;
    }

    private bool CheckInsideCurtain()
    {
        ResolveCurtain();
        Vector3 p = transform.position;

        if (_curtainRenderer != null)
        {
            Bounds b = _curtainRenderer.bounds;
            return p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y && p.y <= b.max.y;
        }

        if (_screenCamera != null)
        {
            Vector3 vp = _screenCamera.WorldToViewportPoint(p);
            return vp.z > 0f && vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f;
        }

        return true;
    }

    private void ResolveCurtain()
    {
        if (_curtainResolved) return;
        _curtainResolved = true;

        CreatShadow shadow = FindFirstObjectByType<CreatShadow>();
        if (shadow != null && shadow.curtain != null)
            _curtainRenderer = shadow.curtain.GetComponentInChildren<Renderer>(true);

        CameraController cam = FindFirstObjectByType<CameraController>();
        if (cam != null) _screenCamera = cam.screenCam;
    }

    private void SetVelocityX(float x)
    {
        if (_rb == null) return;
        _rb.linearVelocity = new Vector2(x, _rb.linearVelocity.y);
    }

    private void SetFacing(int dir)
    {
        if (dir == 0 || dir == _facing) return;
        _facing = dir;

        Vector3 s = transform.localScale;
        bool positive = spriteFacesLeft ? dir < 0 : dir > 0;
        s.x = Mathf.Abs(s.x) * (positive ? 1f : -1f);
        transform.localScale = s;
    }

    private void PlayAnim(string stateName, bool restart = false)
    {
        if (_anim == null) return;
        if (!restart && _currentAnim == stateName) return;

        _currentAnim = stateName;
        _anim.Play(stateName, 0, 0f);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Vector3 center = chaseTrigger != null
            ? (Vector3)chaseTrigger.bounds.center
            : new Vector3(chaseTriggerCenter.x, chaseTriggerCenter.y, transform.position.z);
        Vector3 size = chaseTrigger != null
            ? chaseTrigger.bounds.size
            : new Vector3(chaseTriggerSize.x, chaseTriggerSize.y, 0.01f);

        Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.8f);
        Gizmos.DrawWireCube(center, new Vector3(size.x, size.y, 0.01f));

        Vector3 origin = transform.position + (Vector3)groundRayOffset;
        Vector3 down = Vector3.down * groundRayDistance;
        Vector3 left = Vector3.left * groundRadius;
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(origin + left, origin + left + down);
        Gizmos.DrawLine(origin - left, origin - left + down);
        UnityEditor.Handles.color = Color.blue;
        UnityEditor.Handles.DrawWireDisc(origin, Vector3.forward, groundRadius);
        UnityEditor.Handles.DrawWireDisc(origin + down, Vector3.forward, groundRadius);

        Vector3 ahead = transform.position + (Vector3)cliffOffset
            + new Vector3((startFacingRight ? 1f : -1f) * cliffLookAhead, 0f, 0f);
        Vector3 cliffDown = Vector3.down * cliffDistance;
        Vector3 cliffLeft = Vector3.left * cliffRadius;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(ahead + cliffLeft, ahead + cliffLeft + cliffDown);
        Gizmos.DrawLine(ahead - cliffLeft, ahead - cliffLeft + cliffDown);
        UnityEditor.Handles.color = Color.yellow;
        UnityEditor.Handles.DrawWireDisc(ahead, Vector3.forward, cliffRadius);
        UnityEditor.Handles.DrawWireDisc(ahead + cliffDown, Vector3.forward, cliffRadius);

        Collider2D body = _bodyCollider != null ? _bodyCollider : GetComponent<Collider2D>();
        if (body == null || stepHeight <= 0f) return;

        Bounds b = body.bounds;
        float dirX = Application.isPlaying ? Mathf.Sign(_moveDir) : (startFacingRight ? 1f : -1f);
        float inset = Mathf.Min(0.02f, b.size.y * 0.1f);
        Vector3 boxSize = new Vector3(b.size.x, b.size.y - inset * 2f, 0.01f);
        Vector3 stepOrigin = new Vector3(b.center.x - dirX * inset, b.center.y, transform.position.z);
        Vector3 stepEnd = stepOrigin + new Vector3(dirX * stepProbeDistance, 0f, 0f);
        Vector3 raisedOrigin = stepOrigin + Vector3.up * (stepHeight + inset);
        Vector3 raisedEnd = stepEnd + Vector3.up * (stepHeight + inset);

        Gizmos.color = new Color(0f, 0.9f, 0.9f, 0.9f);
        Gizmos.DrawWireCube(stepOrigin, boxSize);
        Gizmos.DrawWireCube(stepEnd, boxSize);
        Gizmos.DrawLine(stepOrigin, stepEnd);

        Gizmos.color = new Color(0.2f, 1f, 0.35f, 0.9f);
        Gizmos.DrawWireCube(raisedOrigin, boxSize);
        Gizmos.DrawWireCube(raisedEnd, boxSize);
        Gizmos.DrawLine(raisedOrigin, raisedEnd);

        Vector3 bandCenter = new Vector3(
            b.center.x + dirX * (b.size.x * 0.5f + stepProbeDistance * 0.5f),
            b.min.y + stepHeight * 0.5f,
            transform.position.z);
        Gizmos.color = new Color(1f, 0.75f, 0.1f, 0.9f);
        Gizmos.DrawWireCube(bandCenter, new Vector3(stepProbeDistance, stepHeight, 0.01f));

        Vector3 topOrigin = new Vector3(bandCenter.x, b.min.y + stepHeight + inset, transform.position.z);
        Gizmos.color = Color.magenta;
        Gizmos.DrawLine(topOrigin, topOrigin + Vector3.down * (stepHeight + inset * 2f));
        UnityEditor.Handles.color = Color.magenta;
        UnityEditor.Handles.Label(topOrigin + Vector3.up * 0.05f, $"Step <= {stepHeight:0.00}");

        Vector2 wallSize = ResolveWallCapsuleSize();
        float wallRadius = wallSize.x * 0.5f;
        float wallHalfSpan = (wallSize.y - wallSize.x) * 0.5f;
        float wallDirX = Application.isPlaying ? Mathf.Sign(_moveDir) : (startFacingRight ? 1f : -1f);
        Vector3 wallStart = new Vector3(
            transform.position.x + wallOffset.x, transform.position.y + wallOffset.y, transform.position.z);
        Vector3 wallEnd = wallStart + new Vector3(wallDirX * wallProbeDistance, 0f, 0f);
        Vector3 topOff = Vector3.up * wallHalfSpan;
        Vector3 botOff = Vector3.down * wallHalfSpan;
        Vector3 sideOff = Vector3.right * wallRadius;

        Color wallColor = new Color(1f, 0.25f, 0.25f, 0.9f);
        Gizmos.color = wallColor;
        UnityEditor.Handles.color = wallColor;
        for (int i = 0; i < 2; i++)
        {
            Vector3 c = i == 0 ? wallStart : wallEnd;
            Gizmos.DrawLine(c + botOff + sideOff, c + topOff + sideOff);
            Gizmos.DrawLine(c + botOff - sideOff, c + topOff - sideOff);
            UnityEditor.Handles.DrawWireDisc(c + topOff, Vector3.forward, wallRadius);
            UnityEditor.Handles.DrawWireDisc(c + botOff, Vector3.forward, wallRadius);
        }
        Gizmos.DrawLine(wallStart + topOff, wallEnd + topOff);
        Gizmos.DrawLine(wallStart + botOff, wallEnd + botOff);

        if (Application.isPlaying && _stuckTimer > 0.01f)
        {
            UnityEditor.Handles.color = new Color(1f, 0.4f, 0.1f, 1f);
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1.1f,
                $"Stuck {_stuckTimer:0.00}/{stuckDetectTime:0.00} x{_unstuckTries}");
        }
    }
#endif
}
}
