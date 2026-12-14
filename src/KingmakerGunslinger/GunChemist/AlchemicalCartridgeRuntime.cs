using System;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.Items;
using Kingmaker.ResourceLinks;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Reloading;
using UnityEngine;

namespace KingmakerGunslinger.GunChemist
{
    internal sealed class AlchemicalCartridgeBlueprintSet
    {
        internal BlueprintItem Flare;
        internal BlueprintItem DragonsBreath;
        internal BlueprintAbility CraftFlare;
        internal BlueprintAbility CraftDragonsBreath;
        internal BlueprintActivatableAbility UseFlare;
        internal BlueprintActivatableAbility UseDragonsBreath;
        internal BlueprintBuff UseFlareMarker;
        internal BlueprintBuff UseDragonsBreathMarker;
        internal BlueprintAbility DragonsBreathCone;
    }

    /// <summary>
    /// The two craft-only alchemical cartridges (mission sections 2 and 5): items, recipes, future-reload selectors and
    /// the store exclusion. Late-registered with the Gun Chemist (identities always register so saves resolve them). The
    /// recipes are granted through Gunsmithing to every holder, the selectors through firearm proficiency next to Use
    /// Paper Cartridges. Neither item is placed in any vendor table, loot, reward or starting grant, and neither can be
    /// sold (so no merchant row or buyback is ever created).
    /// </summary>
    internal static class AlchemicalCartridgeRuntime
    {
        internal const string FlareSymbol = "KMG.GunChemist.FlareCartridge";
        internal const string DragonsBreathSymbol = "KMG.GunChemist.DragonsBreathCartridge";
        internal const string CraftFlareSymbol = "KMG.GunChemist.CraftFlareCartridges";
        internal const string CraftDragonsBreathSymbol = "KMG.GunChemist.CraftDragonsBreathCartridges";
        internal const string UseFlareSymbol = "KMG.GunChemist.UseFlareCartridges";
        internal const string UseDragonsBreathSymbol = "KMG.GunChemist.UseDragonsBreathCartridges";
        internal const string UseFlareMarkerSymbol = "KMG.GunChemist.UseFlareCartridges.Marker";
        internal const string UseDragonsBreathMarkerSymbol = "KMG.GunChemist.UseDragonsBreathCartridges.Marker";
        internal const string DragonsBreathConeSymbol = "KMG.GunChemist.DragonsBreathCone";

        internal static readonly string[] Symbols = {
            FlareSymbol, DragonsBreathSymbol, CraftFlareSymbol, CraftDragonsBreathSymbol, UseFlareMarkerSymbol,
            UseFlareSymbol, UseDragonsBreathMarkerSymbol, UseDragonsBreathSymbol };

        // Interim native donor icons until the owner's flare-cartridge and dragons-breath-cartridge paintings are bound.
        internal const string FlareIconDonorGuid = "b6308f8cbabd16143a82419cef8c63ff"; // native Wand of Flare
        internal const string DragonsBreathIconDonorGuid = "fd56596e273d1ff49a8c29cc9802ae6e"; // native Alchemist's Fire

        internal const string FlareName = "Flare Cartridge";
        internal const string DragonsBreathName = "Dragon's Breath Cartridge";
        internal const string FlareDescription =
            "An alchemical cartridge for an early pistol, musket or blunderbuss, fired at a single target. It reloads one " +
            "step faster than loose powder and ball and raises the misfire threshold by 2 (by 1 on a blunderbuss). A hit " +
            "deals half normal damage and blinds the target for 1 round (Fortitude DC 15 reduces this to dazzled for 1 " +
            "round); other creatures within 20 feet of the impact are dazzled for 1 round unless they succeed at a " +
            "Fortitude DC 15 save. It cannot be bought or sold; a Gunsmith makes it with a Gunsmith's Kit.";
        internal const string DragonsBreathDescription =
            "An alchemical cartridge for an early blunderbuss. It reloads one step faster than loose powder and ball and is " +
            "fired as a Dragon's Breath cone instead of a shot: roll 2d6 fire, and if either die shows 1 the blunderbuss " +
            "misfires instead. Each creature in the cone may attempt a Reflex DC 15 save for half. It cannot be bought or " +
            "sold; a Gunsmith makes it with a Gunsmith's Kit.";

