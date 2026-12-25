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

    [Tooltip("地面/悬崖检测射线起点相对自身位置的偏移（世界单位）")]
    public Vector2 groundRayOffset = new Vector2(0f, -0.1f);

    [Tooltip("地面/悬崖检测射线长度（世界单位）")]
    [Min(0.05f)]
    public float groundRayDistance = 1.0f;

    [Tooltip("悬崖检测：脚前方探空点距自身的水平距离（世界单位）")]
    [Min(0.05f)]
    public float cliffLookAhead = 0.45f;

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

        if (!HasGroundAhead())
        {
            _moveDir = -_moveDir;
            _state = AiState.TurnPause;
            _stateTimer = turnPause;
            SetVelocityX(0f);
            SetFacing(_moveDir);
            PlayAnim(AnimIdle);
            if (_stateTimer <= 0f) _state = AiState.Patrol;
            return;
        }

        SetFacing(_moveDir);
        PlayAnim(AnimWalk);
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

        PlayAnim(AnimChase);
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
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, groundRayDistance, groundLayer);
        if (hit.collider == null) return false;
        return _rb == null || Mathf.Abs(_rb.linearVelocity.y) < 0.15f;
    }

    private bool HasGroundAhead()
    {
        Vector2 origin = (Vector2)transform.position + groundRayOffset + new Vector2(_moveDir * cliffLookAhead, 0f);
        return Physics2D.Raycast(origin, Vector2.down, groundRayDistance, groundLayer).collider != null;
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
        Vector3 ahead = origin + new Vector3((startFacingRight ? 1f : -1f) * cliffLookAhead, 0f, 0f);
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(origin, origin + Vector3.down * groundRayDistance);
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(ahead, ahead + Vector3.down * groundRayDistance);
    }
#endif
}
}
