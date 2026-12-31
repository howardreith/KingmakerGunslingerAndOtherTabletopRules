#!/usr/bin/env python3
"""Dispatch repository validation from authoritative Info.json version metadata."""
from __future__ import annotations

import argparse
import json
import subprocess
import sys
from pathlib import Path

VALIDATORS = {
    "0.0.29": "validate_sprint29.py",
    "0.0.30": "validate_sprint30.py",
    "0.0.31": "validate_sprint31.py",
    "0.0.32": "validate_sprint32.py",
    "0.0.33": "validate_sprint33.py",
    "0.0.34": "validate_sprint34.py",
    "0.0.35": "validate_sprint35.py",
    "0.0.36": "validate_sprint36.py",
    "0.0.37": "validate_sprint37.py",
    "0.0.38": "validate_sprint38.py",
    "0.0.39": "validate_sprint39.py",
    "0.0.40": "validate_sprint40.py",
    "0.0.41": "validate_sprint41.py",
    "0.0.42": "validate_sprint42.py",
    "0.0.43": "validate_sprint43.py",
    "0.0.44": "validate_sprint44.py",
    "0.0.45": "validate_sprint45.py",
    "0.0.46": "validate_sprint46.py",
    "0.0.47": "validate_sprint47.py",
    "0.0.50": "validate_sprint50.py",
    "0.0.51": "validate_sprint51.py",
    "0.0.52": "validate_sprint52.py",
    "0.0.53": "validate_sprint53.py",
    "0.0.54": "validate_sprint54.py",
    "0.0.55": "validate_sprint55.py",
    "0.0.56": "validate_sprint56.py",
    "0.0.57": "validate_sprint57.py",
    "0.0.58": "validate_sprint58.py",
    "0.0.59": "validate_sprint59.py",
    "0.0.60": "validate_sprint60.py",
    "0.0.61": "validate_playtest61.py",
    "0.0.62": "validate_playtest62.py",
    "0.0.63": "validate_playtest63.py",
    "0.0.64": "validate_playtest64.py",
    "0.0.65": "validate_playtest65.py",
    "0.0.66": "validate_playtest66.py",
    "0.0.67": "validate_playtest67.py",
    "0.0.68": "validate_playtest68.py",
    "0.0.69": "validate_playtest69.py",
    "0.0.70": "validate_playtest70.py",
    "0.0.71": "validate_playtest71.py",
    "0.0.72": "validate_compatibility72.py",
    "0.0.73": "validate_archetypes73.py",
    "0.0.74": "validate_paper74.py",
    "0.0.75": "validate_feature75.py",
    "0.0.76": "validate_acadamae76.py",
    "0.0.77": "validate_shield77.py",
    "0.0.78": "validate_summoning78.py",
    "0.0.79": "validate_spear79.py",
    "0.0.80": "validate_eastern80.py",
    "0.0.81": "validate_brown_fur81.py",
    "0.0.82": "validate_brown_fur82.py",
    "0.0.83": "validate_urban_barbarian83.py",
    "0.0.84": "validate_urban_barbarian84.py",
    "0.0.85": "validate_urban_barbarian85.py",
    "0.0.86": "validate_urban_barbarian86.py",
    "0.0.87": "validate_urban_barbarian87.py",
    "0.0.88": "validate_urban_barbarian88.py",
    "0.0.89": "validate_weapon_presentation89.py",
    "0.0.90": "validate_bodyguard90.py",
    "0.0.91": "validate_bodyguard91.py",
    "0.0.92": "validate_helpful92.py",
    "0.0.93": "validate_eastern_favored93.py",
    "0.0.94": "validate_in_harms_way94.py",
    "0.0.95": "validate_immediate_action95.py",
    "0.0.96": "validate_firearm_audio96.py",
    "0.0.97": "validate_compatibility_attribution97.py",
    "0.0.98": "validate_craft_magic_items98.py",
    "0.0.99": "validate_craft_magic_items99.py",
    "0.0.100": "validate_craft_magic_items100.py",
    "0.0.101": "validate_craft_magic_items101.py",
    "0.0.102": "validate_gunslinger_fixes102.py",
    "0.0.103": "validate_overhaul_summon_fatigue103.py",
    "0.0.104": "validate_summon_same_turn104.py",
    "0.0.105": "validate_player_presentation105.py",
    "0.0.106": "validate_fatigue_authority106.py",
    "0.0.107": "validate_icon_overhaul107.py",
    "0.0.108": "validate_icon_polish108.py",
    "0.0.109": "validate_martial_repair_notifications109.py",
    "0.0.110": "validate_protection_from_alignment110.py",
    "0.0.111": "validate_gunslinger_outfit_kitbash111.py",
    "0.0.112": "validate_ammunition_cmi_copy_notifications112.py",
    "0.0.113": "validate_save_load_hotfix113.py",
    "0.0.114": "validate_elemental_races114.py",
    "0.0.115": "validate_share_transmutation115.py",
    "0.0.116": "validate_midgame_firearms116.py",
    "0.0.117": "validate_elemental_traits117.py",
    "0.0.118": "validate_teleportation118.py",
    "0.0.119": "validate_teleportation119.py",
    "0.0.120": "validate_elemental_completion120.py",
    "0.0.121": "validate_unified_repair121.py",
    "0.0.122": "validate_teleportation122.py",
    "0.0.123": "validate_character_visibility123.py",
    "0.0.124": "validate_teleport_polish124.py",
    "0.0.125": "validate_settlement_button125.py",
    "0.0.126": "validate_word_of_recall_oracle126.py",
    "0.0.127": "validate_firearm_maintenance127.py",
    "0.0.128": "validate_firearm_postrelease128.py",
    "0.0.129": "validate_recall_smart_scroll129.py",
    "0.0.130": "validate_icon_overhaul130.py",
    "0.0.131": "validate_icon_overhaul131.py",
    "0.0.132": "validate_icon_overhaul132.py",
    "0.0.133": "validate_word_of_recall_favored_class133.py",
    "0.0.134": "validate_magic_circle134.py",
    "0.0.136": "validate_rapid_reload_gate136.py",
    "0.0.137": "validate_rapid_reload_combat_feat137.py",
    "0.0.138": "validate_better_vendors138.py",
    "0.0.139": "validate_expanded_summoning139.py",
    "0.0.140": "validate_favored_class140.py",
    "0.0.141": "validate_expanded_summoning_phase2a141.py",
    "0.0.142": "validate_data_content_traits142.py",
    "0.0.143": "validate_weapon_findability143.py",
    "0.0.144": "validate_weapon_findability144.py",
    "0.0.145": "validate_heirloom_nodachi_icon145.py",
    "0.0.146": "validate_expanded_summoning_checkpoint146.py",
    "0.0.147": "validate_expanded_summoning_sprint18147.py",
    "0.0.148": "validate_expanded_summoning_sprint19148.py",
    "0.0.149": "validate_expanded_summoning_sprint20149.py",
    "0.0.150": "validate_expanded_summoning_sprint21150.py",
    "0.0.151": "validate_expanded_summoning_sprint22151.py",
    "0.0.152": "validate_expanded_summoning_sprint23152.py",
    "0.0.153": "validate_expanded_summoning_sprint23152.py",
    "0.0.154": "validate_expanded_summoning_sprint23152.py",
    "0.0.155": "validate_expanded_summoning_sprint24154.py",
    "0.0.156": "validate_firearm_continuation_release156.py",
    "0.0.157": "validate_alternate_summoning_release157.py",
    "0.0.158": "validate_expanded_summoning_visual_refinement_release158.py",
    "0.0.159": "validate_expanded_summoning_sprint25158.py",
    "0.0.160": "validate_expanded_summoning_sprint26160.py",
    "0.0.161": "validate_expanded_summoning_sprint27161.py",
    "0.0.162": "validate_expanded_summoning_sprint28162.py",
    "0.0.163": "validate_expanded_summoning_sprint29163.py",
    "0.0.164": "validate_expanded_summoning_cleanup2_release164.py",
    "0.0.165": "validate_expanded_summoning_cleanup_followup_release165.py",
    "0.0.166": "validate_expanded_summoning_druid_giant_sizes_release166.py",
    "0.0.167": "validate_expanded_summoning_sprints3031.py",
    "0.0.168": "validate_expanded_summoning_sprints3031_followup_release168.py",
    "0.0.169": "validate_expanded_summoning_sprint32_release169.py",
    "0.0.170": "validate_satyr_lillend_repair_release170.py",
    "0.0.171": "validate_expanded_summoning_sprint33_release171.py",
    "0.0.172": "validate_expanded_summoning_sprint34_release172.py",
    "0.0.173": "validate_expanded_summoning_sprint35_release173.py",
    "0.0.174": "validate_expanded_summoning_sprint36_release174.py",
    "0.0.175": "validate_expanded_summoning_sprint37_release175.py",
    "0.0.176": "validate_expanded_summoning_sprint38_release176.py",
    "0.0.177": "validate_expanded_summoning_sprint39_release177.py",
    "0.0.178": "validate_expanded_summoning_sprint40_release178.py",
    "0.0.179": "validate_expanded_summoning_closeout_release179.py",
    "0.0.180": "validate_summon_playtest_release180.py",
    "0.0.181": "validate_cleric_alignment_release181.py",
    "0.0.182": "validate_summon_menu_order_release182.py",
    "0.0.183": "validate_gunslinger_playtest_release183.py",
    "0.0.184": "validate_hide_original_summon_elemental_release184.py",
    "0.0.185": "validate_regional_vendor_withdrawal_release185.py",
    "0.0.186": "validate_gunslinger_audit_repairs_release186.py",
    "0.0.187": "validate_umm_display_name_release187.py",
    "0.0.188": "validate_umm_minimum_release188.py",
    "0.0.189": "validate_elementals_launcher_release189.py",
    "0.0.190": "validate_missing_gunslinger_class_release190.py",
    "0.0.191": "validate_grit_ui_recipient_release191.py",
    "0.0.192": "validate_gunslinger_remediation_release192.py",
    "0.0.193": "validate_spear_bootstrap_tooltip_repair_release193.py",
    "0.0.194": "validate_bag_of_tricks_no_item_weight_release194.py",
    "0.0.195": "validate_gunslinger_sprint6_release195.py",
    "0.0.196": "validate_elemental_heritage_labels_release196.py",
    "0.0.197": "validate_elemental_persistence_coverage_release197.py",
    "0.0.198": "validate_gunslinger_sprint7_release198.py",
    "0.0.199": "validate_turn_undead_release199.py",
    "0.0.200": "validate_turn_undead_providers_release200.py",
    "0.0.201": "validate_tabletop_followup_s4_release201.py",
    "0.0.202": "validate_turn_undead_ui_release202.py",
    "0.0.203": "validate_tabletop_followup_s5_release203.py",
    "0.0.204": "validate_tabletop_closeout_release204.py",
    "0.0.205": "validate_dual_pistols_release205.py",
    "0.0.206": "validate_pistolero_repairs_release206.py",
    "0.0.207": "validate_magic_circle_scroll_release207.py",
    "0.0.208": "validate_moonlit_fork_placement_release208.py",
    "0.0.209": "validate_tenebrous_depths_campaign_stock_release209.py",
    "0.0.210": "validate_gun_chemist_release210.py",
    "0.0.213": "validate_gun_chemist_release213.py",
    "0.0.214": "validate_player_text_release214.py",
    "0.0.215": "validate_refusal_log_release215.py",
    "0.0.216": "validate_black_tentacles_release216.py",
    "0.0.217": "validate_heirloom_weapons_release217.py",
    "0.0.218": "validate_summon_portraits_release218.py",
    "0.0.219": "validate_toxicant_gun_chemist_release219.py",
    "0.0.220": "validate_firearm_followup_release220.py",
    "0.0.221": "validate_mounted_versions_release221.py",
    "0.0.222": "validate_localized_fighter_release222.py",
    "0.0.223": "validate_performance_release223.py",
    "0.0.212": "validate_gun_chemist_release212.py",
    "0.0.211": "validate_gun_chemist_release211.py",
}