        private static AlchemicalCartridgeBlueprintSet _set;

        internal static AlchemicalCartridgeBlueprintSet Blueprints { get { return _set; } }
        internal static BlueprintItem FlareItem { get { return _set == null ? null : _set.Flare; } }
        internal static BlueprintItem DragonsBreathItem { get { return _set == null ? null : _set.DragonsBreath; } }

        internal static bool IsDragonsBreathCone(BlueprintAbility ability)
        {
            AlchemicalCartridgeBlueprintSet set = _set;
            return ability != null && set != null && ReferenceEquals(ability, set.DragonsBreathCone);
        }

        internal static bool IsAlchemicalCartridge(BlueprintItem item)
        {
            return item != null && _set != null && (ReferenceEquals(item, _set.Flare) ||
                ReferenceEquals(item, _set.DragonsBreath));
        }

        // ---- Registration ----

        internal static AlchemicalCartridgeBlueprintSet Register(LibraryScriptableObject library, BlueprintRegistry registry)
        {
            BasicAmmunitionBlueprintSet ammunition = BlueprintBootstrap.BasicAmmunition;
            GunsmithingSupplyBlueprintSet supplies = BlueprintBootstrap.GunsmithingSupplies;
            GunsmithingCraftingBlueprintSet crafting = BlueprintBootstrap.GunsmithingCrafting;
            if (ammunition == null || supplies == null || crafting == null)
                throw new InvalidOperationException("Ammunition, supplies or crafting are not initialized.");
            BlueprintItemAccess access = BlueprintItemAccess.Resolve();
            Sprite flareIcon = DonorIcon(library, FlareIconDonorGuid);
            Sprite dragonsBreathIcon = DonorIcon(library, DragonsBreathIconDonorGuid);
            var set = new AlchemicalCartridgeBlueprintSet();
            set.Flare = registry.Register<BlueprintItem>(FlareSymbol, () => CreateItem(ammunition.Source, access,
                "KMG_FlareCartridge_Item", "KMG.Item.FlareCartridge", FlareName, FlareDescription,
                AlchemicalCartridgeRules.FlareReferenceValue, flareIcon));
            set.DragonsBreath = registry.Register<BlueprintItem>(DragonsBreathSymbol, () => CreateItem(ammunition.Source,
                access, "KMG_DragonsBreathCartridge_Item", "KMG.Item.DragonsBreathCartridge", DragonsBreathName,
                DragonsBreathDescription, AlchemicalCartridgeRules.DragonsBreathReferenceValue, dragonsBreathIcon));
            set.CraftFlare = registry.Register<BlueprintAbility>(CraftFlareSymbol, () => CreateCraft(
                "KMG_CraftFlareCartridges_Ability", "KMG.Crafting.FlareCartridges", "Craft Flare Cartridges",
                "Once per rest, use a Gunsmith's Kit outside combat to pay 20 gp (10% of the reference value) and create 20 " +
                "Flare Cartridges. This shares one entitlement with Craft Basic Firearm Ammunition, Craft Paper Cartridges and " +
                "Craft Dragon's Breath Cartridges; choosing any recipe prevents the others until rest. A failed transaction " +
                "consumes nothing.", set.Flare, supplies.GunsmithKit, crafting.UsedMarker));
            set.CraftDragonsBreath = registry.Register<BlueprintAbility>(CraftDragonsBreathSymbol, () => CreateCraft(
                "KMG_CraftDragonsBreathCartridges_Ability", "KMG.Crafting.DragonsBreathCartridges",
                "Craft Dragon's Breath Cartridges",
                "Once per rest, use a Gunsmith's Kit outside combat to pay 80 gp (10% of the reference value) and create 20 " +
                "Dragon's Breath Cartridges. This shares one entitlement with Craft Basic Firearm Ammunition, Craft Paper " +
                "Cartridges and Craft Flare Cartridges; choosing any recipe prevents the others until rest. A failed " +
                "transaction consumes nothing.", set.DragonsBreath, supplies.GunsmithKit, crafting.UsedMarker));
            set.UseFlareMarker = registry.Register<BlueprintBuff>(UseFlareMarkerSymbol,
                () => CreateMarker("KMG_UseFlareCartridges_MarkerBuff", "Use Flare Cartridges"));
            set.UseFlare = registry.Register<BlueprintActivatableAbility>(UseFlareSymbol, () => CreateSelector(
                "KMG_UseFlareCartridges_ActivatableAbility", "KMG.Ammunition.UseFlareCartridges", "Use Flare Cartridges",
                "When active, future reloads of an early pistol, musket or blunderbuss use Flare Cartridges. Paper, Flare and " +
                "Dragon's Breath cartridges are mutually exclusive; with none selected, reloads use loose powder and ball. " +
                "Changing this never changes what a firearm already holds, and a missing cartridge never switches supply.",
                set.UseFlareMarker, set.Flare.Icon));
            set.UseDragonsBreathMarker = registry.Register<BlueprintBuff>(UseDragonsBreathMarkerSymbol,
                () => CreateMarker("KMG_UseDragonsBreathCartridges_MarkerBuff", "Use Dragon's Breath Cartridges"));
            set.UseDragonsBreath = registry.Register<BlueprintActivatableAbility>(UseDragonsBreathSymbol, () =>
                CreateSelector("KMG_UseDragonsBreathCartridges_ActivatableAbility", "KMG.Ammunition.UseDragonsBreathCartridges",
                    "Use Dragon's Breath Cartridges",
                    "When active, future reloads of an early blunderbuss use Dragon's Breath Cartridges. Paper, Flare and " +
                    "Dragon's Breath cartridges are mutually exclusive; with none selected, reloads use loose powder and ball. " +
                    "Changing this never changes what a firearm already holds, and a missing cartridge never switches supply.",
                    set.UseDragonsBreathMarker, set.DragonsBreath.Icon));
            BlueprintAbility scatter = ScatterAbility();
            set.DragonsBreathCone = registry.Register<BlueprintAbility>(DragonsBreathConeSymbol,
                () => CreateCone(scatter, set.DragonsBreath.Icon));
            Validate(set);
            ValidateDistinctSupplyIcons(set, ammunition, supplies);
            _set = set;
            AttachGrants(set);
            return set;
        }

