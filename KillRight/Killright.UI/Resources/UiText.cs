using System.Globalization;
using Killright.Shared;

namespace Killright.UI.Resources;

public static class UiText
{
    public static string StartupFailureTitle => Strings.Get("Startup.Failure.Title");
    public static string StartupFailureSettingsUnreadable => Strings.Get("Startup.Failure.SettingsUnreadable");
    public static string StartupFailureSettingsInvalid => Strings.Get("Startup.Failure.SettingsInvalid");
    public static string StartupFailureEngineSettings => Strings.Get("Startup.Failure.EngineSettings");

    public static string FormatStartupFailure(string reason) =>
        string.Format(CultureInfo.CurrentCulture, Strings.Get("Startup.Failure.Text"), reason);

    public static string UiStateCorrupt => Strings.Get("Message.UiStateCorrupt");
    public static string WindowTitleMain => Strings.Get("Window.Title.Main");
    public static string GridColumnHeaderThreat => Strings.Get("Grid.ColumnHeader.Threat");
    public static string GridColumnHeaderPilot => Strings.Get("Grid.ColumnHeader.Pilot");
    public static string GridColumnHeaderRelationship => Strings.Get("Grid.ColumnHeader.Relationship");
    public static string GridColumnHeaderStyle => Strings.Get("Grid.ColumnHeader.Style");
    public static string GridColumnHeaderSec => Strings.Get("Grid.ColumnHeader.Sec");
    public static string GridColumnHeaderWeek => Strings.Get("Grid.ColumnHeader.Week");
    public static string GridColumnHeaderCorporation => Strings.Get("Grid.ColumnHeader.Corporation");
    public static string GridColumnHeaderAlliance => Strings.Get("Grid.ColumnHeader.Alliance");
    public static string GridColumnHeaderFactionWarfare => Strings.Get("Grid.ColumnHeader.FactionWarfare");
    public static string GridColumnHeaderLastKill => Strings.Get("Grid.ColumnHeader.LastKill");
    public static string GridColumnHeaderNotes => Strings.Get("Grid.ColumnHeader.Notes");
    public static string GridColumnHeaderGroup => Strings.Get("Grid.ColumnHeader.Group");
    public static string GridContextMenuHide => Strings.Get("Grid.ContextMenu.Hide");
    public static string GridColumnTitleShortThreat => Strings.Get("Grid.ColumnTitle.Short.Threat");
    public static string GridColumnTitleShortPilot => Strings.Get("Grid.ColumnTitle.Short.Pilot");
    public static string GridColumnTitleShortRelationship => Strings.Get("Grid.ColumnTitle.Short.Relationship");
    public static string GridColumnTitleShortStyle => Strings.Get("Grid.ColumnTitle.Short.Style");
    public static string GridColumnTitleShortSec => Strings.Get("Grid.ColumnTitle.Short.Sec");
    public static string GridColumnTitleShortWeek => Strings.Get("Grid.ColumnTitle.Short.Week");
    public static string GridColumnTitleShortGroup => Strings.Get("Grid.ColumnTitle.Short.Group");
    public static string GridColumnTitleShortCorporation => Strings.Get("Grid.ColumnTitle.Short.Corporation");
    public static string GridColumnTitleShortAlliance => Strings.Get("Grid.ColumnTitle.Short.Alliance");
    public static string GridColumnTitleShortFactionWarfare => Strings.Get("Grid.ColumnTitle.Short.FactionWarfare");
    public static string GridColumnTitleShortLastKill => Strings.Get("Grid.ColumnTitle.Short.LastKill");
    public static string GridColumnTitleShortNotes => Strings.Get("Grid.ColumnTitle.Short.Notes");
    public static string GridContextMenuShortTitle => Strings.Get("Grid.ContextMenu.ShortTitle");
    public static string GridContextMenuFullTitle => Strings.Get("Grid.ContextMenu.FullTitle");
    public static string GridFilterMenuIgnore => Strings.Get("Grid.Filter.Menu.Ignore");
    public static string GridFilterMenuFilterTo => Strings.Get("Grid.Filter.Menu.FilterTo");
    public static string GridFilterMenuGeneral => Strings.Get("Grid.Filter.Menu.General");
    public static string GridFilterMenuRecent => Strings.Get("Grid.Filter.Menu.Recent");

    public static string ColumnsLabelThreat => Strings.Get("Columns.Label.Threat");
    public static string ColumnsLabelPilot => Strings.Get("Columns.Label.Pilot");
    public static string ColumnsLabelRelationship => Strings.Get("Columns.Label.Relationship");
    public static string ColumnsLabelStyle => Strings.Get("Columns.Label.Style");
    public static string ColumnsLabelSec => Strings.Get("Columns.Label.Sec");
    public static string ColumnsLabelWeek => Strings.Get("Columns.Label.Week");
    public static string ColumnsLabelGroup => Strings.Get("Columns.Label.Group");
    public static string ColumnsLabelCorporation => Strings.Get("Columns.Label.Corporation");
    public static string ColumnsLabelAlliance => Strings.Get("Columns.Label.Alliance");
    public static string ColumnsLabelFactionWarfare => Strings.Get("Columns.Label.FactionWarfare");
    public static string ColumnsLabelLastKill => Strings.Get("Columns.Label.LastKill");
    public static string ColumnsLabelNotes => Strings.Get("Columns.Label.Notes");

