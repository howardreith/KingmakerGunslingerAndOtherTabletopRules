# Known issue S09-C: the Brown-Fur audit accepted position 60 for position 6

31 December 2026, branch `codex/ki-s09c-brown-fur-index`. Disposition: `TEST_FIXED`.

Players are not affected. Only the check that reads the mod's own publication evidence changes; no gameplay changes.

## Scope

- Base: `master` at `bfa1090a6518b9b006ddb6ea8ab914bfd60a026f` (v0.0.222), still current at the check before handoff.
- Other open PRs, checked at intake and again before handoff on 31 December 2026, 10:18: #303 (`664ef57df`), #329
  (`dd2989d62`), #331 (`e1eb9d017`) and #332 (`5ae9fbc0a`), all drafts. None changes the files of this branch.
- Changed: `BrownFur/BrownFurPublicationAudit.cs`, its domain test and the Brown-Fur boundary record.

## Cause and change

| | Before | Now |
|---|---|---|
| Comparison | The expected text only had to occur inside an evidence line, so `index=6` was also found in `index=60` | The whole line must be equal |
| Several lines for the archetype surface | Accepted if one of them matched | Exactly one line is allowed |

The mod writes the text and the record from the same value, so the two could not differ in a real run. This was a weakness
of the check, not a wrong result.

## Proof

- `brown-fur-publication-boundary.transaction-is-judged-by-its-own-record` now also changes the evidence to positions 60 and
  16, no position, a second position in the same line, another surface, a prefixed line, a contradicting second line and the
  same line twice. Each is refused and named.
- With the old comparison restored, the same test fails at `index=60`.
- The one published record kept in the repository, `before=6;after=7;boundary=False;index=6`, is an exact line and keeps its
  verdict.
- Focused gate `brown-fur-publication`: 8 tests, 0 failures. Wide gate (`-Filter .`): 3554 of 3558 registered tests, 0 failures.

## Limits

- No game was started: the changed code only judges text the mod has already written, and that text is unchanged.
- The commit line (`transaction;action=committed`) is still found inside its line; it carries no number that could be cut off.
- Rollback: revert this branch. Nothing is saved.
