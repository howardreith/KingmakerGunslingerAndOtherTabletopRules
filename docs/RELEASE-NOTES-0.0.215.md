# Tabletop Added Rules v0.0.215

## Firearm refusal log per route

This maintenance release fixes [#272](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/issues/272) in the mod's diagnostic log. A character without class grit may be refused when trying to fire. Each refusal writes a `use.denied-no-grit` line to the log, limited to one line every three seconds. Until now that limit was tracked once per character instead of once per refusal route, such as attack construction, a controller attack or an automatic reload. So refusals that alternated between routes bypassed the limit, and a line could report repeats that belonged to a different route.

Each character now keeps a separate three-second limit and repeat count for every route. A line's `repeatsNotLogged` value counts only that route's suppressed refusals.

Nothing you see in play changes. Firing rules, actions, ammunition, the on-screen refusal warning and its timing, and saves are unchanged.

## Updating

Back up your saves and replace the previous mod with one copy of this version. All 8,013 blueprint identities and every localization key are unchanged.

This release was reviewed in three rounds and verified with automated domain tests, including a regression test for the route sequence that #272 describes. It was not observed in the game.