    public static string WindowTitleMenu => Strings.Get("Window.Title.Menu");
    public static string MenuButtonOk => Strings.Get("Menu.Button.Ok");
    public static string MenuButtonCancel => Strings.Get("Menu.Button.Cancel");
    public static string MenuTabConfig => Strings.Get("Menu.Tab.Config");
    public static string MenuConfigAlwaysOnTop => Strings.Get("Menu.Config.AlwaysOnTop");
    public static string MenuConfigSkipBackupOnClose => Strings.Get("Menu.Config.SkipBackupOnClose");
    public static string MenuConfigCheckForUpdates => Strings.Get("Menu.Config.CheckForUpdates");
    public static string MenuConfigDefaultSectionTitle => Strings.Get("Menu.Config.DefaultSectionTitle");
    public static string MenuConfigSave => Strings.Get("Menu.Config.Save");
    public static string MenuConfigResetMine => Strings.Get("Menu.Config.ResetMine");
    public static string MenuConfigResetSystem => Strings.Get("Menu.Config.ResetSystem");
    public static string MenuAppearanceTheme => Strings.Get("Menu.Appearance.Theme");
    public static string MenuAppearanceThemeLight => Strings.Get("Menu.Appearance.ThemeLight");
    public static string MenuAppearanceThemeDark => Strings.Get("Menu.Appearance.ThemeDark");
    public static string MenuAppearanceThemeFollowWindows => Strings.Get("Menu.Appearance.ThemeFollowWindows");
    public static string MenuAppearanceGridFontSize => Strings.Get("Menu.Appearance.GridFontSize");
    public static string MenuAppearanceBackgroundOpacity => Strings.Get("Menu.Appearance.BackgroundOpacity");
    public static string MenuAppearanceFontSizeLarge => Strings.Get("Menu.Appearance.FontSizeLarge");
    public static string MenuAppearanceFontSizeMedium => Strings.Get("Menu.Appearance.FontSizeMedium");
    public static string MenuAppearanceFontSizeSmall => Strings.Get("Menu.Appearance.FontSizeSmall");
    public static string MenuAppearanceFontSizeTiny => Strings.Get("Menu.Appearance.FontSizeTiny");
    public static string MenuAppearanceHighlightColours => Strings.Get("Menu.Appearance.HighlightColours");
    public static string MenuAppearanceHighlightPilot => Strings.Get("Menu.Appearance.HighlightPilot");
    public static string MenuAppearanceHighlightRelated => Strings.Get("Menu.Appearance.HighlightRelated");
    public static string MenuAppearanceHighlightNewPilot => Strings.Get("Menu.Appearance.HighlightNewPilot");
    public static string MenuAppearanceHighlightNewPilotDefault => Strings.Get("Menu.Appearance.HighlightNewPilotDefault");
    public static string MenuTabColumns => Strings.Get("Menu.Tab.Columns");
    public static string MenuColumnsShort => Strings.Get("Menu.Columns.Short");
    public static string MenuColumnsAllShort => Strings.Get("Menu.Columns.AllShort");
    public static string MenuColumnsAllFull => Strings.Get("Menu.Columns.AllFull");
    public static string MenuTabIgnoreList => Strings.Get("Menu.Tab.IgnoreList");
    public static string MenuIgnoreListSectionTitle => Strings.Get("Menu.IgnoreList.SectionTitle");
    public static string MenuIgnoreListColumnName => Strings.Get("Menu.IgnoreList.ColumnName");
    public static string MenuIgnoreListColumnType => Strings.Get("Menu.IgnoreList.ColumnType");
    public static string MenuIgnoreListRemoveButton => Strings.Get("Menu.IgnoreList.RemoveButton");
    public static string MenuIgnoreListTypePilot => Strings.Get("Menu.IgnoreList.TypePilot");
    public static string MenuIgnoreListTypeCorp => Strings.Get("Menu.IgnoreList.TypeCorp");
    public static string MenuIgnoreListTypeAlliance => Strings.Get("Menu.IgnoreList.TypeAlliance");
    public static string MenuIgnoreListAddButton => Strings.Get("Menu.IgnoreList.AddButton");
    public static string MenuIgnoreListListFromGridTitle => Strings.Get("Menu.IgnoreList.ListFromGridTitle");
    public static string MenuIgnoreListGridColumnPilot => Strings.Get("Menu.IgnoreList.GridColumnPilot");
    public static string MenuIgnoreListGridColumnCorp => Strings.Get("Menu.IgnoreList.GridColumnCorp");
    public static string MenuIgnoreListGridColumnAlliance => Strings.Get("Menu.IgnoreList.GridColumnAlliance");
    public static string MenuWarningCaption => Strings.Get("Menu.Warning.Caption");
    public static string MenuWarningSkipBackupOnClose => Strings.Get("Menu.Warning.SkipBackupOnClose");
    public static string MenuWarningDeveloperTabReveal => Strings.Get("Menu.Warning.DeveloperTabReveal");

    public static string FormatEsiUnresolved(string name, string type) =>
        string.Format(CultureInfo.CurrentCulture, Strings.Get("Menu.IgnoreList.Message.EsiUnresolved"), name, type);

    public static string FormatAlreadyListed(string resolvedName) =>
        string.Format(CultureInfo.CurrentCulture, Strings.Get("Menu.IgnoreList.Message.AlreadyListed"), resolvedName);