def require_validator_source(validator: Path) -> None:
    # An empty Python file exits zero without validating anything. This
    # occurred in the 0.0.141 chain; reject it before launching the child.
    if not validator.read_text(encoding="utf-8").strip():
        raise RuntimeError(f"Repository validator is empty: {validator.name}")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    args = parser.parse_args()
    root = args.root.resolve()
    try:
        info_path = root / "Info.json"
        info = json.loads(info_path.read_text(encoding="utf-8"))
        version = info.get("Version")
        validator_name = VALIDATORS.get(version)
        if validator_name is None:
            raise RuntimeError(f"Unsupported repository version: {version!r}")
        validator = Path(__file__).resolve().parent / validator_name
        require_validator_source(validator)
        command = [sys.executable, str(validator)]
        if version in {"0.0.100", "0.0.101", "0.0.102", "0.0.103",
                "0.0.104", "0.0.105", "0.0.106", "0.0.107", "0.0.108",
                "0.0.109", "0.0.110", "0.0.111", "0.0.112", "0.0.113",
                "0.0.114", "0.0.115", "0.0.116", "0.0.117", "0.0.118", "0.0.119",
                "0.0.120", "0.0.121", "0.0.122", "0.0.123", "0.0.124", "0.0.126", "0.0.127", "0.0.128", "0.0.129", "0.0.130", "0.0.131", "0.0.132", "0.0.133", "0.0.134", "0.0.136", "0.0.137", "0.0.138", "0.0.139", "0.0.140", "0.0.141", "0.0.142", "0.0.143", "0.0.144", "0.0.145", "0.0.146", "0.0.147", "0.0.148", "0.0.149", "0.0.150", "0.0.151", "0.0.152", "0.0.153", "0.0.154", "0.0.155", "0.0.156", "0.0.157", "0.0.158", "0.0.159", "0.0.160", "0.0.161", "0.0.162", "0.0.163", "0.0.164", "0.0.165", "0.0.166", "0.0.167", "0.0.168", "0.0.169", "0.0.170", "0.0.171", "0.0.172", "0.0.173", "0.0.174", "0.0.175", "0.0.176", "0.0.177", "0.0.178"}:
            command.extend(["--root", str(root)])
        elif version in {"0.0.30", "0.0.31", "0.0.32", "0.0.33", "0.0.34", "0.0.35", "0.0.36", "0.0.37", "0.0.38", "0.0.39", "0.0.40", "0.0.41", "0.0.42", "0.0.43", "0.0.44", "0.0.45", "0.0.46", "0.0.47", "0.0.50", "0.0.51", "0.0.52", "0.0.53", "0.0.54", "0.0.55", "0.0.56", "0.0.57", "0.0.58", "0.0.59", "0.0.60", "0.0.61", "0.0.62", "0.0.63", "0.0.64", "0.0.65", "0.0.66", "0.0.67", "0.0.68", "0.0.69", "0.0.70", "0.0.71", "0.0.72", "0.0.73", "0.0.74", "0.0.75", "0.0.76", "0.0.77", "0.0.78", "0.0.79", "0.0.80", "0.0.81", "0.0.82", "0.0.83", "0.0.84", "0.0.85", "0.0.86", "0.0.87", "0.0.88", "0.0.89", "0.0.90", "0.0.91", "0.0.92", "0.0.93", "0.0.94", "0.0.95", "0.0.96", "0.0.97", "0.0.98", "0.0.99"}:
            command.extend(["--root", str(root)])
        elif root != Path(__file__).resolve().parents[1]:
            raise RuntimeError("Sprint 29 fixture-root dispatch is not supported by its historical CLI.")
        completed = subprocess.run(command, check=False)
        if completed.returncode:
            return completed.returncode
        print(f"Repository validation dispatched version {version} to {validator_name}.")
        return 0
    except Exception as exception:
        print(f"Repository validation failed: {exception}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
