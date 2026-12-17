using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist effort 6, the remaining Fast Ordnance boundaries (review F18 and the E6 lifecycle), real native full
    /// attacks. The fixture is the effort-6 one: a level-8 Gun Chemist (two iterative attacks) with Fast Ordnance, Rapid
    /// Reload (pistol) and paper cartridges, every attack a forced natural 19. RTwP step: retarget after a kill with an
    /// ordinary first round and with an infused first shot; target loss with no replacement; interruption after a committed
    /// full-attack reload; uses running out during the sequence; a queued full attack removed before it starts; an order
    /// denied before execution and one cancelled before it starts; a native prediction (temporary command set) with the
    /// intent armed; one command replaced by another; and a genuine two-pistol full attack with mixed loads. TB step: an
    /// armed full attack inside a real turn, then the next real turn (allowance reset), a prediction inside it, and a turn
    /// ended during an armed full attack.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string BoundariesFixture =
            "level-8 Gun Chemist (Int 18, Dex 18, attack bonus +100) with Fast Ordnance and Rapid Reload (pistol), paper " +
            "cartridges, reload auto-use; a disposable hostile dummy 5 m ahead (cannot move, immortal, +5000 hp) and, per case, " +
            "a killable disposable hostile (immortality released, 1 hp left); every attack roll a forced natural 19";

        private UnitEntityData BoundaryChemist(out ItemEntityWeapon pistol, out BlueprintAbilityResource resource,
            out ActivatableAbility nextReload, bool companion, int level = 8)
        {
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ResourcesLibrary.TryGetBlueprint<BlueprintArchetype>(GunChemistArchetypeGuid);
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            if (set == null) throw new InvalidOperationException("the Gun Chemist did not start");
            resource = (BlueprintAbilityResource)Member(set, "Resource");
            UnitEntityData chemist = companion ? StarterCompanion(Near(3f, 0f)) : PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, level);
            chemist.Descriptor.AddFact((BlueprintFeature)Member(set, "FastOrdnance"));
            var rapid = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(RapidReloadPistolFeat);
            if (rapid != null && !chemist.Descriptor.HasFact(rapid)) chemist.Descriptor.Progression.Features.AddFeature(rapid);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            if (!observer.Units.Contains(chemist)) observer.Units.Add(chemist);
            observer.Shooters.Add(chemist);
            PaperMode(chemist, true);
            var reloadAbility = chemist.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
            chemist.AutoUseAbility = reloadAbility == null ? null : new AbilityData(reloadAbility);
            pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            nextReload = Toggle(chemist);
            return chemist;
        }

        /// <summary>A disposable hostile, spawned (the engine creates it on a later tick: SpawnUnit only queues it).</summary>
        private UnitEntityData Killable(UnitEntityData enemyOf, Vector3 at)
        {
            UnitEntityData unit = SpawnHostile(enemyOf, at);
            unit.IsBrainActive = false;
            return unit;
        }

        /// <summary>After the engine created it: it cannot move, its immortality is released and it has 1 hp left.</summary>
        private static JObject ArmKillable(UnitEntityData unit)
        {
            unit.Descriptor.State.AddCondition(UnitCondition.CantMove);
            unit.Descriptor.State.Immortality.Release();
            unit.Descriptor.Damage = Math.Max(0, unit.Descriptor.Stats.HitPoints.ModifiedValue - 1);
            return new JObject
            {
                ["inGame"] = unit.IsInGame, ["hpLeft"] = unit.HPLeft, ["immortal"] = unit.Descriptor.State.Immortality.Count,
                ["enemy"] = unit.IsEnemy(Game.Instance.Player.MainCharacter.Value)
            };
        }

        private static string UnitName(UnitEntityData unit)
        {
            return unit == null ? null : unit.UniqueId;
        }

        private static int RollTargetCount(JObject row)
        {
            var targets = row["rollTargets"] as JArray;
            return targets == null ? 0 : targets.Count;
        }

        private static string RollTarget(JObject row, int index)
        {
            var targets = row["rollTargets"] as JArray;
            return targets == null || targets.Count <= index ? null : (string)targets[index];
        }

        /// <summary>One native full attack command run to its end; <paramref name="onFrame"/> may act on every frame.</summary>
        private static bool ValidReplacement19(JObject row)
        {
            var rolls = row["commits"] as JArray;
            if ((bool?)row["finishedInTime"] != true || (string)row["commandResult"] != "Success" ||
                (bool?)row["isFullAttack"] != true || (int?)row["attackRolls"] != 2 ||
                (int?)row["commandHash"] == null || (string)row["actorId"] == null ||
                rolls == null || rolls.Count != 2 || (string)row["originalTarget"] == null ||
                (string)row["replacement"] == null || (string)row["originalTarget"] == (string)row["replacement"] ||
                (int?)rolls[0]["roll"] == null || (int?)rolls[1]["roll"] == null ||
                (int?)rolls[0]["roll"] == (int?)rolls[1]["roll"] ||
                !((long?)rolls[0]["receipt"] > 0 && (long?)rolls[0]["receipt"] < (long?)rolls[1]["receipt"]) ||
                (int?)rolls[0]["item"] == (int?)rolls[1]["item"] ||
                !(row["itemsBefore"] is JArray) || row["itemsBefore"].Count() != 2 ||
                !(row["itemsAfter"] is JArray) || row["itemsAfter"].Count() != 2) return false;
            for (int i = 0; i < 2; i++)
            {
                var before = row["itemsBefore"][i];
                var after = row["itemsAfter"][i];
                var r = rolls[i];
                if ((bool?)r["bound"] != true || (int?)r["command"] != (int?)row["commandHash"] ||
                    (string)r["actor"] != (string)row["actorId"] || (int?)r["ordinal"] != i ||
                    (string)r["slot"] != (i == 0 ? "main" : "off") || (string)r["result"] != "ordinary/1/0" ||
                    (string)r["target"] != (string)row[i == 0 ? "originalTarget" : "replacement"] ||
                    (int?)r["item"] == null || (int?)r["item"] != (int?)before["instanceHash"] ||
                    (int?)r["item"] != (int?)after["instanceHash"] || (int?)before["loadedRounds"] != 1 ||
                    (string)before["layerStatus"] != "Absent" || (int?)after["loadedRounds"] != 0) return false;
            }
            return true;
        }

        private IEnumerable<object> BoundaryAttack(UnitEntityData shooter, UnitAttack command, JObject row, AmmunitionScope ammunition,
            ItemEntityWeapon[] items, Action<UnitAttack, JObject> onFrame = null, bool requeue = true)
        {
            row["itemsBefore"] = new JArray(items.Select(item => ItemProof(item)));
            row["commandHash"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command);
            row["originalTarget"] = UnitName(command.Target);
            row["ammunitionBefore"] = ammunition.Counts();
            long live = Counter(GunChemistRuntimeType, "LiveDischarges");
            long deliveries = Counter(GunChemistRuntimeType, "Deliveries");
            long withheld = Counter(GunChemistRuntimeType, "WithheldShots");
            long opened = Counter(GunChemistRuntimeType, "ChainsOpened");
            long chainShots = Counter(GunChemistRuntimeType, "ChainShots");
            long infusions = Counter(GunChemistRuntimeType, "FullAttackInfusions");
            long arms = Counter(GunChemistRuntimeType, "FullAttackArms");
            long boundaries = Counter(GunChemistRuntimeType, "SequenceBoundaries");
            long exhaustions = Counter(GunChemistRuntimeType, "FullAttackExhaustions");
            int uses = Uses(shooter);
            int shots = observer.Shots.Count;
            ActivatableAbility arm = FullAttackArm(shooter);
            row["armBefore"] = arm != null && arm.IsOn;
            QueueNatural(19);
            var turn=CombatController.IsInTurnBasedCombat()?Game.Instance.TurnBasedCombatController.CurrentTurn:null;
            row["realTurn"]=turn!=null;
            if(turn==null)
            {
                shooter.CombatState.Cooldown.StandardAction = 0f;
                shooter.CombatState.Cooldown.MoveAction = 0f;
                shooter.Commands.InterruptAll(true);
                command.IgnoreCooldown(null);
            }
            else
            {
                row["startBudget"]=States(turn);
                row["forcedFull"]=command.ForceFullAttack;
                Expect(turn.Unit==shooter && shooter.HasStandardAction(),"real turn spent before command");
            }
            shooter.Commands.Run(command);
            float r0 = Time.realtimeSinceStartup;
            var lifecycle=new JArray();
            row["containerChanges"]=lifecycle;
            JObject previous=null;
            int seen = shots;
            yield return Until("the full attack to end", () =>
            {
                if (onFrame != null && !command.IsFinished) onFrame(command, row);
                if(lifecycle.Count<32)
                {
                    var current=Container25(shooter);
                    if(!JToken.DeepEquals(previous,current))
                    {
                        lifecycle.Add(new JObject { ["frame"]=Time.frameCount,["container"]=current,
                            ["command"]=Id19(command),["target"]=UnitName(command.Target) });
                        previous=current;
                    }
                }
                if (observer.Shots.Count != seen)
                {
                    if(turn!=null && row["firstRollBudget"]==null)
                    {
                        row["firstRollBudget"]=States(turn);
                        row["firstRollStandard"]=shooter.CombatState.Cooldown.StandardAction;
                        row["firstRollMove"]=shooter.CombatState.Cooldown.MoveAction;
                    }
                    seen = observer.Shots.Count;
                    if (requeue) QueueNatural(19);
                }
                return command.IsFinished || Time.realtimeSinceStartup > r0 + 15f;
            }, 90);
            row["finishedInTime"] = command.IsFinished && Time.realtimeSinceStartup <= r0 + 15f;
            CancelNatural();
            Game.Instance.IsPaused = false;
            // A real turn waiting for the player freezes the game clock. The
            // completed rule and its bound receipt are the settlement evidence.
            if(turn==null) yield return GameSeconds(1.0);
            else
            {
                foreach(var wait in Frames(15)) yield return wait;
                row["endBudget"]=States(turn);
                row["acted"]=command.IsActed;
                row["sameTurn"]=Game.Instance.TurnBasedCombatController.CurrentTurn==turn;
            }
            List<KeyValuePair<Kingmaker.RuleSystem.Rules.RuleAttackRoll, JObject>> made = observer.Shots.Skip(shots)
                .Where(shot => shot.Key.Initiator == shooter).ToList();
            row["actorId"] = shooter.UniqueId;
            row["commits"] = new JArray(made.Select(pair =>
            {
                var roll = pair.Key;
                var binding = Product(PreviewType).GetMethod("CommitBinding", Any).Invoke(null, new object[] { roll });
                if (binding == null) return new JObject { ["bound"] = false };
                var slot = Member(binding, "Slot");
                return new JObject
                {
                    ["bound"] = ReferenceEquals(Member(binding, "Command"), command) &&
                        ReferenceEquals(Member(binding, "Actor"), shooter) && ReferenceEquals(command.Executor, shooter) &&
                        ReferenceEquals(Member(binding, "Item"), roll.Weapon) && ReferenceEquals(Member(binding, "Target"), roll.Target),
                    ["command"] = Id19(Member(binding, "Command")), ["actor"] = roll.Initiator.UniqueId,
                    ["roll"] = Id19(roll), ["receipt"] = (long)Member(binding, "Sequence"),
                    ["ordinal"] = (int)Member(binding, "Index"), ["item"] = Id19(roll.Weapon),
                    ["slot"] = ReferenceEquals(slot, shooter.Body.PrimaryHand) ? "main" :
                        ReferenceEquals(slot, shooter.Body.SecondaryHand) ? "off" : "other",
                    ["target"] = UnitName(roll.Target),
                    ["result"] = (string)Product(PreviewType).GetMethod("Committed", Any).Invoke(null, new object[] { roll })
                };
            }));
            row["commandResult"] = command.Result.ToString();
            row["isFullAttack"] = command.IsFullAttack;
            row["plannedAttacks"] = command.AllAttacks.Count;
            row["attackRolls"] = made.Count;
            row["rollTargets"] = new JArray(made.Select(shot => UnitName(shot.Key.Target)));
            row["rollItems"] = new JArray(made.Select(shot => shot.Key.Weapon == null ? null :
                (int?)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(shot.Key.Weapon)));
            row["targetAfter"] = UnitName(command.Target);
            row["liveDischarges"] = Counter(GunChemistRuntimeType, "LiveDischarges") - live;
            row["deliveries"] = Counter(GunChemistRuntimeType, "Deliveries") - deliveries;
            row["withheld"] = Counter(GunChemistRuntimeType, "WithheldShots") - withheld;
            row["chainsOpened"] = Counter(GunChemistRuntimeType, "ChainsOpened") - opened;
            row["chainShots"] = Counter(GunChemistRuntimeType, "ChainShots") - chainShots;
            row["fullAttackInfusions"] = Counter(GunChemistRuntimeType, "FullAttackInfusions") - infusions;
            row["fullAttackArms"] = Counter(GunChemistRuntimeType, "FullAttackArms") - arms;
            row["sequenceBoundaries"] = Counter(GunChemistRuntimeType, "SequenceBoundaries") - boundaries;
            row["lastBoundary"] = (string)ProductStatic(GunChemistRuntimeType, "LastBoundary");
            row["exhaustions"] = Counter(GunChemistRuntimeType, "FullAttackExhaustions") - exhaustions;
            row["usesSpent"] = uses - Uses(shooter);
            row["armAfter"] = arm != null && arm.IsOn;
            row["itemsAfter"] = new JArray(items.Select(item => ItemProof(item)));
            row["ammunitionAfter"] = ammunition.Counts();
        }

        private IEnumerator<object> GunChemistFastOrdnanceBoundaries()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData chemist = BoundaryChemist(out ItemEntityWeapon pistol, out BlueprintAbilityResource resource,
                out ActivatableAbility nextReload, false);
            var ammunition = new AmmunitionScope();
            ammunition.Exactly(20, 20, 20);
            Vector3 ahead = chemist.Position + chemist.OrientationDirection * 5f;
            UnitEntityData dummy = Dummy(chemist, ahead);
            Record["setup"] = new JObject
            {
                ["fixture"] = BoundariesFixture,
                ["fastOrdnance"] = FullAttackArm(chemist) != null,
                ["autoUseReload"] = chemist.AutoUseAbility != null
            };
            Expect(FullAttackArm(chemist) != null, "the fixture lacks the Infuse Full Attack arm");
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            var rows = new JObject();
            Record["boundaries"] = rows;
            ItemEntityWeapon[] held = { pistol };
            try
            {
                // Warm-up: an ordinary single shot starts combat.
                SetState(pistol, EmptyNormal());
                ProductReload(chemist, Ammo("BlackPowder"), Ammo("LeadBall"));
                foreach (object wait in FireHeld(chemist, dummy, rows, "warmup")) yield return wait;
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // F18-1: an ordinary first round kills A; the same command retargets to the dummy and reloads inline.
                UnitEntityData a = Killable(chemist, ahead + new Vector3(-1.2f, 0f, -0.6f));
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                JObject armed = ArmKillable(a);
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                FullAttackArm(chemist).IsOn = true;
                var row = new JObject { ["killable"] = UnitName(a), ["replacement"] = UnitName(dummy), ["killableState"] = armed };
                rows["retargetOrdinaryFirst"] = row;
                foreach (object wait in BoundaryAttack(chemist, new UnitAttack(a) { ForceFullAttack = true }, row, ammunition, held))
                    yield return wait;
                row["killableDead"] = a.Descriptor.State.IsDead;
                row["killableUnconscious"] = a.Descriptor.State.IsUnconscious;
                Expect((string)row["targetAfter"] == UnitName(dummy) && (int)row["attackRolls"] == 2 &&
                    RollTarget(row, 0) == UnitName(a) && RollTarget(row, 1) == UnitName(dummy),
                    "retarget (ordinary first): the same command did not kill A and continue against the dummy");
                Expect((long)row["sequenceBoundaries"] == 1 && (long)row["fullAttackInfusions"] == 1 && (int)row["usesSpent"] == 1 &&
                    (long)row["liveDischarges"] == 1 && (long)row["chainsOpened"] == 1 && (bool)row["armAfter"],
                    "ordinary first: the eligible replacement reload must buy the first infusion");
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // F18-2: an infused first shot kills A (the chain opens on A); the same chain pays for B.
                a = Killable(chemist, ahead + new Vector3(-1.2f, 0f, -0.6f));
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                armed = ArmKillable(a);
                PrepareLoad(chemist, pistol, resource, nextReload, true);
                FullAttackArm(chemist).IsOn = true;
                row = new JObject { ["killable"] = UnitName(a), ["replacement"] = UnitName(dummy), ["killableState"] = armed };
                rows["retargetInfusedFirst"] = row;
                foreach (object wait in BoundaryAttack(chemist, new UnitAttack(a) { ForceFullAttack = true }, row, ammunition, held))
                    yield return wait;
                Expect((string)row["targetAfter"] == UnitName(dummy) && (int)row["attackRolls"] == 2 &&
                    RollTarget(row, 1) == UnitName(dummy),
                    "retarget (infused first): the same command did not continue against the dummy");
                Expect((long)row["liveDischarges"] == 2 && (long)row["chainsOpened"] == 1 && (long)row["sequenceBoundaries"] == 1 &&
                    (long)row["fullAttackInfusions"] == 1 && (int)row["usesSpent"] == 1 && (bool)row["armAfter"],
                    "infused first: expected one chain and one paid replacement reload");
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // F18-3: target loss with no replacement (the dummy moved out of range).
                Vector3 dummyAt = dummy.Position;
                dummy.Position = chemist.Position + chemist.OrientationDirection * -40f;
                a = Killable(chemist, ahead);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                armed = ArmKillable(a);
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                FullAttackArm(chemist).IsOn = true;
                row = new JObject { ["killable"] = UnitName(a), ["killableState"] = armed };
                rows["lossNoReplacement"] = row;
                foreach (object wait in BoundaryAttack(chemist, new UnitAttack(a) { ForceFullAttack = true }, row, ammunition, held))
                    yield return wait;
                dummy.Position = dummyAt;
                Expect(RollTarget(row, 0) == UnitName(a) && (long)row["fullAttackInfusions"] == 0 &&
                    (int)row["usesSpent"] == 0 && (bool)row["armAfter"],
                    "target loss: a reload was infused or paid after the only target died, or the preference cleared");
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // Interruption after a committed full-attack reload: the paid load stays on the item. A non-provoking free
                // reload is made inside the second attack's own action, immediately before its attack rule, so nothing can
                // come between them. A provoking one (an armed enemy adjacent) commits when the next attack starts, before
                // its animation: the interruption lands in that window.
                UnitEntityData guard = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 1.3f);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                var sword = ResourcesLibrary.GetBlueprints<Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>()
                    .Where(weapon => weapon != null && weapon.Category == Kingmaker.Enums.WeaponCategory.Longsword &&
                        (weapon.Enchantments == null || weapon.Enchantments.Count == 0))
                    .OrderBy(weapon => weapon.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
                if (sword != null) guard.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(sword));
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                FullAttackArm(chemist).IsOn = true;
                row = new JObject { ["guardWeapon"] = sword == null ? null : sword.name,
                    ["guardThreatens"] = guard.CombatState.IsEngage(chemist) };
                rows["interruptAfterReload"] = row;
                long infusionsAtStart = Counter(GunChemistRuntimeType, "FullAttackInfusions");
                foreach (object wait in BoundaryAttack(chemist, new UnitAttack(guard) { ForceFullAttack = true }, row, ammunition, held,
                    (command, r) =>
                    {
                        if (r["interruptedAtAttackIndex"] != null ||
                            Counter(GunChemistRuntimeType, "FullAttackInfusions") == infusionsAtStart) return;
                        r["interruptedAtAttackIndex"] = command.GetAttackIndex();
                        r["itemAtInterrupt"] = ItemProof(pistol);
                        chemist.Commands.Run(new UnitMoveTo(chemist.Position, 0.3f));
                    })) yield return wait;
                RemoveWitness(guard);
                Expect(row["interruptedAtAttackIndex"] != null && (string)row["commandResult"] == "Interrupt" &&
                    RollTargetCount(row) == 1 && (long)row["fullAttackInfusions"] == 1 && (int)row["usesSpent"] == 1 &&
                    (int)row["itemsAfter"][0]["loadedRounds"] == 1 && (string)row["itemsAfter"][0]["layerStatus"] == "Present" &&
                    (string)row["itemsAfter"][0]["record"] == (string)row["itemAtInterrupt"]["record"] && (bool)row["armAfter"],
                    "interruption after a committed reload: the paid infused load was not kept intact, or the preference cleared");
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // Uses running out during the sequence: the reload is ordinary, the arm switches off once, the second attack
                // is still made ordinarily.
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                FullAttackArm(chemist).IsOn = true;
                chemist.Descriptor.Resources.Spend(resource, Uses(chemist));
                row = new JObject { ["usesAtStart"] = Uses(chemist), ["armOnAtZero"] = FullAttackArm(chemist).IsOn };
                rows["exhaustion"] = row;
                foreach (object wait in BoundaryAttack(chemist, new UnitAttack(dummy) { ForceFullAttack = true }, row, ammunition, held))
                    yield return wait;
                Expect((int)row["usesAtStart"] == 0 && !(bool)row["armOnAtZero"] && (long)row["exhaustions"] == 0 && (int)row["attackRolls"] == 2 &&
                    (long)row["liveDischarges"] == 0 && (int)row["usesSpent"] == 0 && !(bool)row["armAfter"] &&
                    (int)row["ammunitionBefore"]["paperCartridges"] - (int)row["ammunitionAfter"]["paperCartridges"] == 1,
                    "exhaustion: the preference did not clear immediately or the two ordinary attacks failed (one paper used)");
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // A queued full attack removed before it starts claims nothing; the arm still applies to the next full attack.
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                FullAttackArm(chemist).IsOn = true;
                row = new JObject();
                rows["queuedRemoved"] = row;
                long armsBefore = Counter(GunChemistRuntimeType, "FullAttackArms");
                int usesBefore = Uses(chemist);
                Game.Instance.IsPaused = true;
                chemist.CombatState.Cooldown.StandardAction = 0f;
                var running = new UnitAttack(dummy) { IsSingleAttack = true };
                running.IgnoreCooldown(null);
                chemist.Commands.Run(running);
                var queued = new UnitAttack(dummy) { ForceFullAttack = true };
                queued.IgnoreCooldown(null);
                chemist.Commands.AddToQueue(queued);
                row["queuedInQueue"] = chemist.Commands.Queue.Contains(queued);
                row["queuedInitialized"] = queued.Executor != null;
                chemist.Commands.InterruptAll(true);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(1.0);
                row["queuedStarted"] = queued.IsStarted;
                row["runningStarted"] = running.IsStarted;
                row["armsDelta"] = Counter(GunChemistRuntimeType, "FullAttackArms") - armsBefore;
                row["armAfterRemoval"] = FullAttackArm(chemist).IsOn;
                row["usesSpent"] = usesBefore - Uses(chemist);
                Expect((bool)row["queuedInQueue"] && (bool)row["queuedInitialized"] && !(bool)row["queuedStarted"] &&
                    (long)row["armsDelta"] == 0 && (bool)row["armAfterRemoval"] && (int)row["usesSpent"] == 0,
                    "queued removal: a queued full attack removed before it started claimed or changed the intent");
                row = new JObject();
                rows["afterQueuedRemoved"] = row;
                foreach (object wait in BoundaryAttack(chemist, new UnitAttack(dummy) { ForceFullAttack = true }, row, ammunition, held))
                    yield return wait;
                Expect((long)row["fullAttackArms"] == 1 && (long)row["fullAttackInfusions"] == 1 && (int)row["usesSpent"] == 1 &&
                    (bool)row["armAfter"], "after the queued removal: the next full attack did not own the intent exactly once");
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // An order denied before execution (an empty pistol and no ammunition) and one cancelled before it starts.
                FullAttackArm(chemist).IsOn = true;
                SetState(pistol, EmptyNormal());
                ammunition.Exactly(0, 0, 0);
                chemist.AutoUseAbility = null;
                row = new JObject();
                rows["deniedBeforeExecution"] = row;
                armsBefore = Counter(GunChemistRuntimeType, "FullAttackArms");
                usesBefore = Uses(chemist);
                UnitCommand denied = UnitAttack.CreateAttackCommand(chemist, dummy);
                row["factoryReturnedCommand"] = denied != null;
                row["factoryCommand"] = denied == null ? "none" : denied.GetType().Name;
                Game.Instance.IsPaused = false;
                yield return GameSeconds(0.5);
                row["armsDelta"] = Counter(GunChemistRuntimeType, "FullAttackArms") - armsBefore;
                row["armAfter"] = FullAttackArm(chemist).IsOn;
                row["usesSpent"] = usesBefore - Uses(chemist);
                Expect(!(bool)row["factoryReturnedCommand"] && (long)row["armsDelta"] == 0 && (bool)row["armAfter"] &&
                    (int)row["usesSpent"] == 0, "denied order: the refused order claimed or changed the intent");
                ammunition.Exactly(20, 20, 20);
                var reloadAbility = chemist.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
                chemist.AutoUseAbility = reloadAbility == null ? null : new AbilityData(reloadAbility);
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                FullAttackArm(chemist).IsOn = true;
                row = new JObject();
                rows["cancelledBeforeStart"] = row;
                armsBefore = Counter(GunChemistRuntimeType, "FullAttackArms");
                Game.Instance.IsPaused = true;
                var cancelled = new UnitAttack(dummy) { ForceFullAttack = true };
                cancelled.IgnoreCooldown(null);
                chemist.Commands.Run(cancelled);
                row["initialized"] = cancelled.Executor != null;
                chemist.Commands.InterruptAll(true);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(1.0);
                row["started"] = cancelled.IsStarted;
                row["result"] = cancelled.Result.ToString();
                row["armsDelta"] = Counter(GunChemistRuntimeType, "FullAttackArms") - armsBefore;
                row["armAfter"] = FullAttackArm(chemist).IsOn;
                row["itemAfter"] = ItemProof(pistol);
                Expect((bool)row["initialized"] && !(bool)row["started"] && (long)row["armsDelta"] == 0 && (bool)row["armAfter"] &&
                    (int)row["itemAfter"]["loadedRounds"] == 1, "cancelled before start: the command claimed or changed the intent");

                // A native prediction: a temporary command set, an attack run in it, then disposed (interrupting it).
                foreach (object wait in PredictionCase(chemist, dummy, rows, "prediction")) yield return wait;
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // One command replaced by another while armed: the first ends the intent; the replacement is unarmed.
                UnitEntityData other = Dummy(chemist, ahead + new Vector3(1.4f, 0f, 0.4f));
                PrepareLoad(chemist, pistol, resource, nextReload, false);
                FullAttackArm(chemist).IsOn = true;
                row = new JObject();
                rows["replaced"] = row;
                UnitAttack replacement = null;
                foreach (object wait in BoundaryAttack(chemist, new UnitAttack(dummy) { ForceFullAttack = true }, row, ammunition, held,
                    (command, r) =>
                    {
                        if (replacement != null || command.GetAttackIndex() < 1) return;
                        replacement = new UnitAttack(other) { ForceFullAttack = true };
                        replacement.IgnoreCooldown(null);
                        r["replacedAtAttackIndex"] = command.GetAttackIndex();
                        chemist.Commands.Run(replacement);
                    })) yield return wait;
                float r1 = Time.realtimeSinceStartup;
                yield return Until("the replacement to end", () => replacement == null || replacement.IsFinished ||
                    Time.realtimeSinceStartup > r1 + 12f, 60);
                Game.Instance.IsPaused = false;
                yield return GameSeconds(1.0);
                row["replacementStarted"] = replacement != null && replacement.IsStarted;
                row["replacementResult"] = replacement == null ? null : replacement.Result.ToString();
                row["usesSpentTotal"] = (int)row["usesSpent"];
                row["armAfterReplacement"] = FullAttackArm(chemist).IsOn;
                // A new command cannot inherit the old chain. A native merge retaining
                // this attack may still reload against its current legal target.
                bool merged = (long)row["sequenceBoundaries"] == 1 && (string)row["commandResult"] == "Success";
                Expect(replacement != null && (bool)row["armAfterReplacement"] &&
                    (merged || (string)row["commandResult"] == "Interrupt") &&
                    (int)row["usesSpent"] == (merged ? 1 : 0) &&
                    (long)row["fullAttackInfusions"] == (merged ? 1 : 0),
                    "replacement: old permission escaped the active attack");
                Game.Instance.IsPaused = false;
                yield return GameSeconds(6.5);

                // A genuine two-pistol full attack with mixed loads (set 1): infused primary, ordinary secondary.
                foreach (object wait in TwoPistolCase(chemist, dummy, resource, nextReload, ammunition, rows)) yield return wait;
            }
            finally
            {
                ammunition.Dispose();
                Game.Instance.IsPaused = true;
            }
        }

        private IEnumerable<object> PredictionCase(UnitEntityData chemist, UnitEntityData target, JObject rows, string label)
        {
            var row = new JObject();
            rows[label] = row;
            ActivatableAbility arm = FullAttackArm(chemist);
            arm.IsOn = true;
            long arms = Counter(GunChemistRuntimeType, "FullAttackArms");
            int uses = Uses(chemist);
            UnitCommands prediction = null;
            UnitAttack predicted;
            using (new UnitCommands.Temporary(ref prediction, chemist))
            {
                predicted = new UnitAttack(target) { ForceFullAttack = true };
                chemist.Commands.Run(predicted);
                row["initialized"] = predicted.Executor != null;
                row["plannedAttacks"] = predicted.AllAttacks == null ? 0 : predicted.AllAttacks.Count;
            }
            Game.Instance.IsPaused = false;
            if(CombatController.IsInTurnBasedCombat())
            {
                foreach(var frame in Frames(15)) yield return frame;
            }
            else yield return GameSeconds(0.5);
            row["started"] = predicted.IsStarted;
            row["result"] = predicted.Result.ToString();
            row["armsDelta"] = Counter(GunChemistRuntimeType, "FullAttackArms") - arms;
            row["armAfter"] = arm.IsOn;
            row["usesSpent"] = uses - Uses(chemist);
            Expect((bool)row["initialized"] && (int)row["plannedAttacks"] >= 1 && !(bool)row["started"] &&
                (string)row["result"] == "Interrupt" && (long)row["armsDelta"] == 0 && (bool)row["armAfter"] && (int)row["usesSpent"] == 0,
                label + ": a prediction claimed the intent, switched the arm off or spent a use");
            arm.IsOn = false;
        }

        private IEnumerable<object> TwoPistolCase(UnitEntityData chemist, UnitEntityData target, BlueprintAbilityResource resource,
            ActivatableAbility nextReload, AmmunitionScope ammunition, JObject rows)
        {
            Game.Instance.IsPaused = true;
            var p1 = new ItemEntityWeapon(Firearm("Pistol"));
            var p2 = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(p1);
            chemist.Body.HandsEquipmentSets[1].SecondaryHand.InsertItem(p2);
            SwitchSet(chemist, 1);
            ActivatableAbility selector = SelectionToggle(chemist);
            chemist.Descriptor.Resources.Restore(resource);
            SetState(p1, EmptyNormal());
            SetState(p2, EmptyNormal());
            var row = new JObject();
            rows["twoPistol"] = row;
            row["loadP1"] = LoadHand(chemist, nextReload, selector, false, true);
            row["loadP2"] = LoadHand(chemist, nextReload, selector, true, false);
            row["p1Hash"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(p1);
            row["p2Hash"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(p2);
            FullAttackArm(chemist).IsOn = true;
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.3);
            foreach (object wait in BoundaryAttack(chemist, new UnitAttack(target) { ForceFullAttack = true }, row, ammunition,
                new[] { p1, p2 })) yield return wait;
            Expect((int)row["attackRolls"] >= 2 && (int)row["usesSpent"] == (long)row["fullAttackInfusions"] &&
                (long)row["liveDischarges"] <= 1 + (long)row["fullAttackInfusions"] && (long)row["chainsOpened"] <= 1 &&
                (bool)row["armAfter"],
                "two-pistol full attack: a use was spent without an infused reload, a live discharge was unpaid, or a second chain opened");
            SwitchSet(chemist, 0);
        }

        // Legacy rows can establish paid delivery but cannot date an interrupt.
        private static bool PurchaseTurnProof(JObject row, string key)
        {
            var a=row["attack"] as JObject;
            var shots=row["receipts"] as JArray;
            var commits=a?["commits"] as JArray;
            var actor=(string)row["turnOwner"];
            var first=(string)row["first"];
            var other=(string)row["other"];
            int? item=(int?)row["loaded"]?["instanceHash"], command=(int?)a?["commandHash"];
            int before=key=="opening"?11:key=="repeat"?10:key=="kill"?7:key=="ordinary"?4:-1;
            int paid=key=="opening"?1:key=="ordinary"?0:3;
            if(before<0 || shots?.Count!=3 || commits?.Count!=3 || !item.HasValue || !command.HasValue ||
                string.IsNullOrEmpty(actor) || string.IsNullOrEmpty(first) || string.IsNullOrEmpty(other) ||
                (first!=other)!=(key=="kill") || (bool?)row["victimGone"]!=(key=="kill") ||
                (bool?)row["turnBased"]!=true || (bool?)row["spentAtStart"]!=false ||
                (bool?)row["fullAtIssue"]!=true || (int?)row["earned"]!=3 || (bool?)row["startsEmpty"]!=true ||
                (bool?)row["prediction"]?["unitClickHandlerSelected"]!=true ||
                (int?)row["usesBefore"]!=before || (int?)row["usesAfterLoad"]!=before-Math.Min(1,paid) ||
                (int?)row["usesAfter"]!=before-paid || (int?)row["paperSpent"]!=3 ||
                (int?)row["loaded"]["loadedRounds"]!=1 || (string)row["loaded"]["loadedAmmunition"]!="kmg.ammunition.paper-cartridge" ||
                (bool?)a["realTurn"]!=true || (bool?)a["acted"]!=true || (bool?)a["forcedFull"]!=false ||
                (bool?)a["isFullAttack"]!=true || (bool?)a["finishedInTime"]!=true ||
                (int?)a["attackRolls"]!=3 || (int?)a["deliveries"]!=paid || (int?)a["liveDischarges"]!=paid ||
                (string)a["actorId"]!=actor || (string)a["originalTarget"]!=first ||
                (int?)a["itemsBefore"]?[0]?["instanceHash"]!=item ||
                (int?)a["ammunitionBefore"]?["paperCartridges"]-(int?)a["ammunitionAfter"]?["paperCartridges"]!=2 ||
                (a["rollItems"] as JArray)?.Count!=3 || (a["rollTargets"] as JArray)?.Count!=3) return false;
            var ids=new HashSet<int>();
            long previous=0;
            for(int i=0;i<3;i++)
            {
                var s=shots[i]; var c=commits[i];
                bool live=i<paid;
                var target=i==0?first:other;
                var result=live?"live/1/0":"ordinary/1/0";
                if((bool?)s["bound"]!=true || (bool?)c["bound"]!=true || (int?)s["ordinal"]!=i || (int?)c["ordinal"]!=i ||
                    (int?)s["commandId"]!=command || (int?)c["command"]!=command || (string)s["actorId"]!=actor ||
                    (string)c["actor"]!=actor || (int?)s["itemId"]!=item || (int?)c["item"]!=item ||
                    (string)s["hand"]!="primary" || (string)c["slot"]!="main" || (int?)a["rollItems"][i]!=item ||
                    (string)s["targetId"]!=target || (string)c["target"]!=target || (string)a["rollTargets"][i]!=target ||
                    (string)s["receipt"]!=result || (string)c["result"]!=result || (bool?)s["observed"]?["hit"]!=true ||
                    (bool?)s["delivered"]!=live || (live?((int?)s["applied"]??0)<=0:(int?)s["applied"]!=0) ||
                    (string)s["contact"]!=(live?"Fire/"+target+"/"+actor+"/0":null) ||
                    (int?)s["rollId"]==null || (int?)c["roll"]!=(int?)s["rollId"] || !ids.Add((int)s["rollId"]) ||
                    ((long?)s["receiptId"]??0)<=previous || (long?)c["receipt"]!=(long?)s["receiptId"]) return false;
                previous=(long)s["receiptId"];
            }
            return true;
        }

        private static Action<UnitCommand,string> purchaseEvent;
        private static void PurchaseInterrupt(UnitCommand __instance) => purchaseEvent?.Invoke(__instance,"interrupt");
        private static void PurchaseEnded(UnitCommand __instance) => purchaseEvent?.Invoke(__instance,"ended");

        private static bool PurchaseTurnEnd(JObject a, int paid)
        {
            var events=a["terminal"] as JArray;
            var result=(string)a["commandResult"];
            return (result=="Interrupt" || result=="Success") && (bool?)a["finishedInTime"]==true &&
                (bool?)a["advanced"]==true && (bool?)a["acted"]==true && (bool?)a["realTurn"]==true &&
                (bool?)a["forcedFull"]==false && (bool?)a["isFullAttack"]==true &&
                (int?)a["attackRolls"]==3 && events!=null && events.Any(e=>(string)e["kind"]=="ended") &&
                (result!="Interrupt" || events.Any(e=>(string)e["kind"]=="interrupt")) &&
                events.All(e=>(int?)e["rolls"]==3 && (int?)e["deliveries"]==paid);
        }

        private IEnumerator<object> GunChemistFastOrdnanceTurnBased(bool comparePurchases = false, bool rangedControl = false)
        {
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            bool wasEnabled = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            game.IsPaused = true;
            var silenced = SilenceOthers();
            UnitEntityData chemist = BoundaryChemist(out ItemEntityWeapon pistol, out BlueprintAbilityResource resource,
                out ActivatableAbility nextReload, false);
            var ammunition = new AmmunitionScope();
            ammunition.Exactly(20, 20, 20);
            UnitEntityData dummy = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 4f);
            // A swap inside the turn spends Move. Equip the comparison weapon before initiative.
            if(rangedControl)
            {
                chemist.AutoUseAbility=null;
                FullAttackArm(chemist).IsOn=nextReload.IsOn=false;
                Equip(chemist,Blueprint<BlueprintItemWeapon>("crossbow"));
            }
            var turns = new JObject();
            Record["turnBased"] = turns;
            try
            {
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
                controller.Activate();
                chemist.JoinCombat();
                dummy.JoinCombat();
                UnitEntityData mainCharacter = game.Player.MainCharacter.Value;
                mainCharacter.JoinCombat();
                if (!dummy.Memory.Contains(mainCharacter)) dummy.Memory.Add(mainCharacter);
                if (!dummy.Memory.Contains(chemist)) dummy.Memory.Add(chemist);
                if (!chemist.Memory.Contains(dummy)) chemist.Memory.Add(dummy);
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = true;
                controller.Activate();
                if (comparePurchases)
                {
                    chemist.Descriptor.AddBuff(ResourcesLibrary.TryGetBlueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(
                        NativeHasteBuff),chemist,TimeSpan.FromMinutes(3));
                    chemist.IsBrainActive=true;
                }
                var cases=rangedControl ? new[]{"crossbow","next"} :
                    comparePurchases ? new[]{"opening","repeat","kill","ordinary","next"} :
                    new[]{"armedFullAttack","nextTurn","moveLimited","noInfusion","exhausted"};
                int lastRound=-1;
                for (int index = 0; index < cases.Length; index++)
                {
                    var row = new JObject();
                    turns[cases[index]] = row;
                    Func<bool> ready = () => controller.CurrentTurn?.Unit == chemist && !controller.WaitingForUI.Value &&
                        controller.RoundNumber!=lastRound && (controller.CurrentTurn.Status == TurnController.TurnStatus.Preparing ||
                        controller.CurrentTurn.Status == TurnController.TurnStatus.Acting);
                    // The controller can remain Preparing until the player issues the command.
                    var seen=new JArray();
                    row["turnsSeenWhileWaiting"]=seen;
                    string previousStatus=null;
                    yield return Until("the Gun Chemist's turn", () =>
                    {
                        TurnController current = controller.CurrentTurn;
                        string status = current==null ? "none" : (current.Unit==chemist ? "chemist" :
                            current.Unit==dummy ? "dummy" : "other") + "/" + current.Status + "/" +
                            controller.RoundNumber + "/" + controller.WaitingForUI.Value;
                        if(status!=previousStatus && seen.Count<40) { seen.Add(status); previousStatus=status; }
                        if (current != null && current.Unit != chemist &&
                            (current.Status == TurnController.TurnStatus.Acting || current.Status == TurnController.TurnStatus.Preparing))
                            current.ForceToEnd(true);
                        return ready();
                    }, 40);
                    row["rosterHasActor"]=controller.SortedUnits.Contains(chemist);
                    if (!ready()) { findings.Add("turn-based: the Gun Chemist never got a usable turn"); yield break; }
                    TurnController turn = controller.CurrentTurn;
                    row["turnBased"] = CombatController.IsInTurnBasedCombat();
                    row["round"] = controller.RoundNumber;
                    lastRound=controller.RoundNumber;
                    if(comparePurchases)
                    {
                        row["hasStandard"]=chemist.HasStandardAction();
                        Expect((bool)row["hasStandard"] && turn.Unit==chemist,cases[index]+" unusable turn");
                        if(cases[index]=="next")
                        {
                            row["turnOwner"]=turn.Unit.UniqueId;
                            row["budget"]=States(turn);
                            break;
                        }
                        var first=dummy;
                        if (index==2)
                        {
                            first=Killable(chemist,chemist.Position+chemist.OrientationDirection*3f+
                                Vector3.Cross(Vector3.up,chemist.OrientationDirection)*3f);
                            foreach(var w in Frames(18)) yield return w;
                            row["victim"]=ArmKillable(first);
                            first.JoinCombat();
                            if(!chemist.Memory.Contains(first))chemist.Memory.Add(first);
                        }
                        row["spentAtStart"]=UsedAllowance(chemist);
                        row["round"]=controller.RoundNumber;
                        row["turnOwner"]=turn.Unit.UniqueId;
                        row["fullAllowed"]=turn.EnabledFullAttack;
                        var full=FullAttackArm(chemist);
                        if(index==0 && !rangedControl)
                        {
                            chemist.Descriptor.Resources.Restore(resource);
                            if(Uses(chemist)>11) chemist.Descriptor.Resources.Spend(resource,Uses(chemist)-11);
                            nextReload.IsOn=true;
                        }
                        if(index==1) full.IsOn=true;
                        if(index==3) full.IsOn=nextReload.IsOn=false;
                        bool bow=rangedControl;
                        var held=chemist.Body.PrimaryHand.MaybeWeapon;
                        row["usesBefore"]=Uses(chemist);
                        var stockBefore=ammunition.Counts();
                        row["startsEmpty"]=(int?)ItemProof(pistol)["loadedRounds"]==0;
                        if(!bow) row["load"]=ProductReload(chemist,Ammo("BlackPowder"),Ammo("LeadBall"));
                        row["usesAfterLoad"]=Uses(chemist);
                        row["loaded"]=ItemProof(pistol);
                        // Without a hovered enemy the native controller defaults to
                        // SingleAttack. Let the engine predict its legal action from
                        // the target and real budget, without setting an attack mode.
                        SelectAsPlayer(chemist);
                        row["prediction"]=R6NativeHoverPrediction(chemist,first,turn);
                        row["fullAtIssue"]=turn.EnabledFullAttack;
                        if(!bow) row["earned"]=Order17(chemist).Count;
                        var cmd=UnitAttack.CreateAttackCommand(chemist,first) as UnitAttack;
                        if (cmd==null || turn!=controller.CurrentTurn || !CombatController.IsInTurnBasedCombat())
                        {
                            Expect(false,cases[index]+" no native command in turn");
                            yield break;
                        }
                        int start=observer.Shots.Count;
                        var observed=new JObject();
                        row["attack"]=observed;
                        var trace=new JArray();
                        observed["terminal"]=trace;
                        var beforeDelivery=Counter(GunChemistRuntimeType,"Deliveries");
                        purchaseEvent=(command,kind)=>{
                            if(!ReferenceEquals(command,cmd))return;
                            trace.Add(new JObject { ["kind"]=kind,["frame"]=Time.frameCount,["result"]=cmd.Result.ToString(),
                                ["turn"]=turn.Status.ToString(),["deliveries"]=Counter(GunChemistRuntimeType,"Deliveries")-beforeDelivery,
                                ["rolls"]=observer.Shots.Skip(start).Count(x=>x.Key.Initiator==chemist),
                                ["stack"]=new System.Diagnostics.StackTrace(false).ToString() });
                        };
                        var harmony=HarmonyInstance.Create("KmgLoaderCompatHarness.PurchaseTurns");
                        var interrupt=typeof(UnitCommand).GetMethod("Interrupt",Any);
                        var end=typeof(UnitCommand).GetMethod("OnEnded",Any);
                        try
                        {
                            harmony.Patch(interrupt,new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("PurchaseInterrupt",Any)));
                            harmony.Patch(end,null,new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod("PurchaseEnded",Any)));
                            foreach(var w in BoundaryAttack(chemist,cmd,observed,ammunition,bow?new ItemEntityWeapon[0]:new[]{pistol}))
                                yield return w;
                        }
                        finally
                        {
                            purchaseEvent=null;
                            harmony.Unpatch(interrupt,HarmonyPatchType.All,harmony.Id);
                            harmony.Unpatch(end,HarmonyPatchType.All,harmony.Id);
                        }
                        float until=Time.realtimeSinceStartup+6f;
                        while(controller.CurrentTurn==turn && Time.realtimeSinceStartup<until) yield return null;
                        observed["advanced"]=controller.CurrentTurn!=turn;
                        observed["settledFrame"]=Time.frameCount;
                        var rolls=new JArray(DischargesSince(start,chemist,pistol,cmd,true).Where(e=>(bool)e["bound"]));
                        row["receipts"]=rolls;
                        row["usesAfter"]=Uses(chemist);
                        row["paperSpent"]=(int)stockBefore["paperCartridges"]-(int)ammunition.Counts()["paperCartridges"];
                        row["victimGone"]=first.Descriptor.State.IsUnconscious || first.Descriptor.State.IsDead;
                        row["first"]=first.UniqueId;
                        row["other"]=dummy.UniqueId;
                        var made=observer.Shots.Skip(start).Where(x=>x.Key.Initiator==chemist).ToList();
                        row["weapon"]=held?.Blueprint.name;
                        row["weaponId"]=Id19(held);
                        row["nativeRolls"]=new JArray(made.Select(x=>new JObject {
                            ["roll"]=Id19(x.Key), ["item"]=Id19(x.Key.Weapon), ["actor"]=x.Key.Initiator.UniqueId,
                            ["target"]=x.Key.Target.UniqueId, ["hit"]=x.Key.IsHit }));
                        row["deliveryPass"]=bow ?
                            held?.Blueprint==Blueprint<BlueprintItemWeapon>("crossbow") && made.Count==3 &&
                            made.All(x=>x.Key.Weapon==held && x.Key.Target==dummy && x.Key.IsHit) &&
                            (int)row["paperSpent"]==0 && Uses(chemist)==(int)row["usesBefore"] && rolls.Count==0 :
                            held==pistol && PurchaseTurnProof(row,cases[index]);
                        row["progressionPass"]=PurchaseTurnEnd(observed,bow?0:index==0?1:index<3?3:0);
                        Expect(!cmd.IsIgnoreCooldown && (bool)row["deliveryPass"],cases[index]+" native turn payment or delivery");
                        Expect((bool)row["progressionPass"],cases[index]+" turn settlement or early interrupt");
                        if(controller.CurrentTurn==turn)yield break;
                        continue;
                    }
                    if(index>=2)
                    {
                        bool downgrade=index==2;
                        PaperMode(chemist,!downgrade);
                        PrepareLoad(chemist,pistol,resource,nextReload,index==3);
                        if(index==4) chemist.Descriptor.Resources.Spend(resource,Uses(chemist));
                        row["usesAtIssue"]=Uses(chemist);
                        row["enabledFullAttack"]=turn.EnabledFullAttack;
                        row["allowanceAtIssue"]=UsedAllowance(chemist);
                        Decision24(chemist,pistol,null,ammunition,row,"preview");
                        var observation=new JObject();
                        row["attack"]=observation;
                        var actual=new UnitAttack(dummy){ForceFullAttack=!downgrade};
                        foreach(var wait in BoundaryAttack(chemist,actual,observation,ammunition,new[]{pistol}))
                            yield return wait;
                        int count=downgrade ? 1 : 2;
                        var price=observation["endBudget"];
                        Expect((bool)row["turnBased"] && (bool)observation["realTurn"] &&
                            (bool)observation["acted"] && (int)observation["attackRolls"]==count &&
                            (int)row["previewDecision"]["count"]==count &&
                            (bool)observation["isFullAttack"]==!downgrade && (int)observation["usesSpent"]==0 &&
                            (long)observation["liveDischarges"]==(index==3?1:0) &&
                            (int)observation["ammunitionBefore"]["paperCartridges"]-
                                (int)observation["ammunitionAfter"]["paperCartridges"]==count-1 &&
                            observation["commits"].Count()==count && observation["commits"].All(c=>(bool?)c["bound"]==true) &&
                            !FullAttackArm(chemist).IsOn && (index!=4 || Uses(chemist)==0) &&
                            (!downgrade || ((bool)observation["sameTurn"] && (bool)price["hasMove"] && !(bool)price["hasStandard"])),
                            "real turn price or receipt "+cases[index]);
                        if(controller.CurrentTurn==turn) turn.ForceToEnd(true);
                        continue;
                    }
                    row["allowanceUsedAtTurnStart"] = UsedAllowance(chemist);
                    row["armAtTurnStart"] = FullAttackArm(chemist).IsOn;
                    if (index == 1)
                    {
                        // A prediction inside the real turn, with the intent armed.
                        foreach (object wait in PredictionCase(chemist, dummy, row, "prediction")) yield return wait;
                    }
                    PrepareLoad(chemist, pistol, resource, nextReload, index == 1);
                    FullAttackArm(chemist).IsOn = true;
                    row["before"] = States(turn);
                    var attack = new JObject();
                    row["attack"] = attack;
                    bool ended = false;
                    foreach (object wait in BoundaryAttack(chemist, new UnitAttack(dummy) { ForceFullAttack = true }, attack, ammunition,
                        new[] { pistol }, index == 0 ? null : (Action<UnitAttack, JObject>)((command, r) =>
                        {
                            // The real turn is ended after the first attack of the armed full attack.
                            if (ended || command.GetAttackIndex() < 1) return;
                            ended = true;
                            r["turnEndedAtAttackIndex"] = command.GetAttackIndex();
                            if (controller.CurrentTurn == turn) turn.ForceToEnd(true);
                        }))) yield return wait;
                    row["after"] = controller.CurrentTurn == turn ? States(turn) : null;
                    if (index == 0)
                    {
                        Expect((long)attack["fullAttackArms"] == 1 && (int)attack["attackRolls"] == 2 &&
                            (long)attack["fullAttackInfusions"] == 1 && (int)attack["usesSpent"] == 1 && (bool)attack["armAfter"],
                            "turn-based: the armed full attack inside a real turn did not infuse once and retain its preference");
                        if (controller.CurrentTurn == turn) turn.ForceToEnd(true);
                    }
                    else
                    {
                        Expect(!(bool)row["allowanceUsedAtTurnStart"], "turn-based: the round allowance did not reset by the next real turn");
                        // Native: a full attack already executing in a turn-based turn is not interrupted by ending the turn; it
                        // completes inside its own command. Its persistent preference may
                        // survive, but the permission to repeat must not.
                        Expect(attack["turnEndedAtAttackIndex"] != null && (bool)attack["armAfter"] &&
                            (long)attack["fullAttackArms"] == 1 && (long)attack["fullAttackInfusions"] <= 1 &&
                            (int)attack["usesSpent"] == (long)attack["fullAttackInfusions"],
                            "turn-based: ending the real turn during an armed full attack cleared the preference or paid outside the command");
                    }
                }
            }
            finally
            {
                ammunition.Dispose();
                chemist.CombatState.LeaveCombat();
                dummy.CombatState.LeaveCombat();
                game.Player.MainCharacter.Value.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = wasEnabled;
                controller.Activate();
                Restore(silenced);
                Record["turnBasedRestored"] = !CombatController.IsInTurnBasedCombat() &&
                    SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue == wasEnabled;
            }
        }
    }
}