    public static string WindowTitleShortcuts => Strings.Get("Window.Title.Shortcuts");
    public static string ShortcutsButtonClose => Strings.Get("Shortcuts.Button.Close");
    public static string ShortcutsTabShortcuts => Strings.Get("Shortcuts.Tab.Shortcuts");
    public static string ShortcutsKeyOpenMenu => Strings.Get("Shortcuts.Key.OpenMenu");
    public static string ShortcutsActionOpenMenu => Strings.Get("Shortcuts.Action.OpenMenu");
    public static string ShortcutsKeyQuit => Strings.Get("Shortcuts.Key.Quit");
    public static string ShortcutsActionQuit => Strings.Get("Shortcuts.Action.Quit");
    public static string ShortcutsKeyMoveWindow => Strings.Get("Shortcuts.Key.MoveWindow");
    public static string ShortcutsActionMoveWindow => Strings.Get("Shortcuts.Action.MoveWindow");
    public static string ShortcutsKeyMinimizeWindow => Strings.Get("Shortcuts.Key.MinimizeWindow");
    public static string ShortcutsActionMinimizeWindow => Strings.Get("Shortcuts.Action.MinimizeWindow");
    public static string ShortcutsKeyClearFilters => Strings.Get("Shortcuts.Key.ClearFilters");
    public static string ShortcutsActionClearFilters => Strings.Get("Shortcuts.Action.ClearFilters");
    public static string ShortcutsKeyPilotFilter => Strings.Get("Shortcuts.Key.PilotFilter");
    public static string ShortcutsActionPilotFilter => Strings.Get("Shortcuts.Action.PilotFilter");
    public static string ShortcutsKeyPilotHold => Strings.Get("Shortcuts.Key.PilotHold");
    public static string ShortcutsActionPilotHold => Strings.Get("Shortcuts.Action.PilotHold");
    public static string ShortcutsTabStyle => Strings.Get("Shortcuts.Tab.Style");
    public static string ShortcutsStyleCodeBlob => Strings.Get("Shortcuts.StyleCode.Blob");
    public static string ShortcutsStyleCodeFleet => Strings.Get("Shortcuts.StyleCode.Fleet");
    public static string ShortcutsStyleCodeGang => Strings.Get("Shortcuts.StyleCode.Gang");
    public static string ShortcutsStyleCodeInactive => Strings.Get("Shortcuts.StyleCode.Inactive");
    public static string ShortcutsStyleWordInactive => Strings.Get("Shortcuts.StyleWord.Inactive");
    public static string ShortcutsStyleCodeSolo => Strings.Get("Shortcuts.StyleCode.Solo");
    public static string ShortcutsStyleWordSolo => Strings.Get("Shortcuts.StyleWord.Solo");
    public static string ShortcutsStyleCodeVictim => Strings.Get("Shortcuts.StyleCode.Victim");
    public static string ShortcutsStyleWordVictim => Strings.Get("Shortcuts.StyleWord.Victim");
    public static string ShortcutsSuffixHeading => Strings.Get("Shortcuts.Suffix.Heading");
    public static string ShortcutsSuffixBeginnerCode => Strings.Get("Shortcuts.Suffix.BeginnerCode");
    public static string ShortcutsSuffixBeginnerDescription => Strings.Get("Shortcuts.Suffix.BeginnerDescription");
    public static string ShortcutsSuffixPodderCode => Strings.Get("Shortcuts.Suffix.PodderCode");
    public static string ShortcutsSuffixPodderDescription => Strings.Get("Shortcuts.Suffix.PodderDescription");
    public static string ShortcutsTabThreat => Strings.Get("Shortcuts.Tab.Threat");
    public static string ShortcutsTabRelationship => Strings.Get("Shortcuts.Tab.Relationship");
    public static string ShortcutsTabGroup => Strings.Get("Shortcuts.Tab.Group");
    public static string ShortcutsTabAbout => Strings.Get("Shortcuts.Tab.About");
    public static string ShortcutsGroupWindow => Strings.Get("Shortcuts.Group.Window");
    public static string ShortcutsGroupFilters => Strings.Get("Shortcuts.Group.Filters");
    public static string ShortcutsGroupGeneral => Strings.Get("Shortcuts.Group.General");
    public static string ShortcutsNumberFormat => Strings.Get("Shortcuts.NumberFormat");
    public static string ShortcutsStyleSizeGang => Strings.Get("Shortcuts.StyleSize.Gang");
    public static string ShortcutsStyleSizeBlob => Strings.Get("Shortcuts.StyleSize.Blob");
    public static string ShortcutsStyleSizeFleet => Strings.Get("Shortcuts.StyleSize.Fleet");
    public static string ShortcutsThreatIntro => Strings.Get("Shortcuts.Threat.Intro");
    public static string ShortcutsThreatNone => Strings.Get("Shortcuts.Threat.None");
    public static string ShortcutsThreatLow => Strings.Get("Shortcuts.Threat.Low");
    public static string ShortcutsThreatMedium => Strings.Get("Shortcuts.Threat.Medium");
    public static string ShortcutsThreatHigh => Strings.Get("Shortcuts.Threat.High");
    public static string ShortcutsThreatVeryHigh => Strings.Get("Shortcuts.Threat.VeryHigh");
    public static string ShortcutsThreatExtreme => Strings.Get("Shortcuts.Threat.Extreme");
    public static string ShortcutsRelationshipShown => Strings.Get("Shortcuts.Relationship.Shown");
    public static string ShortcutsRelationshipNumber => Strings.Get("Shortcuts.Relationship.Number");
    public static string ShortcutsRelationshipNumberCode => Strings.Get("Shortcuts.Relationship.NumberCode");
    public static string ShortcutsRelationshipIntro => Strings.Get("Shortcuts.Relationship.Intro");
    public static string ShortcutsRelationshipLow => Strings.Get("Shortcuts.Relationship.Low");
    public static string ShortcutsRelationshipMedium => Strings.Get("Shortcuts.Relationship.Medium");
    public static string ShortcutsRelationshipHigh => Strings.Get("Shortcuts.Relationship.High");
    public static string ShortcutsGroupIntro => Strings.Get("Shortcuts.Group.Intro");
    public static string ShortcutsGroupDirect => Strings.Get("Shortcuts.Group.Direct");
    public static string ShortcutsGroupChain => Strings.Get("Shortcuts.Group.Chain");
    public static string ShortcutsAboutVersion => Strings.Get("Shortcuts.About.Version");
    public static string ShortcutsAboutGuideLink => Strings.Get("Shortcuts.About.GuideLink");
    public static string ShortcutsAboutGuideNote => Strings.Get("Shortcuts.About.GuideNote");