        /// <summary>
        /// Appends the two recipes to Gunsmithing's existing grant (repair, basic, paper stay first and unchanged) and the
        /// selectors to firearm proficiency's grants next to Use Paper Cartridges. Idempotent; native AddFacts restores a
        /// missing granted fact to an existing holder, so current Gunsmithing holders gain both recipes once, and nothing
        /// grants an item or clears the crafted-this-rest marker.
        /// </summary>
        private static void AttachGrants(AlchemicalCartridgeBlueprintSet set)
        {
            BlueprintFeature gunsmithing = BlueprintBootstrap.GunslingerClass == null ? null :
                BlueprintBootstrap.GunslingerClass.Gunsmithing;
            if (gunsmithing == null) throw new InvalidOperationException("Gunsmithing is not initialized.");
            AddFacts grant = gunsmithing.ComponentsArray.OfType<AddFacts>().Single(value =>
                string.Equals(value.name, GunsmithingBlueprints.MaintenanceGrantName, StringComparison.Ordinal));
            Append(grant, set.CraftFlare, set.CraftDragonsBreath);
            if (grant.Facts.Length != 5)
                throw new InvalidOperationException("Gunsmithing must grant exactly its three original facts (repair, basic " +
                    "ammunition, paper cartridges) followed by the two cartridge recipes.");

            BlueprintActivatableAbility paper = BlueprintBootstrap.PaperCartridgeMode.Ability;
            foreach (BlueprintFeature feature in ProficiencyCarriers())
            {
                foreach (AddFacts facts in feature.ComponentsArray.OfType<AddFacts>()
                    .Where(value => value.Facts != null && value.Facts.Contains(paper)).ToArray())
                {
                    bool twoHanded = feature == BlueprintBootstrap.FirearmProficiency ||
                        ReferenceEquals(feature, BlueprintBootstrap.ScopedFirearmProficiencies.TwoHanded);
                    if (twoHanded) Append(facts, set.UseFlare, set.UseDragonsBreath, set.DragonsBreathCone);
                    else Append(facts, set.UseFlare);
                }
            }
        }

