using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The dual-pistol feat route through Kingmaker's own level-up controller (legitimate selections, no directly added
    /// feats): a Gunslinger to level 8 taking Weapon Focus (Pistol), Two-Weapon Fighting, Dazzling Display, Gun Twirling
    /// (Gunslinger bonus feat), Quick Draw, Improved Two-Weapon Fighting and Rapid Reload (Pistol); a Fighter's combat
    /// bonus feat must not offer the grit feats; a Fighter with Amateur Gunslinger trades it for Extra Grit at
    /// Gunslinger level 1. The built Gunslinger then makes a native dual full attack with paper cartridges.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string FighterClass = "48ac8db94d5de7645906c7d0ad3bcfbd";
        private const string TwoWeaponFightingFeat = "ac8aaf29054f5b74eb18f2af950e752d";
        private const string ImprovedTwoWeaponFightingFeat = "9af88f3ed8a017b45a6837eab7437629";
        private const string RapidReloadSelection = "85103137b2f54b7dacd98d51e856d8c3";
        private const string AmateurExchangeForExtraGrit = "2508f4c369f040ba8043fe829714fc9e";
        private const string QuickClearDeedFeatureSymbolHint = "QuickClear";

        private sealed class Pick
        {
            internal string Selection, Feature, Param;
            internal Pick(string selection, string feature, string param = null) { Selection = selection; Feature = feature; Param = param; }
        }

        private IEnumerator<object> DualPistolLevelUpRoute()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var gunslingerClass = Blueprint<BlueprintCharacterClass>("class");
            var fighter = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass);
            var silenced = SilenceOthers();
            try
            {
                // Gunslinger route.
                UnitEntityData unit = SpawnFriendly("RouteGunslinger", from);
                // No prewritten attributes: native chargen point buy sets them (recorded below).
                var levels = new JArray();
                Record["gunslingerRoute"] = levels;
                var plan = new Dictionary<int, Pick[]>
                {
                    // Weapon Focus is parametrized: picked from the basic selection, then from its own parameter selection.
                    { 1, new[] { new Pick(BasicFeatSelection, WeaponFocusParametrized), new Pick(WeaponFocusParametrized, WeaponFocusParametrized, WeaponFocusPistolParam),
                        new Pick(BasicFeatSelection, TwoWeaponFightingFeat) } },
                    { 3, new[] { new Pick(BasicFeatSelection, DazzlingDisplayFeature) } },
                    { 4, new[] { new Pick(CombatFeatSelection, GunTwirlingFeat) } },
                    { 5, new[] { new Pick(BasicFeatSelection, FallbackQuickDraw) } },
                    { 7, new[] { new Pick(BasicFeatSelection, ImprovedTwoWeaponFightingFeat) } },
                    { 8, new[] { new Pick(CombatFeatSelection, RapidReloadSelection), new Pick(RapidReloadSelection, RapidReloadPistolChoice) } }
                };
                for (int level = 1; level <= 8; level++)
                {
                    var row = new JObject { ["level"] = level };
                    levels.Add(row);
                    if (level == 7 && !HasFeat(unit, TwoWeaponFightingFeat))
                        plan[7] = new[] { new Pick(BasicFeatSelection, TwoWeaponFightingFeat) };
                    LevelWith(unit, gunslingerClass, level, plan.TryGetValue(level, out Pick[] picks) ? picks : new Pick[0], row);
                }
                Record["gunslingerFacts"] = new JObject
                {
                    ["attributes"] = new JObject
                    {
                        ["str"] = unit.Descriptor.Stats.Strength.ModifiedValue, ["dex"] = unit.Descriptor.Stats.Dexterity.ModifiedValue,
                        ["con"] = unit.Descriptor.Stats.Constitution.ModifiedValue, ["int"] = unit.Descriptor.Stats.Intelligence.ModifiedValue,
                        ["wis"] = unit.Descriptor.Stats.Wisdom.ModifiedValue, ["cha"] = unit.Descriptor.Stats.Charisma.ModifiedValue,
                        ["dexBase"] = unit.Descriptor.Stats.Dexterity.BaseValue
                    },
                    ["gunslingerLevel"] = unit.Descriptor.Progression.GetClassLevel(gunslingerClass),
                    ["bab"] = unit.Descriptor.Stats.BaseAttackBonus.ModifiedValue,
                    ["gunTwirling"] = HasFeat(unit, GunTwirlingFeat), ["quickDraw"] = HasFeat(unit, FallbackQuickDraw) || HasFeat(unit, ProviderQuickDraw),
                    ["dazzlingDisplay"] = HasFeat(unit, DazzlingDisplayFeature), ["twoWeaponFighting"] = HasFeat(unit, TwoWeaponFightingFeat),
                    ["improvedTwoWeaponFighting"] = HasFeat(unit, ImprovedTwoWeaponFightingFeat), ["rapidReloadPistol"] = HasFeat(unit, RapidReloadPistolChoice),
                    ["feintAbilityGranted"] = unit.Descriptor.Abilities.GetAbility(ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(GunTwirlingFeintAbility)) != null,
                    ["grit"] = GritOf(unit)
                };

                // A Fighter's combat bonus feat does not offer grit feats.
                UnitEntityData fighterUnit = SpawnFriendly("RouteFighter", from + Vector3.right * 2f);
                SetStats(fighterUnit, 14, 16, 12, 10, 12, 10);
                var fighterRow = new JObject();
                Record["fighterCombatBonusFeat"] = fighterRow;
                OfferCheck(fighterUnit, fighter, CombatFeatSelection, new[] { GunTwirlingFeat, ExtraGritFeat, FallbackQuickDraw }, fighterRow);

                // Amateur Gunslinger fighter trades it for Extra Grit at Gunslinger level 1.
                UnitEntityData amateur = SpawnFriendly("RouteAmateur", from + Vector3.left * 2f);
                SetStats(amateur, 14, 16, 12, 10, 14, 10);
                var amateurRow = new JObject();
                Record["amateurRoute"] = amateurRow;
                var deed = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(AmateurGunslingerFeat).AllFeatures
                    .FirstOrDefault(f => f.name.IndexOf(QuickClearDeedFeatureSymbolHint, StringComparison.OrdinalIgnoreCase) >= 0);
                var fighterLevel = new JObject();
                amateurRow["fighterLevel1"] = fighterLevel;
                LevelWith(amateur, fighter, 1, new[] { new Pick(BasicFeatSelection, AmateurGunslingerFeat),
                    new Pick(AmateurGunslingerFeat, deed == null ? "" : deed.AssetGuid) }, fighterLevel);
                var grit = Blueprint<BlueprintAbilityResource>("grit");
                amateurRow["afterAmateur"] = new JObject { ["hasGrit"] = amateur.Descriptor.Resources.ContainsResource(grit),
                    ["grit"] = GritOf(amateur), ["max"] = grit.GetMaxAmount(amateur.Descriptor), ["deed"] = deed == null ? null : deed.name,
                    ["hasDeed"] = deed != null && amateur.Descriptor.HasFact(deed) };
                var tradeLevel = new JObject();
                amateurRow["gunslingerLevel1"] = tradeLevel;
                LevelWith(amateur, gunslingerClass, 1, new[] { new Pick(AmateurExchange, AmateurExchangeForExtraGrit) }, tradeLevel, multiclass: true);
                amateurRow["afterTrade"] = new JObject { ["extraGrit"] = HasFeat(amateur, ExtraGritFeat), ["grit"] = GritOf(amateur),
                    ["max"] = grit.GetMaxAmount(amateur.Descriptor), ["amateur"] = HasFeat(amateur, AmateurGunslingerFeat),
                    ["hasDeed"] = deed != null && amateur.Descriptor.HasFact(deed) };

                // The built Gunslinger fires.
                var fire = new JObject();
                Record["builtGunslingerFullAttack"] = fire;
                foreach (object wait in BuiltFullAttack(unit, to, fire)) yield return wait;

                RemoveWitness(fighterUnit); spawned.Remove(fighterUnit);
                RemoveWitness(amateur); spawned.Remove(amateur);
            }
            finally
            {
                Restore(silenced);
            }
        }

        private static void SetStats(UnitEntityData unit, int str, int dex, int con, int intel, int wis, int cha)
        {
            var s = unit.Descriptor.Stats;
            s.Strength.BaseValue = str; s.Dexterity.BaseValue = dex; s.Constitution.BaseValue = con;
            s.Intelligence.BaseValue = intel; s.Wisdom.BaseValue = wis; s.Charisma.BaseValue = cha;
        }

        private static bool HasFeat(UnitEntityData unit, string guid)
        {
            var feature = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(guid);
            return feature != null && unit.Descriptor.HasFact(feature);
        }

        /// <summary>One native level with the planned selections; every pick records whether it was offered and taken.</summary>
        private static void LevelWith(UnitEntityData unit, BlueprintCharacterClass characterClass, int classLevel, Pick[] picks, JObject row,
            bool multiclass = false, BlueprintArchetype archetype = null, bool cancelInsteadOfCommit = false,
            bool finishAlchemist = false)
        {
            bool chargen = unit.Descriptor.Progression.CharacterLevel == 0;
            // With Call of the Wild the automatic picks include a deity that can rule out the alignment.
            finishAlchemist |= script == "gunChemistAcceptanceLifecycle" && AppDomain.CurrentDomain.GetAssemblies().Any(value => value.GetName().Name == "CallOfTheWild");
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null,
                chargen ? LevelUpState.CharBuildMode.CharGen : LevelUpState.CharBuildMode.LevelUp);
            var taken = new JArray();
            row["picks"] = taken;
            try
            {
                if (chargen) CompleteCharGen(controller, row);
                if (!controller.SelectClass(characterClass, false)) throw new InvalidOperationException("class refused at level " + classLevel);
                if (archetype != null)
                {
                    row["archetypeAdded"] = controller.AddArchetype(archetype);
                    if (!(bool)row["archetypeAdded"]) throw new InvalidOperationException("archetype refused: " + archetype.name);
                }
                controller.ApplyClassMechanics();
                foreach (Pick pick in picks)
                {
                    var state = controller.State.Selections.FirstOrDefault(s => !s.Selected &&
                        (s.Selection as BlueprintScriptableObject)?.AssetGuid == pick.Selection);
                    var item = state == null ? null : state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                        .FirstOrDefault(i => i.Feature != null && i.Feature.AssetGuid == pick.Feature &&
                            (pick.Param == null || (i.Param != null && i.Param.Blueprint != null && i.Param.Blueprint.AssetGuid == pick.Param)));
                    bool offered = item != null && state.Selection.CanSelect(controller.Preview, controller.State, state, item);
                    bool selected = offered && controller.SelectFeature(state, item);
                    taken.Add(new JObject { ["selection"] = pick.Selection, ["feature"] = pick.Feature, ["param"] = pick.Param,
                        ["selectionPresent"] = state != null, ["offered"] = offered, ["selected"] = selected });
                }
                row["unselectedSelectionsBeforeCompletion"] = new JArray(controller.State.Selections.Where(s => !s.Selected &&
                    s.CanSelectAnything(controller.State, controller.Preview)).Select(s => (s.Selection as BlueprintScriptableObject)?.name));
                // Every remaining mandatory choice is made through the native controller: attribute increases, any open
                // feature selection (first selectable item by GUID, deterministic) and skill points.
                while (controller.State.AttributePoints > 0 && controller.SpendAttributePoint(StatType.Dexterity)) { }
                var automatic = new JArray();
                row["automaticPicks"] = automatic;
                for (int guard = 0; guard < 40; guard++)
                {
                    var open = controller.State.Selections.FirstOrDefault(s => !s.Selected && s.CanSelectAnything(controller.State, controller.Preview));
                    if (open == null) break;
                    var choice = open.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                        .Where(i => i.Feature != null && open.Selection.CanSelect(controller.Preview, controller.State, open, i))
                        .OrderBy(i => i.Feature.AssetGuid + "|" + (i.Param != null && i.Param.Blueprint != null ? i.Param.Blueprint.AssetGuid : ""), StringComparer.Ordinal)
                        .FirstOrDefault();
                    if (choice == null || !controller.SelectFeature(open, choice)) break;
                    automatic.Add(new JObject { ["selection"] = (open.Selection as BlueprintScriptableObject)?.name, ["feature"] = choice.Feature.name,
                        ["param"] = choice.Param != null && choice.Param.Blueprint != null ? choice.Param.Blueprint.name : null });
                }
                SpendSkills(controller);
                if (finishAlchemist)
                {
                    // Class level 1 may have mandatory formulae in ExtraSelected.
                    var spells=new JArray();
                    row["formulae"]=spells;
                    row["extraBefore"]=new JArray(controller.State.SpellSelections.Select(x=>x.ExtraSelected?.Count(s=>s==null)??0));
                    for(int guard=0;guard<48 && !controller.State.IsComplete();guard++)
                        if(!BrownFurProbe.ChooseCombinationSpell(controller,spells)) break;
                    row["extraAfter"]=new JArray(controller.State.SpellSelections.Select(x=>x.ExtraSelected?.Count(s=>s==null)??0));
                    if (!controller.State.IsComplete() && controller.State.CanSelectAlignment)
                    {
                        // A newly selected deity can constrain the original choice.
                        foreach(var alignment in new[]{Alignment.TrueNeutral,Alignment.ChaoticEvil,Alignment.NeutralGood})
                            if(controller.SelectAlignment(alignment) && controller.State.IsComplete()) break;
                    }
                }
                row["unselectedSelectionsWithChoices"] = new JArray(controller.State.Selections.Where(s => !s.Selected &&
                    s.CanSelectAnything(controller.State, controller.Preview)).Select(s => (s.Selection as BlueprintScriptableObject)?.name));
                row["exchangeSelectionPresent"] = controller.State.Selections.Any(s =>
                    (s.Selection as BlueprintScriptableObject)?.AssetGuid == AmateurExchange);
                row["exchangeSelectionCanSelectAnything"] = controller.State.Selections.Where(s =>
                    (s.Selection as BlueprintScriptableObject)?.AssetGuid == AmateurExchange)
                    .Select(s => (JToken)s.CanSelectAnything(controller.State, controller.Preview)).FirstOrDefault();
                bool complete = controller.State.IsComplete();
                row["nativeLevelUpComplete"] = complete;
                if (cancelInsteadOfCommit)
                {
                    row["previewHadExtraGritRanks"] = controller.Preview.Progression.Features.GetRank(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ExtraGritFeat));
                    row["previewHadAmateur"] = controller.Preview.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(AmateurGunslingerFeat));
                    controller.Cancel();
                    row["cancelled"] = true;
                    row["classLevelAfter"] = unit.Descriptor.Progression.GetClassLevel(characterClass);
                    return;
                }
                if (!complete)
                {
                    row["incompleteBecause"] = new JObject
                    {
                        ["stats"] = controller.State.StatsDistribution.IsComplete(), ["race"] = controller.State.CanSelectRace,
                        ["raceStat"] = controller.State.CanSelectRaceStat, ["alignment"] = controller.State.CanSelectAlignment,
                        ["name"] = controller.State.CanSelectName, ["portrait"] = controller.State.CanSelectPortrait,
                        ["gender"] = controller.State.CanSelectGender, ["voice"] = controller.State.CanSelectVoice,
                        ["attributePoints"] = controller.State.AttributePoints, ["skills"] = controller.State.IsSkillPointsComplete()
                    };
                    controller.Cancel();
                    throw new InvalidOperationException("native level-up incomplete at class level " + classLevel);
                }
                controller.Commit();
            }
            catch
            {
                if (unit.Descriptor.Progression.GetClassLevel(characterClass) < classLevel) controller.Cancel();
                throw;
            }
            row["classLevelAfter"] = unit.Descriptor.Progression.GetClassLevel(characterClass);
        }

        private static void CompleteCharGen(LevelUpController controller, JObject row)
        {
            var chargen = new JObject();
            row["chargen"] = chargen;
            LevelUpState state = controller.State;
            if (state.CanSelectRace)
                chargen["race"] = controller.SelectRace(controller.Unit.Progression.Race ?? BlueprintRoot.Instance.Progression.CharacterRaces.First());
            if (state.CanSelectRaceStat) chargen["raceStat"] = controller.SelectRaceStat(StatType.Dexterity);
            // Point buy through the native distribution: Dexterity, Wisdom, Constitution, Strength, Intelligence, Charisma.
            var order = new[] { StatType.Dexterity, StatType.Wisdom, StatType.Constitution, StatType.Strength, StatType.Intelligence, StatType.Charisma };
            for (int guard = 0; guard < 200 && !state.StatsDistribution.IsComplete(); guard++)
                if (!order.Any(stat => controller.AddStatPoint(stat))) break;
            chargen["statsComplete"] = state.StatsDistribution.IsComplete();
            if (state.CanSelectAlignment) chargen["alignment"] = controller.SelectAlignment(Alignment.TrueNeutral);
            if (state.CanSelectGender) chargen["gender"] = controller.SelectGender(Gender.Male);
            if (state.CanSelectName) chargen["name"] = controller.SelectName("Probe Gunslinger");
            if (state.CanSelectPortrait) chargen["portrait"] = controller.SelectPortrait(BlueprintRoot.Instance.CharGen.Portraits.First());
            if (state.CanSelectVoice) chargen["voice"] = controller.SelectVoice(BlueprintRoot.Instance.CharGen.MaleVoices.First());
        }

        private static void SpendSkills(LevelUpController controller)
        {
            var skills = new[] { StatType.SkillPerception, StatType.SkillMobility, StatType.SkillAthletics, StatType.SkillKnowledgeWorld,
                StatType.SkillPersuasion, StatType.SkillStealth, StatType.SkillThievery, StatType.SkillLoreNature, StatType.SkillUseMagicDevice,
                StatType.SkillKnowledgeArcana, StatType.SkillLoreReligion };
            for (int guard = 0; guard < 400 && !controller.State.IsSkillPointsComplete(); guard++)
                if (!skills.Any(skill => controller.SpendSkillPoint(skill))) break;
        }

        private static void OfferCheck(UnitEntityData unit, BlueprintCharacterClass characterClass, string selectionGuid, string[] features, JObject row)
        {
            LevelUpController controller = LevelUpController.StartWithoutAssigningStaticInstance(unit.Descriptor, false, null, null,
                LevelUpState.CharBuildMode.CharGen);
            try
            {
                controller.SelectClass(characterClass, false);
                controller.ApplyClassMechanics();
                var state = controller.State.Selections.FirstOrDefault(s => !s.Selected &&
                    (s.Selection as BlueprintScriptableObject)?.AssetGuid == selectionGuid);
                row["selectionPresent"] = state != null;
                if (state == null) return;
                var items = state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview).ToList();
                foreach (string guid in features)
                {
                    var item = items.FirstOrDefault(i => i.Feature != null && i.Feature.AssetGuid == guid);
                    row[guid] = new JObject { ["listed"] = item != null,
                        ["selectable"] = item != null && state.Selection.CanSelect(controller.Preview, controller.State, state, item) };
                }
            }
            finally
            {
                controller.Cancel();
            }
        }

        private IEnumerable<object> BuiltFullAttack(UnitEntityData actor, Vector3 to, JObject row)
        {
            UnitEntityData target = SpawnHostile(actor, to);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, ModifierDescriptor.None);
            actor.IsBrainActive = false;
            observer.Shooters.Add(actor);
            row["fixture"] = "the normally built Gunslinger 8; target: hostile fixture with a hit-point buffer; no attack bonus added; attributes from native point buy; preparation reloads wait for the actor's own cooldown";
            ItemEntityWeapon primary = Equip(actor, Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            actor.Body.SecondaryHand.InsertItem(secondary);
            actor.View.HandsEquipment.UpdateAll();
            actor.View.HandsEquipment.ForceSwitch(true);
            SetRounds(primary, false);
            SetRounds(secondary, false);
            object ammunition = ProductStatic(Bootstrap, "BasicAmmunition");
            var paper = (BlueprintItem)Member(ammunition, "PaperCartridge");
            var inventory = Game.Instance.Player.Inventory;
            int paperBefore = inventory.Count(paper);
            inventory.Add(paper, 6);
            Type orders = Product("KingmakerGunslinger.Firing.NativeFirearmAttackOrder");
            try
            {
                // Granted controls only: the paper cartridge mode toggle (if the build has it), Reload Firearm for each
                // pistol (Use Off-Hand Pistol selects the second), and Reload Firearm set as the auto-use ability.
                object mode = ProductStatic(Bootstrap, "PaperCartridgeMode");
                var toggleBlueprint = (BlueprintActivatableAbility)Member(mode, "Ability");
                var paperToggle = actor.Descriptor.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>().FirstOrDefault(a => a.Blueprint == toggleBlueprint);
                row["paperModeGranted"] = paperToggle != null;
                if (paperToggle != null) paperToggle.IsOn = true;
                var reloadBlueprint = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                var reload = actor.Descriptor.Abilities.GetAbility(reloadBlueprint);
                row["reloadGranted"] = reload != null;
                row["gritBefore"] = GritOf(actor);
                row["paperBefore"] = inventory.Count(paper);
                yield return GameSeconds(0.4);
                var selection = (BlueprintActivatableAbility)ProductStatic("KingmakerGunslinger.Actions.DualPistolSelection", "Ability");
                var offHand = actor.Descriptor.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>().FirstOrDefault(a => a.Blueprint == selection);
                row["offHandToggleGranted"] = offHand != null;
                var loads = new JArray();
                row["loadingWithGrantedReload"] = loads;
                foreach (bool off in new[] { false, true })
                {
                    if (offHand != null) offHand.IsOn = off;
                    yield return GameSeconds(0.3);
                    var load = new JObject { ["offHandToggle"] = off };
                    loads.Add(load);
                    // Normal action budget: wait for the actor's own cooldowns, no bypass.
                    double ready = Now();
                    yield return Until("reload cooldown", () => actor.CombatState.Cooldown.StandardAction <= 0f && actor.CombatState.Cooldown.MoveAction <= 0f || Now() > ready + 12, 30);
                    load["cooldownBefore"] = new JObject { ["standard"] = actor.CombatState.Cooldown.StandardAction, ["move"] = actor.CombatState.Cooldown.MoveAction };
                    Ability fact = actor.Descriptor.Abilities.GetAbility(reloadBlueprint);
                    var reloadCommand = new UnitUseAbility(new AbilityData(fact), new Kingmaker.Utility.TargetWrapper(actor));
                    load["commandType"] = reloadCommand.Type.ToString();
                    actor.Commands.Run(reloadCommand);
                    UnitUseAbility use = reloadCommand;
                    double t0 = Now();
                    yield return Until("built reload", () => (use.IsFinished && use.ExecutionProcess != null && use.ExecutionProcess.IsEnded) || Now() > t0 + 12, 30);
                    load["result"] = Used(use);
                    load["cooldownAfter"] = new JObject { ["standard"] = actor.CombatState.Cooldown.StandardAction, ["move"] = actor.CombatState.Cooldown.MoveAction };
                    load["after"] = new JObject { ["primary"] = Loaded(primary), ["secondary"] = Loaded(secondary) };
                }
                if (offHand != null) offHand.IsOn = false;
                actor.AutoUseAbility = reload == null ? null : new AbilityData(reload);
                row["paperBeforeAttack"] = inventory.Count(paper);
                yield return GameSeconds(6.5);
                Fight(actor, target);
                yield return GameSeconds(0.5);
                int before = observer.Shots.Count;
                var command = (UnitCommand)orders.GetMethod("CreateAttack", Any).Invoke(null, new object[] { actor, target });
                object invocation = orders.GetMethod("BeginInput", Any).Invoke(null, null);
                orders.GetMethod("Submit", Any).Invoke(null, new object[] { actor.Commands, command, invocation });
                orders.GetMethod("CompleteInput", Any).Invoke(null, new[] { invocation });
                orders.GetMethod("EndInput", Any).Invoke(null, new[] { invocation });
                var bonusRule = Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleCalculateAttackBonusWithoutTarget(actor, primary, 0));
                row["mainHandAttackBonusSources"] = new JArray(bonusRule.BonusSources.Select(b => (b.Source == null ? "?" : b.Source.Name) + ":" + b.Bonus));
                row["mainHandAttackBonus"] = bonusRule.Result;
                row["cooldownBeforeAttack"] = new JObject { ["standard"] = actor.CombatState.Cooldown.StandardAction, ["move"] = actor.CombatState.Cooldown.MoveAction };
                row["orderSubmitted"] = actor.Commands.Raw.Contains(command) || actor.Commands.Queue.Contains(command) || command.IsFinished;
                double started = Now();
                yield return Until("the built gunslinger's player attack", () => command.IsFinished || Now() > started + 12d, 60);
                row["commandResult"] = command.Result.ToString();
                row["plannedAttacks"] = new JArray(((UnitAttack)command).AllAttacks.Select(a => Hand(actor, a.Weapon)));
                row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
                {
                    ["hand"] = Hand(actor, s.Key.Weapon), ["attackBonus"] = s.Key.AttackBonus, ["natural"] = s.Key.Roll.ToString(),
                    ["result"] = s.Key.Result.ToString()
                }));
                row["paperAfter"] = inventory.Count(paper);
                row["gritAfter"] = GritOf(actor);
                row["loadedAfter"] = new JObject { ["primary"] = Loaded(primary), ["secondary"] = Loaded(secondary) };
            }
            finally
            {
                inventory.Remove(paper, Math.Max(0, inventory.Count(paper) - paperBefore));
                row["paperRestored"] = inventory.Count(paper) == paperBefore;
            }
            ReleaseWitness(actor, target);
        }
    }
}
