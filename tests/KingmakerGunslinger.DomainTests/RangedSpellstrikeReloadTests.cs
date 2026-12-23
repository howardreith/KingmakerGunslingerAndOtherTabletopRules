using System;
using System.IO;
using KingmakerGunslinger.Firing;

namespace KingmakerGunslinger.DomainTests
{
    internal static class RangedSpellstrikeReloadTests
    {
        private static SpellstrikeStep Submit(SpellstrikeFirearm firearm, out SpellstrikeRefusal refusal,
            bool requested = false, bool sameWeapon = true, bool running = false, bool available = false,
            bool target = true, bool action = true)
        {
            return RangedSpellstrikePolicy.Submit(firearm, requested, sameWeapon, running, available, target, action, out refusal);
        }

        internal static void ReloadWaitsOnlyForARealTimeCooldown()
        {
            Assertions.True(RangedSpellstrikePolicy.ReloadMayWait(false, true, true), "a weapon was just drawn");
            Assertions.False(RangedSpellstrikePolicy.ReloadMayWait(true, true, true), "the action is spent for this turn");
            Assertions.False(RangedSpellstrikePolicy.ReloadMayWait(false, false, true), "something else forbids the reload");
            Assertions.False(RangedSpellstrikePolicy.ReloadMayWait(false, true, false), "no ammunition, or not selected");
        }

        internal static void EmptyOpeningReloadsFirst()
        {
            SpellstrikeRefusal refusal;
            Assertions.Equal(SpellstrikeStep.Reload, Submit(SpellstrikeFirearm.Empty, out refusal, available: true),
                "An empty opening cast with a legal automatic reload must reload before the slot is spent.");
            Assertions.Equal(SpellstrikeRefusal.None, refusal, "A reload is not a refusal.");
            Assertions.Equal(SpellstrikeStep.Wait, Submit(SpellstrikeFirearm.Empty, out refusal, running: true),
                "A reload already under way is respected; no second one is bought.");
        }

        internal static void LoadedAndOtherWeaponsAreNative()
        {
            SpellstrikeRefusal refusal;
            foreach (bool available in new[] { false, true })
            {
                Assertions.Equal(SpellstrikeStep.Native, Submit(SpellstrikeFirearm.Ready, out refusal, available: available),
                    "A preloaded firearm must take the native path with no extra reload.");
                Assertions.Equal(SpellstrikeStep.Native, Submit(SpellstrikeFirearm.None, out refusal, available: available,
                    target: false, action: false), "Bows, crossbows and other weapons must be untouched.");
            }
        }

        internal static void RefusesBeforeCommitment()
        {
            SpellstrikeRefusal refusal;
            Assertions.Equal(SpellstrikeStep.Refuse, Submit(SpellstrikeFirearm.Empty, out refusal),
                "Automatic reload off, no ammunition or no action must refuse the cast.");
            Assertions.Equal(SpellstrikeRefusal.Unloaded, refusal, "The refusal must name the empty firearm.");
            Assertions.Equal(SpellstrikeStep.Refuse, Submit(SpellstrikeFirearm.Blocked, out refusal, available: true, running: true),
                "A Wrecked or held firearm must never buy a reload for a spell.");
            Assertions.Equal(SpellstrikeRefusal.CannotFire, refusal, "The refusal must name the firearm's condition.");
            Assertions.Equal(SpellstrikeStep.Refuse, Submit(SpellstrikeFirearm.Held, out refusal, available: true),
                "A firearm held after a misfire must not spend a slot.");
            Assertions.Equal(SpellstrikeRefusal.HeldAfterMisfire, refusal, "The refusal must say what releases it.");
            Assertions.Equal(SpellstrikeStep.Refuse, Submit(SpellstrikeFirearm.Empty, out refusal, available: true, action: false),
                "No reload may be bought for a cast whose own action (standard, or full round) is gone.");
            Assertions.Equal(SpellstrikeRefusal.ActionUnavailable, refusal, "Missing action reason.");
        }

        internal static void HeldCastSurvivesTheAi()
        {
            Assertions.False(RangedSpellstrikePolicy.MayReplaceHeldCast(true, true, false),
                "An AI order must not clear the player's waiting cast.");
            Assertions.True(RangedSpellstrikePolicy.MayReplaceHeldCast(true, false, false), "A player order replaces it.");
            Assertions.True(RangedSpellstrikePolicy.MayReplaceHeldCast(true, true, true), "The cast and its reload proceed.");
            Assertions.True(RangedSpellstrikePolicy.MayReplaceHeldCast(false, true, false), "Without one the AI is unchanged.");
            Assertions.True(RangedSpellstrikePolicy.HeldCastStays(true, false, true), "A swift or free action leaves it waiting.");
            Assertions.False(RangedSpellstrikePolicy.HeldCastStays(true, false, false), "An attack, a move or another cast replaces it.");
            Assertions.False(RangedSpellstrikePolicy.HeldCastStays(true, true, true), "So does a reload ordered by hand.");
            Assertions.False(RangedSpellstrikePolicy.HeldCastStays(false, false, true), "Other queues are cleared as before.");
            Assertions.True(RangedSpellstrikePolicy.Announce(false, true), "Every player cast gets its answer.");
            Assertions.True(RangedSpellstrikePolicy.Announce(true, false) && !RangedSpellstrikePolicy.Announce(true, true),
                "An automatic cast reports the same refusal once.");
        }

