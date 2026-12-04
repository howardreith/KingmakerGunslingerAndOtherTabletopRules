# Tabletop Added Rules v0.0.200

## Turn Undead for acquired positive channels

Any character with a genuine positive-channel ability can now take Turn Undead, not only the cleric, paladin, Hospitaler, and Empyreal Sorcerer class sources from v0.0.199.

- **Sources:** channels from revelations such as the Life Oracle's, archetypes, spirits, and other mods qualify. The installed-mod audit covered 20 qualifying channel routes across 17 features.
- **Cost and DC:** each Turn action uses the channel it came from: that channel's pool, cost, permission to use it, and save DC.
- **Selection and casting:** you can select the feat even when the channel pool is empty. Casting needs a remaining use.
- **Where to find it:** Turn appears in the acquired channel's submenu, or as a direct action when the channel has no submenu.
- **Saved actions:** existing v0.0.199 Turn actions and hotbar pins keep working. A hotbar pin saved by an unreleased development build stays greyed out if its channel can't be identified. Pin the current Turn action from the channel menu instead.
- **For mod authors:** other mods can grant a recognized positive channel through a native `AddFacts` grant. They can also register a new positive channel through the documented API; see the [provider integration notes](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/master/docs/TURN-UNDEAD-POSITIVE-PROVIDERS.md#mod-integration).

## Feature settings

- If `FeatureModules.json` was written by a newer version of the mod, this version leaves the file unchanged and explains how to start from defaults, including when the file contains comments.

## Compatibility and verification

- Unity Mod Manager 0.31.1 or newer is required. The mod keeps its UMM ID and all 7,946 released blueprint identities. This release adds no new identities.
- Before release, the new channel routes, their costs and save DCs, menus, and save/reload behavior were tested in an isolated copy of Kingmaker. The owner's review accepted the changes. The [provider record](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/master/docs/TURN-UNDEAD-POSITIVE-PROVIDERS.md) lists the retained evidence and the [pull request](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/244) has the review history.
- This release also includes merged verification work: Suggestion with its provider mod present, Brown-Fur with Favored Class, and saving during an active swallow. That work adds tests and evidence and leaves gameplay unchanged.