        /// <summary>The registered Scatter Shot ability (granted by firearm proficiency), whose cone presentation, targeting
        /// and action cost Dragon's Breath reuses.</summary>
        private static BlueprintAbility ScatterAbility()
        {
            BlueprintAbility scatter = BlueprintBootstrap.FirearmProficiency.ComponentsArray.OfType<AddFacts>()
                .SelectMany(value => value.Facts ?? Array.Empty<BlueprintUnitFact>()).OfType<BlueprintAbility>()
                .SingleOrDefault(value => value.ComponentsArray != null &&
                    value.ComponentsArray.OfType<Scatter.ScatterShotAbilityLogic>().Any());
            if (scatter == null) throw new InvalidOperationException("The Scatter Shot ability is not granted by firearm proficiency.");
            return scatter;
        }

        private static BlueprintAbility CreateCone(BlueprintAbility scatter, Sprite icon)
        {
            BlueprintAbility cone = UnityEngine.Object.Instantiate(scatter);
            cone.name = "KMG_GunChemist_DragonsBreathCone_Ability";
            BlueprintUnitFactAccess.Resolve().Configure(cone,
                LocalizationService.Create("KMG.GunChemist.DragonsBreathCone.Name", "Dragon's Breath"),
                LocalizationService.Create("KMG.GunChemist.DragonsBreathCone.Description",
                    "Fire the Dragon's Breath Cartridge loaded in your Blunderbuss as a 15-foot cone of flame. Roll 2d6 once for " +
                    "the whole cone: if either die shows 1, the Blunderbuss misfires and no flame comes out. Otherwise each " +
                    "creature in the cone takes that much fire damage, or half with a Reflex save (DC 15, raised by Cartridge " +
                    "Savant). There is no attack roll, critical hit or weapon damage. A live alchemical ordnance infusion adds " +
                    "its minimum damage to each creature."), icon);
            cone.ComponentsArray = new BlueprintComponent[] {
                DragonsBreathConeAbilityLogic.Create(scatter.ComponentsArray.OfType<Scatter.ScatterShotAbilityLogic>().Single()) };
            return cone;
        }

        private static BlueprintFeature[] ProficiencyCarriers()
        {
            return new[] { BlueprintBootstrap.FirearmProficiency, BlueprintBootstrap.ScopedFirearmProficiencies.OneHanded,
                BlueprintBootstrap.ScopedFirearmProficiencies.TwoHanded };
        }

        private static void Append(AddFacts grant, params BlueprintUnitFact[] facts)
        {
            BlueprintUnitFact[] current = grant.Facts ?? Array.Empty<BlueprintUnitFact>();
            grant.Facts = current.Concat(facts.Where(fact => !current.Contains(fact))).ToArray();
        }

