# Turn Undead positive-channel providers

The original feat read four blueprints for both its prerequisite and its actions. Their localized feature names produced repeated prerequisite text. The Oracle's Life Channel could never satisfy that list. The new prerequisite asks for one acquired positive channel. Each supported route uses its own existing channel pool, cost, caster permissions and save DC.

## Provider and payment inventory

This table starts from the historical CotW audit and the matching installed CotW 1.14.4c-2.1 DLL. The guarded candidate launches matched 20 positive-harm routes across 17 source features and excluded Earth Channel. The current inventory has the observed source, donor, pool and wrapper identifiers for each route. [Current inventory](evidence/turn-undead/positive-provider-routes.json) · [Historical implementation evidence](TURN-UNDEAD-IMPLEMENTATION-RECORD.md)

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

Other mods may call `TurnUndeadChannelProviders.Register(source, channel, requiredFacts)` with their genuine positive channel during blueprint initialization. Do this before KMG's first blueprint-ready update. Supply the acquired feature, the standard ability, and the additional facts required by that acquisition path. Register each independent path and payment pool. Turn verifies that the pending or committed character holds the acquired channel as well as the facts for one complete path. The ability supplies its single spending resource logic, parameter calculator, and caster availability and visibility components. Custom costs are evaluated against the donor ability with the current caster. A mod with resource spending or prerequisites outside those contracts needs a specific adapter. Unsupported registry entries and failed registrations include their source or donor GUID in the diagnostic.

Existing manifest rows keep their GUIDs. Additional IDs use the immutable feat manifest entry as the namespace and the canonical donor and payment pool GUIDs as the route key. The base harm donor takes precedence over a heal representation for the same payment. A menu child also uses its wrapper GUID. Equivalent registrations for the same donor and pool can add or remove granting features without changing Turn's identity. The registry checks generated IDs against both the manifest and the live library. Providers must keep the canonical donor, pool, and wrapper identities stable for saved pins to survive changes to acquisition paths.

The first draft derived these additional GUIDs from the granting feature and pool. The new scheme changes those unreleased draft identities. Disposable pins from the first draft must be written again under the new scheme. The original released feat, effect, direct actions, menu children and Paladin Extra Channel child retain their manifest identities.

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

### Review correction checkpoint

The second producer was `e3ca8848eb8451ffd4657ae3cb25648f32c47816`, package SHA-256 `10e8c50262f3f6ab23afdef254e27c5616bed71853e0abe21440d4af8a5a2a9c` and DLL SHA-256 `4a84e4280e5991f36e090a1a1b67718cf5f4a68752c7ea19dd475169db102fdd`. The source-bound controller gate passed in 22.3 s. The guarded candidate build selected 33 Turn, feature-module, Favored Class revelation and pinned-loader tests. Its exact production DLL passed the loader-reference assertion. The standalone package passed the strict UMM package validator.

| Guarded session | Observed outcome | Session summary SHA-256 |
| --- | --- | --- |
| `20261201T052320Z-owner-0.33.0-turn-undead-positive-provider-corrections` | The 168 s installed-provider launch passed the registry, Oracle, same-level, payment and shipped-source probes. The Oracle learned Turn with 0 uses, later cast from 4 → 3 and provoked a DC 14 Will save (natural 19, total 22, success). The screenshot shows “Turn Undead (Oracle Channel, 1 use)” with hash `d5425ce5394aed18eabd7a4ae9c3d8b8977fb3fa0ace72c22fab2274d3b4db97`. The 108 s extension launch failed on its target distance and missed the Ravener selection path. | `f79c6faa39acc1cac151f0878a318f030ac2901fe7f6c168c252f4280d48efaa` |
| `20261201T053055Z-owner-0.33.0-turn-undead-extension-and-pin` | Two probes passed in the 115 s launch. The unfamiliar channel qualified, its malformed companion did not, the checker refused access, and a discount changed the actual cost from 2 to 1. Its direct Turn action spent 1 → 0 and provoked a DC 14 Will save outside the donor's five-foot burst. Ravener Hunter took Turn in normal general-feat selection with the shared revelation applied as fixture setup. The separate pin writer correctly refused its save precondition, so this session was not a whole-scenario pass. | `9158944fd00a99f810b88926b4125378d61578b3fc19d4ed0602794ebf718e5a` |
| `20261201T053400Z-owner-0.33.0-turn-undead-pin-cold` | A fresh idle fixture wrote the derived Oracle child `0d4886120f5f4ea3912d87be256c950f` into a reserved hotbar slot with 3 uses remaining. The save completed, but the 132 s write probe reported a local pause-restoration failure. The 124 s fresh reload passed and resolved the same available pin, feat and 3 uses. The session retains the write failure. | `f10d2f0fac5aa2352cbe634bd3b4a6dc1a0b643ac77bf20aaa0fc3df4a961ff2` |

All three transactions completed. The runner read the restored settings back and verified the owner installation and all 95 save files. The user's campaign is on a different computer, so its exact Oracle source and save remain unverified.

This is a draft review checkpoint. Remaining native gates include a clean pin-write transaction, migration of an existing pre-expansion Turn owner with a newly supported channel, module-off persistence, respec and temporary-spirit cases, and the earned Life revelation Favored Class DC modifier. The installed Antipaladin contracts were reconciled in the blueprint inventory. Its conditional caster permissions still need a direct gameplay witness. The first independent review is recorded, and its dispositions still need a follow-up review.
