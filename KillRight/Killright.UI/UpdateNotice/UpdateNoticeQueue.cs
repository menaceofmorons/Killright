using Killright.Core.UpdateCheck;

namespace Killright.UI.UpdateNotice;

public sealed class UpdateNoticeQueue
{
    private readonly Action<ReleaseInfo> _show;
    private readonly object _gate = new();
    private ReleaseInfo? _pending;
    private bool _modalOpen;
    private bool _accepted;

    public UpdateNoticeQueue(Action<ReleaseInfo> show)
    {
        _show = show;
    }

    public void Offer(ReleaseInfo release)
    {
        lock (_gate)
        {
            if (_accepted)
                return;

            _accepted = true;

            if (_modalOpen)
            {
                _pending = release;
                return;
            }
        }

        _show(release);
    }

    public void SetModalOpen(bool open)
    {
        ReleaseInfo? toShow = null;

        lock (_gate)
        {
            _modalOpen = open;

            if (!open && _pending is not null)
            {
                toShow = _pending;
                _pending = null;
            }
        }

        if (toShow is not null)
            _show(toShow);
    }
}