        private static Sprite DonorIcon(LibraryScriptableObject library, string guid)
        {
            BlueprintScriptableObject donor;
            BlueprintItem item = library.BlueprintsByAssetId.TryGetValue(guid, out donor) ? donor as BlueprintItem : null;
            if (item == null || item.Icon == null)
                throw new InvalidOperationException("The interim cartridge icon donor " + guid + " is unavailable.");
            return item.Icon;
        }

        private static BlueprintItem CreateItem(BlueprintItem source, BlueprintItemAccess access, string internalName,
            string key, string name, string description, int referenceValue, Sprite icon)
        {
            BlueprintItem clone = BlueprintCloneService.Clone(source, internalName);
            clone.ComponentsArray = Array.Empty<BlueprintComponent>();
            access.Configure(clone, LocalizationService.Create(key + ".Name", name),
                LocalizationService.Create(key + ".Description", description),
                LocalizationService.Create(key + ".Flavor", string.Empty), referenceValue, 0f);
            access.SetIcon(clone, icon);
            return clone;
        }

        private static BlueprintAbility CreateCraft(string internalName, string key, string name, string description,
            BlueprintItem output, BlueprintItem tool, BlueprintUnitFact marker)
        {
            var value = ScriptableObject.CreateInstance<BlueprintAbility>();
            value.name = internalName;
            BlueprintUnitFactAccess.Resolve().Configure(value, LocalizationService.Create(key + ".Name", name),
                LocalizationService.Create(key + ".Description", description), output.Icon);
            value.Type = AbilityType.Extraordinary;
            value.Range = AbilityRange.Personal;
            value.CanTargetSelf = true;
            value.ActionType = UnitCommand.CommandType.Free;
            value.SetIsFullRoundAction(false);
            value.NeedEquipWeapons = false;
            value.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Self;
            value.LocalizedDuration = LocalizationService.Create(key + ".Duration", "Instantaneous");
            value.LocalizedSavingThrow = LocalizationService.Create(key + ".Save", "None");
            value.ComponentsArray = new BlueprintComponent[] { CraftAlchemicalCartridgesAbilityLogic.Create(output, tool, marker) };
            return value;
        }