    public static string ThreatBandNone => Strings.Get("ThreatBand.None");
    public static string ThreatBandLow => Strings.Get("ThreatBand.1");
    public static string ThreatBandMedium => Strings.Get("ThreatBand.2");
    public static string ThreatBandHigh => Strings.Get("ThreatBand.3");
    public static string ThreatBandVeryHigh => Strings.Get("ThreatBand.4");
    public static string ThreatBandExtreme => Strings.Get("ThreatBand.5");
    public static string ThreatBandUnk => Strings.Get("ThreatBand.Unk");

    public static string RelationshipBandLow => Strings.Get("RelationshipBand.1");
    public static string RelationshipBandMedium => Strings.Get("RelationshipBand.2");
    public static string RelationshipBandHigh => Strings.Get("RelationshipBand.3");

    public static string GetThreatBandDisplay(string? bandName) =>
        string.IsNullOrWhiteSpace(bandName) ? ThreatBandUnk : Strings.Get($"ThreatBand.{bandName}", bandName);

    public static string InfoSheetLabelFaction => Strings.Get("InfoSheet.Label.Faction");
    public static string InfoSheetLabelBirthday => Strings.Get("InfoSheet.Label.Birthday");
    public static string InfoSheetLabelThreat => Strings.Get("InfoSheet.Label.Threat");
    public static string InfoSheetLabelSec => Strings.Get("InfoSheet.Label.Sec");
    public static string InfoSheetLabelGeneral => Strings.Get("InfoSheet.Label.General");
    public static string InfoSheetLabelRecent => Strings.Get("InfoSheet.Label.Recent");
    public static string InfoSheetLabelLastActivityTitle => Strings.Get("InfoSheet.Label.LastActivityTitle");
    public static string InfoSheetLabelDateTime => Strings.Get("InfoSheet.Label.DateTime");
    public static string InfoSheetLabelKillLoss => Strings.Get("InfoSheet.Label.KillLoss");
    public static string InfoSheetLabelSystem => Strings.Get("InfoSheet.Label.System");
    public static string InfoSheetLabelShip => Strings.Get("InfoSheet.Label.Ship");
    public static string InfoSheetLabelWeapon => Strings.Get("InfoSheet.Label.Weapon");
    public static string InfoSheetLabelVictim => Strings.Get("InfoSheet.Label.Victim");
    public static string InfoSheetLabelAttackers => Strings.Get("InfoSheet.Label.Attackers");
    public static string InfoSheetLabelNotes => Strings.Get("InfoSheet.Label.Notes");
    public static string InfoSheetLoading => Strings.Get("InfoSheet.Loading");
    public static string InfoSheetSourceBirthday => Strings.Get("InfoSheet.Source.Birthday");
    public static string InfoSheetTableWeek => Strings.Get("InfoSheet.Table.Week");
    public static string InfoSheetTableTotal => Strings.Get("InfoSheet.Table.Total");
    public static string InfoSheetTableKills => Strings.Get("InfoSheet.Table.Kills");
    public static string InfoSheetTableSolos => Strings.Get("InfoSheet.Table.Solos");
    public static string InfoSheetTableLosses => Strings.Get("InfoSheet.Table.Losses");
    public static string InfoSheetSourceLastActivity => Strings.Get("InfoSheet.Source.LastActivity");

    public static string FormatStatsTitle(string pilotName) =>
        string.Format(CultureInfo.CurrentCulture, Strings.Get("InfoSheet.StatsTitleFormat"), pilotName);

    public static string FormatErrorLoading(string source) =>
        string.Format(CultureInfo.CurrentCulture, Strings.Get("InfoSheet.ErrorLoadingFormat"), source);

    public static string InfoSheetButtonShipLosses => Strings.Get("InfoSheet.Button.ShipLosses");
    public static string WindowTitleShipPicker => Strings.Get("Window.Title.ShipPicker");
    public static string ShipPickerFilterHint => Strings.Get("ShipPicker.FilterHint");
    public static string ShipPickerNoMatches => Strings.Get("ShipPicker.NoMatches");
    public static string ShipPickerButtonOpen => Strings.Get("ShipPicker.Button.Open");

    public static string WindowTitleSdeFirstRunLoad => Strings.Get("Window.Title.SdeFirstRunLoad");
    public static string SdeButtonRetry => Strings.Get("Sde.Button.Retry");
    public static string SdeStageCheckingManifest => Strings.Get("Sde.Stage.CheckingManifest");
    public static string SdeStageDownloading => Strings.Get("Sde.Stage.Downloading");
    public static string SdeStageImporting => Strings.Get("Sde.Stage.Importing");
    public static string SdeLoadFailedTitle => Strings.Get("Sde.LoadFailedTitle");
    public static string SdeFailureManifest => Strings.Get("Sde.Failure.Manifest");
    public static string SdeFailureDownload => Strings.Get("Sde.Failure.Download");
    public static string SdeFailureUnexpected => Strings.Get("Sde.Failure.Unexpected");

