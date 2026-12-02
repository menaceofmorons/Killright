using Killright.Core.UpdateCheck;
using Killright.UI.Resources;
using Killright.UI.UpdateNotice;
using Xunit;

namespace Killright.UI.Tests.UpdateNotice;

public sealed class UpdateNoticeViewModelTests
{
    private static readonly Uri Page = new("https://github.com/example/killright/releases/tag/v1.2.0");

    private static ReleaseInfo Release(Uri? page = null) => new("1.2.0", "Fixed things", page ?? Page);

    [Fact]
    public void ExposesVersionNotesAndPageUrl()
    {
        var viewModel = new UpdateNoticeViewModel(Release(), _ => { }, _ => { });

        Assert.Equal("1.2.0", viewModel.Version);
        Assert.Equal("Fixed things", viewModel.Notes);
        Assert.Equal(Page, viewModel.PageUrl);
        Assert.Contains("1.2.0", viewModel.Heading);
    }

    [Fact]
    public void Skip_StoresVersionAndRequestsClose()
    {
        var skipped = new List<string>();
        var closed = 0;
        var viewModel = new UpdateNoticeViewModel(Release(), skipped.Add, _ => { });
        viewModel.CloseRequested += () => closed++;

        viewModel.Skip();

        Assert.Equal(new[] { "1.2.0" }, skipped);
        Assert.Equal(1, closed);
    }

    [Fact]
    public void Close_StoresNothingAndRequestsClose()
    {
        var skipped = new List<string>();
        var closed = 0;
        var viewModel = new UpdateNoticeViewModel(Release(), skipped.Add, _ => { });
        viewModel.CloseRequested += () => closed++;

        viewModel.Close();

        Assert.Empty(skipped);
        Assert.Equal(1, closed);
    }

    [Fact]
    public void OpenLink_OpensAbsoluteHttpsUrl()
    {
        var opened = new List<Uri>();
        var viewModel = new UpdateNoticeViewModel(Release(), _ => { }, opened.Add);

        Assert.True(viewModel.OpenLink());
        Assert.Equal(new[] { Page }, opened);
    }

    [Theory]
    [InlineData("http://github.com/example/releases/1")]
    [InlineData("file:///C:/Windows/System32/calc.exe")]
    [InlineData("ftp://example.com/releases/1")]
    public void OpenLink_RefusesOtherSchemes(string url)
    {
        var opened = new List<Uri>();
        var viewModel = new UpdateNoticeViewModel(Release(new Uri(url)), _ => { }, opened.Add);

        Assert.False(viewModel.OpenLink());
        Assert.Empty(opened);
    }

    [Fact]
    public void OpenLink_RefusesRelativeUrl()
    {
        var opened = new List<Uri>();
        var viewModel = new UpdateNoticeViewModel(Release(new Uri("/releases/1", UriKind.Relative)), _ => { }, opened.Add);

        Assert.False(viewModel.OpenLink());
        Assert.Empty(opened);
    }

    [Fact]
    public void DialogStringsComeFromTheResourceSet()
    {
        Assert.Equal("Close", UiText.UpdateNoticeButtonClose);
        Assert.Equal("Skip this version", UiText.UpdateNoticeButtonSkip);
        Assert.False(string.IsNullOrWhiteSpace(UiText.WindowTitleUpdateNotice));
        Assert.False(string.IsNullOrWhiteSpace(UiText.UpdateNoticeLink));
        Assert.False(string.IsNullOrWhiteSpace(UiText.UpdateNoticeNotesLabel));
    }
}
