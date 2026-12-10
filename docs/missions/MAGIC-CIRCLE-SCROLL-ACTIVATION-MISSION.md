# Mission: fix Magic Circle scroll activation in Pathfinder: Kingmaker

Owner mission of December 9, 2026, recorded as received. The owner also directed the workflow for it: develop the
solution in the foreground session, self-review until it is believed complete, then submit it for independent Codex
review through the repository's agent-review workflow and continue until developer and reviewer are both satisfied.
Merge and release remain separate owner decisions.

---

Work in howardreith/KingmakerGunslingerAndOtherTabletopRules. Diagnose and fix the player-reported failure, verify it in
Kingmaker 2.1.7b, and leave a reviewable development branch. Read AGENTS.md and docs/VALIDATION-POLICY.md. Use a
dedicated worktree and the repo's guarded disposable lab, preserving the player's installation, saves, and any
concurrent mod work.

## Player report

All Tabletop Expansion components are enabled. Leinna is a neutral-good level-5 wizard with INT 25. Her level-3
spellbook shows Magic Circle against Alignment. Her Scroll of Magic Circle against Evil shows "Can't be used by this
character." She cannot activate it from shared inventory or her belt. The player also tried an Oracle and a rogue
trained in Use Magic Device (UMD), with neither able to use the scroll. The red tooltip was observed on Leinna. Whether
her prepared spell succeeds in that same session is unknown.

## Reproduce and locate the refusal

1. Record the installed mod version, candidate revision, and relevant mod stack. Preserve relevant existing session log
   entries before launching a disposable run, if available. Use an ordinary adventuring area out of combat, with a
   conscious character who can act. Compare Magic Circle with a working native scroll on the same reader and target.
2. Start with a playable level-5 wizard with zero UMD ranks who learned only the grouped spell through normal gameplay.
   Prepare and cast against Evil from a regular slot on a willing target. Then exercise inventory right-click Use and
   the equipped belt item through the quick-items UI. Record the tooltip, whether each action is offered, which
   character actually reads, and where activation first fails. Repeat with a trained rogue who has no qualifying
   spellbook.
3. Trace the first failed check on the installed game. The item points to an alignment-specific spell, the wizard
   learns the parent, and a touch cast can involve a separate delivery ability. Compare the identities actually
   inspected by the tooltip, inventory action, and belt action. Record whether the game reaches a UMD check or a cast at
   all.
4. Check the shared startup guard too. MagicCircleCasterChecker requires a live MagicCirclePublication. A learned spell
   can remain visible after a registration failure. Search the startup log for [magic-circle] with publication.failed,
   duplicate.final-live, or optional-list.failed. A successful prepared cast in the same session rules out that guard
   for the scroll's matching spell. Let the evidence determine the repair.

The historical acquisition scenario gave its sorcerer the individual child spells, set IsCheater = true, and called
TryUseFromInventory with a target supplied. Its charge and effect assertions are worth retaining. For this regression,
drive the actual player controls with ordinary characters. Relevant starting points are MagicCircleScrollBlueprints.cs,
MagicCircleFamilySpellListPatch.cs, MagicCircleFinalLiveReconciler.cs, and RuntimeTestRunner.MagicCircleAcquisition.cs.
The existing disposable-magic-circle-evil and disposable-magic-circle-ui fixtures provide reusable setup and cleanup.

## Acceptance and handoff

- Show the reported failure on the affected build, or document the first failing decision from equivalent runtime
  evidence. Demonstrate the repaired Evil scroll through both inventory and belt on the wizard without a UMD roll.
  Confirm a qualifying Oracle can activate it through its class list. For the rogue, record a genuine UMD roll and a
  successful scroll cast using ordinary skill ranks and bonuses. A failed roll is a valid attempt and should follow the
  game's normal failure rules. Use an off-list character with zero UMD ranks as a negative control.
- Cover Evil, Good, Law, and Chaos across the focused checks. Each successful activation applies its named circle to
  the intended bearer at CL 5 for 50 minutes, spends one scroll, and leaves spell slots intact. Preserve existing scroll
  IDs and saved stock, grouped scribing and preparation, restricted class access, and module-off behavior. Exercise the
  controls affected by the fix.
- Make the smallest change that corrects the observed failure. Keep normal eligibility and UMD rules in force. Add a
  regression that would have caught the player's case, run the focused gate and affected native scenario, and restore
  the lab. If the disposable profile passes on the original build, compare it with the affected stack before changing
  production code.
- Push a reviewable checkpoint through the repository workflow. Report the root cause, before-and-after player-visible
  results, commit, checks run, and anything still unverified. A runtime blocker leaves the gameplay result unverified.
  Merge and release are separate owner decisions.
