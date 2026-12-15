# Retired: Amateur Gunslinger production files

The Amateur Gunslinger feat was retired by the Pistolero repairs (`f9c81abd2`, 2026-12-09). That change removed the
concept's production-manifest record and catalog entries, but left its active brief, source and export in the production
directories. The scoped exporter (`tools/icon-art/Export-IconProduction.ps1`) correctly refused every later scoped run,
because an active brief had no recorded source or export.

Following the owner's Pro review (Gun Chemist E7, 2026-12-14), the three files are archived here byte-for-byte. The
exporter's strict missing-record check is kept.

| File | SHA-256 |
|---|---|
| `production/briefs/amateur-gunslinger.json` | `a20f06f60a5e740cfea1096d78184ef4ddb4d104dfbd1312c4aa5e89e5b5bb8a` |
| `production/sources/amateur-gunslinger.png` | `733cb3de4c0bb8a00cb1f4496102d7f0707fbef139249ea3bc9623dd67f95ed8` |
| `production/exports/amateur-gunslinger.png` | `a26502aa9bd8b52f78ac346842f70396178775d6bab20c8193f7e1fe11b9d051` |

- **The export is the owner-approved production artifact.** The owner approved it on 2026-12-08
  (`docs/evidence/dual-pistols/ICON-OWNER-APPROVAL.md`, which cites its former path
  `assets-source/original-icons/icon-overhaul-v2/production/exports/amateur-gunslinger.png`).
- **The owner-pack preview is a different file.** The preview under `assets-source/original-icons/dual-pistols/` has a
  different hash, so this archived export is the only copy of the approved bytes.
- **What stays unchanged.** The historical owner pack, the approval record, the lineage and the legacy blueprint
  identities are all kept as they were.
