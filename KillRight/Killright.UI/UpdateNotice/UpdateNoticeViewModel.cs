using Killright.Core.UpdateCheck;
using Killright.UI.Resources;

namespace Killright.UI.UpdateNotice;

public sealed class UpdateNoticeViewModel
{
    private readonly Action<string> _recordSkippedVersion;
    private readonly Action<Uri> _openLink;

    public UpdateNoticeViewModel(
        ReleaseInfo release,
        Action<string> recordSkippedVersion,
        Action<Uri> openLink)
    {
        Version = release.Version;
        Notes = release.Notes;
        PageUrl = release.PageUrl;
        _recordSkippedVersion = recordSkippedVersion;
        _openLink = openLink;
    }

    public string Version { get; }

    public string Notes { get; }

    public Uri PageUrl { get; }

    public string Heading => UiText.FormatUpdateNoticeHeading(Version);

    public event Action? CloseRequested;

    public bool OpenLink()
    {
        if (!PageUrl.IsAbsoluteUri || PageUrl.Scheme != Uri.UriSchemeHttps)
            return false;

        _openLink(PageUrl);
        return true;
    }

    public void Skip()
    {
        _recordSkippedVersion(Version);
        CloseRequested?.Invoke();
    }

    public void Close() => CloseRequested?.Invoke();
}
