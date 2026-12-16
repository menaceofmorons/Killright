using System.ComponentModel;
using Killright.Shared.Sde;
using Killright.UI.ShipPicker;
using Killright.UI.ViewModels;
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

    [Fact]
    public void SetField_ChangedValue_AssignsAndRaisesOnce()
    {
        var raised = new List<string?>();
        PropertyChangedEventHandler handler = (_, e) => raised.Add(e.PropertyName);
        var field = 1;

        var changed = PropertyChangeNotifier.SetField(this, handler, ref field, 2, "Value");

        Assert.True(changed);
        Assert.Equal(2, field);
        Assert.Equal(["Value"], raised);
    }

    [Fact]
    public void SetField_SameValue_DoesNotRaise()
    {
        var raised = 0;
        PropertyChangedEventHandler handler = (_, _) => raised++;
        var field = 1;

        var changed = PropertyChangeNotifier.SetField(this, handler, ref field, 1, "Value");

        Assert.False(changed);
        Assert.Equal(0, raised);
    }
}
