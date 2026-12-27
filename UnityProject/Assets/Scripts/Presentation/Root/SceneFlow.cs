using Unfinished.Logic;
using UnityEngine;

namespace Unfinished.Presentation.Root
{
public sealed class SceneFlow : MonoBehaviour, ISceneRoot
{
    public int Order => SceneOrder.Entry;

    [Tooltip("本场景的基准游戏状态")]
    [SerializeField] private GameState initialState = GameState.Backstage;

    private void Start() => GameRoot.Instance.RegisterSceneRoot(this);

    private void OnDisable() => GameRoot.Instance.UnregisterSceneRoot(this);

    public void Attach() => GameRoot.Instance.GameManager.ChangeState(initialState);
}
}
