use std::fs;
use std::path::Path;

use serde::Deserialize;

use crate::group_analysis::group_detection_configuration::{
    validate_group_detection_configuration, GroupDetectionConfiguration,
};
use crate::shared::recent_window_configuration::{
    validate_recent_window_configuration, RecentWindowConfiguration,
};
use crate::shared::style_configuration::{validate_style_configuration, StyleConfiguration};
use crate::shared::timing_recorder::TimingConfiguration;
use crate::threat_analysis::threat_configuration_loader::validate_threat_configuration;
use crate::threat_analysis::threat_configuration_models::ThreatConfiguration;

#[derive(Debug, Clone, Deserialize)]
struct SettingsFile {
    #[serde(rename = "recentWindowDays")]
    recent_window_days: i64,
    threat: ThreatConfiguration,
    #[serde(rename = "groupDetection")]
    group_detection: GroupDetectionConfiguration,
    style: StyleConfiguration,
    #[serde(default)]
    timing: TimingConfiguration,
}

pub struct EngineSettings {
    pub recent_window: RecentWindowConfiguration,
    pub threat: ThreatConfiguration,
    pub group_detection: GroupDetectionConfiguration,
    pub style: StyleConfiguration,
    pub timing: TimingConfiguration,
}

pub fn load_engine_settings_from_path(path: &Path) -> Result<EngineSettings, String> {
    let text = fs::read_to_string(path)
        .map_err(|error| format!("failed to read {}: {}", path.display(), error))?;

    let text = text.trim_start_matches('\u{feff}');

    let parsed = serde_json::from_str::<SettingsFile>(text)
        .map_err(|error| format!("failed to parse {}: {}", path.display(), error))?;

    let recent_window = RecentWindowConfiguration {
        recent_window_days: parsed.recent_window_days,
    };

    validate_recent_window_configuration(&recent_window).map_err(|error| {
        format!(
            "recent window configuration validation failed for {}: {}",
            path.display(),
            error
        )
    })?;

    validate_threat_configuration(&parsed.threat).map_err(|error| {
        format!(
            "threat configuration validation failed for {}: {}",
            path.display(),
            error
        )
    })?;

    validate_group_detection_configuration(&parsed.group_detection).map_err(|error| {
        format!(
            "group detection configuration validation failed for {}: {}",
            path.display(),
            error
        )
    })?;

    validate_style_configuration(&parsed.style).map_err(|error| {
        format!(
            "style configuration validation failed for {}: {}",
            path.display(),
            error
        )
    })?;

    Ok(EngineSettings {
        recent_window,
        threat: parsed.threat,
        group_detection: parsed.group_detection,
        style: parsed.style,
        timing: parsed.timing,
    })
}

#[cfg(test)]
mod tests {
    use super::*;

    fn unique_suffix() -> u128 {
        std::time::SystemTime::now()
            .duration_since(std::time::UNIX_EPOCH)
            .unwrap()
            .as_nanos()
    }

