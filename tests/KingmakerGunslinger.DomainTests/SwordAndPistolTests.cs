using System;
using System.IO;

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
    }
}
