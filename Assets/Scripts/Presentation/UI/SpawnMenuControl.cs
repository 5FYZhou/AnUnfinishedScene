using Unfinished.Logic;
using UnityEngine;

namespace Unfinished.Presentation.UI
{
/// <summary>
/// 生成菜单显隐控制：替代 GGJ 的 CanvasControl。
/// 幕后主相机视角显示放置菜单，切到幕前视角时隐藏。
/// 通过 EventCenter.ChangeCamera 事件驱动（isScreen=true 表示幕前视角）。
/// </summary>
public class SpawnMenuControl : MonoBehaviour
{
    [Tooltip("要控制的生成菜单对象（GGJ 的 SpawnMenu / Scroll View）")]
    public GameObject spawnMenu;

    [Tooltip("主相机：当它启用时显示菜单；留空则仅按相机切换事件控制")]
    public Camera mainCamera;

    private void OnEnable()
    {
        EventCenter.ChangeCamera += OnChangeCamera;
    }

    private void OnDisable()
    {
        EventCenter.ChangeCamera -= OnChangeCamera;
    }

    private bool _inScreenView;

    private void Start()
    {
        // 初始为幕后视角（与 CameraController.Start 一致）
        _inScreenView = false;
        Apply();
    }

    private void OnChangeCamera(bool isScreen)
    {
        // isScreen=true 表示切到幕前视角 -> 隐藏放置菜单
        _inScreenView = isScreen;
        Apply();
    }

    private void Apply()
    {
        if (spawnMenu == null) return;
        // 幕后显示、幕前隐藏；mainCamera 若指定，再叠加它的 enabled 状态
        bool show = !_inScreenView && (mainCamera == null || mainCamera.enabled);
        spawnMenu.SetActive(show);
    }
}
}
