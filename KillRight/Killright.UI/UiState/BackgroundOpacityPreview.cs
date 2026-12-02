namespace Killright.UI.UiState;

public sealed class BackgroundOpacityPreview
{
    private readonly Action<int> _apply;
    private readonly Func<int> _committedPercent;

    public BackgroundOpacityPreview(Action<int> apply, Func<int> committedPercent)
    {
        _apply = apply;
        _committedPercent = committedPercent;
    }

    public int Preview(int percent)
    {
        var clamped = BackgroundOpacityModel.Clamp(percent);
        _apply(clamped);
        return clamped;
    }

    public void Revert() => _apply(BackgroundOpacityModel.Clamp(_committedPercent()));
}