    public static string WindowTitleUpdateNotice => Strings.Get("Window.Title.UpdateNotice");
    public static string UpdateNoticeLink => Strings.Get("Update.Notice.Link");
    public static string UpdateNoticeNotesLabel => Strings.Get("Update.Notice.NotesLabel");
    public static string UpdateNoticeButtonClose => Strings.Get("Update.Notice.Button.Close");
    public static string UpdateNoticeButtonSkip => Strings.Get("Update.Notice.Button.Skip");

    public static string FormatUpdateNoticeHeading(string version) =>
        string.Format(CultureInfo.CurrentCulture, Strings.Get("Update.Notice.Heading"), version);

    public static string PlaceholderDash => Strings.Get("Placeholder.Dash");
    public static string PlaceholderUnk => Strings.Get("Placeholder.Unk");
    public static string PlaceholderUnkLower => Strings.Get("Placeholder.UnkLower");
    public static string PlaceholderUnknownGlyph => Strings.Get("Placeholder.UnknownGlyph");

    public static string GridLastKillOver => Strings.Get("Grid.LastKill.Over");
    public static string GridFilterIgnorePrefix => Strings.Get("Grid.Filter.IgnorePrefix");
    public static string GridFilterFilterPrefix => Strings.Get("Grid.Filter.FilterPrefix");

    public static string FormatLastKillHours(int hours) =>
        string.Format(CultureInfo.InvariantCulture, Strings.Get("Grid.LastKill.HoursFormat"), hours);

    public static string FormatLastKillDays(int days) =>
        string.Format(CultureInfo.InvariantCulture, Strings.Get("Grid.LastKill.DaysFormat"), days);

    public static string NotesCallEsi => Strings.Get("Notes.Call.Esi");
    public static string NotesCallStatistics => Strings.Get("Notes.Call.Statistics");
    public static string NotesCallRecent => Strings.Get("Notes.Call.Recent");
    public static string NotesCallEngine => Strings.Get("Notes.Call.Engine");
    public static string NotesSeparator => Strings.Get("Notes.Separator");

