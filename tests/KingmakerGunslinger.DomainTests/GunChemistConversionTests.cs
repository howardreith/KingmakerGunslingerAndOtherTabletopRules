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
            Assertions.Equal(11, all.Length, "eight starred families, Cursed Bomb with four curses");
            Assertions.Equal(8, OrdnanceConversionCatalog.Families().Count(), "eight starred native discovery families");
            Assertions.True(all.Select(value => value.Code).SequenceEqual(Enumerable.Range(2, 11)),
                "codes 2..12 in catalog order: " + string.Join(",", all.Select(value => value.Code)));
            Assertions.True(all.All(value => OrdnanceModifierCodes.IsKnown(value.Code)) &&
                !OrdnanceModifierCodes.IsKnown(13) && !OrdnanceModifierCodes.IsKnown(-1), "known code range");
            // Review F2: Dispelling Bomb is not starred; it is an independent rider flag, native level 6.
            Assertions.True(all.All(value => value.FamilyKey != "dispelling-bomb") &&
                OrdnanceConversionCatalog.Dispelling.MinimumLevel == 6 &&
                OrdnanceConversionCatalog.Dispelling.RiderFlag == OrdnanceRiderFlags.DispellingBomb,
                "Dispelling Bomb is unstarred, level 6, a rider flag");
            // Native level prerequisites (installed census): Force, Holy, Blinding 8; Dispelling 6; Cursed 12; others none.
            string levels = string.Join(",", OrdnanceConversionCatalog.Families()
                .Select(family => family + "=" + OrdnanceConversionCatalog.Family(family)[0].MinimumLevel));
            Assertions.Equal("acid-bomb=0,force-bomb=8,holy-bomb=8,blinding-bomb=8,tanglefoot-bomb=0," +
                "choking-bomb=0,cursed-bomb=12,explosive-bomb=0", levels, "native discovery levels");
            Assertions.Equal(4, OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Force).DieSides, "Force Bomb uses d4");
            Assertions.True(all.Where(value => value.Code != OrdnanceModifierCodes.Force).All(value => value.DieSides == 6),
                "every other conversion keeps d6");
            Assertions.True(!OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Choking).DealsAlchemicalDamage &&
                all.Count(value => value.DealsAlchemicalDamage) == 10, "Choking exchanges the damage");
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

            // Review F2: Dispelling exchanges the alchemical damage, direct and splash, whatever starred rider it carries.
            OrdnanceConversion blindingWithDispel = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Blinding);
            Assertions.Equal(0, OrdnanceConversionDamage.Direct(blindingWithDispel, 12, 4, OrdnanceAlignment.Evil,
                OrdnanceRiderFlags.DispellingBomb), "no extra damage packet with Dispelling Bomb");
            Assertions.Equal(0, OrdnanceConversionDamage.Splash(blindingWithDispel, minimum, OrdnanceAlignment.Evil,
                OrdnanceRiderFlags.DispellingBomb), "no splash damage with Dispelling Bomb (the dazzle rider still applies)");
            Assertions.Equal(16, OrdnanceConversionDamage.Direct(blindingWithDispel, 12, 4, OrdnanceAlignment.Evil,
                OrdnanceRiderFlags.PreciseBomb), "Precise Bomb alone changes no damage");
            Assertions.True(DispellingCompatibility.Compatible(OrdnanceModifierCodes.Force) &&
                DispellingCompatibility.Compatible(OrdnanceModifierCodes.Holy) &&
                DispellingCompatibility.Compatible(OrdnanceModifierCodes.Blinding) &&
                DispellingCompatibility.Compatible(OrdnanceModifierCodes.Tanglefoot) &&
                DispellingCompatibility.Compatible(OrdnanceModifierCodes.Choking) &&
                DispellingCompatibility.Compatible(OrdnanceModifierCodes.CurseIdiocy) &&
                !DispellingCompatibility.Compatible(OrdnanceModifierCodes.Acid) &&
                !DispellingCompatibility.Compatible(OrdnanceModifierCodes.Explosive) &&
                !DispellingCompatibility.Compatible(OrdnanceModifierCodes.ExplodingBullet),
                "Dispelling coexists with rider discoveries, not with damage discoveries");
            Assertions.True(TargetedDispelPolicy.IsCandidate(true, false) &&
                !TargetedDispelPolicy.IsCandidate(false, false) && !TargetedDispelPolicy.IsCandidate(true, true),
                "targeted dispel: dispelable spell effects only");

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
                OrdnanceModifierCodes.CurseWeakness, OrdnanceRiderFlags.PreciseBomb | OrdnanceRiderFlags.DispellingBomb, 500);
            string rejection;
            OrdnanceInfusionRecord decoded = OrdnanceInfusionRecordCodec.TryDecode("chemist",
                OrdnanceInfusionRecordCodec.Encode(cursed), out rejection);
            Assertions.True(decoded != null && decoded.Equals(cursed), "a curse choice and Precise Bomb round-trip: " + rejection);
            int[] unknown = OrdnanceInfusionRecordCodec.Encode(cursed);
            unknown[OrdnanceInfusionRecordCodec.ModifierSlot] = 13;
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("chemist", unknown, out rejection) == null,
                "an unknown modifier is an invalid layer");
            int[] flags = OrdnanceInfusionRecordCodec.Encode(cursed);
            flags[OrdnanceInfusionRecordCodec.RiderSlot] = 4;
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("chemist", flags, out rejection) == null,
                "an unknown rider flag is an invalid layer");
            int[] incompatible = OrdnanceInfusionRecordCodec.Encode(OrdnanceInfusionRecord.Create("chemist", 12, 4,
                OrdnanceModifierCodes.Holy, OrdnanceRiderFlags.DispellingBomb, 500));
            incompatible[OrdnanceInfusionRecordCodec.ModifierSlot] = OrdnanceModifierCodes.Acid;
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("chemist", incompatible, out rejection) == null,
                "Dispelling with Acid is an invalid layer");
            Assertions.True(OrdnanceInfusionRecordCodec.TryDecode("chemist", OrdnanceInfusionRecordCodec.Encode(
                OrdnanceInfusionRecord.Create("chemist", 6, 2, OrdnanceModifierCodes.Unmodified, OrdnanceRiderFlags.DispellingBomb,
                    10)), out rejection) != null, "Dispelling alone persists");
            Assertions.Equal(OrdnanceModifierCodes.Unmodified,
                StarredModifierPolicy.Applied(OrdnanceModifierCodes.Acid, OrdnanceModifierCodes.ExplodingBullet),
                "two starred choices apply none");
            Assertions.Equal(OrdnanceModifierCodes.CurseIdiocy, StarredModifierPolicy.Applied(OrdnanceModifierCodes.CurseIdiocy),
                "one curse choice applies");
        }

        /// <summary>Review F3: one d20 for the hit, tested against eligible effects in descending caster-level order, stopping
        /// after one actual removal.</summary>
        internal static void SingleRollTargetedDispel()
        {
            var basic = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Unmodified);
            var blind = OrdnanceConversionCatalog.For(OrdnanceModifierCodes.Blinding);
            string successLine = OrdnancePresentation.ConvertedDelivery("A", "B", "C", basic, 4, 3, 0,
                DispelOutcome.Removed, "none").Text;
            Assertions.True(successLine.Contains("removed one effect") && !successLine.Contains("damage") &&
                !successLine.Contains("4d6"), "dispelling exchanges the packet");
            string paired = OrdnancePresentation.ConvertedDelivery("A", "B", "C", blind, 4, 3, 0,
                DispelOutcome.Failed, "saved").Text;
            Assertions.True(paired.Contains("failed to remove") && paired.Contains("saved against Blinding Bomb") &&
                !paired.Contains("damage"), "independent rider and dispel outcomes");
            Assertions.True(OrdnancePresentation.ConvertedDelivery("A", "B", "C", blind, 4, 3, 0,
                DispelOutcome.NoEligibleEffect, "blind:4r").Text.Contains("no spell to dispel"), "no dispel target");
            Assertions.True(OrdnancePresentation.ConvertedDelivery("A", "B", "C", basic, 4, 3, 0,
                DispelOutcome.None, "none").Text.Contains("0 fire damage (4d6+3)"), "resisted fire remains damage");

            // Alchemist 8, d20 10: check 18 beats an effect of caster level 7 or less.
            var tried = new System.Collections.Generic.List<int>();
            int removed = TargetedDispelPolicy.Resolve(8, 10, new[] { 12, 7, 5, 3 }, index => { tried.Add(index); return true; });
            Assertions.Equal(1, removed, "the highest effect the one check beats is removed");
            Assertions.Equal("1", string.Join(",", tried), "the caster level 12 effect is not dispatched; stop after one removal");
            tried.Clear();
            removed = TargetedDispelPolicy.Resolve(8, 10, new[] { 12, 7, 5, 3 }, index => { tried.Add(index); return index == 2; });
            Assertions.Equal(2, removed, "a dispatch that removed nothing moves on with the same check");
            Assertions.Equal("1,2", string.Join(",", tried), "no reroll: the same check is carried");
            Assertions.Equal(-1, TargetedDispelPolicy.Resolve(1, 2, new[] { 9, 5 }, index => true), "a low check removes nothing");
            Assertions.True(TargetedDispelPolicy.Beats(8, 10, 7) && !TargetedDispelPolicy.Beats(8, 10, 8), "d20 + CL >= 11 + effect CL");
            // Review F13: the dispeller's own spell succeeds automatically; an otherwise identical foreign effect does not.
            tried.Clear();
            removed = TargetedDispelPolicy.Resolve(12, 1, new[] { 12, 12 }, new[] { false, true },
                index => { tried.Add(index); return true; });
            Assertions.Equal(1, removed, "chemist 12, d20 1, the chemist's own caster level 12 effect is removed");
            Assertions.Equal("1", string.Join(",", tried), "the identical foreign effect (13 vs 23) is not dispatched");
            Assertions.Equal(-1, TargetedDispelPolicy.Resolve(12, 1, new[] { 12, 12 }, new[] { false, false }, index => true),
                "foreign control: the same effects without the own-caster exception stay");
            tried.Clear();
            removed = TargetedDispelPolicy.Resolve(12, 1, new[] { 20, 9, 3 }, new[] { false, true, true },
                index => { tried.Add(index); return true; });
            Assertions.Equal(1, removed, "descending order kept: the highest own effect, one removal");
            Assertions.Equal("1", string.Join(",", tried), "stop after one removal");
            Assertions.True(TargetedDispelPolicy.Succeeds(1, 1, 30, true) && !TargetedDispelPolicy.Succeeds(1, 1, 30, false),
                "own-spell exception independent of the numbers");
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

            string dispelling = GunChemistConversionText.Discovery(OrdnanceConversionCatalog.Dispelling.Key);
            string dispelToggle = GunChemistConversionText.DispellingToggle();
            Assertions.True(!dispelling.Contains("*") && !dispelToggle.Contains("*") &&
                dispelling.Contains("alchemist level 6") && dispelling.Contains("1d20") &&
                dispelling.Contains("DC 11") && dispelling.Contains("highest caster level first") &&
                dispelling.Contains("own spells") && dispelToggle.Contains("one spell on a direct hit"),
                "unstarred Dispelling uses one roll, honors the caster exception and ends at most one spell");
            foreach (string text in new[] { dispelling, dispelToggle })
                Assertions.True(text.Contains("Scatter Shot") && text.Contains("Dragon’s Breath") &&
                    text.Contains("Acid Bomb") && text.Contains("Explosive Bombs") && text.Contains("Exploding Bullet"),
                    "Dispelling describes its cone limits and three incompatible discoveries");
            foreach (string family in OrdnanceConversionCatalog.Families())
            {
                string text = GunChemistConversionText.Discovery(family);
                int level = OrdnanceConversionCatalog.Family(family)[0].MinimumLevel;
                Assertions.True(text.Contains("*") && text.Contains("one starred discovery") &&
                    (level == 0 ? !text.Contains("Requires alchemist level") : text.Contains("alchemist level " + level)),
                    "star and level requirement for " + family);
            }
            Assertions.True(GunChemistConversionText.Discovery("explosive-bomb").Contains("Exploding Bullet"),
                "the explosive exclusion is explained");

            CheckToggle(OrdnanceModifierCodes.Acid, "1d6 acid damage", "one round later");
            CheckToggle(OrdnanceModifierCodes.Force, "force damage", "d4s", "prone", "Reflex");
            CheckToggle(OrdnanceModifierCodes.Holy, "evil", "half", "none to good", "staggers", "1 round", "Fortitude");
            CheckToggle(OrdnanceModifierCodes.Blinding, "blinds", "1 minute", "Fortitude", "splash dazzles", "Reflex");
            CheckToggle(OrdnanceModifierCodes.Tanglefoot, "entangle", "splash", "1 minute", "Reflex", "glues", "break free");
            CheckToggle(OrdnanceModifierCodes.Choking, "replace", "nauseate", "splash", "1 round per ordnance die", "Fortitude");
            CheckToggle(OrdnanceModifierCodes.CurseDeterioration, "−4", "attack rolls", "saving throws", "ability checks", "skill checks");
            CheckToggle(OrdnanceModifierCodes.CurseFeebleBody, "−6", "Constitution");
            CheckToggle(OrdnanceModifierCodes.CurseIdiocy, "−6", "Intelligence", "Wisdom", "Charisma");
            CheckToggle(OrdnanceModifierCodes.CurseWeakness, "−6", "Strength", "Dexterity");
            CheckToggle(OrdnanceModifierCodes.Explosive, "1d6 fire damage each round", "Reflex");
        }

        private static void CheckToggle(int code, params string[] effects)
        {
            OrdnanceConversion choice = OrdnanceConversionCatalog.For(code);
            string text = GunChemistConversionText.Toggle(choice);
            Assertions.True(text.Contains("*"), "starred choice " + choice.Key);
            Assertions.Equal(!DispellingCompatibility.Compatible(code), text.Contains("Incompatible with Dispelling Bomb"),
                "dispelling compatibility for " + choice.Key);
            foreach (string effect in effects)
                Assertions.True(text.Contains(effect), choice.Key + " missing " + effect);
            if (choice.Direct == OrdnanceDirectRider.CurseOnFailedWill)
                Assertions.True(text.Contains("Will") && text.Contains("until the curse is removed"),
                    "curse save and duration for " + choice.Key);
        }
    }
}
