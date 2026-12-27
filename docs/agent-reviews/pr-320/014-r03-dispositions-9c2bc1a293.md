<!-- agent-review:v1 enrollment=kmg-codex-v217-firearm-followup-20261226012448-27bf key=r03-dispositions-9c2bc1a293 part=1/1 sha256=9c2bc1a29385bf852776d656cf7e8bdc17e1b24bd381343f9beaa82ffa79df2c -->
### Claude — finding dispositions — round 3

Candidate after corrections: `e62c9c7f216eed4537a50f0153dd358311d9366b`

- **R3-F1** — `fixed` — commits: `251dfdc134`, `e49e07a576`
  ReporterSaveCheck stores a copy of the save list at the moment it judges the shot, with the identity of the judged target (the creature beside it for the exploding round), so a save rolled later cannot enter an earlier shot's record. Native, run 20261227T045937Z, followup-8, launch with the fresh load: each of the three shots keeps its own list, one Reflex save at DC 29 for the judged creature. The first rerun (045155Z) failed: the frozen list of the last shot also held a DC 13 save. Saves now name their source and the room's companions are quiet while shots are judged; let loose afterwards, the DC 13 save is Kanerah's Burning Infusion. The older record that the finding quotes has the same kind of save but does not name its source.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| python C:/Dev/agent-review/agent_review.py verify --enrollment kmg-codex-v217-firearm-followup-20261226012448-27bf --gate focused -- -Filter . | yes | pass | 71.1 s | Production compilation and the complete selection on the exact candidate: registered 3538, completed 3534, 0 failures, 1 not applicable to this machine. |
| scripts/Build-Local.ps1 -DevelopmentPurpose followup-8 (a532bade1) | yes | pass | 333 s | v0.0.219 base. Package 0233648bc015..., DLL 865d772a2840..., strict package validation, 12 related tests of 3538. No product file changed after it. Never a release. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-cartridge-switch-candidate (run 20261227T040710Z) | no | fail | 149 s | followup-7, the unfixed build, with the new cases. Expected failure: four cartridge switches draw one or two needless enemy attacks. A fifth message was a test mistake: it asked a loaded pistol for a free reload. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-cartridge-switch-candidate (run 20261227T041758Z) | yes | pass | 145 s | followup-8: the same nine cases with their unchanged controls. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-toxicant-candidate (run 20261227T042045Z) | no | fail | 107+109 s | followup-8. Nothing was tested: the recipe left out Races Unleashed, which Tweak or Treat requires. Corrected in abaad9942. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-toxicant-candidate (run 20261227T042458Z) | yes | pass | 119+125+231 s | followup-8 with Call of the Wild, Favored Class, Tweak or Treat and the required Races Unleashed: Toxicant / Gun Chemist and Gun Chemist discoveries, save, fresh process, Force once, ring, toxin; ring table on the combined archetype. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-snap-bounds-candidate (run 20261227T043314Z) | yes | pass | 252+166 s | followup-8: 38 bound Snap Shot cases, among them the unchanged test of an interruption after the provocation; provider contracts; the infused cases with one new switch. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-turn-based-candidate (run 20261227T044043Z) | yes | pass | 154 s | followup-8, turn-based: free reload, loaded control, empty pistol that must not react, sword control. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-reactions-candidate (run 20261227T044338Z) | yes | pass | 326 s | followup-8: all ordinary cases, turn-based cases, two opponents with the feat, Point-Blank Master. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-candidate (run 20261227T045155Z) | no | fail | 203+90+95 s | followup-8. Ring table passes. After the fresh load all three rounds are rolled at 29, but a companion of the room asked the last target for a DC 13 save inside the judged window. Test corrected, no mod code changed. |
| Invoke-LoaderCompatSession.ps1, UMM 0.32.4, session firearm-followup-ring-candidate (run 20261227T045937Z) | yes | pass | 201+88+114 s | followup-8 without other mods: ring table, save, fresh load, the frozen save lists. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