        internal static void ResumesOnceAfterRevalidation()
        {
            SpellstrikeRefusal refusal;
            Assertions.Equal(SpellstrikeStep.Native, Submit(SpellstrikeFirearm.Ready, out refusal, requested: true),
                "The held cast must resume once the firearm is loaded.");
            Assertions.Equal(SpellstrikeStep.Wait, Submit(SpellstrikeFirearm.Empty, out refusal, requested: true, running: true),
                "The held cast must not resume while its reload is still running.");
            Assertions.Equal(SpellstrikeStep.Wait, Submit(SpellstrikeFirearm.Ready, out refusal, requested: true, running: true),
                "A partly finished reload must finish before the cast.");
            Assertions.Equal(SpellstrikeStep.Refuse, Submit(SpellstrikeFirearm.Empty, out refusal, requested: true, available: true),
                "An interrupted reload must not be retried automatically.");
            Assertions.Equal(SpellstrikeRefusal.ReloadDidNotLoad, refusal, "Interrupted reload reason.");
            Assertions.Equal(SpellstrikeStep.Refuse, Submit(SpellstrikeFirearm.Ready, out refusal, requested: true, sameWeapon: false),
                "Another firearm must not receive the captured cast.");
            Assertions.Equal(SpellstrikeRefusal.WeaponChanged, refusal, "Changed weapon reason.");
            Assertions.Equal(SpellstrikeStep.Refuse, Submit(SpellstrikeFirearm.None, out refusal, requested: true),
                "Spellstrike switched off during the reload must drop the captured cast.");
            Assertions.Equal(SpellstrikeRefusal.SpellstrikeOff, refusal, "Switched-off reason.");
            Assertions.Equal(SpellstrikeStep.Refuse, Submit(SpellstrikeFirearm.None, out refusal, requested: true, sameWeapon: false),
                "A bow equipped during the reload must drop the captured cast.");
            Assertions.Equal(SpellstrikeRefusal.WeaponChanged, refusal, "Replaced firearm reason.");
            Assertions.Equal(SpellstrikeStep.Refuse, Submit(SpellstrikeFirearm.Ready, out refusal, requested: true, target: false),
                "A lost target must drop the cast.");
            Assertions.Equal(SpellstrikeRefusal.TargetLost, refusal, "Lost target reason.");
            Assertions.Equal(SpellstrikeStep.Refuse, Submit(SpellstrikeFirearm.Ready, out refusal, requested: true, action: false),
                "A reload that used the standard action must not leave a free cast.");
            Assertions.Equal(SpellstrikeRefusal.NoStandardAction, refusal, "Spent action reason.");
        }

        internal static void CommitBoundary()
        {
            SpellstrikeRefusal refusal;
            Assertions.True(RangedSpellstrikePolicy.MayCommit(SpellstrikeFirearm.Ready, true, out refusal),
                "A ready firearm must commit.");
            Assertions.True(!RangedSpellstrikePolicy.MayCommit(SpellstrikeFirearm.Empty, true, out refusal) &&
                refusal == SpellstrikeRefusal.Unloaded, "An empty firearm must never spend the slot.");
            Assertions.True(!RangedSpellstrikePolicy.MayCommit(SpellstrikeFirearm.Blocked, true, out refusal) &&
                refusal == SpellstrikeRefusal.CannotFire, "A Wrecked firearm must never spend the slot.");
            Assertions.True(!RangedSpellstrikePolicy.MayCommit(SpellstrikeFirearm.Held, true, out refusal) &&
                refusal == SpellstrikeRefusal.HeldAfterMisfire, "A held firearm must never spend the slot.");
            Assertions.True(!RangedSpellstrikePolicy.MayCommit(SpellstrikeFirearm.Ready, false, out refusal) &&
                refusal == SpellstrikeRefusal.WeaponChanged, "A swapped firearm must never spend the slot.");
        }

        internal static void FeedbackIsLocalized()
        {
            foreach (SpellstrikeRefusal refusal in Enum.GetValues(typeof(SpellstrikeRefusal)))
            {
                string english = RangedSpellstrikePolicy.Message(refusal, "Pistol", "Snowball", false);
                string chinese = RangedSpellstrikePolicy.Message(refusal, "Pistol", "Snowball", true);
                if (refusal == SpellstrikeRefusal.None)
                {
                    Assertions.True(english == null && chinese == null, "No refusal has no message.");
                    continue;
                }
                Assertions.True(english.Contains("Snowball was not cast") && chinese.Contains("未施放Snowball") &&
                    english != chinese, "Refusal feedback must be localized: " + refusal);
            }
        }

        internal static void UsesNativeQueueAndNormalReload()
        {
            string source = Read("RangedSpellstrikeReload.cs");
            foreach (string required in new[] { "\"TryUseCustomHandler\"", "\"OnAction\"", "m_IsEldritchArcherSpell",
                "GetAvailableAutoUseAbility", "AutomaticReloadScope.Enter", "\"m_PredictionCommands\"", "HasUniterrapitble()" })
                Assertions.True(source.Contains(required), "Spellstrike reload lacks: " + required);
            foreach (string forbidden in new[] { "ResumeAttack", "new UnitAttack", "SetEldritchArcherSpell", ".Spend(" })
                Assertions.True(!source.Contains(forbidden), "Spellstrike reload must not itself: " + forbidden);
            Assertions.True(Read("NativeFirearmAttackOrderPatch.cs").Contains("RangedSpellstrikeReload.Submitting("),
                "Native command submission must consult the Spellstrike decision.");
        }

        private static string Read(string file)
        {
            return File.ReadAllText(Path.Combine("src", "KingmakerGunslinger", "Firing", file));
        }
    }
}