    fn valid_settings_json() -> &'static str {
        r#"{
            "recentWindowDays": 14,
            "backupRotationCount": 5,
            "threat": {
                "version": "2.0",
                "lastUpdated": "2026-09-24",
                "componentWeights": {
                    "historicalCapability": {"maximumScore": 40},
                    "survivability": {"maximumScore": 25},
                    "lossQuality": {"maximumScore": 20},
                    "recentActivity": {"maximumScore": 10},
                    "securityStatus": {"maximumScore": 5}
                },
                "historicalCapability": {
                    "killVolumeBands": [{"maximumKills": 0, "score": 0}],
                    "soloKillBands": [{"maximumSoloKills": 0, "score": 0}],
                    "soloRatio": {"minimumRatio": 60.0, "score": 2},
                    "styleModifiers": [{"style": "Solo", "score": 4}]
                },
                "survivability": {
                    "ratios": [{"maximumRatio": 1.0, "score": 8}],
                    "noLossBands": [{"minimumKills": 1, "score": 10}]
                },
                "lossQuality": {
                    "styles": [{"style": "Solo", "bands": [{"minimumSoloLossRatio": 0.0, "score": 18}]}],
                    "defaultStyle": {"bands": [{"minimumSoloLossRatio": 0.0, "score": 16}]},
                    "noLossesWithKillsScore": 15
                },
                "recentActivity": {"points": [{"dailyRate": 0.0, "score": 0.0}, {"dailyRate": 1.0, "score": 10.0}]},
                "securityStatus": {"bands": [{"belowSecurityStatus": 0.0, "score": 1}]},
                "gating": {"mediumCap": 40, "killLossCap1": 40, "highCap": 60, "mediumRatioMaximum": 0.5, "highRatioBelow": 1.0, "floor": 1}
            },
            "groupDetection": {
                "minimumSharedEvents": 2,
                "strengthStep": 10,
                "gangSizeWeights": [{"maximumGangSize": 3, "weight": 1.0}],
                "sampleFactor": {"minimum": 0.5, "maximum": 1.0, "saturatesAtCountedSharedKills": 10},
                "splitBonus": 20,
                "chainDiscount": 0.75,
                "chainStrengthMaximum": 75,
                "intermediaryBonus": {"perAdditional": 10, "maximum": 30}
            },
            "style": {"blobMinimumAverageAttackers": 5, "fleetMinimumAverageAttackers": 11, "podderMinimumSharePercent": 35, "podderMinimumKillCount": 5, "recentSoloSharePercent": 60, "recentVictimKillLossRatio": 0.2, "recentVictimSoloLossRatio": 0.7}
        }"#
    }

    #[test]
    fn load_engine_settings_from_path_parses_all_sections() {
        let path =
            std::env::temp_dir().join(format!("killright-settings-{}.json", unique_suffix()));
        fs::write(&path, valid_settings_json()).unwrap();

        let settings = load_engine_settings_from_path(&path).unwrap();

        fs::remove_file(&path).unwrap();
        assert_eq!(settings.recent_window.recent_window_days, 14);
        assert_eq!(
            settings
                .threat
                .component_weights
                .historical_capability
                .maximum_score,
            40
        );
        assert_eq!(settings.group_detection.minimum_shared_events, 2);
        assert_eq!(settings.style.blob_minimum_average_attackers, 5.0);
    }

    #[test]
    fn load_engine_settings_from_path_defaults_timing_to_disabled_when_section_absent() {
        let path = std::env::temp_dir().join(format!(
            "killright-settings-no-timing-{}.json",
            unique_suffix()
        ));
        fs::write(&path, valid_settings_json()).unwrap();

        let settings = load_engine_settings_from_path(&path).unwrap();

        fs::remove_file(&path).unwrap();
        assert!(!settings.timing.enabled);
    }

    #[test]
    fn load_engine_settings_from_path_reads_timing_enabled() {
        let path = std::env::temp_dir().join(format!(
            "killright-settings-timing-{}.json",
            unique_suffix()
        ));
        let json = valid_settings_json().replacen(
            "\"backupRotationCount\": 5,",
            "\"backupRotationCount\": 5, \"timing\": {\"enabled\": true},",
            1,
        );
        fs::write(&path, json).unwrap();

        let settings = load_engine_settings_from_path(&path).unwrap();

        fs::remove_file(&path).unwrap();
        assert!(settings.timing.enabled);
    }

    #[test]
    fn load_engine_settings_from_path_ignores_unknown_top_level_keys() {
        let path = std::env::temp_dir().join(format!(
            "killright-settings-unknown-{}.json",
            unique_suffix()
        ));
        let json = valid_settings_json().replacen(
            "\"backupRotationCount\": 5,",
            "\"backupRotationCount\": 5, \"someFutureKey\": {\"nested\": true},",
            1,
        );
        fs::write(&path, json).unwrap();

        let result = load_engine_settings_from_path(&path);

        fs::remove_file(&path).unwrap();
        assert!(result.is_ok());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_invalid_recent_window() {
        let path = std::env::temp_dir().join(format!(
            "killright-settings-invalid-window-{}.json",
            unique_suffix()
        ));
        let json =
            valid_settings_json().replace("\"recentWindowDays\": 14,", "\"recentWindowDays\": 0,");
        fs::write(&path, json).unwrap();

        let result = load_engine_settings_from_path(&path);

        fs::remove_file(&path).unwrap();
        assert!(result.is_err());
    }

    fn load_with_replacement(label: &str, from: &str, to: &str) -> Result<EngineSettings, String> {
        let path = std::env::temp_dir().join(format!(
            "killright-settings-{}-{}.json",
            label,
            unique_suffix()
        ));
        let json = valid_settings_json().replace(from, to);
        assert_ne!(json, valid_settings_json());
        fs::write(&path, json).unwrap();

        let result = load_engine_settings_from_path(&path);

        fs::remove_file(&path).unwrap();
        result
    }

    #[test]
    fn load_engine_settings_from_path_reads_chain_strength_maximum() {
        let settings = load_with_replacement(
            "chain-maximum",
            "\"chainStrengthMaximum\": 75",
            "\"chainStrengthMaximum\": 30",
        )
        .unwrap();

        assert_eq!(settings.group_detection.chain_strength_maximum, 30.0);
    }

    #[test]
    fn load_engine_settings_from_path_rejects_missing_chain_strength_maximum() {
        assert!(
            load_with_replacement("no-chain-maximum", "\"chainStrengthMaximum\": 75,", "").is_err()
        );
    }

    #[test]
    fn load_engine_settings_from_path_rejects_gang_weight_outside_zero_one() {
        assert!(load_with_replacement("weight", "\"weight\": 1.0", "\"weight\": 1.5").is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_non_positive_saturation() {
        assert!(load_with_replacement(
            "saturation",
            "\"saturatesAtCountedSharedKills\": 10",
            "\"saturatesAtCountedSharedKills\": 0"
        )
        .is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_sample_factor_out_of_order() {
        assert!(load_with_replacement(
            "sample-order",
            "\"minimum\": 0.5, \"maximum\": 1.0",
            "\"minimum\": 0.9, \"maximum\": 0.6"
        )
        .is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_chain_discount_outside_zero_one() {
        assert!(load_with_replacement(
            "discount",
            "\"chainDiscount\": 0.75",
            "\"chainDiscount\": 1.5"
        )
        .is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_chain_strength_maximum_outside_zero_to_hundred() {
        for (label, value) in [("above", "150"), ("negative", "-1")] {
            assert!(
                load_with_replacement(
                    label,
                    "\"chainStrengthMaximum\": 75",
                    &format!("\"chainStrengthMaximum\": {value}")
                )
                .is_err(),
                "{label}"
            );
        }
    }

    #[test]
    fn load_engine_settings_from_path_rejects_non_positive_strength_step() {
        assert!(
            load_with_replacement("step", "\"strengthStep\": 10", "\"strengthStep\": 0").is_err()
        );
    }

    #[test]
    fn load_engine_settings_from_path_reads_gating() {
        let path = std::env::temp_dir().join(format!(
            "killright-settings-gating-{}.json",
            unique_suffix()
        ));
        fs::write(&path, valid_settings_json()).unwrap();

        let settings = load_engine_settings_from_path(&path).unwrap();

        fs::remove_file(&path).unwrap();
        assert_eq!(settings.threat.gating.medium_cap, 40);
        assert_eq!(settings.threat.gating.kill_loss_cap_1, 40);
        assert_eq!(settings.threat.gating.high_cap, 60);
        assert_eq!(settings.threat.gating.medium_ratio_maximum, 0.5);
        assert_eq!(settings.threat.gating.high_ratio_below, 1.0);
        assert_eq!(settings.threat.gating.floor, 1);
    }

    #[test]
    fn load_engine_settings_from_path_rejects_cap_out_of_range() {
        assert!(
            load_with_replacement("cap-high", "\"mediumCap\": 40", "\"mediumCap\": 101").is_err()
        );
        assert!(load_with_replacement("cap-low", "\"highCap\": 60", "\"highCap\": 0").is_err());
        assert!(load_with_replacement("floor-low", "\"floor\": 1", "\"floor\": 0").is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_caps_out_of_order() {
        assert!(load_with_replacement(
            "caps-order",
            "\"killLossCap1\": 40, \"highCap\": 60",
            "\"killLossCap1\": 60, \"highCap\": 40"
        )
        .is_err());
    }

    #[test]
    fn load_engine_settings_from_path_keeps_medium_cap_and_kill_loss_cap_1_separate() {
        let settings = load_with_replacement(
            "separate-caps",
            "\"mediumCap\": 40, \"killLossCap1\": 40",
            "\"mediumCap\": 30, \"killLossCap1\": 45",
        )
        .unwrap();

        assert_eq!(settings.threat.gating.medium_cap, 30);
        assert_eq!(settings.threat.gating.kill_loss_cap_1, 45);
    }

    #[test]
    fn load_engine_settings_from_path_rejects_missing_kill_loss_cap_1() {
        assert!(load_with_replacement("no-cap-1", "\"killLossCap1\": 40, ", "").is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_floor_above_kill_loss_cap_1() {
        assert!(load_with_replacement(
            "floor-above-cap-1",
            "\"killLossCap1\": 40, \"highCap\": 60, \"mediumRatioMaximum\": 0.5, \"highRatioBelow\": 1.0, \"floor\": 1",
            "\"killLossCap1\": 40, \"highCap\": 60, \"mediumRatioMaximum\": 0.5, \"highRatioBelow\": 1.0, \"floor\": 41"
        )
        .is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_band_scores_above_a_component_maximum() {
        assert!(load_with_replacement(
            "kill-volume-score",
            "\"killVolumeBands\": [{\"maximumKills\": 0, \"score\": 0}]",
            "\"killVolumeBands\": [{\"maximumKills\": 0, \"score\": 41}]"
        )
        .is_err());
        assert!(load_with_replacement(
            "survivability-score",
            "\"ratios\": [{\"maximumRatio\": 1.0, \"score\": 8}]",
            "\"ratios\": [{\"maximumRatio\": 1.0, \"score\": 26}]"
        )
        .is_err());
        assert!(load_with_replacement(
            "loss-quality-score",
            "\"noLossesWithKillsScore\": 15",
            "\"noLossesWithKillsScore\": 21"
        )
        .is_err());
        assert!(load_with_replacement(
            "security-score",
            "\"belowSecurityStatus\": 0.0, \"score\": 1",
            "\"belowSecurityStatus\": 0.0, \"score\": 6"
        )
        .is_err());
        assert!(load_with_replacement(
            "activity-score",
            "{\"dailyRate\": 1.0, \"score\": 10.0}",
            "{\"dailyRate\": 1.0, \"score\": 11.0}"
        )
        .is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_component_maxima_that_do_not_total_the_score_maximum()
    {
        let error = load_with_replacement(
            "weights-total",
            "\"historicalCapability\": {\"maximumScore\": 40}",
            "\"historicalCapability\": {\"maximumScore\": 39}",
        )
        .err()
        .unwrap();

        assert!(error.contains("must total 100"), "{error}");
    }

    #[test]
    fn load_engine_settings_from_path_reads_recent_solo_share() {
        let settings = load_with_replacement(
            "solo-share",
            "\"recentSoloSharePercent\": 60",
            "\"recentSoloSharePercent\": 75",
        )
        .unwrap();

        assert_eq!(settings.style.recent_solo_share_percent, 75.0);
    }

    #[test]
    fn load_engine_settings_from_path_rejects_missing_or_invalid_recent_solo_share() {
        assert!(
            load_with_replacement("no-solo-share", ", \"recentSoloSharePercent\": 60", "").is_err()
        );
        assert!(load_with_replacement(
            "zero-solo-share",
            "\"recentSoloSharePercent\": 60",
            "\"recentSoloSharePercent\": 0"
        )
        .is_err());
        assert!(load_with_replacement(
            "huge-solo-share",
            "\"recentSoloSharePercent\": 60",
            "\"recentSoloSharePercent\": 101"
        )
        .is_err());
    }

    #[test]
    fn load_engine_settings_from_path_reads_recent_victim_ratios() {
        let settings = load_with_replacement(
            "victim-ratios",
            "\"recentVictimKillLossRatio\": 0.2, \"recentVictimSoloLossRatio\": 0.7",
            "\"recentVictimKillLossRatio\": 1.5, \"recentVictimSoloLossRatio\": 0.4",
        )
        .unwrap();

        assert_eq!(settings.style.recent_victim_kill_loss_ratio, 1.5);
        assert_eq!(settings.style.recent_victim_solo_loss_ratio, 0.4);
    }

    #[test]
    fn load_engine_settings_from_path_rejects_missing_or_invalid_recent_victim_ratios() {
        for (label, from, to, key) in [
            (
                "no-victim-kill-loss",
                ", \"recentVictimKillLossRatio\": 0.2",
                "",
                "recentVictimKillLossRatio",
            ),
            (
                "negative-victim-kill-loss",
                "\"recentVictimKillLossRatio\": 0.2",
                "\"recentVictimKillLossRatio\": -0.1",
                "recentVictimKillLossRatio",
            ),
            (
                "text-victim-kill-loss",
                "\"recentVictimKillLossRatio\": 0.2",
                "\"recentVictimKillLossRatio\": \"low\"",
                "invalid type",
            ),
            (
                "no-victim-solo-loss",
                ", \"recentVictimSoloLossRatio\": 0.7",
                "",
                "recentVictimSoloLossRatio",
            ),
            (
                "negative-victim-solo-loss",
                "\"recentVictimSoloLossRatio\": 0.7",
                "\"recentVictimSoloLossRatio\": -0.1",
                "recentVictimSoloLossRatio",
            ),
            (
                "huge-victim-solo-loss",
                "\"recentVictimSoloLossRatio\": 0.7",
                "\"recentVictimSoloLossRatio\": 1.1",
                "recentVictimSoloLossRatio",
            ),
        ] {
            let error = load_with_replacement(label, from, to).err().unwrap();

            assert!(error.contains(key), "{label}: {error}");
        }
    }

    #[test]
    fn load_engine_settings_from_path_rejects_recent_window_below_one() {
        for days in ["0", "-3"] {
            assert!(load_with_replacement(
                "window",
                "\"recentWindowDays\": 14,",
                &format!("\"recentWindowDays\": {days},")
            )
            .is_err());
        }
    }

    #[test]
    fn load_engine_settings_from_path_rejects_ratio_thresholds_out_of_order() {
        assert!(load_with_replacement(
            "ratio-order",
            "\"highRatioBelow\": 1.0",
            "\"highRatioBelow\": 0.4"
        )
        .is_err());
        assert!(load_with_replacement(
            "ratio-equal",
            "\"highRatioBelow\": 1.0",
            "\"highRatioBelow\": 0.5"
        )
        .is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_missing_gating() {
        let from = ",\n                \"gating\": {\"mediumCap\": 40, \"killLossCap1\": 40, \"highCap\": 60, \"mediumRatioMaximum\": 0.5, \"highRatioBelow\": 1.0, \"floor\": 1}";
        let json = valid_settings_json().replace("\r\n", "\n");
        assert!(json.contains(from));
        let path = std::env::temp_dir().join(format!(
            "killright-settings-no-gating-{}.json",
            unique_suffix()
        ));
        fs::write(&path, json.replace(from, "")).unwrap();

        let result = load_engine_settings_from_path(&path);

        fs::remove_file(&path).unwrap();
        assert!(result.is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_old_security_band_field() {
        assert!(
            load_with_replacement("old-band", "belowSecurityStatus", "minimumSecurityStatus")
                .is_err()
        );
    }

    #[test]
    fn load_engine_settings_from_path_rejects_component_weights_not_totalling_100() {
        assert!(load_with_replacement(
            "weights",
            "\"securityStatus\": {\"maximumScore\": 5}",
            "\"securityStatus\": {\"maximumScore\": 6}"
        )
        .is_err());
    }

    #[test]
    fn load_engine_settings_from_path_rejects_invalid_style_boundaries() {
        assert!(load_with_replacement(
            "invalid-style",
            "\"blobMinimumAverageAttackers\": 5,",
            "\"blobMinimumAverageAttackers\": 11,"
        )
        .is_err());
    }
}
