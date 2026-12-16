using Killright.Shared.Sde;
using Killright.UI.ShipPicker;
using Xunit;

namespace Killright.UI.Tests.ShipPicker;

public sealed class ShipNameFilterTests
{
    private static readonly IReadOnlyList<SdeShip> Ships =
    [
        new(1, "Caracal"),
        new(2, "Rifter"),
        new(3, "Rifter Fleet Issue"),
        new(4, "Thrasher"),
    ];

    [Fact]
    public void Rif_NarrowsToRifterAndVariants_CaseInsensitive()
    {
        var lower = ShipNameFilter.Apply(Ships, "rif");
        var upper = ShipNameFilter.Apply(Ships, "RIF");

        Assert.Equal(["Rifter", "Rifter Fleet Issue"], lower.Select(s => s.Name));
        Assert.Equal(lower, upper);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("   ")]
    public void EmptyText_ShowsAll(string? text)
    {
        Assert.Equal(Ships, ShipNameFilter.Apply(Ships, text));
    }

    [Fact]
    public void MatchesInsideName()
    {
        Assert.Equal(["Thrasher"], ShipNameFilter.Apply(Ships, "ash").Select(s => s.Name));
    }

    [Fact]
    public void NoMatch_GivesEmptyList()
    {
        Assert.Empty(ShipNameFilter.Apply(Ships, "zzz"));
    }
}

public sealed class ShipLossesAddressTests
{
    [Fact]
    public void Build_PutsPilotAndShipIdsInAddress()
    {
        Assert.Equal(
            "https://zkillboard.com/character/2112345678/ship/587/losses/",
            ShipLossesAddress.Build(2112345678, 587));
    }
}

public sealed class ShipPickerOpenRuleTests
{
    [Fact]
    public void Open_DisabledWithoutSelection_EnabledWithSelection()
    {
        Assert.False(ShipPickerOpenRule.IsOpenEnabled(null));
        Assert.True(ShipPickerOpenRule.IsOpenEnabled(new SdeShip(587, "Rifter")));
    }

    [Fact]
    public void ViewModel_OpenFollowsSelection_AndFilterClearsHiddenSelection()
    {
        var rifter = new SdeShip(587, "Rifter");
        var model = new ShipPickerViewModel(42, [new SdeShip(1, "Caracal"), rifter]);

        Assert.False(model.IsOpenEnabled);
        Assert.Null(model.BuildLossesAddress());

        model.SelectedShip = rifter;

        Assert.True(model.IsOpenEnabled);
        Assert.Equal("https://zkillboard.com/character/42/ship/587/losses/", model.BuildLossesAddress());

        model.FilterText = "cara";

        Assert.False(model.IsOpenEnabled);
        Assert.Single(model.VisibleShips);

        model.FilterText = "zzz";

        Assert.Equal(System.Windows.Visibility.Visible, model.NoMatchesVisibility);
    }
}

public sealed class ShipLossesButtonRuleTests
{
    [Theory]
    [InlineData(null, true, false)]
    [InlineData(42L, false, false)]
    [InlineData(null, false, false)]
    [InlineData(42L, true, true)]
    public void Enabled_OnlyForResolvedPilotWithClassification(long? characterId, bool loaded, bool expected)
    {
        Assert.Equal(expected, ShipLossesButtonRule.IsEnabled(characterId, loaded));
    }
}
