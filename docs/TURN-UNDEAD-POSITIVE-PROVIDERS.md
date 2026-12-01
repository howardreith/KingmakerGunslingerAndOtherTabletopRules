# Turn Undead positive-channel providers

The original feat read four blueprints for both its prerequisite and its actions. Their localized feature names produced repeated prerequisite text. The Oracle's Life Channel could never satisfy that list. The new prerequisite asks for one acquired positive channel. Each supported route uses its own existing channel pool, cost, caster permissions and save DC.

## Provider and payment inventory

This table starts from the historical CotW audit and the matching installed CotW 1.14.4c-2.1 DLL. It records the expected payment routes to reconcile in the running game. The original record stays at [historical implementation evidence](TURN-UNDEAD-IMPLEMENTATION-RECORD.md).

| Acquired provider | Existing payments per Turn |
| --- | --- |
| Cleric, including an actual Versatile Channeler positive grant | 1 Cleric channel |
| Paladin | 2 Lay on Hands, or 1 from its separate CotW Extra Channel pool |
| Hospitaler | 1 Hospitaler channel |
| Empyreal | 1 Empyreal channel |
| Life Channel revelation, including its Ravener Hunter acquisition path | 1 Life Channel revelation use |
| Oracle Spirit Guide, Life spirit | 1 Spirit Guide channel |
| Shaman, Life spirit | 1 Shaman channel |
| Shaman, Witch Doctor | 1 Witch Doctor channel |
| Shaman, Spirit Warden | 1 Rebuke Spirits use |
| Spirit Summoner, Life spirit | 1 Spirit Summoner channel |
| Spirit Whisperer, Life spirit | 1 Spirit Whisperer channel |
| Evangelist | 1 Evangelist channel |
| Priest of the Fallen | 1 Priest of the Fallen channel |
| Sunsinger | 1 Sunsinger channel |
| Witch Hex Channeler | 1 Witch channel |
| Antipaladin positive channel | 2 Lay on Hands, or 1 from its separate Extra Channel pool |
| Warpriest positive channel | 2 Fervor, or 1 from its separate Extra Channel pool |

Installed CotW DLL SHA-256 is `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`. Installed Tweak or Treat 1.1.0 DLL SHA-256 is `a518324e15632aba46d6c467b156a31e9afd282e9827dee3e79ad14673852b92`. Tweak or Treat gives its Stonelord Earth Channel CotW's positive tags to reuse channel derivatives. The IL replaces the target checks with the earth subtype. The two verified Earth Channel ability identities are excluded by the CotW reader.

## Mod integration

CotW's public `getChannels(Predicate<ChannelEntry>)` supplies the base channel entries. Turn reads the exact positive-harm and positive-heal tags and uses one action per source and pool. The harm presentation takes precedence when both exist. A registered positive-harm route can stand alone. Turn appends compatible menu children and ability-list integrations directly.

Other mods may call `TurnUndeadChannelProviders.Register(source, channel, requiredFacts)` with their genuine positive channel during blueprint initialization. Do this before KMG's first blueprint-ready update. Supply the acquired feature, the standard ability, and any additional facts that grant access. Each independent payment pool needs its own registration. The ability supplies its single spending resource logic, parameter calculator, and caster availability and visibility components. Custom costs are evaluated against the donor ability with the current caster. A mod with resource spending or prerequisites outside those contracts needs a specific adapter. Unsupported registry entries and failed registrations include their source or donor GUID in the diagnostic.

Existing manifest rows keep their GUIDs. Additional IDs use the immutable feat manifest entry as the namespace and the source and payment pool GUIDs as the route key. A menu child also uses its wrapper GUID. The registry checks generated IDs against both the manifest and the live library. Providers must keep these source, pool, and wrapper IDs stable for pinned actions to survive changes to their blueprints.