    public static string? FactionShortCode(long? factionId)
    {
        if (factionId is not { } id)
            return null;

        var key = $"Faction.Code.{id}";
        var code = Strings.Get(key, string.Empty);

        return code.Length == 0 ? null : code;
    }
    public static string DeveloperControlMinus30 => Strings.Get("Developer.Control.Minus30");
    public static string DeveloperControlMinus7 => Strings.Get("Developer.Control.Minus7");
    public static string DeveloperControlMinus1 => Strings.Get("Developer.Control.Minus1");
    public static string DeveloperControlClockReset => Strings.Get("Developer.Control.ClockReset");
    public static string DeveloperControlPlus1 => Strings.Get("Developer.Control.Plus1");
    public static string DeveloperControlPlus7 => Strings.Get("Developer.Control.Plus7");
    public static string DeveloperControlPlus30 => Strings.Get("Developer.Control.Plus30");
    public static string DeveloperControlRefresh => Strings.Get("Developer.Control.Refresh");
    public static string DeveloperControlRemoveExpired => Strings.Get("Developer.Control.RemoveExpired");
    public static string DeveloperControlCopySummary => Strings.Get("Developer.Control.CopySummary");
    public static string DeveloperControlClearIdentity => Strings.Get("Developer.Control.ClearIdentity");
    public static string DeveloperControlClearActivity => Strings.Get("Developer.Control.ClearActivity");
    public static string DeveloperControlClearKillmail => Strings.Get("Developer.Control.ClearKillmail");
    public static string DeveloperControlClearStatistics => Strings.Get("Developer.Control.ClearStatistics");
    public static string DeveloperControlClearAll => Strings.Get("Developer.Control.ClearAll");
    public static string DeveloperControlTabIdentityCache => Strings.Get("Developer.Control.TabIdentityCache");
    public static string DeveloperControlTabActivityCache => Strings.Get("Developer.Control.TabActivityCache");
    public static string DeveloperControlTabRecentKillmails => Strings.Get("Developer.Control.TabRecentKillmails");
    public static string DeveloperControlTabDiagnostics => Strings.Get("Developer.Control.TabDiagnostics");
    public static string DeveloperControlTabDiagnosticsQueries => Strings.Get("Developer.Control.TabDiagnosticsQueries");
    public static string DeveloperControlTabGroupDetection => Strings.Get("Developer.Control.TabGroupDetection");
    public static string DeveloperControlTabThreatBreakdown => Strings.Get("Developer.Control.TabThreatBreakdown");
    public static string DeveloperControlQueryLabel => Strings.Get("Developer.Control.QueryLabel");
    public static string DeveloperControlRunQuery => Strings.Get("Developer.Control.RunQuery");
    public static string DeveloperControlCopyResults => Strings.Get("Developer.Control.CopyResults");
    public static string DeveloperControlScannedIdsLabel => Strings.Get("Developer.Control.ScannedIdsLabel");
    public static string DeveloperControlRunGroupDetection => Strings.Get("Developer.Control.RunGroupDetection");
    public static string DeveloperControlDirectRelationships => Strings.Get("Developer.Control.DirectRelationships");
    public static string DeveloperControlChains => Strings.Get("Developer.Control.Chains");
    public static string DeveloperControlIntermediaryHubs => Strings.Get("Developer.Control.IntermediaryHubs");
    public static string DeveloperControlCharacterIdLabel => Strings.Get("Developer.Control.CharacterIdLabel");
    public static string DeveloperControlRunThreat => Strings.Get("Developer.Control.RunThreat");
    public static string DeveloperMessageDialogTitle => Strings.Get("Developer.Message.DialogTitle");
    public static string DeveloperMessageEnterScannedIds => Strings.Get("Developer.Message.EnterScannedIds");
    public static string DeveloperMessageEnterCharacterId => Strings.Get("Developer.Message.EnterCharacterId");
    public static string DeveloperMessageConfirmClearIdentity => Strings.Get("Developer.Message.ConfirmClearIdentity");
    public static string DeveloperMessageConfirmClearActivity => Strings.Get("Developer.Message.ConfirmClearActivity");
    public static string DeveloperMessageConfirmClearKillmail => Strings.Get("Developer.Message.ConfirmClearKillmail");
    public static string DeveloperMessageConfirmClearStatistics => Strings.Get("Developer.Message.ConfirmClearStatistics");
    public static string DeveloperMessageConfirmClearAllLocked => Strings.Get("Developer.Message.ConfirmClearAllLocked");
    public static string DeveloperMessageConfirmClearAll => Strings.Get("Developer.Message.ConfirmClearAll");
    public static string DeveloperMessageFailed => Strings.Get("Developer.Message.Failed");
    public static string DeveloperMessageActionRemoveExpired => Strings.Get("Developer.Message.ActionRemoveExpired");
    public static string DeveloperMessageActionGroupDetection => Strings.Get("Developer.Message.ActionGroupDetection");
    public static string DeveloperMessageActionThreat => Strings.Get("Developer.Message.ActionThreat");
    public static string DeveloperMessageActionRefresh => Strings.Get("Developer.Message.ActionRefresh");
    public static string DeveloperMessageActionClock => Strings.Get("Developer.Message.ActionClock");
    public static string DeveloperMessageActionClear => Strings.Get("Developer.Message.ActionClear");
    public static string DeveloperMessageActionCopy => Strings.Get("Developer.Message.ActionCopy");
    public static string DeveloperMessageActionQuery => Strings.Get("Developer.Message.ActionQuery");
    public static string MessageAppTitle => Strings.Get("Message.AppTitle");
    public static string MessageDatabaseRefused => Strings.Get("Message.DatabaseRefused");
    public static string MessageDatabaseTitle => Strings.Get("Message.DatabaseRefused.Title");
    public static string MessageSchemaNewer => Strings.Get("Message.Schema.Newer");
    public static string MessageSchemaNoMigrationPath => Strings.Get("Message.Schema.NoMigrationPath");
    public static string MessageSchemaTitle => Strings.Get("Message.Schema.Title");
    public static string MessageUnexpectedErrorTitle => Strings.Get("Message.UnexpectedError.Title");
    public static string MenuTabDeveloper => Strings.Get("Menu.Tab.Developer");
    public static string MenuColumnsDragGlyph => Strings.Get("Menu.Columns.DragGlyph");
    public static string MenuAppearancePercent => Strings.Get("Menu.Appearance.PercentFormat");
    public static string MenuIgnoreListTypeCorporation => Strings.Get("Menu.IgnoreList.TypeCorporation");
    public static string HighlightColourBlue => Strings.Get("Highlight.Colour.Blue");
    public static string HighlightColourGreen => Strings.Get("Highlight.Colour.Green");
    public static string HighlightColourPurple => Strings.Get("Highlight.Colour.Purple");
    public static string HighlightColourOrange => Strings.Get("Highlight.Colour.Orange");
    public static string HighlightColourPink => Strings.Get("Highlight.Colour.Pink");
    public static string HighlightColourYellow => Strings.Get("Highlight.Colour.Yellow");
    public static string HighlightColourTeal => Strings.Get("Highlight.Colour.Teal");
    public static string HighlightColourGray => Strings.Get("Highlight.Colour.Gray");
    public static string HighlightDefaultGlyph => Strings.Get("Highlight.DefaultGlyph");
    public static string PlaceholderEmDash => Strings.Get("Placeholder.EmDash");
    public static string LastActivityKill => Strings.Get("LastActivity.Kill");
    public static string LastActivityLoss => Strings.Get("LastActivity.Loss");
    public static string GridSlashPair => Strings.Get("Grid.Format.SlashPair");
    public static string GridSpacedSlashPair => Strings.Get("Grid.Format.SpacedSlashPair");
    public static string GridNameWithGroupCount => Strings.Get("Grid.Format.NameWithGroupCount");
    public static string GridCodeWithCount => Strings.Get("Grid.Format.CodeWithCount");
    public static string InfoSheetSourceSeparator => Strings.Get("InfoSheet.SourceSeparator");
    public static string DeveloperQueryPilotRefreshStatus => Strings.Get("Developer.Query.PilotRefreshStatus");
    public static string DeveloperQueryLatestKillmailPerPilot => Strings.Get("Developer.Query.LatestKillmailPerPilot");
    public static string DeveloperQueryKillmailCountPerPilot => Strings.Get("Developer.Query.KillmailCountPerPilot");
    public static string DeveloperQueryDuplicateKillmailCheck => Strings.Get("Developer.Query.DuplicateKillmailCheck");
    public static string DeveloperQueryExpiredKillmailCheck => Strings.Get("Developer.Query.ExpiredKillmailCheck");
    public static string DeveloperQueryRecentKillmailRows => Strings.Get("Developer.Query.RecentKillmailRows");
    public static string DeveloperQueryShipUsageCheck => Strings.Get("Developer.Query.ShipUsageCheck");
    public static string DeveloperQueryAttackerWeaponTypeCheck => Strings.Get("Developer.Query.AttackerWeaponTypeCheck");
    public static string DeveloperQueryZKillStatisticsCacheRows => Strings.Get("Developer.Query.ZKillStatisticsCacheRows");
    public static string DeveloperQueryZKillStatisticsCacheCount => Strings.Get("Developer.Query.ZKillStatisticsCacheCount");
    public static string DeveloperQueryExpiredZKillStatisticsCacheRows => Strings.Get("Developer.Query.ExpiredZKillStatisticsCacheRows");
    public static string DeveloperQueryActivityCacheRows => Strings.Get("Developer.Query.ActivityCacheRows");
    public static string DeveloperQueryIdentityCacheRows => Strings.Get("Developer.Query.IdentityCacheRows");
    public static string DeveloperQueryGroupDetectionPairsBySharedKillCount => Strings.Get("Developer.Query.GroupDetectionPairsBySharedKillCount");
    public static string DeveloperQueryGroupDetectionAfterSplitCandidatePairs => Strings.Get("Developer.Query.GroupDetectionAfterSplitCandidatePairs");
    public static string DeveloperQueryGroupDetectionGatedOutPairsCurrentSameCorpAlliance => Strings.Get("Developer.Query.GroupDetectionGatedOutPairsCurrentSameCorpAlliance");
    public static string DeveloperQueryGroupDetectionUnscannedHubCandidates => Strings.Get("Developer.Query.GroupDetectionUnscannedHubCandidates");
    public static string DeveloperQueryGroupDetectionPairsWithMultipleIntermediaryCandidates => Strings.Get("Developer.Query.GroupDetectionPairsWithMultipleIntermediaryCandidates");
    public static string DeveloperQueryGroupDetectionTopHubCandidates => Strings.Get("Developer.Query.GroupDetectionTopHubCandidates");
    public static string DeveloperValueNone => Strings.Get("Developer.Value.None");
    public static string DeveloperClockFormat => Strings.Get("Developer.ClockFormat");
    public static string DeveloperSummaryFormat => Strings.Get("Developer.SummaryFormat");
    public static string DeveloperDiagnosticSummaryFormat => Strings.Get("Developer.DiagnosticSummaryFormat");
    public static string DeveloperQueryResultTitle => Strings.Get("Developer.QueryResult.Title");
    public static string DeveloperQueryResultNoRows => Strings.Get("Developer.QueryResult.NoRows");
    public static string DeveloperGroupTimingFormat => Strings.Get("Developer.GroupTimingFormat");
    public static string DeveloperDiagnosticComponent => Strings.Get("Developer.Diagnostic.Component");
    public static string DeveloperDiagnosticValue => Strings.Get("Developer.Diagnostic.Value");
    public static string DeveloperDiagnosticFailure => Strings.Get("Developer.Diagnostic.Failure");
    public static string DeveloperDiagnosticHistoricalCapability => Strings.Get("Developer.Diagnostic.HistoricalCapability");
    public static string DeveloperDiagnosticSurvivability => Strings.Get("Developer.Diagnostic.Survivability");
    public static string DeveloperDiagnosticLossQuality => Strings.Get("Developer.Diagnostic.LossQuality");
    public static string DeveloperDiagnosticRecentActivityModifier => Strings.Get("Developer.Diagnostic.RecentActivityModifier");
    public static string DeveloperDiagnosticSecurityModifier => Strings.Get("Developer.Diagnostic.SecurityModifier");
    public static string DeveloperDiagnosticScore => Strings.Get("Developer.Diagnostic.Score");
    public static string DeveloperDiagnosticCoverageStartPresent => Strings.Get("Developer.Diagnostic.CoverageStartPresent");
    public static string DeveloperDiagnosticObservedDays => Strings.Get("Developer.Diagnostic.ObservedDays");
    public static string DeveloperDiagnosticCountedKills => Strings.Get("Developer.Diagnostic.CountedKills");
    public static string DeveloperDiagnosticDailyRate => Strings.Get("Developer.Diagnostic.DailyRate");
    public static string DeveloperDiagnosticGateRule => Strings.Get("Developer.Diagnostic.GateRule");
    public static string DeveloperDiagnosticGateCap => Strings.Get("Developer.Diagnostic.GateCap");
    public static string DeveloperDiagnosticFloorApplied => Strings.Get("Developer.Diagnostic.FloorApplied");
    public static string DeveloperDiagnosticPilotA => Strings.Get("Developer.Diagnostic.PilotA");
    public static string DeveloperDiagnosticPilotB => Strings.Get("Developer.Diagnostic.PilotB");
    public static string DeveloperDiagnosticQualifies => Strings.Get("Developer.Diagnostic.Qualifies");
    public static string DeveloperDiagnosticGatedByCurrentMembership => Strings.Get("Developer.Diagnostic.GatedByCurrentMembership");
    public static string DeveloperDiagnosticAfterSplitBranch => Strings.Get("Developer.Diagnostic.AfterSplitBranch");
    public static string DeveloperDiagnosticCountedSharedKills => Strings.Get("Developer.Diagnostic.CountedSharedKills");
    public static string DeveloperDiagnosticSplitBonusApplied => Strings.Get("Developer.Diagnostic.SplitBonusApplied");
    public static string DeveloperDiagnosticGangQuality => Strings.Get("Developer.Diagnostic.GangQuality");
    public static string DeveloperDiagnosticSampleFactor => Strings.Get("Developer.Diagnostic.SampleFactor");
    public static string DeveloperDiagnosticStrength => Strings.Get("Developer.Diagnostic.Strength");
    public static string DeveloperDiagnosticConfidence => Strings.Get("Developer.Diagnostic.Confidence");
    public static string DeveloperDiagnosticLastCountedKillTimeUtc => Strings.Get("Developer.Diagnostic.LastCountedKillTimeUtc");
    public static string DeveloperDiagnosticContributingKillmails => Strings.Get("Developer.Diagnostic.ContributingKillmails");
    public static string DeveloperDiagnosticPilotC => Strings.Get("Developer.Diagnostic.PilotC");
    public static string DeveloperDiagnosticIntermediaryPilot => Strings.Get("Developer.Diagnostic.IntermediaryPilot");
    public static string DeveloperDiagnosticIntermediaryInScan => Strings.Get("Developer.Diagnostic.IntermediaryInScan");
    public static string DeveloperDiagnosticLinkAbCountedSharedKills => Strings.Get("Developer.Diagnostic.LinkAbCountedSharedKills");
    public static string DeveloperDiagnosticLinkAbStrength => Strings.Get("Developer.Diagnostic.LinkAbStrength");
    public static string DeveloperDiagnosticLinkAbConfidence => Strings.Get("Developer.Diagnostic.LinkAbConfidence");
    public static string DeveloperDiagnosticLinkCbCountedSharedKills => Strings.Get("Developer.Diagnostic.LinkCbCountedSharedKills");
    public static string DeveloperDiagnosticLinkCbStrength => Strings.Get("Developer.Diagnostic.LinkCbStrength");
    public static string DeveloperDiagnosticLinkCbConfidence => Strings.Get("Developer.Diagnostic.LinkCbConfidence");
    public static string DeveloperDiagnosticChainAgeDays => Strings.Get("Developer.Diagnostic.ChainAgeDays");
    public static string DeveloperDiagnosticChainStrengthForThisIntermediary => Strings.Get("Developer.Diagnostic.ChainStrengthForThisIntermediary");
    public static string DeveloperDiagnosticIsStrongestIntermediaryForPair => Strings.Get("Developer.Diagnostic.IsStrongestIntermediaryForPair");
    public static string DeveloperDiagnosticPairDistinctIntermediaryCount => Strings.Get("Developer.Diagnostic.PairDistinctIntermediaryCount");
    public static string DeveloperDiagnosticPairIntermediaryBonus => Strings.Get("Developer.Diagnostic.PairIntermediaryBonus");
    public static string DeveloperDiagnosticPairChainConfidence => Strings.Get("Developer.Diagnostic.PairChainConfidence");
    public static string DeveloperDiagnosticScannedPilotsLinkedCount => Strings.Get("Developer.Diagnostic.ScannedPilotsLinkedCount");
    public static string DeveloperDiagnosticNoResponse => Strings.Get("Developer.Diagnostic.NoResponse");
    public static string DeveloperDiagnosticSame => Strings.Get("Developer.Diagnostic.Same");
    public static string DeveloperDiagnosticNotSame => Strings.Get("Developer.Diagnostic.NotSame");
    public static string DeveloperDiagnosticKillmailFormat => Strings.Get("Developer.Diagnostic.KillmailFormat");
    public static string DeveloperDiagnosticKillmailSeparator => Strings.Get("Developer.Diagnostic.KillmailSeparator");

