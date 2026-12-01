# Turn Undead positive-channel providers

The original feat read four blueprints for both its prerequisite and its actions. Their localized feature names produced repeated prerequisite text. The Oracle's Life Channel could never satisfy that list. The new prerequisite asks for one acquired positive channel. Each supported route uses its own existing channel pool, cost, caster permissions and save DC.

## Provider and payment inventory

This table starts from the historical CotW audit and the matching installed CotW 1.14.4c-2.1 DLL. The first follow-up candidate matched 20 positive-harm routes across the 17 source features, plus one excluded Earth Channel, in the running game. The original record stays at [historical implementation evidence](TURN-UNDEAD-IMPLEMENTATION-RECORD.md).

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

## Guarded development evidence

The launcher used the isolated `KMCS_AFTER_NORMAL_012_MODONLY.zks` fixture with UMM `0.33.0.0`. The baseline loaded the installed CotW binary. Candidate runs also loaded the installed RacesUnleashed, TweakOrTreat and ZFavoredClass binaries. All four mod DLLs matched the owner's installed hashes. Each completed transaction restored and read back the game settings and verified the owner installation and all 95 save files. The nominated `KMG_AUTOMATION_WORKING` save contained neither of the two known Oracle channel feature GUIDs in its party or player records. The native fixture evidence refers to a disposable Oracle.

| Run | Observed result | Session summary SHA-256 |
| --- | --- | --- |
| `20261201T044033Z-owner-0.33.0-turn-undead-oracle-baseline`, 142 s | With the installed Life Channel fact, wrapper and pool as fixture setup, master rejected the normal general-feat choice. It also rejected the Oracle without the revelation. | `97d8c1b0ccfe4cdc26f5a759ec5c098c709d19d763fa91360175b6308d00ac9e` |
| `20261201T045144Z-owner-0.33.0-turn-undead-positive-providers`, 114 s | All 20 positive-harm routes found, one Earth Channel excluded and no Turn registrations in the CotW generator. The same fixture selected Turn after gaining Life Channel. One native menu command spent 4 → 3 and triggered a DC 14 Will save. The skeleton rolled 12 for 15 and saved. Revelation loss removed the grant and disabled the old action. Returning the revelation restored access. Captured screenshot hash `dd41b73fadfd901d5fe9980f99d0fb5824b0175307b84b96f4f411fbcac44868`. | `8ff4bb290e7d24f52be84668c731beb687683eddc30ad20426c8c91ea295bbab` |
| `20261201T045634Z-owner-0.33.0-turn-undead-payment-routes`, 138 s | On Oracle 2 / Warpriest 6, Fervor spent 8 → 6 and Extra Channel spent 2 → 1 at DC 18. Life Channel separately spent 4 → 3 at DC 14. Fervor alone did not qualify. An exhausted Fervor action stayed unavailable while Life Channel was funded. Paladin spent 5 → 3 Lay on Hands or 2 → 1 Extra Channel at DC 15. Cleric 5 / Holy Vindicator 2 rolled DC 16, compared with DC 15 on Cleric 5 / Fighter 2. | `cceb5c0a2402b1f38c43caaf8521fc720427e622eafc4337edefeb13d24319f0` |
| `20261201T050509Z-owner-0.33.0-turn-undead-provider-acquisition`, 121 s | Wizard turning-power control passed. The same-level observer failed to open the Life Revelations submenu and reached the Turn check without a pending revelation. Its corrected observer ran separately. | `80e6aa723e7d18e0ffe2519e711812ec86815e51477376b325da2edcd6ff39ea` |
| `20261201T050858Z-owner-0.33.0-turn-undead-nested-oracle-selection`, 104 s | The native selector accepted Life mystery, the nested Life Revelations choice, Channel and Turn in the same Oracle level. Cancellation kept both feats off the committed unit. Repeating and committing the selections applied both. | `634089f01eae9cf7ac0c8b91a2b221b68d164cf997fa14fdf0aee163e7057c5c` |

The baseline producer was `e53e56e4db3b833af72284f211b32634c9328db2` with package SHA-256 `05904320e8fb6c1237b1dfb5b4362585364d57e5bb59d556759de6801c21081d` and DLL SHA-256 `05d534b1b54c63cf771ee82637d1dfd5cfb5649205dfe3780a63dff5220bfbd6`. The candidate runs above used `a06800cf6840e3ad75137cfcb3679a7fd8236a73`, package `5f6d944f8f676aa75da44f9bef792ccd711b0295bb69d4d6e27c308f71ff1f53` and DLL `79aa04d1e74c634121b7913a7b1067b817c54d17fd2a6f7c6ff9c9102ed88be1`. These records describe the first candidate. The independent review requested follow-up fixes, including stricter donor acquisition, donor checker and payment delegation, scoped DC publication and cold-load reconciliation. [PR #244 review](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/pull/244#issuecomment-7301501198)
