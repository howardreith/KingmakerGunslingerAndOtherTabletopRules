using System;
using System.IO;
using KingmakerGunslinger.Feats;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// Snap Shot without Call of the Wild, and Sword and Pistol. Who threatens whom, the reactions and the level-up lists are
    /// native behaviour and are observed in the game; these checks hold the wiring that the observations depend on.
    /// </summary>
    internal static class SwordAndPistolTests
    {
        private static string Source(params string[] path)
        {
            return File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "src", "KingmakerGunslinger", Path.Combine(path)));
        }

        /// <summary>GS09-A: one Snap Shot, whoever supplies it.</summary>
        internal static void OneSnapShot()
        {
            string feat = Source("Feats", "SnapShotFeat.cs");
            Assertions.True(feat.Contains("Stat(StatType.Dexterity, 13), Requires(pointBlank), Requires(rapid), Requires(focus)") &&
                feat.Contains("Stat(StatType.BaseAttackBonus, 6), Component<SnapShotThreat>"), "Every requirement is a real one.");
            int canonical = feat.IndexOf("case QuickDrawProviderMode.ProviderCanonical:", StringComparison.Ordinal);
            int own = feat.IndexOf("case QuickDrawProviderMode.FallbackPublished:", StringComparison.Ordinal);
            string provided = feat.Substring(canonical, own - canonical);
            Assertions.True(provided.Contains("grant.Facts = new BlueprintUnitFact[] { provider };") && provided.Contains("Canonical = provider;") &&
                !provided.Contains("Offer(") && !provided.Contains("Standalone"), "With another mod's feat, ours is not offered and does nothing itself.");
            Assertions.True(feat.IndexOf("registry.Register(Symbol", StringComparison.Ordinal) < canonical,
                "The feat is registered in every case, so a saved character can be loaded.");
            string main = Source("Main.cs");
            Assertions.True(main.IndexOf("Feats.SnapShotFeat.Install(context);", StringComparison.Ordinal) <
                main.IndexOf("CotwFirearmSnapShot.Install(context);", StringComparison.Ordinal), "The reactions ask the feat which mod supplies it.");
        }

        /// <summary>GS09-E: the same reactions for both feats, and only for a weapon that may be used.</summary>
        internal static void OneReaction()
        {
            string source = Source("Compatibility", "CotwFirearmSnapShot.cs");
            Assertions.True(source.Contains("SnapShotFeat.Standalone ? ApplyStandalone() :"), "Only one of the two installs.");
            foreach (string step in new[] { "BeforeOpportunity", "AfterOpportunity", "AfterInit", "BeforeTick", "BeforeAction" })
                Assertions.Equal(source.IndexOf("\"" + step + "\"", StringComparison.Ordinal), source.LastIndexOf("\"" + step + "\"", StringComparison.Ordinal),
                    step + ": both feats use the one patch.");
            int engage = source.IndexOf("private static void AfterEngage(", StringComparison.Ordinal);
            string threat = source.Substring(engage, source.IndexOf("private static void AfterThreatHand(", engage, StringComparison.Ordinal) - engage);
            Assertions.True(threat.Contains("if (__result || !_ready") && threat.Contains("State.CanAct") && threat.Contains("Threatens(") &&
                threat.Contains("!= Concealment.Total"), "A melee threat is left alone and the game's own conditions apply.");
            Assertions.True(source.Contains("_rangedFrame == UnityEngine.Time.frameCount) __result = _rangedHand;"),
                "The game is told about the ranged hand for one reaction only.");
            Assertions.True(Source("Feats", "SnapShotFeat.cs").Contains("attack.IsAttackOfOpportunity && evt.Weapon != null && evt.Weapon.Blueprint.IsRanged"),
                "Only reaction shots are kept from provoking.");
        }

        /// <summary>GS09-B and GS09-C.</summary>
        internal static void CoveredShots()
        {
            const SwordAndPistolHand gun = SwordAndPistolHand.Shooting, blade = SwordAndPistolHand.MeleeWeapon, none = SwordAndPistolHand.Other;
            Assertions.True(SwordAndPistolPolicy.Covers(true, true, false, gun, blade, false), "A full attack with sword and pistol.");
            Assertions.False(SwordAndPistolPolicy.Covers(false, true, false, gun, blade, false), "Without the feat.");
            Assertions.False(SwordAndPistolPolicy.Covers(true, false, false, gun, blade, false), "A single shot.");
            Assertions.False(SwordAndPistolPolicy.Covers(true, true, true, gun, blade, false), "A reaction shot.");
            Assertions.False(SwordAndPistolPolicy.Covers(true, true, false, gun, gun, false), "Two pistols.");
            Assertions.False(SwordAndPistolPolicy.Covers(true, true, false, gun, none, false), "The sword is put away, or the hand is empty.");
            Assertions.False(SwordAndPistolPolicy.Covers(true, true, false, none, blade, false), "A thrown weapon.");
            Assertions.False(SwordAndPistolPolicy.Covers(true, true, false, gun, blade, true), "A weapon held in both hands.");
            Assertions.True(SwordAndPistolPolicy.Threatens(true, true, false), "In reach.");
            Assertions.False(SwordAndPistolPolicy.Threatens(false, true, false) || SwordAndPistolPolicy.Threatens(true, false, false) ||
                SwordAndPistolPolicy.Threatens(true, true, true), "Unable to act, out of reach, or unseen.");
        }

        /// <summary>GS09-A, GS09-B and GS09-D.</summary>
        internal static void FoeByFoe()
        {
            string source = Source("Feats", "SwordAndPistol.cs");
            Assertions.False(source.Contains("DoNotProvokeAttacksOfOpportunity ="), "No blanket protection.");
            Assertions.True(source.Contains("if (__0 == null || __0.DoNotProvokeAttacksOfOpportunity ||"), "A shot that does not provoke stays that way.");
            Assertions.True(source.Contains("foreach (UnitEntityData foe in foes.Except(spared))") &&
                source.Contains("__instance.ForceAttackOfOpportunity(foe, shooter)"), "Every other foe gets the game's own opportunity.");
            Assertions.True(source.Contains("shooter.IsReach(foe, blade)"), "The melee weapon's own reach decides, not another threat.");
            foreach (string needed in new[] { "Stat(StatType.Dexterity, 13)", "PointBlankShotGuid", "RapidShotGuid", "Requires(snapShot)", "TwoWeaponFightingGuid",
                "Stat(StatType.BaseAttackBonus, 6)" })
                Assertions.True(source.Contains(needed), "Requirement: " + needed);
            Assertions.True(source.Contains("BlueprintFeature snapShot = SnapShotFeat.Canonical;") && source.Contains("if (snapShot == null) return"),
                "Without a Snap Shot the feat is not offered.");
            string main = Source("Main.cs");
            Assertions.True(main.IndexOf("Feats.SnapShotFeat.Install(context);", StringComparison.Ordinal) <
                main.IndexOf("Feats.SwordAndPistol.Install(context);", StringComparison.Ordinal), "Snap Shot is settled first.");
        }
    }
}
