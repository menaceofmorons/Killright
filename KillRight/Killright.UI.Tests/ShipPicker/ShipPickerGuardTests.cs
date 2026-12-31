using Killright.Shared.Sde;
using Killright.UI.ShipPicker;
using Xunit;

namespace Killright.UI.Tests.ShipPicker;

public sealed class ShipPickerGuardTests
{
    [Fact]
    public void Apply_NullShips_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ShipNameFilter.Apply(null!, "a"));
    }

    [Fact]
    public void ViewModel_NullShips_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ShipPickerViewModel(1, null!));
    }
}