        /// <summary>Hidden compatibility marker of a selector (the activatable stays the authority). Fact text must be
        /// readable, so it carries the selector's name.</summary>
        private static BlueprintBuff CreateMarker(string internalName, string selectorName)
        {
            var marker = ScriptableObject.CreateInstance<BlueprintBuff>();
            marker.name = internalName;
            BlueprintUnitFactAccess.Resolve().Configure(marker, LocalizationService.Create(internalName + ".Name", selectorName),
                LocalizationService.Create(internalName + ".Description",
                    selectorName + " is selected for future reloads."), null);
            marker.ComponentsArray = Array.Empty<BlueprintComponent>();
            marker.FxOnStart = new PrefabLink();
            marker.FxOnRemove = new PrefabLink();
            marker.ResourceAssetIds = Array.Empty<string>();
            FieldInfo flags = typeof(BlueprintBuff).GetField("m_Flags",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (flags == null || !flags.FieldType.IsEnum)
                throw new MissingFieldException(typeof(BlueprintBuff).FullName, "m_Flags");
            flags.SetValue(marker, Enum.Parse(flags.FieldType, "HiddenInUi"));
            return marker;
        }

        private static BlueprintActivatableAbility CreateSelector(string internalName, string key, string name,
            string description, BlueprintBuff marker, Sprite icon)
        {
            var ability = ScriptableObject.CreateInstance<BlueprintActivatableAbility>();
            ability.name = internalName;
            BlueprintUnitFactAccess.Resolve().Configure(ability, LocalizationService.Create(key + ".Name", name),
                LocalizationService.Create(key + ".Description", description), icon);
            ability.Buff = marker;
            ability.Group = ActivatableAbilityGroup.None;
            ability.WeightInGroup = 1;
            ability.IsOnByDefault = false;
            ability.ActivationType = AbilityActivationType.Immediately;
            ability.DeactivateIfCombatEnded = false;
            ability.DeactivateAfterFirstRound = false;
            ability.DeactivateImmediately = true;
            ability.DeactivateIfOwnerDisabled = false;
            ability.DeactivateIfOwnerUnconscious = false;
            ability.OnlyInCombat = false;
            ability.ActionBarAutoFillIgnored = false;
            ability.ComponentsArray = Array.Empty<BlueprintComponent>();
            ability.ResourceAssetIds = Array.Empty<string>();
            return ability;
        }

        private static void Validate(AlchemicalCartridgeBlueprintSet set)
        {
            if (set.Flare == null || set.DragonsBreath == null || ReferenceEquals(set.Flare, set.DragonsBreath) ||
                set.Flare.Cost != AlchemicalCartridgeRules.FlareReferenceValue ||
                set.DragonsBreath.Cost != AlchemicalCartridgeRules.DragonsBreathReferenceValue ||
                set.CraftFlare.ComponentsArray.OfType<CraftAlchemicalCartridgesAbilityLogic>().Single().GoldCost != 20 ||
                set.CraftDragonsBreath.ComponentsArray.OfType<CraftAlchemicalCartridgesAbilityLogic>().Single().GoldCost != 80 ||
                set.UseFlare.Buff != set.UseFlareMarker || set.UseDragonsBreath.Buff != set.UseDragonsBreathMarker ||
                set.UseFlare.IsOnByDefault || set.UseDragonsBreath.IsOnByDefault || set.Flare.Icon == null ||
                set.DragonsBreath.Icon == null || ReferenceEquals(set.Flare.Icon, set.DragonsBreath.Icon) ||
                set.DragonsBreathCone == null || set.DragonsBreathCone.ActionType != UnitCommand.CommandType.Standard ||
                set.DragonsBreathCone.ComponentsArray.OfType<DragonsBreathConeAbilityLogic>().Count() != 1 ||
                set.DragonsBreathCone.ComponentsArray.Length != 1)
                throw new InvalidOperationException("Alchemical cartridge blueprint validation failed.");
        }

        /// <summary>
        /// The ValidateDistinctSupplyIcons rule extended to the two cartridges: each has its own non-template icon, distinct
        /// from every existing supply item (loose powder and ball, Paper Cartridge, kits) and from each other. (The pinned
        /// bootstrap validation runs before these late identities exist.)
        /// </summary>
        private static void ValidateDistinctSupplyIcons(AlchemicalCartridgeBlueprintSet set,
            BasicAmmunitionBlueprintSet ammunition, GunsmithingSupplyBlueprintSet supplies)
        {
            Sprite[] existing = { ammunition.LeadBall.Icon, ammunition.BlackPowder.Icon, ammunition.PaperCartridge.Icon,
                supplies.GunsmithKit.Icon, supplies.OverhaulKit.Icon, ammunition.Source.Icon };
            foreach (BlueprintItem item in new[] { set.Flare, set.DragonsBreath })
                if (item.Icon == null || existing.Any(icon => ReferenceEquals(icon, item.Icon)))
                    throw new InvalidOperationException("Every supply item must have one distinct non-template icon: " + item.name);
        }

        // ---- Future-reload selection ----

        internal static SelectedCartridgeSupply SelectedSupply(UnitDescriptor unit)
        {
            PaperCartridgeModeBlueprintSet paper = BlueprintBootstrap.PaperCartridgeMode;
            bool paperOn = paper != null && PaperCartridgeModeRuntime.IsActive(unit, paper.Ability, paper.Marker);
            bool flareOn = _set != null && IsOn(unit, _set.UseFlare);
            bool dragonsBreathOn = _set != null && IsOn(unit, _set.UseDragonsBreath);
            return AlchemicalCartridgeRules.Resolve(paperOn, flareOn, dragonsBreathOn);
        }

        /// <summary>The reload profile the unit's selection names, or null when the selection is ambiguous.</summary>
        internal static ReloadAmmunitionProfile SelectedProfile(UnitDescriptor unit)
        {
            return AlchemicalCartridgeRules.ProfileFor(SelectedSupply(unit));
        }

        private static SelectedCartridgeSupply SupplyOf(ActivatableAbility ability)
        {
            if (ability == null) return SelectedCartridgeSupply.Loose;
            if (PaperCartridgeModeRuntime.IsPaperToggle(ability)) return SelectedCartridgeSupply.Paper;
            if (_set != null && ReferenceEquals(ability.Blueprint, _set.UseFlare)) return SelectedCartridgeSupply.Flare;
            if (_set != null && ReferenceEquals(ability.Blueprint, _set.UseDragonsBreath))
                return SelectedCartridgeSupply.DragonsBreath;
            return SelectedCartridgeSupply.Loose;
        }

        /// <summary>Switching one supply on switches the other two off at once (the activatable stays the authority).</summary>
        internal static void OnToggleChanged(ActivatableAbility ability)
        {
            SelectedCartridgeSupply switched = SupplyOf(ability);
            if (switched == SelectedCartridgeSupply.Loose || !ability.IsOn || ability.Owner == null) return;
            foreach (ActivatableAbility other in ability.Owner.ActivatableAbilities.Enumerable.ToArray())
            {
                if (ReferenceEquals(other, ability) || !other.IsOn) continue;
                if (AlchemicalCartridgeRules.MustSwitchOff(switched, SupplyOf(other))) other.IsOn = false;
            }
        }

        private static bool IsOn(UnitDescriptor unit, BlueprintActivatableAbility blueprint)
        {
            try
            {
                if (unit == null || unit.ActivatableAbilities == null) return false;
                ActivatableAbility[] matches = unit.ActivatableAbilities.Enumerable
                    .Where(value => value != null && ReferenceEquals(value.Blueprint, blueprint)).ToArray();
                return matches.Length == 1 && matches[0].IsOn;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ---- Store exclusion ----

        private static double _lastWarning = double.NegativeInfinity;

        internal static void RefusedSale()
        {
            double now = Time.realtimeSinceStartup;
            if (now - _lastWarning < 3d) return;
            _lastWarning = now;
            try { UIUtility.SendWarning("Alchemical cartridges cannot be sold."); }
            catch (Exception) { }
        }
    }

    [HarmonyPatch(typeof(ActivatableAbility), "set_IsOn")]
    internal static class AlchemicalCartridgeSelectorExclusionPatch
    {
        private static void Postfix(ActivatableAbility __instance)
        {
            try { AlchemicalCartridgeRuntime.OnToggleChanged(__instance); }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context)) context.Logger.Failure("gun-chemist", "cartridge-selector.exclusion-failed",
                    "A cartridge supply selector could not switch the others off.", exception);
            }
            try { GunChemistRuntime.OnModifierToggleChanged(__instance); }
            catch (Exception exception)
            {
                ModContext context;
                if (ModContext.TryGet(out context)) context.Logger.Failure("gun-chemist", "starred-modifier.exclusion-failed",
                    "A starred ordnance modifier could not switch the others off.", exception);
            }
        }
    }

    /// <summary>
    /// The craft-only cartridges never enter a vendor's sell list, so a deal can never move them into store stock (no
    /// merchant row, no buyback). Every other item, and every other sale, is untouched.
    /// </summary>
    [HarmonyPatch(typeof(VendorLogic), "AddForSell", new[] { typeof(ItemEntity), typeof(int) })]
    internal static class AlchemicalCartridgeSaleRefusalPatch
    {
        private static bool Prefix(ItemEntity item, ref ItemEntity __result)
        {
            if (item == null || !AlchemicalCartridgeRuntime.IsAlchemicalCartridge(item.Blueprint)) return true;
            __result = null;
            AlchemicalCartridgeRuntime.RefusedSale();
            return false;
        }
    }
}
