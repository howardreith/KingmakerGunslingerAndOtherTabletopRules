using System;
using System.IO;
using System.Linq;
using KingmakerGunslinger.GunChemist;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>Gun Chemist effort 5: the converted bomb discoveries, Precise Bomb and swarms (mission sections 4 and 6).</summary>
    internal static class GunChemistConversionTests
    {
        internal static void CatalogMatchesTheInstalledDiscoveries()
        {
            OrdnanceConversion[] all = OrdnanceConversionCatalog.All;
            Assertions.Equal(12, all.Length, "nine families, Cursed Bomb with four curses");
            Assertions.Equal(9, OrdnanceConversionCatalog.Families().Count(), "nine native discovery families");
            Assertions.True(all.Select(value => value.Code).SequenceEqual(Enumerable.Range(2, 12)),
                "codes 2..13 in catalog order: " + string.Join(",", all.Select(value => value.Code)));
            Assertions.True(all.All(value => OrdnanceModifierCodes.IsKnown(value.Code)) &&
                !OrdnanceModifierCodes.IsKnown(14) && !OrdnanceModifierCodes.IsKnown(-1), "known code range");
            // Native level prerequisites (installed census): Force, Holy, Blinding 8; Dispelling 6; Cursed 12; others none.
            string levels = string.Join(",", OrdnanceConversionCatalog.Families()
                .Select(family => family + "=" + OrdnanceConversionCatalog.Family(family)[0].MinimumLevel));
            Assertions.Equal("acid-bomb=0,force-bomb=8,holy-bomb=8,dispelling-bomb=6,blinding-bomb=8,tanglefoot-bomb=0," +
                "choking-bomb=0,cursed-bomb=12,explosive-bomb=0", levels, "native discovery levels");
            Assertions.Equal(4, OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Force).DieSides, "Force Bomb uses d4");
            Assertions.True(all.Where(value => value.Code != OrdnanceModifierCodes.Force).All(value => value.DieSides == 6),
                "every other conversion keeps d6");
            Assertions.True(!OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Dispelling).DealsAlchemicalDamage &&
                !OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Choking).DealsAlchemicalDamage &&
                all.Count(value => value.DealsAlchemicalDamage) == 10, "Dispelling and Choking exchange the damage");
            Assertions.True(ReferenceEquals(OrdnanceConversionCatalog.PlainFire,
                    OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Unmodified)) &&
                ReferenceEquals(OrdnanceConversionCatalog.PlainFire,
                    OrdnanceConversionCatalog.For(OrdnanceModifierCodes.ExplodingBullet)),
                "the plain infusion and Exploding Bullet deal plain fire");
            Assertions.True(all.All(value => value.NativeFeatureGuid != null && value.NativeFeatureGuid.Length == 32 &&
                value.NativeAbilityGuid != null && value.NativeAbilityGuid.Length == 32), "exact native identities");
            Assertions.Equal(4, OrdnanceConversionCatalog.Family("cursed-bomb").Select(value => value.RiderBuffGuid)
                .Distinct().Count(), "four distinct native curses");
        }

        internal static void DirectAndSplashBranches()
        {
            // Level 8, Intelligence 18: 4 dice + 4; minimum 8.
            const int minimum = 8;
            OrdnanceConversion acid = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Acid);
            Assertions.Equal(13, OrdnanceConversionDamage.Direct(acid, 9, 4, OrdnanceAlignment.Other), "acid direct 9+4");
            Assertions.Equal(minimum, OrdnanceConversionDamage.Splash(acid, minimum, OrdnanceAlignment.Other), "acid splash");
            Assertions.Equal(OrdnanceDirectRider.DelayedAcid, acid.Direct, "the lingering die is direct-only");
            Assertions.Equal(OrdnanceSplashRider.None, acid.Splash, "no lingering die on splash");

            OrdnanceConversion dispelling = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Dispelling);
            Assertions.Equal(0, OrdnanceConversionDamage.Direct(dispelling, 12, 4, OrdnanceAlignment.Evil),
                "no extra damage packet with Dispelling Bomb");
            Assertions.Equal(0, OrdnanceConversionDamage.Splash(dispelling, minimum, OrdnanceAlignment.Evil),
                "no splash target for a direct-only dispel");
            Assertions.True(TargetedDispelPolicy.StopsAfterFirstSuccess && TargetedDispelPolicy.IsCandidate(true, false) &&
                !TargetedDispelPolicy.IsCandidate(false, false) && !TargetedDispelPolicy.IsCandidate(true, true),
                "targeted dispel: one dispelable spell effect");

            OrdnanceConversion blinding = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Blinding);
            Assertions.True(blinding.Direct == OrdnanceDirectRider.BlindOnFailedFortitude &&
                blinding.Splash == OrdnanceSplashRider.DazzleOnFailedReflex, "blindness direct, dazzle splash");
            OrdnanceConversion tanglefoot = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Tanglefoot);
            Assertions.True(tanglefoot.Direct == OrdnanceDirectRider.GlueOnFailedReflex &&
                tanglefoot.Splash == OrdnanceSplashRider.EntangleOnFailedReflex, "immobilized direct, entangled splash");
            Assertions.Equal(OrdnanceConversionCatalog.OneMinuteRounds, OrdnanceConversionCatalog.RiderRoundsFor(tanglefoot, 4),
                "tanglefoot lasts 1 minute");
            OrdnanceConversion choking = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Choking);
            Assertions.Equal(4, OrdnanceConversionCatalog.RiderRoundsFor(choking, 4), "nausea lasts 1 round per die");
            Assertions.True(choking.Splash == OrdnanceSplashRider.NauseaOnFailedFortitude, "choking reaches splash");
            OrdnanceConversion force = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Force);
            Assertions.True(force.Direct == OrdnanceDirectRider.ProneOnFailedReflex && force.Splash == OrdnanceSplashRider.None,
                "prone check is direct-only");
            OrdnanceConversion curse = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.CurseIdiocy);
            Assertions.True(curse.Direct == OrdnanceDirectRider.CurseOnFailedWill &&
                OrdnanceConversionCatalog.RiderRoundsFor(curse, 6) == OrdnanceConversionCatalog.Permanent,
                "a permanent curse on a failed Will save");
            OrdnanceConversion explosive = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Explosive);
            Assertions.True(explosive.Direct == OrdnanceDirectRider.Burning && explosive.Splash == OrdnanceSplashRider.None,
                "burning is direct-only; the radius creates no splash");
        }

        internal static void HolyScaling()
        {
            OrdnanceConversion holy = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Holy);
            Assertions.Equal(0, OrdnanceConversionDamage.Direct(holy, 10, 4, OrdnanceAlignment.Good), "good takes none");
            Assertions.Equal(14, OrdnanceConversionDamage.Direct(holy, 10, 4, OrdnanceAlignment.Evil), "evil takes all");
            Assertions.Equal(7, OrdnanceConversionDamage.Direct(holy, 10, 4, OrdnanceAlignment.Other), "others take half");
            Assertions.Equal(4, OrdnanceConversionDamage.Splash(holy, 8, OrdnanceAlignment.Other), "half the minimum");
            Assertions.True(HolyOrdnanceRules.StaggerApplies(OrdnanceAlignment.Evil) &&
                !HolyOrdnanceRules.StaggerApplies(OrdnanceAlignment.Other) &&
                !HolyOrdnanceRules.StaggerApplies(OrdnanceAlignment.Good), "only an evil direct target saves vs stagger");
        }

        internal static void PreciseBombAndSwarms()
        {
            Assertions.True(PreciseOrdnancePolicy.ReceivesSplash(OrdnanceRiderFlags.None, false), "no Precise Bomb: allies splashed");
            Assertions.True(!PreciseOrdnancePolicy.ReceivesSplash(OrdnanceRiderFlags.PreciseBomb, false), "Precise Bomb spares allies");
            Assertions.True(PreciseOrdnancePolicy.ReceivesSplash(OrdnanceRiderFlags.PreciseBomb, true), "enemies still splashed");
            Assertions.True(OrdnanceSwarmPolicy.BypassesSwarmWeaponResistance(true) &&
                !OrdnanceSwarmPolicy.BypassesSwarmWeaponResistance(false), "only a live infused attack ignores swarm resistance");
        }

        internal static void RecordsCarryOnlyKnownModifiers()
        {
            OrdnanceInfusionRecord cursed = OrdnanceInfusionRecord.Create("chemist", 12, 4,
                OrdnanceModifierCodes.CurseWeakness, OrdnanceRiderFlags.PreciseBomb, 500);
            string rejection;
            OrdnanceInfusionRecord decoded = OrdnanceInfusionRecordCodec.TryDecode("chemist",
                OrdnanceInfusionRecordCodec.Encode(cursed), out rejection);
            Assertions.True(decoded != null && decoded.Equals(cursed), "a curse choice and Precise Bomb round-trip: " + rejection);
            int[] unknown = OrdnanceInfusionRecordCodec.Encode(cursed);
            unknown[OrdnanceInfusionRecordCodec.ModifierSlot] = 14;
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("chemist", unknown, out rejection) == null,
                "an unknown modifier is an invalid layer");
            int[] flags = OrdnanceInfusionRecordCodec.Encode(cursed);
            flags[OrdnanceInfusionRecordCodec.RiderSlot] = 2;
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("chemist", flags, out rejection) == null,
                "an unknown rider flag is an invalid layer");
            Assertions.Equal(OrdnanceModifierCodes.Unmodified,
                StarredModifierPolicy.Applied(OrdnanceModifierCodes.Acid, OrdnanceModifierCodes.ExplodingBullet),
                "two starred choices apply none");
            Assertions.Equal(OrdnanceModifierCodes.CurseIdiocy, StarredModifierPolicy.Applied(OrdnanceModifierCodes.CurseIdiocy),
                "one curse choice applies");
        }

        internal static void IdentitiesAndText()
        {
            Assertions.Equal("CursedBomb.FeebleBody", GunChemistConversionSymbols.Pascal("cursed-bomb.feeble-body"), "pascal");
            string[] symbols = GunChemistConversionSymbols.All().ToArray();
            Assertions.Equal(21, symbols.Length, "nine features and twelve toggles");
            Assertions.Equal(symbols.Length, symbols.Distinct().Count(), "distinct symbols");
            string manifest = File.ReadAllText(Path.Combine(Environment.CurrentDirectory, "blueprints", "blueprints.json"));
            foreach (string symbol in symbols.Concat(new[] { "KMG.GunChemist.StarredModifier.Buff" }))
                Assertions.True(manifest.Split(new[] { "\"" + symbol + "\"" }, StringSplitOptions.None).Length == 2,
                    "exactly one manifest identity for " + symbol);
            foreach (string family in OrdnanceConversionCatalog.Families())
            {
                string text = GunChemistConversionText.Discovery(family);
                int level = OrdnanceConversionCatalog.Family(family)[0].MinimumLevel;
                Assertions.True(text.Contains("Starred") && text.Contains("no bomb is thrown") &&
                    (level == 0 || text.Contains(level + "th level")), "discovery text for " + family);
            }
            Assertions.True(GunChemistConversionText.Toggle(OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Acid))
                .Contains("plain fire"), "the toggle explains the unmodified state");
            Assertions.True(GunChemistConversionText.Discovery("explosive-bomb").Contains("Exploding Bullet"),
                "the explosive exclusion is explained");
        }
    }
}
