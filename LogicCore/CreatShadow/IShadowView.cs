namespace Unfinished.Logic.CreatShadow
{
    /// <summary>影子执行端：Show 开显示并重置采集，Hide 只隐藏不销毁</summary>
    public interface IShadowView
    {
        void Show();
        void Hide();
        bool TryGetNextProjectionInput(out ShadowProjectionInput input);
        void ApplyProjection(in ShadowProjectionOutput output);
    }
}
