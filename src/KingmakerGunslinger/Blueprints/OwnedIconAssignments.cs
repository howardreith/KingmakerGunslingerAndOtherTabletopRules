using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;

namespace KingmakerGunslinger.Blueprints
{
    // Exact owned presentation only. The authoring catalog validates this table;
    // it is never read by the running mod. No recursive or native-donor mapping.
    internal static class OwnedIconAssignments
    {
        internal sealed class Binding
        {
            internal Binding(string symbol, string key, Type type)
            { Symbol = symbol; Key = key; BlueprintType = type; }
            internal string Symbol { get; private set; }
            internal string Key { get; private set; }
            internal Type BlueprintType { get; private set; }
            internal bool IsCharacterTrait => Symbol.StartsWith("KMG.ElementalRaces.CharacterTraits.", StringComparison.Ordinal);
            internal bool IsMagicCircle => Symbol.StartsWith("KMG.Spells.MagicCircle.", StringComparison.Ordinal);
            internal bool IsStrategic => Symbol.StartsWith("KMG.Spells.", StringComparison.Ordinal) && !IsMagicCircle && !IsLateBlackTentacles;
            // Registered on the first update after the core bootstrap by BlackTentaclesModule, which applies these itself.
            internal bool IsLateBlackTentacles => Symbol.StartsWith("KMG.Spells.BlackTentacles.", StringComparison.Ordinal);
            // Registered after core bootstrap by TurnUndeadModule, which applies
            // these bindings itself through ApplyTurnUndead.
            internal bool IsTurnUndead => Symbol.StartsWith("KMG.Feats.TurnUndead.", StringComparison.Ordinal);
            // Registered on the first UMM update by GritFeatsModule, QuickDrawModule and DualPistolSelection, which
            // apply these bindings themselves through ApplyLate once their blueprints are configured.
            // Registered on a later UMM update by GunChemistModule, which applies these bindings itself through
            // ApplyGunChemist once every Gun Chemist identity is registered and validated.
            internal bool IsLateGunChemist => Symbol.StartsWith("KMG.GunChemist.", StringComparison.Ordinal);
            internal bool IsLateDualPistols => Symbol == "KMG.Feats.QuickDraw" || Symbol == "KMG.Feats.ExtraGrit" ||
                Symbol == "KMG.Feats.GunTwirling" || Symbol == "KMG.Feats.SignatureDeed" || Symbol == "KMG.Feats.SnapShot" || Symbol == "KMG.Feats.SwordAndPistol" ||
                Symbol.StartsWith("KMG.Feats.SignatureDeed.", StringComparison.Ordinal) || Symbol.StartsWith("KMG.Feats.GunTwirling.", StringComparison.Ordinal) ||
                Symbol.StartsWith("KMG.DualPistols.", StringComparison.Ordinal);
            // Registered on the first UMM update by DoubleBarreledFirearms, which applies these itself through ApplyLate.
            internal bool IsLateDoubleBarreled => Symbol == "KMG.Firearms.SwitchBarrel" || Symbol == "KMG.Firearms.FireBothBarrels" || Symbol.StartsWith("KMG.Firearms.DoubleBarreled", StringComparison.Ordinal);

            // Registered on the first UMM update by DeadeyeIntent, which applies it itself through ApplyLate.
            internal bool IsLateDeadeye => Symbol == "KMG.Deeds.DeadeyeCancelAbility";

            // Registered on the first UMM update by GraveslingerBlueprints, which applies these itself through ApplyLate.
            internal bool IsLateGraveslinger => Symbol.StartsWith("KMG.Graveslinger.", StringComparison.Ordinal);

            internal BlueprintScriptableObject Resolve(LibraryScriptableObject library,
                BlueprintManifest manifest)
            {
                string guid = manifest.ResolveActive(Symbol, BlueprintType).Id.Value;
                BlueprintScriptableObject value;
                if (!library.BlueprintsByAssetId.TryGetValue(guid, out value) ||
                    value == null || value.AssetGuid != guid || value.GetType() != BlueprintType)
                    throw new InvalidOperationException("Missing exact owned icon consumer: " + Symbol);
                return value;
            }
        }