    public static string FormatSchemaNewer(int storedVersion, int currentVersion) =>
        string.Format(CultureInfo.CurrentCulture, MessageSchemaNewer, storedVersion, currentVersion);

    public static string FormatSchemaNoMigrationPath(int storedVersion, int currentVersion) =>
        string.Format(CultureInfo.CurrentCulture, MessageSchemaNoMigrationPath, storedVersion, currentVersion);

    public static string FormatPercent(int percent) =>
        string.Format(CultureInfo.CurrentCulture, MenuAppearancePercent, percent);

    public static string EntityTypeName(IgnoreEntryType type) => type switch
    {
        IgnoreEntryType.Pilot => MenuIgnoreListTypePilot,
        IgnoreEntryType.Corporation => MenuIgnoreListTypeCorporation,
        IgnoreEntryType.Alliance => MenuIgnoreListTypeAlliance,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    public static string FormatSlashPair(string first, string second) =>
        string.Format(CultureInfo.CurrentCulture, GridSlashPair, first, second);

    public static string FormatSpacedSlashPair(string first, string second) =>
        string.Format(CultureInfo.CurrentCulture, GridSpacedSlashPair, first, second);

    public static string FormatNameWithGroupCount(string name, int count) =>
        string.Format(CultureInfo.CurrentCulture, GridNameWithGroupCount, name, count);

    public static string FormatCodeWithCount(string code, int count) =>
        string.Format(CultureInfo.CurrentCulture, GridCodeWithCount, code, count);

    public static string FormatGroupDetectionTiming(long directMilliseconds, long chainMilliseconds) =>
        string.Format(CultureInfo.CurrentCulture, DeveloperGroupTimingFormat, directMilliseconds, chainMilliseconds);

    public static string FormatDiagnosticKillmail(long killmailId, string killTimeUtc, bool isSame, long attackerCount) =>
        string.Format(
            CultureInfo.CurrentCulture,
            DeveloperDiagnosticKillmailFormat,
            killmailId,
            killTimeUtc,
            isSame ? DeveloperDiagnosticSame : DeveloperDiagnosticNotSame,
            attackerCount);
}
