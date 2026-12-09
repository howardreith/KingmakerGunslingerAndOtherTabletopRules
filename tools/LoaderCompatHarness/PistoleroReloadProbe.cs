using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Pistolero playtest repairs, Sprint 4. Automatic reloading in an eligible dual full attack (paper cartridges with
    /// Rapid Reload, Gun Twirling's free holster with Quick Draw, auto-use Reload Firearm) for each loadout and both selector
    /// states, a contested single cartridge, auto-use off, the reload the game generates on a click when neither pistol can
    /// fire (selector on, the off-hand pistol loaded but held back), Quick Clear's banner and successive clears, and the
    /// two-weapon attack modifiers of a level-7 Pistolero with and without Two-Weapon Fighting.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> PistoleroReloadMatrix()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["reloadMatrix"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (bool selector in new[] { false, true })
                    foreach (string loadout in new[] { "main-empty-off-loaded", "main-loaded-off-empty", "both-empty" })
                    {
                        string key = "fullAttack-" + loadout + "-selector-" + (selector ? "on" : "off");
                        foreach (object w in Round2Step(key, rows, () => DualAutoReloadCase(key, rows, from, to, loadout, selector,
                            loadout == "both-empty" ? 2 : 4, autoUse: true))) yield return w;
                    }
                foreach (object w in Round2Step("fullAttack-both-empty-one-cartridge", rows, () => DualAutoReloadCase(
                    "fullAttack-both-empty-one-cartridge", rows, from, to, "both-empty", false, 1, autoUse: true))) yield return w;
                foreach (object w in Round2Step("fullAttack-both-empty-auto-use-off", rows, () => DualAutoReloadCase(
                    "fullAttack-both-empty-auto-use-off", rows, from, to, "both-empty", false, 4, autoUse: false))) yield return w;
                foreach (object w in Round2Step("singlePistolAutoUse", rows, () => SinglePistolAutoReload(rows, from, to))) yield return w;
                foreach (bool selector in new[] { true, false })
                {
                    string key = "generatedReload-selector-" + (selector ? "on" : "off");
                    foreach (object w in Round2Step(key, rows, () => GeneratedReloadCase(key, rows, from, to, selector))) yield return w;
                }
                foreach (object w in Round2Step("quickClear", rows, () => QuickClearCases(rows, from, to))) yield return w;
                foreach (bool twf in new[] { false, true })
                {
                    string key = "twoWeaponModifiers-" + (twf ? "with-twf" : "without-twf");
                    foreach (object w in Round2Step(key, rows, () => TwoWeaponModifierCase(key, rows, from, to, twf))) yield return w;
                }
            }
            finally
            {
                Restore(silenced);
            }
        }

        private void FreeReloadKit(UnitEntityData actor)
        {
            HandlingFeats(actor);
            AddFeat(actor, RapidReloadPistolChoice);
            PaperMode(actor, true);
        }

        private IEnumerable<object> DualAutoReloadCase(string key, JObject rows, Vector3 from, Vector3 to, string loadout, bool selector,
            int cartridges, bool autoUse)
        {
            var row = new JObject();
            rows[key] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("ReloadMatrix", from, to, out UnitEntityData target, out ItemEntityWeapon primary,
                out ItemEntityWeapon secondary, 1);
            FreeReloadKit(actor);
            if (autoUse) AutoUseReload(actor); else actor.AutoUseAbility = null;
            var toggle = SelectionToggle(actor);
            if (toggle != null) toggle.IsOn = selector;
            row["fixture"] = "level-1 Gunslinger, two early pistols, paper cartridges with Rapid Reload (free), Gun Twirling + Quick Draw (free holster), " +
                "auto-use Reload Firearm " + (autoUse ? "on" : "off") + ", Use Off-Hand Pistol " + (selector ? "on" : "off") + ", " + cartridges + " paper cartridge(s)";
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("dual.reload-before-attack", "dual.attack-skipped", "dual.reload", "[reload][ability.loaded]", "attack.round-consumed");
            try
            {
                ammunition.Exactly(0, 0, cartridges);
                SetRounds(primary, loadout == "main-loaded-off-empty");
                SetRounds(secondary, loadout == "main-empty-off-loaded");
                yield return GameSeconds(0.2);
                row["selectorOn"] = toggle != null && toggle.IsOn;
                row["before"] = new JObject { ["weapons"] = Pair(primary, secondary), ["ammunition"] = ammunition.Counts() };
                foreach (object w in FullAttackRecorded(actor, target, row)) yield return w;
                row["after"] = new JObject { ["weapons"] = Pair(primary, secondary), ["ammunition"] = ammunition.Counts() };
                row["productLog"] = log.Lines;
                row["reloadsByHand"] = new JObject
                {
                    ["Primary"] = log.Lines.Count(l => ((string)l).Contains("reload-before-attack") && ((string)l).Contains("Primary")),
                    ["Secondary"] = log.Lines.Count(l => ((string)l).Contains("reload-before-attack") && ((string)l).Contains("Secondary"))
                };
            }
            finally
            {
                log.Dispose();
                ammunition.Dispose();
            }
            ReleaseWitness(actor, target);
            yield return GameSeconds(0.3);
        }

        private IEnumerable<object> SinglePistolAutoReload(JObject rows, Vector3 from, Vector3 to)
        {
            var row = new JObject();
            rows["singlePistolAutoUse"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("SingleAutoUse", from, to, out UnitEntityData target, out ItemEntityWeapon primary,
                out ItemEntityWeapon secondary, 1);
            actor.Body.SecondaryHand.RemoveItem(false);
            secondary.Dispose();
            AddFeat(actor, RapidReloadPistolChoice);
            PaperMode(actor, true);
            AutoUseReload(actor);
            var ammunition = new AmmunitionScope();
            try
            {
                ammunition.Exactly(0, 0, 2);
                SetRounds(primary, false);
                row["fixture"] = "one empty pistol, paper cartridges with Rapid Reload (free), auto-use Reload Firearm on: an ordinary attack order";
                row["before"] = new JObject { ["weapon"] = FullState(primary), ["ammunition"] = ammunition.Counts() };
                Fight(actor, target);
                yield return GameSeconds(0.3);
                int before = observer.Shots.Count;
                var command = UnitAttack.CreateAttackCommand(actor, target);
                row["constructed"] = command == null ? null : command.GetType().Name;
                if (command != null) actor.Commands.Run(command);
                double started = Now();
                yield return Until("single auto-use", () => observer.Shots.Count > before || Now() > started + 8, 25);
                yield return GameSeconds(1.0);
                row["after"] = new JObject { ["weapon"] = FullState(primary), ["ammunition"] = ammunition.Counts() };
                row["attackRolls"] = observer.Shots.Count - before;
            }
            finally { ammunition.Dispose(); }
            ReleaseWitness(actor, target);
        }

        /// <summary>
        /// Neither pistol can fire and only the main pistol can take a reload: the fixture main character (a selectable party
        /// member with Reload Firearm on auto-use, loose ammunition, no Rapid Reload) holds an empty main pistol and a Wrecked
        /// off-hand pistol. The player's click on the enemy (native ClickUnitHandler.OnClick) makes the game generate the
        /// auto-use reload; the selector decides nothing here because the off-hand pistol cannot take a reload.
        /// </summary>
        private IEnumerable<object> GeneratedReloadCase(string key, JObject rows, Vector3 from, Vector3 to, bool selector)
        {
            var row = new JObject();
            rows[key] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var reloadBlueprint = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            ItemEntity priorPrimary = main.Body.PrimaryHand.MaybeItem, priorSecondary = main.Body.SecondaryHand.MaybeItem;
            bool grantedReload = main.Descriptor.Abilities.GetAbility(reloadBlueprint) == null;
            if (grantedReload) main.Descriptor.AddFact(reloadBlueprint);
            var added = new List<Feature>();
            object gunslinger = ProductStatic(Bootstrap, "GunslingerClass");
            foreach (BlueprintFeature fact in new[] { (BlueprintFeature)Member(Member(gunslinger, "Grit"), "Feature") })
                if (fact != null && !main.Descriptor.HasFact(fact)) added.Add(main.Descriptor.Progression.Features.AddFeature(fact));
            var priorAutoUse = main.AutoUseAbility;
            bool priorBrain = main.IsBrainActive;
            var ammunition = new AmmunitionScope();
            UnitEntityData target = SpawnHostile(main, main.Position + (to - from).normalized * 5f);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            var primary = new ItemEntityWeapon(Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            try
            {
                main.IsBrainActive = false;
                main.Commands.InterruptAll(true);
                if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                main.Body.PrimaryHand.InsertItem(primary);
                main.Body.SecondaryHand.InsertItem(secondary);
                main.View.HandsEquipment.UpdateAll();
                HandlingFeats(main);
                PaperMode(main, false);
                ammunition.Exactly(4, 4, 0);
                SetRounds(primary, false);
                SetState(secondary, WreckedEmpty());
                var toggle = SelectionToggle(main);
                if (toggle != null) toggle.IsOn = selector;
                main.AutoUseAbility = new AbilityData(main.Descriptor.Abilities.GetAbility(reloadBlueprint));
                Fight(main, target);
                yield return GameSeconds(0.5);
                Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, false, false);
                main.CombatState.Cooldown.StandardAction = 0f;
                main.CombatState.Cooldown.MoveAction = 0f;
                row["fixture"] = "fixture main character (grit class feature added), empty main pistol, Wrecked off-hand pistol, loose ammunition, " +
                    "no Rapid Reload, Gun Twirling + Quick Draw, auto-use Reload Firearm, Use Off-Hand Pistol " + (selector ? "on" : "off") +
                    "; native ClickUnitHandler.OnClick on the enemy";
                row["selectorOn"] = toggle != null && toggle.IsOn;
                row["before"] = new JObject { ["weapons"] = Pair(primary, secondary), ["ammunition"] = ammunition.Counts() };
                row["clickHandled"] = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
                UnitCommand retained = main.Commands.Raw.FirstOrDefault(c => c != null && !c.IsFinished);
                row["generated"] = retained == null ? null : retained.GetType().Name +
                    (retained is UnitUseAbility ? ":" + ((UnitUseAbility)retained).Spell.Blueprint.name : "");
                row["generatedActionType"] = retained == null ? null : retained.Type.ToString();
                Game.Instance.IsPaused = false;
                double started = Now();
                yield return Until(key, () => retained == null || retained.IsFinished || Now() > started + 8, 25);
                Game.Instance.IsPaused = true;
                row["commandResult"] = retained == null ? null : retained.Result.ToString();
                row["after"] = new JObject { ["weapons"] = Pair(primary, secondary), ["ammunition"] = ammunition.Counts(),
                    ["standardCooldown"] = main.CombatState.Cooldown.StandardAction, ["moveCooldown"] = main.CombatState.Cooldown.MoveAction };
            }
            finally
            {
                ammunition.Dispose();
                main.Commands.InterruptAll(true);
                if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                primary.Dispose();
                secondary.Dispose();
                main.CombatState.LeaveCombat();
            }
            observer.Units.Remove(target);
            RemoveWitness(target);
            spawned.Remove(target);
            if (priorPrimary != null && priorPrimary.Collection != null) main.Body.PrimaryHand.InsertItem(priorPrimary);
            if (priorSecondary != null && priorSecondary.Collection != null) main.Body.SecondaryHand.InsertItem(priorSecondary);
            main.AutoUseAbility = priorAutoUse;
            main.IsBrainActive = priorBrain;
            foreach (Feature fact in added) if (fact != null) main.Descriptor.Progression.Features.RemoveFact(fact);
            if (grantedReload) main.Descriptor.RemoveFact(main.Descriptor.Abilities.GetAbility(reloadBlueprint));
            yield return GameSeconds(0.3);
        }

        private static object WreckedEmpty()
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object wrecked = Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Wrecked");
            object schema = stateType.GetField("CurrentSchemaVersion", Any).GetValue(null);
            return stateType.GetConstructors(Any).Single(c => c.GetParameters().Length == 4).Invoke(new[] { schema, 0, null, wrecked });
        }

        private static object BrokenLoaded()
        {
            Type stateType = Product("KingmakerGunslinger.Firearms.FirearmState");
            object broken = Enum.Parse(Product("KingmakerGunslinger.Firearms.FirearmCondition"), "Broken");
            object loose = Member(ProductStatic("KingmakerGunslinger.Ammunition.ReloadAmmunitionProfileCatalog", "LooseBasic"), "LoadedAmmunition");
            object schema = stateType.GetField("CurrentSchemaVersion", Any).GetValue(null);
            return stateType.GetConstructors(Any).Single(c => c.GetParameters().Length == 4).Invoke(new[] { schema, 1, loose, broken });
        }

        private IEnumerable<object> QuickClearCases(JObject rows, Vector3 from, Vector3 to)
        {
            var root = new JObject();
            rows["quickClear"] = root;
            object quickClear = Member(ProductStatic(Bootstrap, "GunslingerClass"), "QuickClear");
            var standard = (BlueprintAbility)Member(quickClear, "StandardAbility");
            var move = (BlueprintAbility)Member(quickClear, "MoveAbility");
            foreach (string scenario in new[] { "selector-off-both-broken", "selector-off-off-hand-broken", "selector-on-both-broken", "none-broken" })
            {
                var row = new JObject();
                root[scenario] = row;
                Game.Instance.IsPaused = true;
                UnitEntityData actor = DualWitness("QuickClear", from, to, out UnitEntityData target, out ItemEntityWeapon primary,
                    out ItemEntityWeapon secondary, 1);
                var toggle = SelectionToggle(actor);
                if (toggle != null) toggle.IsOn = scenario.StartsWith("selector-on");
                var warnings = new WarningWitness();
                IDisposable subscription = EventBus.Subscribe(warnings);
                var log = new ProductLogTap("quick-clear", "dual.action-bound", "[condition]");
                try
                {
                    SetRounds(primary, true);
                    SetRounds(secondary, true);
                    if (scenario == "selector-off-both-broken" || scenario == "selector-on-both-broken") { SetState(primary, BrokenLoaded()); SetState(secondary, BrokenLoaded()); }
                    if (scenario == "selector-off-off-hand-broken") SetState(secondary, BrokenLoaded());
                    Fight(actor, target);
                    yield return GameSeconds(0.3);
                    var uses = new JArray();
                    row["uses"] = uses;
                    foreach (BlueprintAbility ability in new[] { standard, move })
                    {
                        var use = new JObject();
                        uses.Add(use);
                        use["ability"] = ability.name;
                        int grit = Grit(actor);
                        actor.CombatState.Cooldown.StandardAction = 0f;
                        actor.CombatState.Cooldown.MoveAction = 0f;
                        Ability fact = actor.Descriptor.Abilities.GetAbility(ability);
                        if (fact == null) { use["granted"] = false; continue; }
                        var data = new AbilityData(fact);
                        use["available"] = data.IsAvailable;
                        use["reason"] = ability.ComponentsArray.OfType<IAbilityAvailabilityProvider>().Select(p => p.GetReason()).FirstOrDefault();
                        use["before"] = Pair(primary, secondary);
                        if (data.IsAvailable)
                        {
                            UnitUseAbility command = Use(actor, ability, actor, use);
                            yield return Finished(command);
                            use.Merge(Used(command));
                        }
                        else
                        {
                            // The player's click on the unavailable action-bar slot: the native slot shows the reason banner
                            // and logs it; the banner is photographed.
                            Game.Instance.UI.SelectionManager.SelectUnit(actor.View, true, false, false);
                            var slot = new Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility { Ability = data, Unit = actor };
                            slot.OnClick();
                            for (int f = 0; f < 6; f++) yield return null;
                            foreach (object w in CaptureNamed(new JArray(), "quick-clear-banner-" + scenario + "-" + ability.name)) yield return w;
                        }
                        use["after"] = Pair(primary, secondary);
                        use["gritSpent"] = grit - Grit(actor);
                    }
                    row["warnings"] = warnings.Text;
                    row["productLog"] = log.Lines;
                }
                finally
                {
                    log.Dispose();
                    subscription.Dispose();
                }
                ReleaseWitness(actor, target);
                yield return GameSeconds(0.3);
            }
        }

        private IEnumerable<object> TwoWeaponModifierCase(string key, JObject rows, Vector3 from, Vector3 to, bool twf)
        {
            var row = new JObject();
            rows[key] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("TwoWeapon", from, to, out UnitEntityData target, out ItemEntityWeapon primary,
                out ItemEntityWeapon secondary, 7);
            actor.Stats.AdditionalAttackBonus.BaseValue = 0;
            if (twf) AddFeat(actor, TwoWeaponFightingFeat);
            row["fixture"] = "level-7 Gunslinger (base attack bonus 7), two mundane early pistols, Dexterity 18, " + (twf ? "with" : "without") +
                " Two-Weapon Fighting; the native attack bonus without a target per hand, then a full attack's roll breakdowns";
            row["hasTwoWeaponFighting"] = actor.Descriptor.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TwoWeaponFightingFeat));
            foreach (var pair in new[] { new { Name = "main", Weapon = primary }, new { Name = "off", Weapon = secondary } })
            {
                var sheet = Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(actor, pair.Weapon, 0));
                row["withoutTarget-" + pair.Name] = new JObject { ["result"] = sheet.Result, ["sources"] = Sources(sheet.BonusSources) };
            }
            SetRounds(primary, true);
            SetRounds(secondary, true);
            var breakdown = new JArray();
            row["fullAttack"] = breakdown;
            var tap = new AttackBreakdownTap { Attacker = actor, Rows = breakdown };
            IDisposable subscription = EventBus.Subscribe(tap);
            try
            {
                foreach (object w in FullAttackRecorded(actor, target, row)) yield return w;
            }
            finally { subscription.Dispose(); }
            ReleaseWitness(actor, target);
            yield return GameSeconds(0.3);
        }

        private static JArray Sources(IEnumerable sources)
        {
            var result = new JArray();
            if (sources == null) return result;
            foreach (object source in sources)
            {
                if (source == null) continue;
                var row = new JObject();
                foreach (string member in new[] { "Value", "Bonus", "Descriptor", "Source", "Fact", "Name" })
                {
                    object value = TryMember(source, member);
                    if (value != null) row[member] = value is UnityEngine.Object ? ((UnityEngine.Object)value).name : Convert.ToString(value);
                }
                if (row.Count == 0) row["text"] = source.ToString();
                result.Add(row);
            }
            return result;
        }

        private static object TryMember(object instance, string name)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo property = instance.GetType().GetProperty(name, flags);
            if (property != null && property.GetIndexParameters().Length == 0) { try { return property.GetValue(instance, null); } catch (Exception) { return null; } }
            FieldInfo field = instance.GetType().GetField(name, flags);
            return field == null ? null : field.GetValue(instance);
        }

        private sealed class AttackBreakdownTap : IGlobalRulebookHandler<RuleAttackRoll>
        {
            internal UnitEntityData Attacker;
            internal JArray Rows;
            public void OnEventAboutToTrigger(RuleAttackRoll evt) { }
            public void OnEventDidTrigger(RuleAttackRoll evt)
            {
                if (evt.Initiator != Attacker) return;
                var rule = evt.AttackBonusRule;
                Rows.Add(new JObject
                {
                    ["hand"] = Hand(Attacker, evt.Weapon), ["attackBonus"] = evt.AttackBonus, ["penaltyPassed"] = evt.AttackBonusPenalty,
                    ["ruleResult"] = rule == null ? null : (JToken)rule.Result,
                    ["ruleAttackBonusPenalty"] = rule == null ? null : (JToken)rule.AttackBonusPenalty,
                    ["sources"] = rule == null ? null : Sources(rule.BonusSources)
                });
            }
        }
    }
}
