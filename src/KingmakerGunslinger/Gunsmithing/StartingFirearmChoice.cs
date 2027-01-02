using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.Gunsmithing
{
    /// <summary>
    /// The level 1 choice between a battered pistol, musket and blunderbuss. The chosen feature only states the intent; the
    /// starter transaction delivers the item. Pistolero and Musket Master remove the choice with their other level 1
    /// replacements. Runs once on the first update, in a registry of its own, so a failure here leaves the default pistol.
    /// </summary>
    internal static class StartingFirearmChoice
    {
        internal const string SelectionSymbol = "KMG.Classes.StartingFirearmSelection";
        internal static readonly FirearmKind[] Kinds = { FirearmKind.Pistol, FirearmKind.Musket, FirearmKind.Blunderbuss };
        private const string Phase = "starting-firearm-choice";
        private static ModContext _context;
        private static BlueprintFeature[] _choices = new BlueprintFeature[0];

        internal static string Status { get; private set; } = "pending";
        internal static BlueprintFeatureSelection Selection { get; private set; }

        internal static string SymbolFor(FirearmKind kind) { return "KMG.Classes.StartingFirearm" + kind; }

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= OnUpdate;
            if (BlueprintBootstrap.IsFailed)
            {
                Status = "blocked: core blueprint initialization failed";
                return;
            }
            try
            {
                Status = Initialize();
                _context.Logger.Info(Phase, "initialize.complete", Status);
            }
            catch (Exception exception)
            {
                Status = "failed: " + exception.GetType().Name;
                _context.Logger.Failure(Phase, "initialize.failed",
                    "The choice of a starting firearm is not offered. New Gunslingers receive their default firearm.", exception);
            }
        }

        private static string Initialize()
        {
            GunslingerClassBlueprintSet gunslinger = BlueprintBootstrap.GunslingerClass;
            LibraryScriptableObject library = BlueprintBootstrap.Library;
            var registry = new BlueprintRegistry(library,
                BlueprintManifestGeneration.Shared.For(library, Path.GetDirectoryName(_context.Assembly.Location)), _context.Logger);
            try
            {
                BlueprintFeature[] choices = Kinds.Select(kind => registry.Register(SymbolFor(kind), () => CreateChoice(kind))).ToArray();
                Selection = registry.Register(SelectionSymbol, () => CreateSelection(choices, gunslinger.Gunsmithing.Icon));
                _choices = choices;
            }
            catch
            {
                registry.RollbackAll();
                Selection = null;
                throw;
            }
            // Always registered, so a save that holds a choice always loads.
            if (!_context.FeatureModules.Active.Gunslinger) return "registered;module-off";
            if (!StartingItemSubstitution.Ready)
                throw new InvalidOperationException("The game's starting item code does not have its known shape.");
            StartingFirearmPolicy.Publish(new IList<BlueprintFeatureBase>[] { gunslinger.Progression.LevelEntries.Single(value => value.Level == 1).Features,
                LevelOneRemovals(gunslinger.Pistolero.Archetype), LevelOneRemovals(gunslinger.MusketMaster.Archetype) }, Selection);
            return "offered";
        }

        private static List<BlueprintFeatureBase> LevelOneRemovals(BlueprintArchetype archetype)
        {
            return archetype.RemoveFeatures.Single(value => value.Level == 1).Features;
        }

        private static BlueprintFeature CreateChoice(FirearmKind kind)
        {
            var feature = ScriptableObject.CreateInstance<BlueprintFeature>();
            feature.name = "KMG_StartingFirearm_" + kind;
            feature.Ranks = 1;
            feature.IsClassFeature = true;
            var once = ScriptableObject.CreateInstance<PrerequisiteNoStarterReceived>();
            once.name = "$KMG_StartingFirearm_Once_" + kind;
            feature.ComponentsArray = new BlueprintComponent[] { once };
            string text = kind == FirearmKind.Pistol ? "You start with a battered pistol, a one-handed firearm."
                : kind == FirearmKind.Musket ? "You start with a battered musket, a two-handed firearm with a longer range and a heavier ball than the pistol."
                : "You start with a battered blunderbuss, a two-handed firearm that can also fire a cone of pellets.";
            BlueprintUnitFactAccess.Resolve().Configure(feature,
                LocalizationService.Create("KMG.StartingFirearm." + kind + ".Name", "Battered " + kind),
                LocalizationService.Create("KMG.StartingFirearm." + kind + ".Description", text), ItemFor(kind).Icon);
            return feature;
        }

        private static BlueprintFeatureSelection CreateSelection(BlueprintFeature[] choices, Sprite icon)
        {
            var selection = ScriptableObject.CreateInstance<BlueprintFeatureSelection>();
            selection.name = "KMG_StartingFirearm_Selection";
            selection.Ranks = 1;
            selection.IsClassFeature = true;
            // Not obligatory: the level needs a pick while one is possible, and the game leaves the page out for a character
            // who already received a starter.
            selection.Obligatory = false;
            selection.IgnorePrerequisites = false;
            selection.Group = FeatureGroup.None;
            selection.Group2 = FeatureGroup.None;
            selection.Features = (BlueprintFeature[])choices.Clone();
            selection.AllFeatures = (BlueprintFeature[])choices.Clone();
            selection.ComponentsArray = Array.Empty<BlueprintComponent>();
            BlueprintUnitFactAccess.Resolve().Configure(selection,
                LocalizationService.Create("KMG.StartingFirearm.Selection.Name", "Starting Firearm"),
                LocalizationService.Create("KMG.StartingFirearm.Selection.Description",
                    "Choose the battered firearm you start with. It comes with 20 Black Powder, 20 Lead Balls and a Gunsmith’s Kit.\n\n" +
                    "For anyone but you, the firearm counts as broken. You receive a starting firearm only once. Retraining does not grant another."), icon);
            return selection;
        }

        internal static BlueprintItemWeapon ItemFor(FirearmKind kind)
        {
            return kind == FirearmKind.Blunderbuss ? BlueprintBootstrap.ProductionFirearms.Blunderbuss.Item
                : kind == FirearmKind.Musket ? BlueprintBootstrap.ProductionFirearms.Musket.Item
                : BlueprintBootstrap.ProductionFirearms.Pistol.Item;
        }

        /// <summary>The one chosen kind this character holds; null without a choice, as after an automatic creation.</summary>
        internal static FirearmKind? ChosenBy(UnitDescriptor unit)
        {
            FirearmKind[] held = Enumerable.Range(0, _choices.Length)
                .Where(index => unit.Progression.Features.HasFact(_choices[index])).Select(index => Kinds[index]).ToArray();
            return held.Length == 1 ? held[0] : (FirearmKind?)null;
        }

        /// <summary>Takes the stated intent back together with a grant that failed.</summary>
        internal static void Withdraw(UnitDescriptor unit)
        {
            foreach (BlueprintFeature choice in _choices)
                if (unit.Progression.Features.HasFact(choice)) unit.Progression.Features.RemoveFact(choice);
        }
    }

    /// <summary>A character receives one starter, whichever class brought it and wherever it is now.</summary>
    [Serializable]
    public sealed class PrerequisiteNoStarterReceived : Prerequisite
    {
        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            return unit != null && !GunslingerStartingFirearmGrantTransaction.HasReceivedStarter(unit);
        }

        public override string GetUIText() { return "You have not received a starting firearm yet."; }
    }

    /// <summary>
    /// The game hands out the class's fixed list of starting items. For a Gunslinger who chose another firearm, this gives the
    /// game a copy of that list with the chosen one in the default's place. The class's own list never changes.
    /// </summary>
    [HarmonyPatch(typeof(LevelUpHelper), "AddStartingItems")]
    internal static class StartingItemSubstitution
    {
        internal static bool Ready { get; private set; }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> original = instructions.ToList();
            FieldInfo[] lists = { AccessTools.Field(typeof(BlueprintCharacterClass), "StartingItems"),
                AccessTools.Field(typeof(BlueprintArchetype), "StartingItems") };
            bool known = lists.All(list => list != null &&
                original.Count(code => code.opcode == OpCodes.Ldfld && Equals(code.operand, list)) == 1);
            Ready = known;
            if (!known) return original;
            MethodInfo items = AccessTools.Method(typeof(StartingItemSubstitution), "ItemsFor");
            var result = new List<CodeInstruction>();
            foreach (CodeInstruction code in original)
            {
                result.Add(code);
                if (code.opcode != OpCodes.Ldfld || !lists.Any(list => Equals(code.operand, list))) continue;
                result.Add(new CodeInstruction(OpCodes.Ldarg_0));
                result.Add(new CodeInstruction(OpCodes.Call, items));
            }
            return result;
        }

        internal static BlueprintItem[] ItemsFor(BlueprintItem[] items, UnitDescriptor unit)
        {
            GunslingerClassBlueprintSet gunslinger = BlueprintBootstrap.GunslingerClass;
            if (items == null || unit == null || gunslinger == null ||
                !ReferenceEquals(items, gunslinger.CharacterClass.StartingItems) ||
                !GunslingerStartingFirearmGrantTransaction.GrantsNow(unit)) return items;
            BlueprintItem chosen = GunslingerStartingFirearmResolver.Resolve(unit).Item;
            BlueprintItem standard = StartingFirearmChoice.ItemFor(FirearmKind.Pistol);
            return ReferenceEquals(chosen, standard) ? items
                : items.Select(item => ReferenceEquals(item, standard) ? chosen : item).ToArray();
        }
    }
}
