using Unfinished.Logic;
using Unfinished.Presentation.Root;
using UnityEngine;

namespace Unfinished.Presentation.UI
{
/// <summary>
/// 生成菜单显隐控制：替代 GGJ 的 CanvasControl。
/// 幕后主相机视角显示放置菜单，切到幕前视角时隐藏。
/// 通过 EventCenter.GameStateChanged 事件驱动（仅 Backstage 显示）。
/// </summary>
public class SpawnMenuControl : MonoBehaviour
{
    [Tooltip("要控制的生成菜单对象（GGJ 的 SpawnMenu / Scroll View）")]
    public GameObject spawnMenu;

    [Tooltip("主相机：当它启用时显示菜单；留空则仅按游戏状态控制")]
    public Camera mainCamera;

    private void OnEnable()
    {
        EventCenter.GameStateChanged += OnGameStateChanged;
    }

    private void OnDisable()
    {
        EventCenter.GameStateChanged -= OnGameStateChanged;
    }

    private void Start()
    {
        Apply(GameRoot.Instance.GameManager.CurrentState);
    }

    private void OnGameStateChanged(GameState state, EventCenter.GameStateFlags flags)
    {
        Apply(state);
    }

    private void Apply(GameState state)
    {
        if (spawnMenu == null) return;
        bool show = state == GameState.Backstage && (mainCamera == null || mainCamera.enabled);
        spawnMenu.SetActive(show);
    }
}
}
