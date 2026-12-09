using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.LevelUp.Phase;
using Kingmaker.Assets.UI.LevelUp;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Pistolero playtest repairs, Sprint 1 (Amateur Gunslinger retired; firing needs the grit class feature).
    ///
    /// Legacy saves (sessions pistolero-legacy-setup, run on the released v0.0.205 product source): the fixture main
    /// character is rebuilt by the native respec and native level-ups into one released Amateur build per launch and the
    /// game is saved: Amateur-only (Fighter 1, Amateur Gunslinger with Quick Clear), a kept deed overlapping a class grant
    /// (then Gunslinger 1 keeping Amateur Gunslinger; the standard class grants Quick Clear), a completed trade (Fighter 3
    /// with Extra Grit, then Gunslinger 1 trading for Extra Grit) and a Mysterious Stranger keep (the archetype does not
    /// grant Quick Clear). Those saves, copied into the private fixture folder, are loaded by the candidate.
    ///
    /// Candidate checks: the retired build after load, after a second load of a save written by the candidate, and after
    /// an ordinary native respec (Amateur Gunslinger must not be offered); the firing rule on a non-grit character with a
    /// borrowed loaded pistol (native click, dual pistols, auto-use reload, automatic attack construction, the discharge
    /// backstop) against Pistolero and Mysterious Stranger controls at zero grit; a non-firearm Quick Draw control; and the
    /// native new-character screen for a Human Pistolero's first level with both availability-filter states.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string PistoleroArchetype = "32a41699a7bf42dbbe7ae755d68d73cb";
        private const string ExoticFirearmsFeat = "b1a58cfdbf004f04ade7765373484c29";
        private const string DeadeyeDeedHint = "Deadeye";

        // ---- legacy setup (v0.0.205 product) ----

        private IEnumerator<object> PistoleroLegacySetup(string build)
        {
            var rows = new JObject();
            Record["pistoleroLegacy"] = rows;
            rows["build"] = build;
            rows["productVersion"] = ProductVersion();
            rows["beforeRespec"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
            foreach (object w in RespecInto(rows, "respecIntoAmateur", AmateurFighterPicks(), null)) yield return w;
            if (!RespecCommitted(rows, "respecIntoAmateur")) yield break;
            rows["afterRespec"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            var stranger = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(MysteriousStrangerArchetype);
            try
            {
                if (build == "keep" || build == "stranger-keep")
                {
                    var g1 = new JObject(); rows["gunslinger1"] = g1;
                    LevelWith(main, gunslinger, 1, new[] { new Pick(AmateurExchange, KeepAmateurOption) }, g1, multiclass: true,
                        archetype: build == "stranger-keep" ? stranger : null);
                }
            }
            catch (Exception exception)
            {
                rows["levelError"] = exception.GetType().Name + ": " + exception.Message;
                findings.Add("legacy " + build + " level-up failed: " + exception.Message);
            }
            if (build == "trade") foreach (object w in TradeLevels(rows, "standard", null)) yield return w;
            yield return GameSeconds(0.3);
            rows["beforeSave"] = GritBuild(Game.Instance.Player.MainCharacter.Value);
        }

        // ---- candidate: legacy load, second load and respec ----

        private IEnumerator<object> PistoleroLegacyCheck()
        {
            var rows = new JObject();
            Record["pistoleroLegacyCheck"] = rows;
            rows["productVersion"] = ProductVersion();
            yield return GameSeconds(0.5);
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            rows["afterLoad"] = RetiredBuild(main);
        }

        private IEnumerator<object> PistoleroLegacyRespec()
        {
            var rows = new JObject();
            Record["pistoleroLegacyRespec"] = rows;
            yield return GameSeconds(0.5);
            rows["afterLoad"] = RetiredBuild(Game.Instance.Player.MainCharacter.Value);
            rows["fixture"] = "an ordinary native respec of the loaded character into Fighter 1 (Toughness, Point Blank Shot, Improved " +
                "Initiative); before the picks the native basic feat selection is read for Amateur Gunslinger and the trade selection";
            var offer = new JObject();
            rows["offeredDuringRespec"] = offer;
            Func<LevelUpController, JObject, bool> inspect = (controller, evidence) =>
            {
                OfferRow(controller, BasicFeatSelection, AmateurGunslingerFeat, offer, "amateurInBasicFeats");
                offer["tradeSelectionPresent"] = controller.State.Selections.Any(s => (s.Selection as BlueprintScriptableObject)?.AssetGuid == AmateurExchange);
                offer["basicFeatSelections"] = controller.State.Selections.Count(s => (s.Selection as BlueprintScriptableObject)?.AssetGuid == BasicFeatSelection);
                return true;
            };
            foreach (object w in RespecInto(rows, "respec", new[]
            {
                new Pick(BasicFeatSelection, ToughnessFeat), new Pick(BasicFeatSelection, PointBlankShotFeat),
                new Pick(CombatFeatSelection, ImprovedInitiativeFeat)
            }, null, null, inspect)) yield return w;
            yield return GameSeconds(0.3);
            rows["afterRespec"] = RetiredBuild(Game.Instance.Player.MainCharacter.Value);
        }

        private static void OfferRow(LevelUpController controller, string selectionGuid, string featureGuid, JObject into, string key)
        {
            var state = controller.State.Selections.FirstOrDefault(s => (s.Selection as BlueprintScriptableObject)?.AssetGuid == selectionGuid);
            var item = state == null ? null : state.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                .FirstOrDefault(i => i.Feature != null && i.Feature.AssetGuid == featureGuid);
            into[key] = new JObject
            {
                ["selectionPresent"] = state != null, ["listed"] = item != null,
                ["selectable"] = item != null && state.Selection.CanSelect(controller.Preview, controller.State, state, item)
            };
        }

        /// <summary>GritBuild plus the retired identities, the class grit facts and the candidate's own firing decision.</summary>
        private JObject RetiredBuild(UnitEntityData unit)
        {
            JObject build = GritBuild(unit);
            foreach (var pair in new[] { new[] { "keepMarker", KeepAmateurOption }, new[] { "tradeSelection", AmateurExchange },
                new[] { "tradeOption", AmateurExchangeForExtraGrit } })
            {
                var fact = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(pair[1]);
                build[pair[0]] = fact != null && unit.Descriptor.HasFact(fact);
            }
            build["hasClassGrit"] = ClassGrit(unit);
            build["mayFire"] = MayFire(unit);
            build["basicFeatSelectionsTaken"] = unit.Descriptor.Progression.GetSelectionData(
                ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(BasicFeatSelection)).SelectionsByLevel
                .Sum(pair => pair.Value.Count);
            return build;
        }

        private static bool ClassGrit(UnitEntityData unit)
        {
            return (bool)Product("KingmakerGunslinger.Grit.GritOwnership").GetMethod("HasClassGrit", Any)
                .Invoke(null, new object[] { unit.Descriptor });
        }

        private static bool MayFire(UnitEntityData unit)
        {
            return (bool)Product("KingmakerGunslinger.Firing.FirearmUseEligibility").GetMethod("MayFire", Any)
                .Invoke(null, new object[] { unit });
        }

        private static string ProductVersion()
        {
            return Product(Bootstrap).Assembly.GetName().Version.ToString();
        }

        // ---- candidate: the firing rule ----

        private sealed class WarningWitness : IWarningNotificationUIHandler
        {
            internal readonly JArray Text = new JArray();
            public void HandleWarning(string text, bool addToLog = true) { Text.Add(text); }
            public void HandleWarning(WarningNotificationType warningType, bool addToLog = true) { Text.Add("<native enum:" + warningType + ">"); }
        }

        private IEnumerator<object> PistoleroFiringGate()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["firingGate"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("nonGritFighter", rows, () => NonGritFighterCases(from, to, rows))) yield return w;
                foreach (object w in Round2Step("mixedLoadout", rows, () => MixedLoadoutCases(from, to, rows))) yield return w;
                if (rows["mixedLoadoutFault"] != null) findings.Add("mixed loadout: the cases faulted before they finished");
                foreach (object w in Round2Step("pistoleroZeroGrit", rows, () => ClassGritControl(from, to, rows, "pistolero"))) yield return w;
                foreach (object w in Round2Step("strangerZeroGrit", rows, () => ClassGritControl(from, to, rows, "mysterious-stranger"))) yield return w;
                foreach (object w in Round2Step("quickDrawControl", rows, () => NonFirearmQuickDrawControl(from, rows))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> NonGritFighterCases(Vector3 from, Vector3 to, JObject rows)
        {
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var setup = new JObject();
            rows["nonGritFighterSetup"] = setup;
            setup["fixture"] = "fixture main character (selectable party member, no grit class feature) given Exotic Weapon Proficiency " +
                "(Firearms) and Reload Firearm, holding a borrowed loaded mundane pistol; a disposable hostile 5 m away; native " +
                "ClickUnitHandler.OnClick on the hostile is the player's order";
            setup["build"] = RetiredBuild(main);
            var reloadBlueprint = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
            ItemEntity priorPrimary = main.Body.PrimaryHand.MaybeItem, priorSecondary = main.Body.SecondaryHand.MaybeItem;
            bool grantedReload = main.Descriptor.Abilities.GetAbility(reloadBlueprint) == null;
            if (grantedReload) main.Descriptor.AddFact(reloadBlueprint);
            var added = new List<Feature>();
            var exotic = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ExoticFirearmsFeat);
            if (exotic != null && !main.Descriptor.HasFact(exotic)) added.Add(main.Descriptor.Progression.Features.AddFeature(exotic));
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            setup["stalePoolPresent"] = main.Descriptor.Resources.ContainsResource(grit);
            var priorAutoUse = main.AutoUseAbility;
            bool priorBrain = main.IsBrainActive;
            setup["mayFire"] = MayFire(main);
            setup["canEquipPistol"] = new ItemEntityWeapon(Firearm("Pistol")).CanBeEquippedBy(main.Descriptor);
            observer.Shooters.Add(main);
            foreach (string mode in new[] { "singleClick", "dualClick", "autoUseReloadClick", "automaticConstruction", "dischargeBackstop", "brainActive" })
            {
                var row = new JObject();
                rows["nonGrit-" + mode] = row;
                Game.Instance.IsPaused = true;
                var ammunition = new AmmunitionScope();
                var warnings = new WarningWitness();
                IDisposable subscription = EventBus.Subscribe(warnings);
                var log = new ProductLogTap("use.denied-no-grit", "attack.command-rejected", "attack.round-consumed", "attack.forced-miss");
                UnitEntityData target = SpawnHostile(main, main.Position + (to - from).normalized * 5f);
                target.IsBrainActive = false;
                target.Descriptor.State.AddCondition(UnitCondition.CantMove);
                target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                ItemEntityWeapon primary = new ItemEntityWeapon(Firearm("Pistol"));
                ItemEntityWeapon secondary = mode == "dualClick" ? new ItemEntityWeapon(Firearm("Pistol")) : null;
                try
                {
                    main.IsBrainActive = false;
                    main.Commands.InterruptAll(true);
                    if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                    if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                    main.Body.PrimaryHand.InsertItem(primary);
                    if (secondary != null) main.Body.SecondaryHand.InsertItem(secondary);
                    main.View.HandsEquipment.UpdateAll();
                    ammunition.Exactly(4, 4, 0);
                    SetRounds(primary, mode != "autoUseReloadClick");
                    if (secondary != null) SetRounds(secondary, true);
                    main.AutoUseAbility = mode == "autoUseReloadClick" || mode == "brainActive"
                        ? new AbilityData(main.Descriptor.Abilities.GetAbility(reloadBlueprint)) : null;
                    if (mode == "brainActive") SetRounds(primary, false);
                    Fight(main, target);
                    yield return GameSeconds(0.5);
                    Game.Instance.UI.SelectionManager.SelectUnit(main.View, true, false, false);
                    main.CombatState.Cooldown.StandardAction = 0f;
                    main.CombatState.Cooldown.MoveAction = 0f;
                    row["before"] = new JObject { ["weapons"] = Pair(primary, secondary), ["ammunition"] = ammunition.Counts(),
                        ["standardCooldown"] = main.CombatState.Cooldown.StandardAction, ["moveCooldown"] = main.CombatState.Cooldown.MoveAction };
                    int shotsBefore = observer.Shots.Count;
                    if (mode == "singleClick" || mode == "dualClick" || mode == "autoUseReloadClick")
                    {
                        row["clickHandled"] = new ClickUnitHandler().OnClick(target.View.gameObject, target.Position, 0);
                        UnitCommand retained = main.Commands.Raw.FirstOrDefault(c => c != null && !c.IsFinished);
                        row["commandRetained"] = retained == null ? null : retained.GetType().Name;
                        Game.Instance.IsPaused = false;
                        double started = Now();
                        yield return Until(mode, () => Now() > started + 3, 15);
                        Game.Instance.IsPaused = true;
                    }
                    else if (mode == "automaticConstruction")
                    {
                        UnitCommand command = UnitAttack.CreateAttackCommand(main, target);
                        row["constructed"] = command == null ? null : command.GetType().Name;
                    }
                    else if (mode == "dischargeBackstop")
                    {
                        // A route that reaches the attack roll without an order: the native rule with the exact pistol.
                        var attack = new RuleAttackWithWeapon(main, target, primary, 0);
                        Rulebook.Trigger(attack);
                        row["attackRollResult"] = attack.AttackRoll == null ? null : attack.AttackRoll.Result.ToString();
                        row["autoMiss"] = attack.AttackRoll != null && attack.AttackRoll.AutoMiss;
                    }
                    else
                    {
                        // Automatic play: the party member's own brain runs with auto-use Reload Firearm and an empty pistol.
                        main.IsBrainActive = true;
                        Game.Instance.IsPaused = false;
                        var seen = new JArray();
                        double started = Now();
                        while (Now() < started + 4)
                        {
                            foreach (UnitCommand c in main.Commands.Raw.Where(c => c != null))
                            {
                                string name = c.GetType().Name + (c is UnitUseAbility ? ":" + ((UnitUseAbility)c).Spell.Blueprint.name : "");
                                if (!seen.Any(t => (string)t == name)) seen.Add(name);
                            }
                            yield return null;
                        }
                        Game.Instance.IsPaused = true;
                        main.IsBrainActive = false;
                        row["commandsSeen"] = seen;
                    }
                    row["after"] = new JObject { ["weapons"] = Pair(primary, secondary), ["ammunition"] = ammunition.Counts(),
                        ["standardCooldown"] = main.CombatState.Cooldown.StandardAction, ["moveCooldown"] = main.CombatState.Cooldown.MoveAction };
                    row["attackRolls"] = new JArray(observer.Shots.Skip(shotsBefore).Select(s => new JObject
                        { ["hand"] = Hand(main, s.Key.Weapon), ["result"] = s.Key.Result.ToString(), ["autoMiss"] = s.Key.AutoMiss }));
                    row["warnings"] = warnings.Text;
                    row["productLog"] = log.Lines;
                }
                finally
                {
                    log.Dispose();
                    subscription.Dispose();
                    ammunition.Dispose();
                    main.Commands.InterruptAll(true);
                    if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem(false);
                    if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem(false);
                    primary.Dispose();
                    if (secondary != null) secondary.Dispose();
                    main.CombatState.LeaveCombat();
                }
                observer.Units.Remove(target);
                RemoveWitness(target);
                spawned.Remove(target);
                yield return GameSeconds(0.3);
            }
            if (priorPrimary != null && priorPrimary.Collection != null) main.Body.PrimaryHand.InsertItem(priorPrimary);
            if (priorSecondary != null && priorSecondary.Collection != null) main.Body.SecondaryHand.InsertItem(priorSecondary);
            main.AutoUseAbility = priorAutoUse;
            main.IsBrainActive = priorBrain;
            observer.Shooters.Remove(main);
            foreach (Feature feat in added) if (feat != null) main.Descriptor.Progression.Features.RemoveFact(feat);
            if (grantedReload) main.Descriptor.RemoveFact(main.Descriptor.Abilities.GetAbility(reloadBlueprint));
        }

        /// <summary>A character with the class grit feature at zero grit points fires a loaded pistol by an accepted order.</summary>
        private IEnumerable<object> ClassGritControl(Vector3 from, Vector3 to, JObject rows, string variant)
        {
            var row = new JObject();
            rows["control-" + variant] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = SpawnFriendly("GritControl", from);
            SetStats(actor, 10, 16, 12, 10, 14, 10);
            var level = new JObject(); row["level1"] = level;
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(variant == "pistolero" ? PistoleroArchetype : MysteriousStrangerArchetype);
            LevelWith(actor, Blueprint<BlueprintCharacterClass>("class"), 1, new Pick[0], level, archetype: archetype);
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            int current = actor.Descriptor.Resources.GetResourceAmount(grit);
            if (current > 0) actor.Descriptor.Resources.Spend(grit, current);
            row["build"] = RetiredBuild(actor);
            UnitEntityData target = SpawnHostile(actor, actor.Position + (to - from).normalized * 5f);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
            observer.Shooters.Add(actor);
            var log = new ProductLogTap("use.denied-no-grit", "attack.round-consumed");
            Type orders = Product("KingmakerGunslinger.Firing.NativeFirearmAttackOrder");
            try
            {
                SetRounds(pistol, true);
                actor.IsBrainActive = false;
                Fight(actor, target);
                yield return GameSeconds(0.4);
                row["before"] = FullState(pistol);
                row["gritBefore"] = actor.Descriptor.Resources.GetResourceAmount(grit);
                int shotsBefore = observer.Shots.Count;
                var command = (UnitCommand)orders.GetMethod("CreateAttack", Any).Invoke(null, new object[] { actor, target });
                row["constructed"] = command == null ? null : command.GetType().Name;
                if (command != null)
                {
                    object invocation = orders.GetMethod("BeginInput", Any).Invoke(null, null);
                    orders.GetMethod("Submit", Any).Invoke(null, new object[] { actor.Commands, command, invocation });
                    orders.GetMethod("CompleteInput", Any).Invoke(null, new[] { invocation });
                    orders.GetMethod("EndInput", Any).Invoke(null, new[] { invocation });
                    Game.Instance.IsPaused = false;
                    double started = Now();
                    yield return Until(variant, () => command.IsFinished || Now() > started + 8, 25);
                    Game.Instance.IsPaused = true;
                }
                row["after"] = FullState(pistol);
                row["attackRolls"] = new JArray(observer.Shots.Skip(shotsBefore).Select(s => new JObject
                    { ["result"] = s.Key.Result.ToString(), ["autoMiss"] = s.Key.AutoMiss }));
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                observer.Shooters.Remove(actor);
                actor.Commands.InterruptAll(true);
            }
            foreach (UnitEntityData unit in new[] { target, actor })
            {
                observer.Units.Remove(unit);
                RemoveWitness(unit);
                spawned.Remove(unit);
            }
            yield return GameSeconds(0.3);
        }

        /// <summary>
        /// Quick Draw keeps its usual rule for other weapons on a character without grit: a longsword drawn from the
        /// inventory into the empty main hand in combat, with and without Quick Draw (Proper Flanking 2's feat when that mod
        /// is installed, otherwise this mod's), observed with the native action charge (RealDraws' recipe: the unit-level
        /// combat join puts the hands view into combat).
        /// </summary>
        private IEnumerable<object> NonFirearmQuickDrawControl(Vector3 from, JObject rows)
        {
            var swordBlueprint = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>()
                .FirstOrDefault(b => b.name == "StandardLongsword");
            foreach (bool withQuickDraw in new[] { true, false })
            {
                var row = new JObject();
                rows["quickDrawControl-" + (withQuickDraw ? "with" : "without")] = row;
                Game.Instance.IsPaused = true;
                UnitEntityData actor = SpawnFriendly("QuickDrawControl", from);
                var quickDraw = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw) ??
                    ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw);
                if (withQuickDraw && quickDraw != null) actor.Descriptor.Progression.Features.AddFeature(quickDraw);
                row["quickDrawFeat"] = withQuickDraw && quickDraw != null ? quickDraw.name : null;
                row["hasQuickDraw"] = (bool)Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime").GetMethod("HasQuickDraw", Any)
                    .Invoke(null, new object[] { actor.Descriptor });
                row["hasClassGrit"] = ClassGrit(actor);
                row["swordResolved"] = swordBlueprint != null;
                UnitEntityData hostile = SpawnHostile(actor, actor.Position + new Vector3(4f, 0f, 0f));
                hostile.IsBrainActive = false;
                hostile.Descriptor.State.AddCondition(UnitCondition.CantMove);
                try
                {
                    if (swordBlueprint == null) yield break;
                    actor.IsBrainActive = false;
                    if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem();
                    if (actor.Body.SecondaryHand.HasItem) actor.Body.SecondaryHand.RemoveItem();
                    var sword = new ItemEntityWeapon(swordBlueprint);
                    using (new ChargeReader())
                    {
                        Fight(actor, hostile);
                        actor.JoinCombat();
                        float joined = Time.realtimeSinceStartup;
                        yield return Until("hands view in combat", () => actor.View.HandsEquipment.InCombat || Time.realtimeSinceStartup > joined + 5f, 10);
                        yield return GameSeconds(0.6);
                        row["handsViewInCombat"] = actor.View.HandsEquipment.InCombat;
                        foreach (object w in ObserveChange(actor, () => actor.Body.PrimaryHand.InsertItem(sword), row, "drawLongsword")) yield return w;
                        row["drawn"] = ReferenceEquals(actor.Body.PrimaryHand.MaybeItem, sword);
                    }
                }
                finally
                {
                    actor.CombatState.LeaveCombat();
                }
                foreach (UnitEntityData unit in new[] { hostile, actor })
                {
                    observer.Units.Remove(unit);
                    RemoveWitness(unit);
                    spawned.Remove(unit);
                }
                yield return GameSeconds(0.3);
            }
        }

        // ---- candidate: the native new-character screen ----

        /// <summary>
        /// The native new-character screen (Player.CreateCustomCompanion, free): a female Human with the Gunslinger class and the
        /// Pistolero archetype, stats and skills through the screen, then the Abilities phase with its selections and the
        /// availability filter off and on (screenshots), then a native commit. Reads the level-1 selections the controller
        /// holds, whether any Amateur Gunslinger trade row exists and how many feat choices the level grants.
        /// </summary>
        private IEnumerator<object> PistoleroNewCharacter()
        {
            var rows = new JObject();
            Record["newCharacter"] = rows;
            var photos = new JArray();
            rows["screenshots"] = photos;
            Game game = Game.Instance;
            var screen = game.UI.CharacterBuildController;
            if (screen == null || screen.IsShow || screen.LevelUpController != null || string.IsNullOrEmpty(evidenceDirectory))
            {
                rows["refused"] = "the character build screen is unavailable or already active";
                findings.Add("new character: build screen unavailable");
                yield break;
            }
            int companionsBefore = game.Player.AllCharacters.Count;
            bool created = false;
            game.Player.CreateCustomCompanion(() => created = true, null, true);
            foreach (object w in Frames(60)) yield return w;
            LevelUpController controller = screen.LevelUpController;
            rows["screenShown"] = screen.IsShow;
            rows["mode"] = controller == null ? null : controller.State.Mode.ToString();
            if (controller == null || !screen.IsShow) { rows["refused"] = "the native new-character screen did not open"; findings.Add("new character: no screen"); yield break; }
            bool committed = false;
            try
            {
                var human = BlueprintRoot.Instance.Progression.CharacterRaces.FirstOrDefault(r => r.name == "HumanRace");
                var gunslinger = Blueprint<BlueprintCharacterClass>("class");
                var pistolero = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(PistoleroArchetype);
                // Each choice is made on its own native phase, as a player makes it (the race panel only exists on the
                // race phase), then the screen moves on with its own Next.
                var navigation = new JArray();
                rows["navigation"] = navigation;
                for (int step = 0; step < 16 && screen.CurrentPhase != CharBPhase.Type.Abilities; step++)
                {
                    var phase = screen.CurrentPhase;
                    navigation.Add(phase.ToString());
                    if (phase == CharBPhase.Type.Portrait && controller.State.CanSelectPortrait)
                        screen.SetPortrait(BlueprintRoot.Instance.CharGen.Portraits.First());
                    else if (phase == CharBPhase.Type.Race)
                    {
                        screen.SetGender(Gender.Female);
                        foreach (object w in Frames(5)) yield return w;
                        if (human != null) screen.SetRace(human);
                        foreach (object w in Frames(10)) yield return w;
                        if (controller.State.CanSelectRaceStat) screen.SetRacialBonus(StatType.Dexterity);
                    }
                    else if (phase == CharBPhase.Type.Class || phase == CharBPhase.Type.ClassInChargen)
                    {
                        screen.SetClass(gunslinger);
                        foreach (object w in Frames(10)) yield return w;
                        if (pistolero != null) screen.SetArchetype(pistolero);
                    }
                    else if (phase == CharBPhase.Type.Determinator)
                    {
                        var order = new[] { StatType.Dexterity, StatType.Wisdom, StatType.Constitution, StatType.Strength, StatType.Intelligence, StatType.Charisma };
                        for (int guard = 0; guard < 200 && !controller.State.StatsDistribution.IsComplete(); guard++)
                            if (!order.Any(stat => controller.AddStatPoint(stat))) break;
                    }
                    else if (phase == CharBPhase.Type.Skills)
                    {
                        var order = new[] { StatType.Dexterity, StatType.Wisdom, StatType.Constitution, StatType.Strength, StatType.Intelligence, StatType.Charisma };
                        for (int guard = 0; guard < 200 && !controller.State.StatsDistribution.IsComplete(); guard++)
                            if (!order.Any(stat => controller.AddStatPoint(stat))) break;
                        SpendSkills(controller);
                        rows["statsComplete"] = controller.State.StatsDistribution.IsComplete();
                        rows["skillsComplete"] = controller.State.IsSkillPointsComplete();
                        foreach (var skill in StatTypeHelper.Skills)
                        {
                            int budget = controller.State.SkillPointsRemaining;
                            while (budget > 0)
                            {
                                screen.SpendSkillPoint(skill, true);
                                if (controller.State.SkillPointsRemaining >= budget) break;
                                budget = controller.State.SkillPointsRemaining;
                            }
                        }
                    }
                    foreach (object w in Frames(15)) yield return w;
                    typeof(CharacterBuildController).GetMethod("SetupButton", Any).Invoke(screen, null);
                    screen.ToNextPhase();
                    foreach (object w in Frames(18)) yield return w;
                    if (screen.CurrentPhase == phase)
                    {
                        // The screen's Next stayed on this phase: open the Abilities phase directly through the screen's own
                        // phase list (CharacterBuildPhaseStates / SetPhase), as clicking its tab does.
                        navigation.Add("stuck:" + phase);
                        var states = (System.Collections.IList)Member(screen, "CharacterBuildPhaseStates");
                        int index = -1;
                        for (int i = 0; states != null && i < states.Count; i++)
                            if (ReferenceEquals(states[i], screen.Abilities)) index = i;
                        rows["abilitiesPhaseIndex"] = index;
                        if (index >= 0)
                        {
                            // The screen unlocks a phase from its own completion pass; stats and skills set through the
                            // controller do not refresh it. The Abilities phase is unlocked by its own flag and opened,
                            // as its tab would open it; its feature lists are the native ones.
                            rows["abilitiesWasUnlocked"] = screen.Abilities.IsUnlocked;
                            screen.Abilities.IsUnlocked = true;
                            screen.SetPhase(index);
                            foreach (object w in Frames(25)) yield return w;
                            navigation.Add("setPhase:" + screen.CurrentPhase);
                        }
                        break;
                    }
                }
                rows["raceSet"] = controller.Preview.Progression.Race != null ? controller.Preview.Progression.Race.name : null;
                rows["archetypeSet"] = pistolero != null && controller.Preview.Progression.IsArchetype(pistolero);
                rows["gender"] = controller.Preview.Gender.ToString();
                rows["abilitiesReached"] = screen.CurrentPhase == CharBPhase.Type.Abilities;
                rows["selections"] = new JArray(controller.State.Selections.Select(s => new JObject
                {
                    ["selection"] = (s.Selection as BlueprintScriptableObject)?.name, ["guid"] = (s.Selection as BlueprintScriptableObject)?.AssetGuid,
                    ["canSelectAnything"] = s.CanSelectAnything(controller.State, controller.Preview)
                }));
                rows["tradeSelectionPresent"] = controller.State.Selections.Any(s => (s.Selection as BlueprintScriptableObject)?.AssetGuid == AmateurExchange);
                rows["featSelections"] = controller.State.Selections.Count(s =>
                    (s.Selection as BlueprintScriptableObject)?.AssetGuid == BasicFeatSelection || (s.Selection as BlueprintScriptableObject)?.AssetGuid == CombatFeatSelection);
                if (screen.CurrentPhase == CharBPhase.Type.Abilities)
                {
                    var phaseView = screen.Abilities;
                    var selector = (CharBFeatureSelector)Member(phaseView, "m_Selector");
                    var switcher = (CharBSelectionSwitchFeatures)Member(phaseView, "m_CollectionSwitcher");
                    var collections = (List<FeatureSelectionState>)Member(switcher, "m_ShowedFeatureCollections");
                    rows["selectionsOnScreen"] = new JArray(collections.Select(s => (s.Selection as BlueprintScriptableObject)?.name));
                    var filter = (CharBSelectorFilter)Member(selector, "Filter");
                    var showAll = filter == null ? null : (Toggle)Member(filter, "m_ShowAllButton");
                    foreach (bool all in new[] { false, true })
                    {
                        if (showAll != null) { showAll.isOn = all; foreach (object w in Frames(20)) yield return w; }
                        rows[all ? "showUnavailableOn" : "showUnavailableOff"] = new JObject
                        {
                            ["filterToggle"] = showAll != null, ["isOn"] = showAll != null && showAll.isOn,
                            ["selectionsOnScreen"] = new JArray(((List<FeatureSelectionState>)Member(switcher, "m_ShowedFeatureCollections"))
                                .Select(s => (s.Selection as BlueprintScriptableObject)?.name))
                        };
                        foreach (object w in CaptureNamed(photos, "pistolero-new-character-abilities-" + (all ? "show-unavailable" : "hide-unavailable"))) yield return w;
                    }
                }
                // Complete the level natively: open choices first-selectable by GUID, then name, portrait and voice.
                var automatic = new JArray();
                rows["automaticPicks"] = automatic;
                for (int guard = 0; guard < 40; guard++)
                {
                    var open = controller.State.Selections.FirstOrDefault(s => !s.Selected && s.CanSelectAnything(controller.State, controller.Preview));
                    if (open == null) break;
                    var choice = open.Selection.ExtractSelectionItems(controller.Unit, controller.Preview)
                        .Where(i => i.Feature != null && open.Selection.CanSelect(controller.Preview, controller.State, open, i))
                        .OrderBy(i => i.Feature.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
                    if (choice == null) break;
                    screen.SetFeature(open, choice);
                    automatic.Add(new JObject { ["selection"] = (open.Selection as BlueprintScriptableObject)?.name, ["feature"] = choice.Feature.name });
                    foreach (object w in Frames(3)) yield return w;
                }
                if (controller.State.CanSelectAlignment) screen.SelectAlignment(Kingmaker.Enums.Alignment.NeutralGood);
                if (controller.State.CanSelectName) screen.SetName("Probe Pistolero");
                if (controller.State.CanSelectPortrait) screen.SetPortrait(BlueprintRoot.Instance.CharGen.Portraits.First());
                if (controller.State.CanSelectVoice) screen.SetVoice(BlueprintRoot.Instance.CharGen.FemaleVoices.First());
                while (controller.State.AttributePoints > 0 && controller.SpendAttributePoint(StatType.Dexterity)) { }
                rows["complete"] = controller.State.IsComplete();
                if (controller.State.IsComplete())
                {
                    screen.Commit();
                    committed = true;
                    foreach (object w in Frames(60)) yield return w;
                }
            }
            finally
            {
                if (!committed)
                {
                    if (screen.IsShow) screen.Show(false);
                    if (screen.LevelUpController != null) screen.LevelUpController.Cancel();
                }
            }
            rows["successCallback"] = created;
            rows["charactersAfter"] = game.Player.AllCharacters.Count - companionsBefore;
            UnitEntityData made = game.Player.AllCharacters.FirstOrDefault(u => u.CharacterName == "Probe Pistolero");
            if (made != null)
            {
                var build = RetiredBuild(made);
                build["race"] = made.Descriptor.Progression.Race == null ? null : made.Descriptor.Progression.Race.name;
                build["gender"] = made.Descriptor.Gender.ToString();
                build["featSelectionsTaken"] = new JArray(made.Descriptor.Progression.Features.Enumerable
                    .Where(f => f.Blueprint.Groups != null && f.Blueprint.Groups.Contains(FeatureGroup.Feat))
                    .Select(f => f.Blueprint.name));
                rows["created"] = build;
            }
        }

        private IEnumerable<object> CaptureNamed(JArray photos, string name)
        {
            string path = Path.Combine(evidenceDirectory, name + ".png");
            if (File.Exists(path)) File.Delete(path);
            ScreenCapture.CaptureScreenshot(path);
            float until = Time.realtimeSinceStartup + 10f;
            while ((!File.Exists(path) || new FileInfo(path).Length == 0) && Time.realtimeSinceStartup < until) yield return null;
            photos.Add(File.Exists(path) && new FileInfo(path).Length > 0 ? Path.GetFileName(path) : "MISSING:" + Path.GetFileName(path));
        }
    }
}
