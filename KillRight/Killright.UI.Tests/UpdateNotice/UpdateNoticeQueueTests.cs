using Killright.Core.UpdateCheck;
using Killright.UI.UpdateNotice;
using Xunit;

namespace Killright.UI.Tests.UpdateNotice;

public sealed class UpdateNoticeQueueTests
{
    private static ReleaseInfo Release(string version) => new(version, "notes", new Uri("https://example.com/r"));

    [Fact]
    public void Offer_ShowsImmediatelyWhenNoModalIsOpen()
    {
        var shown = new List<ReleaseInfo>();
        var queue = new UpdateNoticeQueue(shown.Add);

        queue.Offer(Release("1.2.0"));

        Assert.Single(shown);
    }

    [Fact]
    public void Offer_HoldsWhileModalOpenAndShowsOnClose()
    {
        var shown = new List<ReleaseInfo>();
        var queue = new UpdateNoticeQueue(shown.Add);
        queue.SetModalOpen(true);

        queue.Offer(Release("1.2.0"));
        Assert.Empty(shown);

        queue.SetModalOpen(false);
        Assert.Equal("1.2.0", Assert.Single(shown).Version);

        queue.SetModalOpen(true);
        queue.SetModalOpen(false);
        Assert.Single(shown);
    }

    [Fact]
    public void SecondOffer_InOneSessionShowsNothing()
    {
        var shown = new List<ReleaseInfo>();
        var queue = new UpdateNoticeQueue(shown.Add);

        queue.Offer(Release("1.2.0"));
        queue.Offer(Release("1.3.0"));

        Assert.Single(shown);
    }

    [Fact]
    public void SecondOffer_WhileHeldKeepsTheFirst()
    {
        var shown = new List<ReleaseInfo>();
        var queue = new UpdateNoticeQueue(shown.Add);
        queue.SetModalOpen(true);

        queue.Offer(Release("1.2.0"));
        queue.Offer(Release("1.3.0"));
        queue.SetModalOpen(false);

        Assert.Equal("1.2.0", Assert.Single(shown).Version);
    }

    [Fact]
    public void ModalCloseWithNothingPending_ShowsNothing()
    {
        var shown = new List<ReleaseInfo>();
        var queue = new UpdateNoticeQueue(shown.Add);

        queue.SetModalOpen(true);
        queue.SetModalOpen(false);

        Assert.Empty(shown);
    }
}
