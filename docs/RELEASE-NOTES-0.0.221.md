# Tabletop Added Rules v0.0.221

## Black Tentacles with any Kingmaker Mounted Combat version

A ridden mount held by the tentacles tries to escape by itself again with **Mounted Combat 0.3.2**. Version 0.0.220 only accepted certain versions of that mod, so every update switched the automatic escape off. It no longer depends on the version.

If a future update of Mounted Combat removes something this needs, only the parts for riders stay off: the mount's automatic escape, and staying in place while the rider is held. The rest of the spell keeps working, and the log names what is missing.

Nothing changes if you don't use Mounted Combat.

## Updating

Back up your saves and replace the previous mod with one copy of this version. All 8,034 existing blueprint identities are kept, and none are added.

## Verification

- **Tests.** The mod compiles and the complete test suite passes (3,537 tests).
- **Mounted Combat versions.** The mod finds everything it needs in 0.2.22, 0.2.23, 0.2.30, 0.3.0, 0.3.1 and 0.3.2.
- **In the game.** A development build of the same source, without the version change, passed scripted checks with the public Mounted Combat 0.3.2: a held rider on a free mount, turn-based and in real time. Nobody played through them by hand.
- **Not checked in the game.** Later versions of Mounted Combat. The release ZIP itself has automated validation and has not been run in the game.
