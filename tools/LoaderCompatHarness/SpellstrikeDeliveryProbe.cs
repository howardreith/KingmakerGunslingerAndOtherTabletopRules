using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal static class SpellstrikeFixture
    {
        private const string Fixture = "KMCS_AFTER_NORMAL_012_MODONLY.zks";
        private const string Lab = @"C:\Dev\KingmakerGunslingerLab\runtime-evidence\loader-compat";

        internal static bool AcceptsHash(string sha256)
        {
            // Recorded disposable CotW fixture, GUNSLINGER-SPRINT6-A2-BROWN-FUR-PERSISTENCE.
            return sha256 == "0be64b3f58a0e0bea1b4951f0f6d145e27fd72e6da566acbf5b0b4aff8eda249";
        }

        internal static bool Accepts(HarnessRequest request, string savePath)
        {
            if (request.Save != Fixture || !request.ExitAfterCompletion || request.Steps?.Count != 2 ||
                request.Conditions?.Count != 0 || request.Steps.Any(s => s == null || s.Save ||
                    s.ContinueOnFailure || !string.IsNullOrEmpty(s.ExpectFailure))) return false;
            var mods = request.Steps[0];
            var probe = request.Steps[1];
            if (mods.Op != "expectMods" || mods.Match != "KingmakerGunslinger,CallOfTheWild,KmgLoaderCompatHarness" ||
                probe.Op != "kmgDeedLifecycle" || probe.Match != "spellstrikeDelivery" ||
                probe.Invariants?.Count != 1 || !probe.Invariants.TryGetValue("comparison", out var selection) ||
                (selection != "controls" && selection != "crossbowCombat" && selection != "scorchingRay")) return false;

            var profile = new DirectoryInfo(request.ProfileDir);
            var session = profile.Parent;
            return profile.Name == "profile" && session?.Parent?.FullName == Lab &&
                session.Name.EndsWith("-owner-0.33.0-firearm-spellstrike", StringComparison.Ordinal) &&
                request.RunId == session.Name + "-01-spellstrike" &&
                Path.GetFullPath(request.EvidenceDir) == Path.Combine(session.FullName, "01-spellstrike", "harness") &&
                string.Equals(Path.GetFullPath(savePath).TrimEnd(Path.DirectorySeparatorChar),
                    Path.Combine(profile.FullName, "Saved Games"), StringComparison.OrdinalIgnoreCase);
        }
    }

    // Only the isolated loader harness loads this code. Its verdict covers
    // capture completeness. Inspect both damage events separately in the log.
    internal sealed partial class DeedLifecycleProbe
    {
        private const string TraceSwitch = "KingmakerGunslinger.Diagnostics.CombatTraceSettings";
        private const string DeliveryTrace = "KingmakerGunslinger.Diagnostics.SpellstrikeDeliveryTrace";
        private List<KeyValuePair<string, Action>> spellstrikeReleases;

        // The probe slot calls Release even on timeout, before disposing our actors.
        private void OnSpellstrikeExit(string label, Action action)
        {
            spellstrikeReleases.Insert(0, new KeyValuePair<string, Action>(label, action));
        }

        private static long TraceIdentity(object rule)
        {
            return (long)Product(DeliveryTrace).GetMethod("Id", Any).Invoke(null, new[] { rule });
        }

        private static JObject AttackCounters()
        {
            const string reload = "KingmakerGunslinger.Firing.FreeActionFullAttackReloadPatch";
            const string withheld = "KingmakerGunslinger.Firing.FirearmShotWithholding";
            return new JObject
            {
                ["withheldShots"] = Counter(withheld, "WithheldShots"),
                ["refusedCommands"] = Counter(withheld, "RefusedCommands"),
                ["reloadAttempts"] = Counter(reload, "Attempted"),
                ["reloads"] = Counter(reload, "Succeeded"),
                ["interrupted"] = Counter(reload, "Interrupted"),
                ["unavailable"] = Counter(reload, "Unavailable"),
                ["failed"] = Counter(reload, "Failed")
            };
        }

        private static void SetDeliveryTrace(bool enabled)
        {
            Product(TraceSwitch).GetMethod("SetEnabled", Any).Invoke(null, new object[] { enabled });
            if ((bool)ProductStatic(TraceSwitch, "Enabled") != enabled)
                throw new InvalidOperationException("The delivery trace switch did not change.");
        }

        private static void LevelArcher(UnitEntityData actor, BlueprintCharacterClass magus, BlueprintArchetype archer)
        {
            // The existing Level helper starts at character creation. This is a
            // multiclass level-up after Mysterious Stranger 1.
            var apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            for (int level = 1; level <= 19; ++level)
            {
                var controller = LevelUpController.StartWithoutAssigningStaticInstance(
                    actor.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(magus, false) || (level == 1 && !controller.AddArchetype(archer)))
                        throw new InvalidOperationException("Magus level or Eldritch Archer refused at " + level);
                    controller.ApplyClassMechanics();
                    apply.Invoke(controller, new object[] { actor.Descriptor });
                }
                finally { controller.Cancel(); }
                if (actor.Descriptor.Progression.GetClassLevel(magus) != level)
                    throw new InvalidOperationException("Magus level did not commit at " + level);
            }
        }

        private static ActivatableAbility MagusToggle(UnitEntityData actor, string feature)
        {
            return actor.Descriptor.ActivatableAbilities.Enumerable.Single(toggle =>
                toggle.Blueprint.Buff != null && toggle.Blueprint.Buff.ComponentsArray
                    .OfType<SetMagusFeatureActive>().Any(component => Member(component, "m_Feature").ToString() == feature));
        }

        private static void CheckSpellstrikeTarget(UnitEntityData target)
        {
            if (target.HPLeft < 500 || target.Stats.TemporaryHitPoints.ModifiedValue != 0 ||
                target.Descriptor.State.Features.DeflectArrows || target.Get<UnitPartMirrorImage>() != null ||
                target.Get<UnitPartConcealment>() != null || target.Get<UnitPartSpellResistance>() != null ||
                target.Get<UnitPartDamageReduction>()?.AllSources.Any() == true)
                throw new InvalidOperationException("Target has a defense or insufficient HP. No controlled comparison.");
        }

        private static SpellSlot PrepareArcherSlot(Spellbook book, BlueprintAbility spell, int level)
        {
            if (book.Blueprint.Spontaneous || !book.Blueprint.SpellList.GetSpells(level).Contains(spell))
                throw new InvalidOperationException("Expected a prepared Magus spell on the actual spell list.");
            if (!book.IsKnown(spell)) book.AddKnown(level, spell, true);
            Func<SpellSlot> find = () => book.GetMemorizedSpells(level)
                .FirstOrDefault(slot => ReferenceEquals(slot.Spell?.Blueprint, spell));
            if (find() == null && !book.Memorize(new AbilityData(spell, book)))
                throw new InvalidOperationException("Could not prepare " + spell.name);
            // Only this new witness's spellbook is provisioned between trials.
            book.Rest();
            SpellSlot prepared = find();
            if (prepared == null || !prepared.Available || !ReferenceEquals(prepared.Spell.Spellbook, book))
                throw new InvalidOperationException("No usable prepared slot for " + spell.name);
            return prepared;
        }

        private IEnumerator<object> SpellstrikeDelivery()
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            var main = game.Player.MainCharacter.Value;
            if (game.Player.IsInCombat || CombatController.IsInTurnBasedCombat() ||
                !main.Commands.Empty || Product(DeliveryTrace).GetMethod("Id", Any) == null)
                throw new InvalidOperationException("An idle disposable scene and diagnostic build are required.");

            spellstrikeReleases = new List<KeyValuePair<string, Action>>();
            game.IsPaused = true;
            bool tracing = (bool)ProductStatic(TraceSwitch, "Enabled");
            OnSpellstrikeExit("restore combat trace", () => SetDeliveryTrace(tracing));
            SetDeliveryTrace(true);
            Record["diagnosticMvid"] = Product(DeliveryTrace).Module.ModuleVersionId.ToString();
            Record["capture"] = (string)ProductStatic(DeliveryTrace, "Capture");
            Record["scope"] = "Capture only. Mysterious Stranger 1 / Eldritch Archer 19, no Scion stacking provider.";
            Record["fixture"] = "DEX 18, INT 20, CHA 16, Rapid Reload (pistol), automatic Paper reload, prepared slot supplied per trial.";
            Record["clearanceMeters"] = FindProjectileLane(out Vector3 from, out Vector3 to);
            var actor = SpawnFriendly("Spellstrike", from);
            actor.IsBrainActive = false;
            actor.Stats.Dexterity.BaseValue = 18;
            actor.Stats.Intelligence.BaseValue = 20;
            actor.Stats.Charisma.BaseValue = 16;
            var gunClass = (BlueprintCharacterClass)Member(ProductStatic(Bootstrap, "GunslingerClass"), "CharacterClass");
            var stranger = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(MysteriousStrangerArchetype);
            var magus = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("45a4607686d96a1498891b3286121780");
            var archer = magus.Archetypes.Single(a => a.name == "EldritchArcherArchetype");
            if (stranger == null) throw new InvalidOperationException("Mysterious Stranger is absent.");
            Level(actor, gunClass, stranger, 1);
            LevelArcher(actor, magus, archer);
            var part = actor.Get<UnitPartMagus>();
            var progression = actor.Descriptor.Progression;
            if (part == null || !part.EldritchArcher || part.Spellbook == null ||
                progression.CharacterLevel != 20 || progression.GetClassLevel(gunClass) != 1 ||
                !progression.GetClassData(gunClass).Archetypes.Contains(stranger) ||
                !progression.GetClassData(magus).Archetypes.Contains(archer))
                throw new InvalidOperationException("The disposable archer did not acquire the requested classes.");
            Record["archetypes"] = new JArray(stranger.AssetGuid, archer.AssetGuid);
            Record["spellbook"] = part.Spellbook.Blueprint.AssetGuid;
            var snowball = part.Spellbook.Blueprint.SpellList.GetSpells(1).Single(s => s.name == "Snowball");
            var strike = MagusToggle(actor, "Spellstrike");
            var combat = MagusToggle(actor, "SpellCombat");
            var paper = Activatable(actor, (BlueprintActivatableAbility)Member(ProductStatic(Bootstrap, "PaperCartridgeMode"), "Ability"));
            const string rapid = "070f4f07b5164d8a82d647a93539746d";
            if (!HasFeat(actor, rapid)) AddFeat(actor, rapid);
            if (!HasFeat(actor, rapid)) throw new InvalidOperationException("Rapid Reload (pistol) was not granted.");
            var reload = actor.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
            if (paper == null || reload == null) throw new InvalidOperationException("Missing Paper mode or reload action.");
            actor.AutoUseAbility = new AbilityData(reload);
            var cartridges = Ammo("PaperCartridge");
            var inventory = game.Player.Inventory;
            int intake = inventory.Count(cartridges);
            OnSpellstrikeExit("restore cartridge balance", () =>
            {
                int added = inventory.Count(cartridges) - intake;
                if (added > 0) inventory.Remove(cartridges, added);
                if (inventory.Count(cartridges) != intake) throw new InvalidOperationException("Cartridge balance changed.");
            });
            inventory.Add(cartridges, 32);
            var pistol = Equip(actor, Firearm("Pistol"));
            var bow = new ItemEntityWeapon(ResourcesLibrary.TryGetBlueprint<BlueprintItemWeapon>("511c97c1ea111444aa186b1a58496664"));
            var target = Dummy(actor, to);
            CheckSpellstrikeTarget(target);
            observer.Shooters.Add(actor);
            Record["actor"] = TraceIdentity(actor);
            Record["target"] = TraceIdentity(target);
            Record["pistol"] = TraceIdentity(pistol);
            Record["crossbow"] = TraceIdentity(bow);

            var turnMode = SettingsRoot.Instance.EnableTurnBasedMode;
            bool previous = turnMode.CurrentValue;
            OnSpellstrikeExit("restore turn mode", () =>
            {
                game.Player.UpdateIsInCombat();
                turnMode.CurrentValue = previous;
                controller.Activate();
                if (turnMode.CurrentValue != previous || CombatController.IsInTurnBasedCombat())
                    throw new InvalidOperationException("Turn mode did not return to intake.");
            });
            turnMode.CurrentValue = false;
            controller.Activate();
            // The disposable party anchors the native turn order. Never cancel
            // a pre-existing command or pass a stranger's turn.
            var anchors = game.Player.Party.ToArray();
            if (!anchors.Contains(main) || anchors.Any(unit => unit.IsInCombat || !unit.Commands.Empty))
                throw new InvalidOperationException("The disposable party must be idle at intake.");
            foreach (var unit in anchors)
            {
                bool brain = unit.IsBrainActive;
                OnSpellstrikeExit("restore party anchor", () =>
                {
                    unit.IsBrainActive = brain;
                    if (unit.IsInCombat) unit.CombatState.LeaveCombat();
                });
                unit.IsBrainActive = false;
            }
            OnSpellstrikeExit("leave target combat", () => target.CombatState.LeaveCombat());
            OnSpellstrikeExit("leave caster combat", () => actor.CombatState.LeaveCombat());
            actor.JoinCombat();
            target.JoinCombat();
            main.JoinCombat();
            if (!target.Memory.Contains(main)) target.Memory.Add(main);
            if (!target.Memory.Contains(actor)) target.Memory.Add(actor);
            if (!actor.Memory.Contains(target)) actor.Memory.Add(target);
            game.Player.UpdateIsInCombat();
            turnMode.CurrentValue = true;
            controller.Activate();
            game.IsPaused = false;
            var rows = new JArray();
            Record["attempts"] = rows;
            string selection = Id("comparison");
            var cases = selection == "controls" ? new[] { "A", "B", "C", "D" } :
                selection == "crossbowCombat" ? new[] { "C-combat" } :
                selection == "scorchingRay" ? new[] { "D-ray" } : throw new InvalidOperationException("Unknown comparison.");

            TurnController lastTurn = null;
            Func<bool> ready = () =>
            {
                var current = controller.CurrentTurn;
                if (current == null || current == lastTurn || controller.WaitingForUI.Value) return false;
                if (current.Status != TurnController.TurnStatus.Acting) return false;
                if (current.Unit == actor) return true;
                if ((current.Unit != target && !anchors.Contains(current.Unit)) || !current.Unit.Commands.Empty)
                    throw new InvalidOperationException("Unexpected combatant or command during isolation.");
                current.ForceToEnd(true);
                return false;
            };

            foreach (var trial in cases)
            {
                bool useBow = trial.StartsWith("C", StringComparison.Ordinal);
                bool useCombat = trial == "D" || trial == "D-ray" || trial == "C-combat";
                var weapon = useBow ? bow : pistol;
                var spell = trial == "D-ray" ? ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("cdb106d53c65bbc4086183d54c3b97c7") : snowball;
                bool hit = false;
                for (int attempt = 1; attempt <= 3 && !hit; attempt++)
                {
                    yield return Until("a clean setup turn", ready, 50);
                    if (findings.Count != 0) yield break;
                    var row = new JObject { ["case"] = trial, ["attempt"] = attempt };
                    rows.Add(row);
                    var setup = controller.CurrentTurn;
                    if (!ReferenceEquals(actor.Body.PrimaryHand.MaybeItem, weapon))
                    {
                        actor.Body.PrimaryHand.RemoveItem(false);
                        actor.Body.PrimaryHand.InsertItem(weapon);
                        actor.View.HandsEquipment.UpdateAll();
                        actor.View.HandsEquipment.ForceSwitch(true);
                    }
                    strike.IsOn = trial != "A";
                    combat.IsOn = useCombat;
                    if (!useBow) paper.IsOn = true;
                    if (!useBow && ((int?)FullState(pistol)["loadedRounds"] ?? 0) == 0)
                        row["setupReload"] = ProductReload(actor, Ammo("BlackPowder"), Ammo("LeadBall"));
                    SpellSlot slot = trial == "A" ? null : PrepareArcherSlot(part.Spellbook, spell, trial == "D-ray" ? 2 : 1);
                    // Switching equipment may spend an action. Give setup a
                    // separate turn and always take the shot on a fresh one.
                    lastTurn = setup;
                    if (controller.CurrentTurn == setup) setup.ForceToEnd(true);
                    yield return Until("the archer's firing turn", ready, 50);
                    if (findings.Count != 0) yield break;
                    var turn = controller.CurrentTurn;
                    CheckSpellstrikeTarget(target);
                    row["round"] = controller.RoundNumber;
                    row["before"] = States(turn);
                    row["turnBased"] = CombatController.IsInTurnBasedCombat();
                    row["distanceMeters"] = actor.DistanceTo(target);
                    row["targetHP"] = target.HPLeft;
                    row["weapon"] = weapon.Blueprint.AssetGuid;
                    row["item"] = TraceIdentity(weapon);
                    row["strike"] = part.Spellstrike.Active;
                    row["combat"] = part.SpellCombat.Active;
                    row["paperBefore"] = inventory.Count(cartridges);
                    row["pistolBefore"] = FullState(pistol);
                    row["autoReload"] = ReferenceEquals(actor.AutoUseAbility?.Blueprint, reload.Blueprint);
                    row["paperMode"] = paper.IsOn;
                    if (!(bool)row["turnBased"] || !actor.Commands.Empty || !actor.HasStandardAction() ||
                        !actor.HasMoveAction() || actor.DistanceTo(target) > pistol.Blueprint.Type.AttackRange.Value * 0.3048f ||
                        !ReferenceEquals(actor.Body.PrimaryHand.MaybeItem, weapon) || actor.Body.SecondaryHand.HasItem ||
                        part.Spellstrike.Active != (trial != "A") || part.SpellCombat.Active != useCombat ||
                        (!useBow && (!paper.IsOn || !(bool)row["autoReload"])))
                        throw new InvalidOperationException("Unmet starting conditions for " + trial);
                    if (!useBow && ((int?)row["pistolBefore"]["loadedRounds"] != 1 ||
                        (string)row["pistolBefore"]["condition"] != "Normal" ||
                        (string)row["pistolBefore"]["loadedAmmunition"] != "kmg.ammunition.paper-cartridge"))
                        throw new InvalidOperationException("Missing the intact Paper load for " + trial);

                    UnitCommand command;
                    if (slot == null) command = new UnitAttack(target) { IsSingleAttack = true };
                    else
                    {
                        var destination = new TargetWrapper(target);
                        row["spell"] = slot.Spell.Blueprint.AssetGuid;
                        row["eligible"] = part.IsSuitableForEldritchArcherSpellStrike(slot.Spell);
                        if (!(bool)row["eligible"] || !slot.Available || !slot.Spell.IsAvailable || !slot.Spell.CanTarget(destination))
                            throw new InvalidOperationException("The prepared spell cannot make the requested attack.");
                        command = new UnitUseAbility(slot.Spell, destination);
                    }
                    int first = observer.Shots.Count;
                    int damageStart = observer.Damage.Count;
                    row["countersBefore"] = AttackCounters();
                    actor.Commands.Run(command);
                    int quiet = 0;
                    yield return Until("native command, follow-up attacks and projectiles", () =>
                    {
                        bool idle = command.IsFinished && actor.Commands.Empty &&
                            !game.ProjectileController.Projectiles.Any(p => p.Launcher == actor);
                        quiet = idle ? quiet + 1 : 0;
                        return quiet >= 8;
                    }, 60);
                    row["command"] = command.Result.ToString();
                    row["acted"] = command.IsActed;
                    row["hpAfter"] = target.HPLeft;
                    row["paperAfter"] = inventory.Count(cartridges);
                    row["pistolAfter"] = FullState(pistol);
                    row["countersAfter"] = AttackCounters();
                    row["after"] = States(turn);
                    var rolls = observer.Shots.Skip(first).Select(pair => pair.Key).ToArray();
                    var shots = rolls.Where(r => r.RuleAttackWithWeapon != null).ToArray();
                    row["rolls"] = new JArray(rolls.Select(r => new JObject
                    {
                        ["roll"] = TraceIdentity(r), ["attack"] = TraceIdentity(r.RuleAttackWithWeapon),
                        ["result"] = r.Result.ToString(), ["natural"] = (int)r.Roll,
                        ["index"] = r.RuleAttackWithWeapon?.AttackNumber, ["planned"] = r.RuleAttackWithWeapon?.AttacksCount
                    }));
                    if (findings.Count != 0) yield break;
                    if (observer.Damage.Skip(damageStart).Any(d => (string)d["kind"] == "hitPoints" &&
                        ((string)d["targetId"] != target.UniqueId || (string)d["sourceId"] != actor.UniqueId)))
                        throw new InvalidOperationException("Unrelated damage during " + trial);
                    if (!command.IsActed || shots.Length == 0 || !shots[0].RuleAttackWithWeapon.IsFirstAttack ||
                        shots.Any(r => !ReferenceEquals(r.Weapon, weapon) || !ReferenceEquals(r.Target, target)) ||
                        target.HPLeft <= 0 || (slot != null && slot.Available))
                        throw new InvalidOperationException("Missing or ambiguous first shot for " + trial);
                    hit = shots[0].Result == AttackResult.Hit;
                    row["firstAttack"] = TraceIdentity(shots[0].RuleAttackWithWeapon);
                    row["firstNoncriticalHit"] = hit;
                    lastTurn = turn;
                    if (controller.CurrentTurn == turn) turn.ForceToEnd(true);
                }
                if (!hit) throw new InvalidOperationException("No noncritical first hit in three attempts for " + trial);
            }
            Record["review"] = "Review each firstAttack with Read-SpellstrikeDelivery. Capture alone cannot establish damage.";
        }
    }
}