        private static readonly Binding[] Entries = {
            new Binding("KMG.Gunsmithing.CraftBasicAmmunition", "craft-basic-ammunition", typeof(BlueprintAbility)),
            new Binding("KMG.Gunsmithing.CraftPaperCartridges", "craft-paper-cartridges", typeof(BlueprintAbility)),
            // Gun Chemist mission art (E7): exact late consumers, bound by ApplyGunChemist.
            new Binding("KMG.GunChemist.AlchemicalOrdnance.Feature", "alchemical-ordnance", typeof(BlueprintFeature)),
            new Binding("KMG.GunChemist.InfuseNextReload.Ability", "alchemical-ordnance", typeof(BlueprintActivatableAbility)),
            new Binding("KMG.GunChemist.Gunsmith.Feature", "ordnance-clear", typeof(BlueprintFeature)),
            new Binding("KMG.GunChemist.ClearMisfire.Ability", "ordnance-clear", typeof(BlueprintAbility)),
            new Binding("KMG.GunChemist.CartridgeSavant.Feature", "cartridge-savant", typeof(BlueprintFeature)),
            new Binding("KMG.GunChemist.RepeatFire.Selection", "repeat-fire", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.GunChemist.RepeatFire.CombatFeatSelection", "repeat-fire", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.GunChemist.ChemicalStability.Feature", "chemical-stability", typeof(BlueprintFeature)),
            new Binding("KMG.GunChemist.ExplodingBullet.Feature", "exploding-bullet", typeof(BlueprintFeature)),
            new Binding("KMG.GunChemist.ExplodingBullet.Ability", "exploding-bullet", typeof(BlueprintActivatableAbility)),
            new Binding("KMG.GunChemist.FastOrdnance.Feature", "fast-ordnance", typeof(BlueprintFeature)),
            new Binding("KMG.GunChemist.InfuseFullAttack.Ability", "fast-ordnance", typeof(BlueprintActivatableAbility)),
            new Binding("KMG.GunChemist.FlareCartridge", "flare-cartridge", typeof(BlueprintItem)),
            new Binding("KMG.GunChemist.CraftAmmunition", "craft-ammunition", typeof(BlueprintAbility)),
            new Binding("KMG.GunChemist.CraftFlareCartridges", "craft-flare-cartridges", typeof(BlueprintAbility)),
            new Binding("KMG.GunChemist.UseFlareCartridges", "flare-cartridge", typeof(BlueprintActivatableAbility)),
            new Binding("KMG.GunChemist.DragonsBreathCartridge", "dragons-breath-cartridge", typeof(BlueprintItem)),
            new Binding("KMG.GunChemist.CraftDragonsBreathCartridges", "craft-dragons-breath-cartridges", typeof(BlueprintAbility)),
            new Binding("KMG.GunChemist.UseDragonsBreathCartridges", "dragons-breath-cartridge", typeof(BlueprintActivatableAbility)),
            new Binding("KMG.GunChemist.DragonsBreathCone", "dragons-breath-cone", typeof(BlueprintAbility)),
            new Binding("KMG.Summoning.Special.Bulette.Leap", "bulette-leap", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.CharacterTraits.FieryGlare.Feature", "fiery-glare", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.CharacterTraits.FieryGlare.Toggle", "fiery-glare", typeof(BlueprintActivatableAbility)),
            new Binding("KMG.ElementalRaces.CharacterTraits.StoicDignity.Feature", "stoic-dignity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.CharacterTraits.AerialObserver.Feature", "aerial-observer", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.CharacterTraits.Whiteout.Feature", "whiteout", typeof(BlueprintFeature)),
            new Binding("KMG.Summoning.Special.Crocodile.CombatTraits", "crocodilian-death-roll", typeof(BlueprintBuff)),
            new Binding("KMG.Summoning.Special.DireCrocodile.CombatTraits", "crocodilian-death-roll", typeof(BlueprintBuff)),
            new Binding("KMG.Summoning.Special.Crocodile.Sprint", "crocodilian-sprint", typeof(BlueprintAbility)),
            new Binding("KMG.Summoning.Special.Crocodile.SprintState", "crocodilian-sprint", typeof(BlueprintBuff)),
            new Binding("KMG.Summoning.Special.Crocodile.SprintCooldown", "crocodilian-sprint", typeof(BlueprintBuff)),
            new Binding("KMG.Summoning.Special.DireCrocodile.Sprint", "crocodilian-sprint", typeof(BlueprintAbility)),
            new Binding("KMG.Summoning.Special.DireCrocodile.SprintState", "crocodilian-sprint", typeof(BlueprintBuff)),
            new Binding("KMG.Summoning.Special.DireCrocodile.SprintCooldown", "crocodilian-sprint", typeof(BlueprintBuff)),
            new Binding("KMG.Summoning.Special.DireCrocodile.Swallowed", "dire-crocodile-swallowed", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Ifrit.Race", "general-ifrit", typeof(BlueprintRace)),
            new Binding("KMG.ElementalRaces.Ifrit.FireResistance", "fire-resistance", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Ifrit.FireAffinity", "fire-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Oread.Race", "general-oread", typeof(BlueprintRace)),
            new Binding("KMG.ElementalRaces.Oread.AcidResistance", "acid-resistance", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Oread.AcidAffinity", "acid-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Sylph.Race", "general-sylph", typeof(BlueprintRace)),
            new Binding("KMG.ElementalRaces.Sylph.ElectricityResistance", "electricity-resistance", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Sylph.AirAffinity", "air-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Undine.Race", "general-undine", typeof(BlueprintRace)),
            new Binding("KMG.ElementalRaces.Undine.ColdResistance", "cold-resistance", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Undine.WaterAffinity", "water-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Undine.HydraulicPushFeature", "hydraulic-push", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Undine.HydraulicPushAbility", "hydraulic-push", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Ifrit.HeritageSelection", "general-ifrit", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Oread.HeritageSelection", "general-oread", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Sylph.HeritageSelection", "general-sylph", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Undine.HeritageSelection", "general-undine", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Ifrit.Heritage.General", "general-ifrit", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Ifrit.Heritage.Lavasoul", "lavasoul", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Ifrit.Heritage.Sunsoul", "sunsoul", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Oread.Heritage.General", "general-oread", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Oread.Heritage.Gemsoul", "gemsoul", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Oread.Heritage.Ironsoul", "ironsoul", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Sylph.Heritage.General", "general-sylph", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Sylph.Heritage.Smokesoul", "smokesoul", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Sylph.Heritage.Stormsoul", "stormsoul", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Undine.Heritage.General", "general-undine", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Undine.Heritage.Mistsoul", "mistsoul", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Undine.Heritage.Rimesoul", "rimesoul", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Ifrit.Lavasoul.MagmaAffinity", "magma-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Ifrit.Sunsoul.SolarAffinity", "solar-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Oread.Gemsoul.CrystalAffinity", "crystal-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Oread.Ironsoul.MetalAffinity", "metal-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Sylph.Smokesoul.SmokeAffinity", "smoke-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Sylph.Stormsoul.LightningAffinity", "lightning-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Undine.Mistsoul.MistAffinity", "mist-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Undine.Rimesoul.IceAffinity", "ice-affinity", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Oread.Ironsoul.UnerringWeaponFeature", "unerring-weapon", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Oread.Ironsoul.UnerringWeaponAbility", "unerring-weapon", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Undine.Rimesoul.ChillTouchFeature", "chill-touch", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Undine.Rimesoul.ChillTouchAbility", "chill-touch", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Oread.Ironsoul.UnerringWeaponPrimaryAbility", "unerring-weapon-primary", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Oread.Ironsoul.UnerringWeaponSecondaryAbility", "unerring-weapon-secondary", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Undine.Rimesoul.ChillTouchDeliveryAbility", "chill-touch", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Feats.ElementalStrike", "elemental-strike", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.ScorchingWeapons", "scorching-weapons", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.InnerFlame", "inner-flame", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.BlazingAura", "blazing-aura", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.Firesight", "firesight", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.AiryStep", "airy-step", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.WingsOfAir", "wings-of-air", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.CloudGazer", "cloud-gazer", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.InnerBreath", "inner-breath", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.HydraulicManeuver", "hydraulic-maneuver", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.TritonPortal", "triton-portal", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Feats.ElementalStrike.Ability", "elemental-strike", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Feats.ElementalStrike.Buff", "elemental-strike", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Feats.ScorchingWeapons.Ability", "scorching-weapons", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Feats.ScorchingWeapons.Buff", "scorching-weapons", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Feats.BlazingAura.Ability", "blazing-aura", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Feats.BlazingAura.Buff", "blazing-aura", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Feats.WingsOfAir.Buff", "wings-of-air", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Feats.HydraulicManeuver.Ability", "hydraulic-maneuver", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Feats.HydraulicManeuver.BullRushAbility", "hydraulic-bull-rush", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Feats.HydraulicManeuver.DisarmAbility", "hydraulic-disarm", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Feats.HydraulicManeuver.TripAbility", "hydraulic-trip", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Feats.HydraulicManeuver.DirtyTrickBlindAbility", "hydraulic-blind", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Feats.TritonPortal.Ability", "triton-portal", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.EnergyResistanceSelection", "ifrit-energy-resistance-selection", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.ElementalAffinitySelection", "ifrit-elemental-affinity-selection", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.RacialSpellLikeAbilitySelection", "ifrit-racial-spell-like-ability-selection", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Traits.Oread.EnergyResistanceSelection", "oread-energy-resistance-selection", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Traits.Oread.ElementalAffinitySelection", "oread-elemental-affinity-selection", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Traits.Oread.RacialSpellLikeAbilitySelection", "oread-racial-spell-like-ability-selection", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.EnergyResistanceSelection", "sylph-energy-resistance-selection", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.ElementalAffinitySelection", "sylph-elemental-affinity-selection", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.RacialSpellLikeAbilitySelection", "sylph-racial-spell-like-ability-selection", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Traits.Undine.RacialSpellLikeAbilitySelection", "undine-racial-spell-like-ability-selection", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.EnergyResistance.Retain", "ifrit-energy-resistance-selection", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.ElementalAffinity.Retain", "ifrit-elemental-affinity-selection", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.RacialSpellLikeAbility.Retain", "ifrit-racial-spell-like-ability-selection", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Oread.EnergyResistance.Retain", "oread-energy-resistance-selection", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Oread.ElementalAffinity.Retain", "oread-elemental-affinity-selection", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Oread.RacialSpellLikeAbility.Retain", "oread-racial-spell-like-ability-selection", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.EnergyResistance.Retain", "sylph-energy-resistance-selection", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.ElementalAffinity.Retain", "sylph-elemental-affinity-selection", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.RacialSpellLikeAbility.Retain", "sylph-racial-spell-like-ability-selection", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Undine.RacialSpellLikeAbility.Retain", "undine-racial-spell-like-ability-selection", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.WildfireHeart", "wildfire-heart", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.BrazenFlame", "brazen-flame", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.FireInTheBlood", "fire-in-the-blood", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.EfreetiMagic", "efreeti-magic", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.ForgeHardened", "forge-hardened", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.FireInsight", "fire-insight", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Oread.CrystallineForm", "crystalline-form", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Oread.EarthInsight", "earth-insight", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Oread.GraniteSkin", "granite-skin", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Oread.StoneInTheBlood", "stone-in-the-blood", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Oread.TreacherousEarth", "treacherous-earth", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.AirInsight", "air-insight", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.BreezeKissed", "breeze-kissed", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.LikeTheWind", "like-the-wind", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.Secretive", "secretive", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.StormInTheBlood", "storm-in-the-blood", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.ThunderousResilience", "thunderous-resilience", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.WhisperingWind", "whispering-wind", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Undine.AcidBreath", "acid-breath", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Undine.NereidFascination", "nereid-fascination", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Undine.OozeBreath", "ooze-breath", typeof(BlueprintFeature)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.FireInTheBlood.FastHealingBuff", "fire-in-the-blood", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Traits.Oread.StoneInTheBlood.FastHealingBuff", "stone-in-the-blood", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.StormInTheBlood.FastHealingBuff", "storm-in-the-blood", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Traits.Ifrit.EfreetiMagic.Ability", "efreeti-magic", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Oread.CrystallineForm.ArmedBuff", "deflect-next-ray", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Traits.Oread.CrystallineForm.Mode", "deflect-next-ray", typeof(BlueprintActivatableAbility)),
            new Binding("KMG.ElementalRaces.Traits.Undine.AcidBreath.Ability", "acid-breath", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Undine.OozeBreath.Ability", "ooze-breath", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.BreezeKissed.Gust", "breeze-gust", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.BreezeKissed.BullRush", "breeze-bull-rush", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.BreezeKissed.Trip", "breeze-trip", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.BreezeKissed.CalmedBuff", "calm-winds", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.BreezeKissed.CalmWinds", "calm-winds", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Sylph.BreezeKissed.RenewWinds", "renew-winds", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.Teleport.Ability", "teleport", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.GreaterTeleport.Ability", "greater-teleport", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.WordOfRecall.Ability", "word-of-recall", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Undine.NereidFascination.Ability", "nereid-fascination", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Undine.NereidFascination.FascinatedBuff", "nereid-fascination", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Traits.Undine.NereidFascination.ShakeFreeAbility", "shake-free", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Undine.NereidFascination.AssistanceBuff", "shake-free", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Traits.Undine.NereidFascination.AuraBuff", "nereid-fascination", typeof(BlueprintBuff)),
            new Binding("KMG.ElementalRaces.Traits.Oread.TreacherousEarth.Ability", "treacherous-earth", typeof(BlueprintAbility)),
            new Binding("KMG.ElementalRaces.Traits.Oread.TreacherousEarth.TerrainBuff", "treacherous-earth", typeof(BlueprintBuff)),
            // Scroll ITEMS composite the exact native scroll shell with the
            // approved spell painting as the inner emblem. The spell Ability
            // bindings above keep the bare approved paintings.
            new Binding("KMG.Spells.Teleport.Scroll", "scroll-of-teleport", typeof(BlueprintItemEquipmentUsable)),
            new Binding("KMG.Spells.GreaterTeleport.Scroll", "scroll-of-greater-teleport", typeof(BlueprintItemEquipmentUsable)),
            new Binding("KMG.Spells.WordOfRecall.Scroll", "scroll-of-word-of-recall", typeof(BlueprintItemEquipmentUsable)),
            new Binding("KMG.Spells.MagicCircle.Family", "magic-circle-against-evil", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.PaladinFamily", "magic-circle-against-evil", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.AntipaladinFamily", "magic-circle-against-good", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.Evil.Ability", "magic-circle-against-evil", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.Evil.TouchDelivery", "magic-circle-against-evil", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.Evil.Carrier", "magic-circle-against-evil", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.MagicCircle.Evil.Recipient", "magic-circle-against-evil", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.MagicCircle.Evil.Scroll", "scroll-of-magic-circle-against-evil", typeof(BlueprintItemEquipmentUsable)),
            new Binding("KMG.Spells.MagicCircle.Good.Ability", "magic-circle-against-good", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.Good.TouchDelivery", "magic-circle-against-good", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.Good.Carrier", "magic-circle-against-good", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.MagicCircle.Good.Recipient", "magic-circle-against-good", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.MagicCircle.Good.Scroll", "scroll-of-magic-circle-against-good", typeof(BlueprintItemEquipmentUsable)),
            new Binding("KMG.Spells.MagicCircle.Law.Ability", "magic-circle-against-law", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.Law.TouchDelivery", "magic-circle-against-law", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.Law.Carrier", "magic-circle-against-law", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.MagicCircle.Law.Recipient", "magic-circle-against-law", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.MagicCircle.Law.Scroll", "scroll-of-magic-circle-against-law", typeof(BlueprintItemEquipmentUsable)),
            new Binding("KMG.Spells.MagicCircle.Chaos.Ability", "magic-circle-against-chaos", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.Chaos.TouchDelivery", "magic-circle-against-chaos", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.MagicCircle.Chaos.Carrier", "magic-circle-against-chaos", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.MagicCircle.Chaos.Recipient", "magic-circle-against-chaos", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.MagicCircle.Chaos.Scroll", "scroll-of-magic-circle-against-chaos", typeof(BlueprintItemEquipmentUsable)),
            // Turn Undead: the feat emblem on the selectable feat and its learned
            // fact; the painted action on every executable source action and
            // menu child. The flight buff keeps the native Fear condition icon.
            new Binding("KMG.Feats.TurnUndead.Feat", "turn-undead-feat", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.TurnUndead.Cleric.Ability", "turn-undead-action", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.TurnUndead.Cleric.MenuChild", "turn-undead-action", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.TurnUndead.Paladin.Ability", "turn-undead-action", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.TurnUndead.Paladin.MenuChild", "turn-undead-action", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.TurnUndead.Hospitaler.Ability", "turn-undead-action", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.TurnUndead.Hospitaler.MenuChild", "turn-undead-action", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.TurnUndead.Empyreal.Ability", "turn-undead-action", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.TurnUndead.Empyreal.MenuChild", "turn-undead-action", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.TurnUndead.PaladinExtra.MenuChild", "turn-undead-action", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.GunTwirling", "gun-twirling", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.GunTwirling.Feint", "gun-twirling", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.GunTwirling.FeintTarget", "gun-twirling", typeof(BlueprintBuff)),
            new Binding("KMG.Feats.QuickDraw", "quick-draw", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.ExtraGrit", "extra-grit", typeof(BlueprintFeature)),
            new Binding("KMG.DualPistols.UseOffHandPistol", "use-off-hand-pistol", typeof(BlueprintActivatableAbility)),
            new Binding("KMG.Firearms.DoubleBarreledPistolItem", "double-barreled-pistol", typeof(BlueprintItemWeapon)),
            new Binding("KMG.Firearms.DoubleBarreledMusketItem", "double-barreled-musket", typeof(BlueprintItemWeapon)),
            new Binding("KMG.Firearms.SwitchBarrel", "switch-barrel", typeof(BlueprintAbility)),
            new Binding("KMG.Firearms.FireBothBarrels", "fire-both-barrels", typeof(BlueprintAbility)),
            new Binding("KMG.Deeds.DeadeyeCancelAbility", "cancel-deadeye", typeof(BlueprintAbility)),
            new Binding("KMG.Feats.SignatureDeed", "signature-deed", typeof(BlueprintFeatureSelection)),
            new Binding("KMG.Feats.SignatureDeed.Used", "signature-deed", typeof(BlueprintBuff)),
            new Binding("KMG.Feats.SignatureDeed.Deadeye", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.GunslingersDodge", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.QuickClear", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.PistolWhip", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.DeadShot", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.Targeting", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.BleedingWound", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.ExpertLoading", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.MenacingShot", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.CheatDeath", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.DeathsShot", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.StunningShot", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.FocusedAim", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SignatureDeed.TwinShotKnockdown", "signature-deed", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SnapShot", "snap-shot", typeof(BlueprintFeature)),
            new Binding("KMG.Feats.SwordAndPistol", "sword-and-pistol", typeof(BlueprintFeature)),
            new Binding("KMG.Graveslinger.GhostbaneBullet", "ghostbane-bullet", typeof(BlueprintItem)),
            new Binding("KMG.Graveslinger.PrepareGhostbane", "prepare-ghostbane", typeof(BlueprintAbility)),
            new Binding("KMG.Graveslinger.UseGhostbane", "ghostbane-bullet", typeof(BlueprintActivatableAbility)),
            new Binding("KMG.Graveslinger.GhostbaneShot", "ghostbane-bullet", typeof(BlueprintFeature)),
            new Binding("KMG.Graveslinger.SupernaturalAwareness", "supernatural-awareness", typeof(BlueprintFeature)),
            new Binding("KMG.Graveslinger.EctoplasmicAnchor", "ectoplasmic-anchor", typeof(BlueprintFeature)),
            new Binding("KMG.Graveslinger.Semicorporeal", "ectoplasmic-anchor", typeof(BlueprintBuff)),
            new Binding("KMG.Graveslinger.UndeadHunter", "undead-hunter", typeof(BlueprintFeature)),
            new Binding("KMG.Graveslinger.StaggeringShot", "staggering-shot", typeof(BlueprintFeature)),
            new Binding("KMG.Spells.BlackTentacles.Spell", "black-tentacles", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.BlackTentacles.Control", "black-tentacles", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.BlackTentacles.Terrain", "black-tentacles", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.BlackTentacles.Held", "held-by-black-tentacles", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.BlackTentacles.BreakFree", "break-grapple", typeof(BlueprintAbility)),
            new Binding("KMG.Spells.BlackTentacles.KeepStruggling", "keep-breaking-grapple", typeof(BlueprintActivatableAbility)),
            new Binding("KMG.Spells.BlackTentacles.KeepStruggling.Buff", "keep-breaking-grapple", typeof(BlueprintBuff)),
            new Binding("KMG.Spells.BlackTentacles.Scroll", "scroll-of-black-tentacles", typeof(BlueprintItemEquipmentUsable)),
        };

        internal static IEnumerable<Binding> Bindings => Entries;
        internal static IEnumerable<string> IconKeys => Entries.Select(value => value.Key)
            .Distinct(StringComparer.Ordinal);

        internal static void Apply(LibraryScriptableObject library,
            BlueprintManifest manifest, bool strategicIdentitiesRegistered)
        {
            if (library == null || manifest == null) throw new ArgumentNullException("library/manifest");
            // Preserve the existing independent Teleportation registration failure
            // boundary. An OFF module still registers its save-hydration identities.
            var targets = Entries.Where(value => !value.IsTurnUndead && !value.IsLateDualPistols && !value.IsLateDoubleBarreled && !value.IsLateDeadeye && !value.IsLateGraveslinger && !value.IsLateGunChemist && !value.IsLateBlackTentacles && (!value.IsCharacterTrait || KingmakerGunslinger.ElementalRaces.ElementalCharacterTraitPublicationCoordinator.GraphRegistered) && (!value.IsStrategic || strategicIdentitiesRegistered) &&
                    (!value.IsMagicCircle || KingmakerGunslinger.Bootstrap.BlueprintBootstrap.MagicCircles != null))
                .Select(value => new { Blueprint = value.Resolve(library, manifest),
                    Icon = ProjectAssetIcons.RequireIcon(value.Key) }).ToArray();
            ApplyTargets(targets.Select(value => new KeyValuePair<BlueprintScriptableObject, UnityEngine.Sprite>(
                value.Blueprint, value.Icon)));
        }

        /// <summary>Applies the exact Turn Undead bindings once its identities exist.</summary>
        internal static void ApplyTurnUndead(BlueprintRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            var targets = Entries.Where(value => value.IsTurnUndead)
                .Select(value => new { Blueprint = registry.FindRegistered(value.Symbol), value.Key })
                .Where(value => value.Blueprint != null)
                .Select(value => new KeyValuePair<BlueprintScriptableObject, UnityEngine.Sprite>(
                    value.Blueprint, ProjectAssetIcons.RequireIcon(value.Key)));
            ApplyTargets(targets);
        }

        /// <summary>
        /// Applies the exact Gun Chemist bindings once GunChemistModule has registered and validated every Gun Chemist
        /// identity (replacing the interim donor sprites). An unregistered symbol is a failure: the module registers all.
        /// </summary>
        internal static void ApplyGunChemist(BlueprintRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            var targets = Entries.Where(value => value.IsLateGunChemist)
                .Select(value => new { Blueprint = registry.FindRegistered(value.Symbol), value.Symbol, value.Key })
                .ToArray();
            string missing = string.Join(", ", targets.Where(value => value.Blueprint == null).Select(value => value.Symbol).ToArray());
            if (missing.Length > 0) throw new InvalidOperationException("Missing exact Gun Chemist icon consumer: " + missing);
            ApplyTargets(targets.Select(value => new KeyValuePair<BlueprintScriptableObject, UnityEngine.Sprite>(
                value.Blueprint, ProjectAssetIcons.RequireIcon(value.Key))));
        }

        /// <summary>Applies the exact Black Tentacles bindings once its module has registered every identity.</summary>
        internal static void ApplyBlackTentacles(BlueprintRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            var targets = Entries.Where(value => value.IsLateBlackTentacles)
                .Select(value => new { Blueprint = registry.FindRegistered(value.Symbol), value.Symbol, value.Key }).ToArray();
            string missing = string.Join(", ", targets.Where(value => value.Blueprint == null).Select(value => value.Symbol).ToArray());
            if (missing.Length > 0) throw new InvalidOperationException("Missing exact Black Tentacles icon consumer: " + missing);
            ApplyTargets(targets.Select(value => new KeyValuePair<BlueprintScriptableObject, UnityEngine.Sprite>(
                value.Blueprint, ProjectAssetIcons.RequireIcon(value.Key))));
        }

        /// <summary>
        /// Applies the exact late dual-pistols, double-barreled or Deadeye bindings for the named symbols once the calling module has registered and
        /// configured them (replacing its native donor sprite). Unregistered symbols are skipped.
        /// </summary>
        internal static void ApplyLate(BlueprintRegistry registry, params string[] symbols)
        {
            if (registry == null) throw new ArgumentNullException(nameof(registry));
            var wanted = new HashSet<string>(symbols ?? new string[0], StringComparer.Ordinal);
            var targets = Entries.Where(value => (value.IsLateDualPistols || value.IsLateDoubleBarreled || value.IsLateDeadeye || value.IsLateGraveslinger) && wanted.Contains(value.Symbol))
                .Select(value => new { Blueprint = registry.FindRegistered(value.Symbol), value.Key })
                .Where(value => value.Blueprint != null)
                .Select(value => new KeyValuePair<BlueprintScriptableObject, UnityEngine.Sprite>(
                    value.Blueprint, ProjectAssetIcons.RequireIcon(value.Key)));
            ApplyTargets(targets);
        }

        private static void ApplyTargets(IEnumerable<KeyValuePair<BlueprintScriptableObject, UnityEngine.Sprite>> targets)
        {
            var facts = BlueprintUnitFactAccess.Resolve();
            var items = BlueprintItemAccess.Resolve();
            foreach (var pair in targets)
            {
                var fact = pair.Key as BlueprintUnitFact;
                var item = pair.Key as BlueprintItem;
                if (fact != null) facts.SetIcon(fact, pair.Value);
                else if (item != null) items.SetIcon(item, pair.Value);
                else throw new InvalidOperationException("Unsupported owned icon type: " + pair.Key.GetType());
            }
        }
    }
}
