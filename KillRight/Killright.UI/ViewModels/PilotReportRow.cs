using Killright.UI.Resources;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using Killright.Core.Style;
using Killright.UI.Analysis;

namespace Killright.UI.ViewModels;

public enum RowBackgroundKind
{
    None,
    NewPilot,
    Highlight
}

public class PilotReportRow : INotifyPropertyChanged
{
    public long? CharacterId { get; set; }
    public string InputName { get; set; } = string.Empty;
    public IReadOnlyList<PilotRelationship> GroupRelationships { get; set; } = Array.Empty<PilotRelationship>();
    public string Pilot { get; set; } = string.Empty;
    public bool EngineAnalysisFailed { get; set; }
    public bool DataRetrievalFailed { get; set; }
    public string Verify { get; set; } = string.Empty;
    public string Threat { get; set; } = string.Empty;
    public string SecurityStatus { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public long? CorporationId { get; set; }
    public string Corporation { get; set; } = string.Empty;
    public string CorporationPlain { get; set; } = string.Empty;
    public long? AllianceId { get; set; }
    public string Alliance { get; set; } = string.Empty;
    public string AlliancePlain { get; set; } = string.Empty;
    public long? FactionId { get; set; }
    public string FactionWarfare { get; set; } = string.Empty;
    public string Style { get; set; } = string.Empty;
    public string GeneralStyle { get; set; } = string.Empty;
    public string RecentStyle { get; set; } = string.Empty;
    public StyleClassification GeneralStyleClassification { get; set; } = StyleClassification.Unknown;
    public StyleClassification RecentStyleClassification { get; set; } = StyleClassification.Unknown;
    public string? StyleTooltip => PilotGridTooltips.Style(GeneralStyle, RecentStyle);
    public string Week { get; set; } = string.Empty;
    public string Kills { get; set; } = string.Empty;
    public string Solos { get; set; } = string.Empty;
    public string LastKill { get; set; } = string.Empty;
    public string InfoWeekKills { get; set; } = string.Empty;
    public string InfoWeekSolos { get; set; } = string.Empty;
    public string InfoWeekLosses { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string? StatsFailureSource { get; set; }
    public int ThreatSortKey { get; set; }
    public double SecuritySortKey { get; set; }
    public long WeekSortKey { get; set; }
    public double LastKillSortKey { get; set; }

    private Brush? _highlightBrush;
    public Brush? HighlightBrush
    {
        get => _highlightBrush;
        set
        {
            SetField(ref _highlightBrush, value, nameof(HasHighlight));
            OnPropertyChanged(nameof(RowBackgroundKind));
        }
    }

    public bool HasHighlight => _highlightBrush is not null;

    private bool _isNewPilot;
    public bool IsNewPilot
    {
        get => _isNewPilot;
        set => SetField(ref _isNewPilot, value, nameof(RowBackgroundKind));
    }

    private bool _isHighlightShowing;
    public bool IsHighlightShowing
    {
        get => _isHighlightShowing;
        set => SetField(ref _isHighlightShowing, value, nameof(RowBackgroundKind));
    }

    public RowBackgroundKind RowBackgroundKind => _highlightBrush is not null
        ? RowBackgroundKind.Highlight
        : _isNewPilot && !_isHighlightShowing
            ? RowBackgroundKind.NewPilot
            : RowBackgroundKind.None;

    private string _relationshipStrengthDisplay = UiText.PlaceholderDash;
    public string RelationshipStrengthDisplay
    {
        get => _relationshipStrengthDisplay;
        set => SetField(ref _relationshipStrengthDisplay, value);
    }

    private string? _relationshipConfidenceBand;
    public string? RelationshipConfidenceBand
    {
        get => _relationshipConfidenceBand;
        set
        {
            if (_relationshipConfidenceBand == value)
                return;

            _relationshipConfidenceBand = value;
            OnPropertyChanged(nameof(RelationshipConfidenceBand));
            OnPropertyChanged(nameof(RelationshipGlyphVisibility));
            OnPropertyChanged(nameof(RelationshipStrengthMargin));
        }
    }

    public Visibility RelationshipGlyphVisibility => RelationshipCellAlignment.GlyphVisibility(_relationshipConfidenceBand);

    public Thickness RelationshipStrengthMargin => RelationshipCellAlignment.StrengthMargin(_relationshipConfidenceBand);

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private void SetField<T>(ref T field, T value, string? alsoNotify = null, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        if (alsoNotify is not null)
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(alsoNotify));
    }
}