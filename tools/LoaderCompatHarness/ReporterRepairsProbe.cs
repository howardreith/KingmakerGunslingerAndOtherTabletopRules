using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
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
using Kingmaker.View.Animation;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// The December 2026 reporter repairs, each on disposable units through the game's own commands and rules. The step's
    /// "product" invariant is "baseline" (record only) or "candidate" (record and judge), so that one script measures the
    /// released behavior and the repaired one from the same starting state.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string SpellstrikeReloadType = "KingmakerGunslinger.Firing.RangedSpellstrikeReload";
        private RepairWatch repairWatch;
        private readonly List<Action> repairReleases = new List<Action>();

        private bool Candidate => Id("product") == "candidate";

        private void Judge(bool condition, string finding)
        {
            if (Candidate) Expect(condition, finding);
        }

        /// <summary>What the build without the repair has to show, so that the comparison proves something.</summary>
        private void JudgeBaseline(bool condition, string finding)
        {
            if (!Candidate) Expect(condition, "baseline: " + finding);
        }

        private void ReleaseReporterRepairs()
        {
            if (repairWatch != null) EventBus.Unsubscribe(repairWatch);
            repairWatch = null;
            var faults = new List<string>();
            for (int i = repairReleases.Count - 1; i >= 0; i--)
                try { repairReleases[i](); } catch (Exception exception) { faults.Add(exception.Message); }
            repairReleases.Clear();
            if (faults.Count != 0) throw new InvalidOperationException(string.Join("; ", faults.ToArray()));
        }

        private sealed class RepairWatch : IGlobalRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleDealDamage>,
            IGlobalRulebookHandler<RuleCastSpell>, IGlobalRulebookHandler<RuleSavingThrow>, IGlobalRulebookHandler<RuleAttackRoll>, IUnitCommandEndHandler
        {
            internal UnitEntityData Actor;
            // Turn-based only: whether the watched turn was still the current one.
            internal Func<bool> SameTurn;
            private JObject Timed(JObject row)
            {
                if (SameTurn != null) row["sameTurn"] = SameTurn();
                return row;
            }
            internal JArray Attacks = new JArray(), Damage = new JArray(), Casts = new JArray(), Saves = new JArray(), Ends = new JArray(), Rolls = new JArray();
            internal void Clear()
            {
                Attacks = new JArray(); Damage = new JArray(); Casts = new JArray(); Saves = new JArray(); Ends = new JArray(); Rolls = new JArray();
            }
            public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
            public void OnEventDidTrigger(RuleAttackWithWeapon evt)
            {
                if (ReferenceEquals(evt.Initiator, Actor))
                    Attacks.Add(Timed(new JObject { ["weapon"] = evt.Weapon.Blueprint.name, ["target"] = evt.Target.UniqueId,
                        ["result"] = evt.AttackRoll?.Result.ToString(), ["hit"] = evt.AttackRoll?.IsHit, ["seconds"] = Math.Round(Now(), 2) }));
            }
            public void OnEventAboutToTrigger(RuleAttackRoll evt) { }
            public void OnEventDidTrigger(RuleAttackRoll evt)
            {
                if (!ReferenceEquals(evt.Initiator, Actor)) return;
                Rolls.Add(new JObject { ["weapon"] = evt.Weapon.Blueprint.name, ["type"] = evt.AttackType.ToString(),
                    ["ofWeaponAttack"] = evt.RuleAttackWithWeapon != null, ["die"] = (int)evt.Roll, ["bonus"] = evt.AttackBonus, ["penalty"] = evt.AttackBonusPenalty,
                    ["ac"] = evt.TargetAC, ["result"] = evt.Result.ToString(), ["autoMiss"] = evt.AutoMiss, ["autoHit"] = evt.AutoHit,
                    ["missChance"] = evt.MissChance, ["seconds"] = Math.Round(Now(), 2) });
            }
            public void OnEventAboutToTrigger(RuleDealDamage evt) { }
            public void OnEventDidTrigger(RuleDealDamage evt)
            {
                if (!ReferenceEquals(evt.Initiator, Actor)) return;
                Damage.Add(new JObject { ["target"] = evt.Target.UniqueId, ["damage"] = evt.Damage,
                    ["kind"] = evt.SourceAbility != null ? "spell:" + evt.SourceAbility.name
                        : evt.AttackRoll?.RuleAttackWithWeapon != null ? "weapon" : "other",
                    ["packets"] = new JArray(evt.ResultDamage.Select(v => v.Source.GetType().Name + ":" + v.Source.Dice + "+" + v.Source.Bonus + "=" + v.FinalValue)),
                    ["roll"] = evt.AttackRoll == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(evt.AttackRoll),
                    ["seconds"] = Math.Round(Now(), 2) });
            }
            public void OnEventAboutToTrigger(RuleCastSpell evt) { }
            public void OnEventDidTrigger(RuleCastSpell evt)
            {
                if (ReferenceEquals(evt.Initiator, Actor))
                    Casts.Add(Timed(new JObject { ["spell"] = evt.Spell.Blueprint.name, ["target"] = evt.SpellTarget?.Unit?.UniqueId,
                        ["success"] = evt.Success, ["seconds"] = Math.Round(Now(), 2) }));
            }
            public void OnEventAboutToTrigger(RuleSavingThrow evt) { }
            public void OnEventDidTrigger(RuleSavingThrow evt)
            {
                Saves.Add(new JObject { ["who"] = evt.Initiator.UniqueId, ["type"] = evt.Type.ToString(), ["dc"] = evt.DifficultyClass, ["from"] = evt.Reason?.Caster?.UniqueId, ["fromName"] = evt.Reason?.Caster?.Blueprint.name,
                    ["by"] = (evt.Reason?.Ability?.Blueprint ?? evt.Reason?.Context?.SourceAbility)?.name ?? evt.Reason?.Name, ["seconds"] = Math.Round(Now(), 2) });
            }
            public void HandleUnitCommandDidEnd(UnitCommand command)
            {
                if (ReferenceEquals(command.Executor, Actor))
                    Ends.Add(new JObject { ["command"] = command.GetType().Name + ":" + ((command as UnitUseAbility)?.Spell?.Blueprint.name ?? ""),
                        ["result"] = command.Result.ToString(), ["acted"] = command.IsActed, ["seconds"] = Math.Round(Now(), 2) });
            }
        }

        private void WatchRepairs(UnitEntityData actor)
        {
            if (repairWatch == null) EventBus.Subscribe(repairWatch = new RepairWatch());
            repairWatch.Actor = actor;
            repairWatch.Clear();
        }

        private static BlueprintItemWeapon PlainWeapon(WeaponCategory category)
        {
            // A weapon type can carry its own enchantments, so the plainest item of the category is the one with the fewest.
            BlueprintItemWeapon plain = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().Where(w => w.Type != null && w.Category == category && !w.IsNatural)
                .OrderBy(w => w.Enchantments == null ? 0 : w.Enchantments.Count).ThenBy(w => w.name.Contains("Standard") ? 0 : 1)
                .ThenBy(w => w.AssetGuid, StringComparer.Ordinal).FirstOrDefault();
            if (plain == null) throw new InvalidOperationException("no weapon of category " + (int)category);
            return plain;
        }

        // ---- repair 1 ----

        private UnitEntityData Archer(out UnitPartMagus part, Vector3 at)
        {
            UnitEntityData actor = SpawnFriendly("Spellstrike", at);
            actor.IsBrainActive = false;
            actor.Stats.Dexterity.BaseValue = 18;
            actor.Stats.Intelligence.BaseValue = 20;
            var gunClass = (BlueprintCharacterClass)Member(ProductStatic(Bootstrap, "GunslingerClass"), "CharacterClass");
            var magus = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("45a4607686d96a1498891b3286121780");
            Level(actor, gunClass, null, 1);
            MethodInfo apply = typeof(LevelUpController).GetMethod("ApplyLevelup", Any);
            for (int level = 1; level <= 7; level++)
            {
                var controller = LevelUpController.StartWithoutAssigningStaticInstance(actor.Descriptor, false, null, null, LevelUpState.CharBuildMode.LevelUp);
                try
                {
                    if (!controller.SelectClass(magus, false) || level == 1 && !controller.AddArchetype(magus.Archetypes.Single(a => a.name == "EldritchArcherArchetype")))
                        throw new InvalidOperationException("Magus level or Eldritch Archer refused at " + level);
                    controller.ApplyClassMechanics();
                    controller.ApplySpellbook();
                    apply.Invoke(controller, new object[] { actor.Descriptor });
                }
                finally { controller.Cancel(); }
            }
            part = actor.Get<UnitPartMagus>();
            if (part == null || !part.EldritchArcher || part.Spellbook == null) throw new InvalidOperationException("no Eldritch Archer");
            AddFeat(actor, "070f4f07b5164d8a82d647a93539746d"); // Rapid Reload (pistol)
            // The state a new archer has before any trial touches it: the class unlocks both features switched on.
            Record["untouchedToggles"] = new JObject { ["spellCombat"] = (bool)part.SpellCombat.Active, ["spellCombatToggle"] = MagusToggle(actor, "SpellCombat").IsOn,
                ["spellstrike"] = (bool)part.Spellstrike.Active, ["spellstrikeToggle"] = MagusToggle(actor, "Spellstrike").IsOn };
            Activatable(actor, (BlueprintActivatableAbility)Member(ProductStatic(Bootstrap, "PaperCartridgeMode"), "Ability")).IsOn = true;
            return actor;
        }

        private static ActivatableAbility MagusToggle(UnitEntityData actor, string feature)
        {
            return actor.Descriptor.ActivatableAbilities.Enumerable.Single(t => t.Blueprint.Buff != null && t.Blueprint.Buff.ComponentsArray
                .OfType<SetMagusFeatureActive>().Any(c => Member(c, "m_Feature").ToString() == feature));
        }

        /// <summary>
        /// Sets both Magus toggles as a player does. The features start active while their toggles are off, and only switching a
        /// running toggle off clears one, so "off" goes through "on" first.
        /// </summary>
        private IEnumerable<object> SetMagus(UnitEntityData actor, UnitPartMagus part, bool combat)
        {
            ActivatableAbility strikeToggle = MagusToggle(actor, "Spellstrike"), combatToggle = MagusToggle(actor, "SpellCombat");
            strikeToggle.IsOn = true;
            combatToggle.IsOn = true;
            yield return Until("both Magus toggles to run", () => strikeToggle.IsRunning && combatToggle.IsRunning, 20);
            combatToggle.IsOn = combat;
            yield return Until("Spell Combat to be " + (combat ? "on" : "off"), () => part.Spellstrike.Active && part.SpellCombat.Active == combat &&
                combatToggle.IsRunning == combat, 20);
        }

        /// <summary>
        /// The full attack of an order that carries a spell with Spell Combat on: the unit's own full attack and the extra attack
        /// of the game's Spellstrike effect, which is on the unit only while that order runs.
        /// </summary>
        private static int FullSpellAttack(UnitEntityData actor)
        {
            return UnitAttack.EstimateFullAttacks(actor) + Kingmaker.Blueprints.Root.BlueprintRoot.Instance.SystemMechanics.MagusSpellStrikeBuff.ComponentsArray
                .OfType<Kingmaker.Designers.Mechanics.Buffs.BuffExtraAttack>().Sum(c => c.Number);
        }

        /// <summary>Spell Combat makes the order that carries the spell a full attack; without it that order is one shot.</summary>
        private static bool WholeAttack(int shots, int fullAttack, bool combat, bool gunBroke, bool oneRoundOnly)
        {
            if (!combat) return shots == 1;
            // A misfire ends the attack, and loose powder cannot be reloaded between shots.
            return shots == fullAttack || gunBroke && shots >= 1 && shots < fullAttack || oneRoundOnly && shots == 1;
        }

        private static int CastsOf(JArray casts, BlueprintAbility spell) => casts.Count(c => (string)c["spell"] == spell.name);

        private static SpellSlot Prepare(Spellbook book, BlueprintAbility spell, int level)
        {
            if (!book.IsKnown(spell)) book.AddKnown(level, spell, true);
            Func<SpellSlot> find = () => book.GetMemorizedSpells(level).FirstOrDefault(s => ReferenceEquals(s.Spell?.Blueprint, spell));
            if (find() == null)
            {
                foreach (SpellSlot slot in book.GetMemorizedSpells(level).ToArray()) book.ForgetMemorized(slot);
                if (!book.Memorize(new AbilityData(spell, book))) throw new InvalidOperationException("could not prepare " + spell.name);
            }
            book.Rest();
            return find();
        }

        private static long Reload(string member)
        {
            Type type = ProductProbes.Entry().Assembly.GetType(SpellstrikeReloadType, false);
            return type == null ? -1 : Convert.ToInt64(type.GetProperty(member, Any).GetValue(null, null));
        }

        // Game time stands still during a turn, so a turn is measured in real seconds.
        private static double Clock(bool realTime) => realTime ? Time.realtimeSinceStartup : Now();

        private bool ActorSettled(UnitEntityData actor, ref double quietSince, bool realTime = false)
        {
            bool busy = !actor.Commands.Empty || actor.Commands.Queue.Count != 0;
            if (busy) quietSince = Clock(realTime);
            return Clock(realTime) - quietSince > 3.5; // the last projectile lands well inside this
        }

        private sealed class CastTrial
        {
            internal string Name;
            internal BlueprintAbility Spell;
            internal int Level = 1;
            internal bool Loaded, Auto = true, Crossbow, Broken;
            internal int Paper = 5, Natural = 19;
            internal Func<UnitEntityData, UnitUseAbility, bool> When;
            internal Action<UnitEntityData, UnitEntityData> Interfere;
            // Reloads: the cast itself orders the reload. Combat: the Spell Combat toggle; the reporter plays with it on.
            internal bool Fires = true, Hits = true, Reloads, Misfires, Combat = true;
            // A touch spell: with Reach Spellstrike it travels with the shot on its own roll, without it the gun is not used.
            internal bool Touch, Reach;
            // Loose powder and ball: a real reload action that can be interrupted, and no free reload between shots.
            internal bool Loose;
            // Real time only: the companion AI stays on until the spell is cast; other orders are given in one pause first.
            internal bool Ai, AttackFirst, MoveBetween, SwiftFirst;
            // The move action is cooling down, as it is just after a weapon is drawn.
            internal bool JustDrawn;
            // The bullet misses by its own roll; the target keeps its ordinary armor class.
            internal bool OrdinaryTarget;
        }

        private static Ability SwiftSelfAbility(UnitEntityData unit)
        {
            return unit.Descriptor.Abilities.Enumerable.FirstOrDefault(a => a.Blueprint.ActionType == UnitCommand.CommandType.Swift &&
                a.Data.IsAvailableForCast && a.Data.CanTarget(new TargetWrapper(unit)) && !a.Blueprint.HasVariants);
        }

        private IEnumerator<object> ReporterSpellstrike(bool reachOnly = false)
        {
            Game.Instance.IsPaused = true;
            Record["clearanceMeters"] = FindProjectileLane(out Vector3 from, out Vector3 to);
            UnitPartMagus part;
            UnitEntityData actor = Archer(out part, from);
            Spellbook book = part.Spellbook;
            observer.Shooters.Add(actor);
            var snowball = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("9f10909f0be1f5141bf1c102041f93d9");
            var ray = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("cdb106d53c65bbc4086183d54c3b97c7");
            var grasp = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("ab395d2335d3f384e99dddee8562978f");
            var reload = actor.Descriptor.Abilities.GetAbility((BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility"));
            var ammo = new AmmunitionScope();
            repairReleases.Add(ammo.Dispose);
            ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
            var crossbow = new ItemEntityWeapon(PlainWeapon(WeaponCategory.LightCrossbow));
            Func<UnitEntityData, UnitUseAbility, bool> reloading = (u, cast) => u.Commands.Raw.OfType<UnitUseAbility>()
                .Any(c => !c.IsFinished && c.IsStarted && ReferenceEquals(c.Spell?.Blueprint, reload.Blueprint));
            // Waiting for the action the reload needs: the reload is ordered but has not begun.
            Func<UnitEntityData, UnitUseAbility, bool> waiting = (u, cast) => u.Commands.Queue.Contains(cast) && !reloading(u, cast);
            var trials = new List<CastTrial>
            {
                new CastTrial { Name = "snowball-preloaded", Spell = snowball, Loaded = true },
                new CastTrial { Name = "snowball-empty", Spell = snowball, Reloads = true },
                new CastTrial { Name = "snowball-preloaded-combat-off", Spell = snowball, Loaded = true, Combat = false },
                new CastTrial { Name = "snowball-empty-combat-off", Spell = snowball, Reloads = true, Combat = false },
                new CastTrial { Name = "ray-preloaded", Spell = ray, Level = 2, Loaded = true },
                new CastTrial { Name = "ray-empty", Spell = ray, Level = 2, Reloads = true },
                new CastTrial { Name = "grasp-touch-empty", Spell = grasp, Touch = true, Fires = false },
                new CastTrial { Name = "grasp-reach-preloaded", Spell = grasp, Touch = true, Reach = true, Loaded = true },
                new CastTrial { Name = "grasp-reach-empty", Spell = grasp, Touch = true, Reach = true, Reloads = true },
                new CastTrial { Name = "snowball-empty-miss", Spell = snowball, Reloads = true, Natural = 5, Hits = false },
                new CastTrial { Name = "snowball-empty-auto-off", Spell = snowball, Auto = false, Fires = false },
                new CastTrial { Name = "snowball-empty-no-ammunition", Spell = snowball, Paper = 0, Fires = false },
                new CastTrial { Name = "snowball-empty-loose", Spell = snowball, Reloads = true, Loose = true },
                new CastTrial { Name = "snowball-empty-just-drawn", Spell = snowball, Reloads = true, Loose = true, JustDrawn = true },
                new CastTrial { Name = "snowball-just-drawn-swift", Spell = snowball, Reloads = true, Loose = true, JustDrawn = true, When = waiting,
                    Interfere = (u, t) =>
                    {
                        Ability swift = SwiftSelfAbility(u);
                        if (swift == null) throw new InvalidOperationException("No swift ability is available.");
                        u.Commands.Run(new UnitUseAbility(swift.Data, new TargetWrapper(u)));
                    } },
                new CastTrial { Name = "snowball-just-drawn-stopped", Spell = snowball, Reloads = true, Loose = true, Fires = false, JustDrawn = true, When = waiting,
                    Interfere = (u, t) => u.Commands.InterruptAll(true) },
                new CastTrial { Name = "snowball-just-drawn-weapon-changed", Spell = snowball, Reloads = true, Loose = true, Fires = false, JustDrawn = true, When = waiting,
                    Interfere = (u, t) => { u.Body.PrimaryHand.RemoveItem(false); u.Body.PrimaryHand.InsertItem(crossbow); } },
                new CastTrial { Name = "snowball-empty-stopped", Spell = snowball, Reloads = true, Loose = true, Fires = false, When = reloading,
                    Interfere = (u, t) => u.Commands.InterruptAll(true) },
                new CastTrial { Name = "snowball-empty-weapon-changed", Spell = snowball, Reloads = true, Loose = true, Fires = false, When = reloading,
                    Interfere = (u, t) => { u.Body.PrimaryHand.RemoveItem(false); u.Body.PrimaryHand.InsertItem(crossbow); } },
                new CastTrial { Name = "snowball-empty-new-order", Spell = snowball, Reloads = true, Loose = true, Fires = false, When = reloading,
                    Interfere = (u, t) => u.Commands.Run(new UnitMoveTo(u.Position + new Vector3(1.5f, 0f, 0f), 0.1f)) },
                new CastTrial { Name = "snowball-empty-target-dies", Spell = snowball, Reloads = true, Loose = true, Fires = false, When = reloading,
                    Interfere = (u, t) => t.Descriptor.State.MarkedForDeath = true },
                new CastTrial { Name = "snowball-empty-ai-on", Spell = snowball, Reloads = true, Ai = true },
                new CastTrial { Name = "snowball-after-swift-action", Spell = snowball, Reloads = true, SwiftFirst = true },
                // The earlier attack order opened this reload; the cast only waits for it.
                new CastTrial { Name = "snowball-over-paused-attack", Spell = snowball, AttackFirst = true },
                new CastTrial { Name = "snowball-over-paused-move", Spell = snowball, Loose = true, Reloads = true, AttackFirst = true, MoveBetween = true },
                new CastTrial { Name = "snowball-crossbow", Spell = snowball, Crossbow = true },
                new CastTrial { Name = "snowball-empty-misfire", Spell = snowball, Reloads = true, Natural = 2, Hits = false, Misfires = true },
            };
            if (reachOnly)
            {
                // Does a held touch spell that travels with the shot follow the shot, and is a firearm different from a crossbow?
                trials.Clear();
                for (int i = 1; i <= 4; i++)
                {
                    trials.Add(new CastTrial { Name = "reach-hit-" + i, Spell = grasp, Touch = true, Reach = true, Loaded = true });
                    trials.Add(new CastTrial { Name = "reach-miss-" + i, Spell = grasp, Touch = true, Reach = true, Loaded = true, Natural = 2, Hits = false,
                        Misfires = true, OrdinaryTarget = true });
                    trials.Add(new CastTrial { Name = "reach-crossbow-" + i, Spell = grasp, Touch = true, Reach = true, Crossbow = true });
                }
            }
            // The feat that carries a touch spell with the shot belongs to Call of the Wild.
            if (ResourcesLibrary.TryGetBlueprint("12ebb355c7e34596badbf3cf5b88c30f") == null) Record["withoutReachSpellstrike"] = trials.RemoveAll(trial => trial.Reach);
            var rows = new JObject();
            Record["trials"] = rows;
            WatchRepairs(actor);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.5);
            foreach (CastTrial trial in trials)
            {
                var row = new JObject();
                rows[trial.Name] = row;
                foreach (object wait in SetMagus(actor, part, trial.Combat)) yield return wait;
                UnitEntityData target = Dummy(actor, to);
                if (!trial.Hits && !trial.OrdinaryTarget) target.Stats.AC.AddModifier(100, (Kingmaker.Blueprints.GameLogicComponent)null, ModifierDescriptor.UntypedStackable);
                yield return GameSeconds(0.4);
                // A misfire holds back its own pistol until the next attack order, so every trial has a pistol of its own.
                pistol = new ItemEntityWeapon(Firearm("Pistol"));
                ItemEntityWeapon weapon = trial.Crossbow ? crossbow : pistol;
                if (!ReferenceEquals(actor.Body.PrimaryHand.MaybeItem, weapon))
                {
                    if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                    actor.Body.PrimaryHand.InsertItem(weapon);
                    yield return GameSeconds(1.0);
                }
                SetState(pistol, EmptyNormal());
                if (trial.Loose) ammo.Exactly(trial.Paper, trial.Paper, 0); else ammo.Exactly(0, 0, trial.Loaded ? trial.Paper + 1 : trial.Paper);
                if (trial.Loaded) row["preload"] = ProductReload(actor, ammo.Powder, ammo.Ball);
                actor.AutoUseAbility = trial.Auto ? new AbilityData(reload) : null;
                ActivatableAbility paperMode = Activatable(actor, (BlueprintActivatableAbility)Member(ProductStatic(Bootstrap, "PaperCartridgeMode"), "Ability"));
                row["leftBehind"] = new JObject { ["pendingSpell"] = PendingSpell(part), ["paperMode"] = paperMode.IsOn };
                part.SetEldritchArcherSpell(null);
                paperMode.IsOn = !trial.Loose;
                Feature reach = trial.Reach ? AddFeat(actor, "12ebb355c7e34596badbf3cf5b88c30f") : null;
                SpellSlot slot = Prepare(book, trial.Spell, trial.Level);
                Func<int> slots = () => book.GetMemorizedSpells(trial.Level).Count(s => s.Available);
                Func<int> paper = () => Game.Instance.Player.Inventory.Count(ammo.Paper) + Game.Instance.Player.Inventory.Count(ammo.Ball);
                int slotsBefore = slots(), paperBefore = paper();
                long reloadsBefore = Reload("Reloads"), resumedBefore = Reload("Resumed"), refusedBefore = Reload("RefusedCasts");
                row["before"] = new JObject { ["weapon"] = FullState(weapon), ["slots"] = slotsBefore, ["paper"] = paperBefore,
                    ["targetHp"] = target.HPLeft, ["spellstrike"] = (bool)part.Spellstrike.Active,
                    ["spellCombat"] = (bool)part.SpellCombat.Active, ["fullAttack"] = FullSpellAttack(actor), ["canTarget"] = slot.Spell.CanTarget(new TargetWrapper(target)),
                    ["suitable"] = part.IsSuitableForEldritchArcherSpellStrike(slot.Spell) };
                actor.CombatState.Cooldown.StandardAction = actor.CombatState.Cooldown.MoveAction = actor.CombatState.Cooldown.SwiftAction = 0f;
                repairWatch.Clear();
                QueueNatural(trial.Natural);
                double start = Now(), quiet = start;
                var command = new UnitUseAbility(slot.Spell, new TargetWrapper(target));
                if (trial.AttackFirst)
                {
                    if (!trial.MoveBetween) Game.Instance.IsPaused = true;
                    UnitCommand opening = UnitAttack.CreateAttackCommand(actor, target);
                    row["openingOrder"] = opening == null ? "refused" : opening.GetType().Name;
                    if (opening != null) actor.Commands.Run(opening);
                    if (trial.MoveBetween)
                    {
                        yield return Until("the opening reload", () => reloading(actor, command) || Now() - start > 20, 60);
                        row["openingReloadRunning"] = reloading(actor, command);
                        Judge((bool)row["openingReloadRunning"], trial.Name + ": the opening reload was never observed");
                        Game.Instance.IsPaused = true;
                        actor.Commands.Run(new UnitMoveTo(actor.Position + new Vector3(1.5f, 0f, 0f), 0.1f));
                    }
                }
                if (trial.SwiftFirst)
                {
                    Ability swift = SwiftSelfAbility(actor);
                    row["swift"] = swift?.Blueprint.name ?? "none";
                    if (swift != null)
                    {
                        var opening = new UnitUseAbility(swift.Data, new TargetWrapper(actor));
                        actor.Commands.Run(opening);
                        yield return Until("the swift action to start", () => actor.Commands.HasUniterrapitble() || opening.IsFinished || Now() - start > 12, 40);
                        row["swiftStillPlaying"] = actor.Commands.HasUniterrapitble();
                    }
                }
                if (trial.Ai)
                {
                    actor.JoinCombat();
                    target.JoinCombat();
                    if (!actor.Memory.Contains(target)) actor.Memory.Add(target);
                    actor.IsBrainActive = true;
                    actor.CombatState.AIData.NextCommandTime = 0f;
                }
                if (trial.JustDrawn) actor.CombatState.Cooldown.MoveAction = 3f;
                actor.Commands.Run(command);
                row["heldInQueue"] = actor.Commands.Queue.Contains(command);
                if (trial.AttackFirst) Game.Instance.IsPaused = false;
                if (trial.Ai)
                {
                    row["inCombat"] = actor.IsInCombat;
                    yield return Until("the cast with the AI on", () => repairWatch.Casts.Count != 0 || Now() - start > 8, 40);
                    actor.IsBrainActive = false;
                    Judge((bool)row["inCombat"], trial.Name + ": never in combat, so the AI never ran");
                }
                if (trial.Interfere != null)
                {
                    bool reached = false;
                    yield return Until("the reload or the end of the order", () => (reached = trial.When(actor, command)) || Now() - start > 20, 60);
                    row["interfered"] = reached;
                    if (reached) trial.Interfere(actor, target);
                }
                yield return Until(trial.Name + " to settle", () => ActorSettled(actor, ref quiet) || Now() - start > 25, 90);
                CancelNatural();
                row["startedAt"] = Math.Round(start, 2);
                row["settledAt"] = Math.Round(Now(), 2);
                row["attacks"] = repairWatch.Attacks;
                row["casts"] = repairWatch.Casts;
                row["rolls"] = repairWatch.Rolls;
                row["damage"] = repairWatch.Damage;
                row["commandEnds"] = repairWatch.Ends;
                JToken firstHit = repairWatch.Damage.FirstOrDefault();
                row["firstDamageAfter"] = firstHit == null ? null : (JToken)Math.Round((double)firstHit["seconds"] - start, 2);
                row["attackCommandEndedAfter"] = repairWatch.Ends.Where(e => ((string)e["command"]).StartsWith("UnitAttack"))
                    .Select(e => (JToken)Math.Round((double)e["seconds"] - start, 2)).LastOrDefault();
                int slotsSpent = slotsBefore - slots(), paperSpent = paperBefore - paper();
                row["slotsSpent"] = slotsSpent;
                row["paperSpent"] = paperSpent;
                row["after"] = FullState(weapon);
                row["reloads"] = Reload("Reloads") - reloadsBefore;
                row["resumed"] = Reload("Resumed") - resumedBefore;
                row["refused"] = Reload("RefusedCasts") - refusedBefore;
                row["reloadCasts"] = CastsOf(repairWatch.Casts, reload.Blueprint);
                row["spellCombatAfter"] = (bool)part.SpellCombat.Active;
                row["spellstrikeAfter"] = (bool)part.Spellstrike.Active;
                row["pendingSpell"] = PendingSpell(part);
                int weaponHits = repairWatch.Damage.Count(d => (string)d["kind"] == "weapon");
                int spellEvents = repairWatch.Damage.Count(d => ((string)d["kind"]).StartsWith("spell:"));
                row["weaponDamageEvents"] = weaponHits;
                row["spellDamageEvents"] = spellEvents;
                string label = trial.Name + ": ";
                int shotCount = repairWatch.Attacks.Count, hits = repairWatch.Attacks.Count(x => (bool)x["hit"]);
                // Every shot of the attack, the spell-carrying one first, must have used one real round.
                int rounds = trial.Crossbow ? shotCount : paperSpent + (trial.Loaded ? 1 : 0) - (int)row["after"]["loadedRounds"];
                row["roundsFired"] = rounds;
                bool casts = trial.Fires || trial.Touch;
                Judge((bool)row["before"]["spellstrike"] && (bool)row["spellstrikeAfter"], label + "Spellstrike was not on throughout");
                Judge((bool)row["before"]["spellCombat"] == trial.Combat && (bool)row["spellCombatAfter"] == trial.Combat,
                    label + "Spell Combat was not " + (trial.Combat ? "on" : "off") + " throughout");
                Judge((int)row["reloads"] == (trial.Reloads ? 1 : 0), label + "the cast ordered " + row["reloads"] + " reloads");
                Judge(slotsSpent == (casts ? 1 : 0), label + slotsSpent + " slots spent");
                Judge(weaponHits == hits, label + weaponHits + " weapon damage events for " + hits + " hits");
                Judge((string)row["pendingSpell"] == "none", label + "a pending spell remains");
                if (trial.Fires)
                {
                    Judge(shotCount >= 1 && rounds == shotCount, label + shotCount + " shots used " + rounds + " rounds");
                    Judge(WholeAttack(shotCount, (int)row["before"]["fullAttack"], trial.Combat, (string)row["after"]["condition"] == "Broken", trial.Loose),
                        label + shotCount + " shots, the full attack being " + row["before"]["fullAttack"]);
                    // One reload finishes before the spell when the gun was empty, whoever ordered it.
                    int reloadCasts = (int)row["reloadCasts"], emptyGun = trial.Loaded || trial.Crossbow ? 0 : 1;
                    Judge(reloadCasts == emptyGun, label + reloadCasts + " reload actions were completed");
                    if (shotCount >= 1) Judge((bool)repairWatch.Attacks[0]["hit"] == trial.Hits, label + "the first shot was " + repairWatch.Attacks[0]["result"]);
                    Judge(repairWatch.Attacks.All(x => (string)x["target"] == target.UniqueId), label + "wrong target");
                    JToken first = repairWatch.Damage.FirstOrDefault(d => (string)d["kind"] == "weapon");
                    if (!trial.Touch) Judge(trial.Hits ? spellEvents >= 1 && repairWatch.Damage.Where(d => ((string)d["kind"]).StartsWith("spell:"))
                        .All(d => first != null && (int)d["roll"] == (int)first["roll"]) : spellEvents == 0, label + spellEvents + " spell damage events, or not on the first shot's roll");
                    else Judge(spellEvents <= 1, label + spellEvents + " spell damage events");
                    Judge(repairWatch.Casts.Count >= 1, label + "the spell was not delivered");
                    Judge((string)row["after"]["condition"] == "Broken" == trial.Misfires || trial.Crossbow || shotCount > 1, label + "condition " + row["after"]["condition"]);
                }
                else
                {
                    Judge(shotCount == 0, label + shotCount + " weapon attacks");
                    Judge(paperSpent == 0 || trial.Interfere != null && paperSpent == 1, label + paperSpent + " cartridges spent");
                    Judge(trial.Touch ? spellEvents <= 1 : spellEvents == 0, label + spellEvents + " spell damage events");
                }
                if (reach != null) actor.Descriptor.RemoveFact(reach);
                if (trial.Interfere != null) Judge((bool)row["interfered"], label + "the reload was never observed, so nothing was interrupted");
                Unqueue(target);
                RemoveWitness(target);
                yield return GameSeconds(6.2);
            }
            if (reachOnly) { Game.Instance.IsPaused = true; yield break; }
            // The null-ammunition hover: the tooltip of an empty exact firearm.
            SetState(pistol, EmptyNormal());
            try
            {
                object service = ProductStatic("KingmakerGunslinger.Firearms.FirearmRuntimeState", "Service");
                var held = new object[] { pistol, null, null };
                if (!(bool)service.GetType().GetMethod("TryGetExisting", Any).Invoke(service, held)) throw new InvalidOperationException("no state");
                Record["emptyTooltip"] = (string)Product("KingmakerGunslinger.Firearms.FirearmQualitiesTooltipPatch").GetMethod("Describe", Any)
                    .Invoke(null, new[] { (object)pistol, held[1] });
            }
            catch (Exception exception)
            {
                Record["emptyTooltip"] = (exception.InnerException ?? exception).GetType().Name;
                Judge(false, "the empty firearm's tooltip data threw " + exception.GetType().Name);
            }
            pistol = Equip(actor, Firearm("Pistol"));
            part.SetEldritchArcherSpell(null);
            Activatable(actor, (BlueprintActivatableAbility)Member(ProductStatic(Bootstrap, "PaperCartridgeMode"), "Ability")).IsOn = true;
            foreach (object wait in SpellstrikeTurn(actor, part, pistol, to, snowball, ammo, reload)) yield return wait;
            Game.Instance.IsPaused = true;
        }

        private static string PendingSpell(UnitPartMagus part)
        {
            foreach (FieldInfo field in typeof(UnitPartMagus).GetFields(Any).Where(f => f.FieldType == typeof(AbilityData)))
                if (field.GetValue(part) != null) return field.Name + "=" + ((AbilityData)field.GetValue(part)).Blueprint.name;
            foreach (PropertyInfo property in typeof(UnitPartMagus).GetProperties(Any).Where(p => p.PropertyType == typeof(AbilityData)))
                if (property.GetValue(part, null) != null) return property.Name;
            return "none";
        }

        /// <summary>One empty-pistol cast on the archer's own native turn.</summary>
        private IEnumerable<object> SpellstrikeTurn(UnitEntityData actor, UnitPartMagus part, ItemEntityWeapon pistol, Vector3 to,
            BlueprintAbility spell, AmmunitionScope ammo, Ability reload)
        {
            var row = new JObject();
            Record["turnBased"] = row;
            foreach (object wait in SetMagus(actor, part, true)) yield return wait;
            Game game = Game.Instance;
            CombatController controller = game.TurnBasedCombatController;
            var turnMode = SettingsRoot.Instance.EnableTurnBasedMode;
            bool previous = turnMode.CurrentValue;
            var anchors = game.Player.Party.ToArray();
            UnitEntityData target = Dummy(actor, to);
            var others = game.State.Units.Where(u => u?.View != null && u != actor && u != target && !anchors.Contains(u) &&
                u.Descriptor.State.IsIgnoredByCombat.Count == 0).ToArray();
            foreach (UnitEntityData unit in others) unit.Descriptor.State.IsIgnoredByCombat.Retain();
            var brains = anchors.ToDictionary(u => u, u => u.IsBrainActive);
            repairReleases.Add(() =>
            {
                foreach (UnitEntityData unit in others) unit.Descriptor.State.IsIgnoredByCombat.Release();
                foreach (var pair in brains) { pair.Key.IsBrainActive = pair.Value; if (pair.Key.IsInCombat) pair.Key.CombatState.LeaveCombat(); }
                if (actor.IsInCombat) actor.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
                turnMode.CurrentValue = previous;
                controller.Activate();
            });
            foreach (UnitEntityData unit in anchors) unit.IsBrainActive = false;
            if (!ReferenceEquals(actor.Body.PrimaryHand.MaybeItem, pistol))
            {
                if (actor.Body.PrimaryHand.HasItem) actor.Body.PrimaryHand.RemoveItem(false);
                actor.Body.PrimaryHand.InsertItem(pistol);
            }
            actor.JoinCombat();
            target.JoinCombat();
            game.Player.MainCharacter.Value.JoinCombat();
            if (!target.Memory.Contains(actor)) target.Memory.Add(actor);
            if (!actor.Memory.Contains(target)) actor.Memory.Add(target);
            game.Player.UpdateIsInCombat();
            turnMode.CurrentValue = true;
            controller.Activate();
            SpellSlot slot = null;
            int phase = 0;
            TurnController passed = null, mine = null;
            Func<bool> myTurn = () =>
            {
                TurnController turn = controller.CurrentTurn;
                if (turn?.Unit == null || controller.WaitingForUI.Value || ReferenceEquals(turn, passed) || !turn.Unit.Commands.Empty ||
                    turn.Unit.Commands.Queue.Count != 0 || turn.Status != TurnController.TurnStatus.Preparing && turn.Status != TurnController.TurnStatus.Acting) return false;
                if (ReferenceEquals(turn.Unit, actor) && phase > 0) { mine = turn; return true; }
                if (ReferenceEquals(turn.Unit, actor)) phase++;
                passed = turn;
                turn.ForceToEnd(true);
                return false;
            };
            // The first turn only settles equipment and combat entry.
            yield return Until("the archer's own turn", myTurn, 120);
            if (mine == null) yield break;
            SetState(pistol, EmptyNormal());
            ammo.Exactly(0, 0, 5);
            actor.AutoUseAbility = new AbilityData(reload);
            slot = Prepare(part.Spellbook, spell, 1);
            int slotsBefore = part.Spellbook.GetMemorizedSpells(1).Count(s => s.Available);
            repairWatch.Clear();
            QueueNatural(19);
            row["spellstrike"] = (bool)part.Spellstrike.Active;
            row["spellCombat"] = (bool)part.SpellCombat.Active;
            row["fullAttack"] = FullSpellAttack(actor);
            long reloadsBefore = Reload("Reloads");
            repairWatch.SameTurn = () => ReferenceEquals(controller.CurrentTurn, mine);
            row["standardBefore"] = actor.HasStandardAction();
            double start = Clock(true), quiet = start;
            actor.Commands.Run(new UnitUseAbility(slot.Spell, new TargetWrapper(target)));
            yield return Until("the turn-based cast to settle", () => ActorSettled(actor, ref quiet, true) || Clock(true) - start > 40, 90);
            CancelNatural();
            repairWatch.SameTurn = null;
            // The turn ends by itself once every action is spent, so each shot and cast records whether it fell inside it.
            row["turnStillOpenAfterwards"] = ReferenceEquals(controller.CurrentTurn, mine);
            row["spellCombatAfter"] = (bool)part.SpellCombat.Active;
            row["reloads"] = Reload("Reloads") - reloadsBefore;
            row["reloadCasts"] = CastsOf(repairWatch.Casts, reload.Blueprint);
            row["pendingSpell"] = PendingSpell(part);
            row["standardAfter"] = actor.HasStandardAction();
            row["moveAfter"] = actor.HasMoveAction();
            row["attacks"] = repairWatch.Attacks;
            row["casts"] = repairWatch.Casts;
            row["damage"] = repairWatch.Damage;
            row["commandEnds"] = repairWatch.Ends;
            row["slotsSpent"] = slotsBefore - part.Spellbook.GetMemorizedSpells(1).Count(s => s.Available);
            row["paperSpent"] = 5 - game.Player.Inventory.Count(ammo.Paper);
            row["after"] = FullState(pistol);
            int shots = repairWatch.Attacks.Count, rounds = (int)row["paperSpent"] - (int)row["after"]["loadedRounds"];
            row["roundsFired"] = rounds;
            JToken[] spells = repairWatch.Damage.Where(d => ((string)d["kind"]).StartsWith("spell:")).ToArray();
            JToken firstShot = repairWatch.Damage.FirstOrDefault(d => (string)d["kind"] == "weapon");
            Judge((bool)row["spellstrike"] && (bool)row["spellCombat"] && (bool)row["spellCombatAfter"], "turn-based: both Magus toggles were not on throughout");
            Judge((int)row["slotsSpent"] == 1, "turn-based: " + row["slotsSpent"] + " slots spent");
            Judge((int)row["reloads"] == 1 && (int)row["reloadCasts"] == 1, "turn-based: the cast ordered " + row["reloads"] + " reloads and " + row["reloadCasts"] + " completed");
            Judge(shots >= 1 && (bool)repairWatch.Attacks[0]["hit"], "turn-based: the first shot did not hit");
            Judge(WholeAttack(shots, (int)row["fullAttack"], true, (string)row["after"]["condition"] == "Broken", false),
                "turn-based: " + shots + " shots, the full attack being " + row["fullAttack"]);
            Judge(shots == rounds, "turn-based: " + shots + " shots used " + rounds + " rounds");
            Judge(spells.Length == 1 && firstShot != null && (int)spells[0]["roll"] == (int)firstShot["roll"], "turn-based: " + spells.Length + " spell damage events, or not on the first shot's roll");
            Judge((string)row["pendingSpell"] == "none", "turn-based: a pending spell remains");
            Judge(repairWatch.Attacks.Concat(repairWatch.Casts).All(e => (bool)e["sameTurn"]), "turn-based: a cast or a shot fell outside the archer's turn");
        }

        // ---- repairs 2 and 5 ----

        private static JObject Modifiers(UnitEntityData unit, ItemEntityWeapon weapon)
        {
            var attack = Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(unit, weapon, 0));
            var stats = Rulebook.Trigger(new RuleCalculateWeaponStats(unit, weapon));
            return new JObject { ["attack"] = attack.Result, ["damage"] = stats.DamageDescription.Sum(d => d.Bonus),
                ["dice"] = string.Join("+", stats.DamageDescription.Select(d => d.Dice.ToString()).ToArray()),
                ["trainingRank"] = unit.Get<UnitPartWeaponTraining>()?.GetWeaponRank(weapon) ?? 0,
                ["edge"] = stats.CriticalEdge, ["damageStat"] = stats.DamageBonusStat?.ToString() };
        }

        private JObject ModifiersOf(UnitEntityData unit, BlueprintItemWeapon[] weapons)
        {
            var row = new JObject();
            foreach (BlueprintItemWeapon blueprint in weapons)
            {
                ItemEntityWeapon weapon = Equip(unit, blueprint);
                row[blueprint.name] = Modifiers(unit, weapon);
                unit.Body.PrimaryHand.RemoveItem(false);
            }
            return row;
        }

        private static bool Same(JObject a, JObject b, string weapon) => JToken.DeepEquals(a[weapon], b[weapon]);

        private IEnumerator<object> ReporterModifiers()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData unit = SpawnFriendly("Modifiers", Near(3f, 0f));
            unit.IsBrainActive = false;
            unit.Stats.Strength.BaseValue = 14;
            unit.Stats.Dexterity.BaseValue = 18;
            Level(unit, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("48ac8db94d5de7645906c7d0ad3bcfbd"), null, 10);
            unit.Descriptor.AddFact((BlueprintFeature)ProductStatic(Bootstrap, "FirearmProficiency"));
            foreach (WeaponCategory category in new[] { (WeaponCategory)4934983, (WeaponCategory)4934984, (WeaponCategory)4934985, (WeaponCategory)4934986 })
                unit.Descriptor.Proficiencies.Add(category);
            BlueprintItemWeapon pistol = Firearm("Pistol"), musket = Firearm("Musket"), blunderbuss = Firearm("Blunderbuss");
            BlueprintItemWeapon light = PlainWeapon(WeaponCategory.LightCrossbow), heavy = PlainWeapon(WeaponCategory.HeavyCrossbow);
            var guns = new[] { pistol, musket, blunderbuss };
            var ranged = new[] { pistol, musket, blunderbuss, light, heavy };
            var training = new JObject();
            Record["crossbowTraining"] = training;
            Record["donors"] = new JObject { ["pistol"] = pistol.Category + "/" + pistol.Type.FighterGroup, ["musket"] = musket.Category + "/" + musket.Type.FighterGroup,
                ["light"] = light.Type.FighterGroup.ToString(), ["heavy"] = heavy.Type.FighterGroup.ToString() };
            JObject plain = ModifiersOf(unit, ranged);
            training["none"] = plain;
            var gloves = new ItemEntityUsable[0];
            var glove = Kingmaker.Items.ItemsEntityFactory.CreateEntity(ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipmentGloves>("c8f949c03b92f714b83edd610f3e9348"));
            glove.Identify();
            unit.Body.Gloves.InsertItem(glove);
            training["gloves"] = ModifiersOf(unit, ranged);
            Feature crossbows = AddFeat(unit, "9cdfc2a236ee6d349ad6d8a2170477d5");
            // Put on again: these gloves raise only the training their wearer already has.
            unit.Body.Gloves.RemoveItem(false);
            unit.Body.Gloves.InsertItem(glove);
            JObject both = ModifiersOf(unit, ranged);
            training["training+gloves"] = both;
            unit.Body.Gloves.RemoveItem(false);
            JObject trained = ModifiersOf(unit, ranged);
            training["training"] = trained;
            foreach (BlueprintItemWeapon gun in guns)
                Judge(Same(plain, trained, gun.name) && Same(plain, both, gun.name), gun.name + " still reads Crossbow Training");
            foreach (BlueprintItemWeapon bow in new[] { light, heavy })
                Judge((int)trained[bow.name]["attack"] == (int)plain[bow.name]["attack"] + 1 && (int)both[bow.name]["attack"] > (int)trained[bow.name]["attack"],
                    bow.name + " lost its own Crossbow Training");
            foreach (BlueprintItemWeapon bow in new[] { light, heavy })
                Judge((int)trained[bow.name]["trainingRank"] == 1, bow.name + ": weapon training rank " + trained[bow.name]["trainingRank"]);
            unit.Descriptor.RemoveFact(crossbows);

            var focusBlueprint = ResourcesLibrary.TryGetBlueprint<BlueprintParametrizedFeature>("1e1f627d26ad36f43bbd26cc2bf8ac7e");
            var focus = new JObject();
            Record["weaponFocus"] = focus;
            Func<FeatureParam, BlueprintItemWeapon[], JObject> with = (param, weapons) =>
            {
                Feature feature = unit.Descriptor.Progression.Features.AddFeature(focusBlueprint, null);
                feature.Param = param;
                feature.Deactivate();
                feature.Activate();
                try { return ModifiersOf(unit, weapons); }
                finally { unit.Descriptor.RemoveFact(feature); }
            };
            foreach (WeaponCategory category in new[] { WeaponCategory.LightCrossbow, WeaponCategory.HeavyCrossbow })
            {
                JObject row = with(new FeatureParam(category), ranged);
                focus[category.ToString()] = row;
                foreach (BlueprintItemWeapon gun in guns) Judge(Same(plain, row, gun.name), gun.name + " takes Weapon Focus (" + category + ")");
                string own = category == WeaponCategory.LightCrossbow ? light.name : heavy.name;
                Judge((int)row[own]["attack"] == (int)plain[own]["attack"] + 1, own + " lost its own Weapon Focus");
            }
            JObject pistolFocus = with(PistolFocusParam(), ranged);
            focus["pistol"] = pistolFocus;
            Judge((int)pistolFocus[pistol.name]["attack"] == (int)plain[pistol.name]["attack"] + 1, "Weapon Focus (pistol) is not exactly +1");
            foreach (BlueprintItemWeapon other in new[] { musket, blunderbuss, light, heavy })
                Judge(Same(plain, pistolFocus, other.name), "Weapon Focus (pistol) reaches " + other.name);

            // Call of the Wild's own category rules, each from the same Weapon Focus (Light Crossbow) state.
            Assembly cotw = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "CallOfTheWild");
            if (cotw != null)
            {
                Type isolation = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.Compatibility.CotwFirearmCategoryIsolation", false);
                var wild = new JObject { ["status"] = isolation == null ? "none" : (string)isolation.GetProperty("Status", Any).GetValue(null, null) };
                Record["callOfTheWild"] = wild;
                var chaplain = (BlueprintFeature)cotw.GetType("CallOfTheWild.Warpriest").GetField("arsenal_chaplain_weapon_training", Any).GetValue(null);
                BlueprintFeature focused = ResourcesLibrary.GetBlueprints<BlueprintFeature>()
                    .Single(f => f.name == "LightCrossbowFocusedWeaponAdvancedWeaponTrainingFeatureSelection");
                foreach (BlueprintFeature rule in new[] { chaplain, focused })
                {
                    Feature fact = AddFeat(unit, rule.AssetGuid);
                    JObject row = with(new FeatureParam(WeaponCategory.LightCrossbow), ranged);
                    unit.Descriptor.RemoveFact(fact);
                    wild[rule.name] = row;
                    JObject focusOnly = (JObject)focus[WeaponCategory.LightCrossbow.ToString()];
                    foreach (BlueprintItemWeapon gun in guns) Judge(Same(plain, row, gun.name), gun.name + " takes " + rule.name);
                    Judge(!Same(focusOnly, row, light.name), light.name + " lost " + rule.name);
                }
            }

            // Weapon Focus Plus: one +1 in both directions inside a pairing, none outside it.
            bool plus = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "WeaponFocusPlus") && Id("groups") == "on";
            Record["weaponFocusPlus"] = plus;
            Type integration = ProductProbes.Entry().Assembly.GetType("KingmakerGunslinger.Compatibility.WeaponFocusPlusCompatibility", false);
            Record["weaponFocusPlusStatus"] = integration == null ? "none" : (string)integration.GetProperty("Status", Any).GetValue(null, null);
            var pairs = new[]
            {
                new[] { (WeaponCategory)4934983, WeaponCategory.Longspear }, new[] { (WeaponCategory)4934984, WeaponCategory.Kukri },
                new[] { (WeaponCategory)4934985, WeaponCategory.Longsword }, new[] { (WeaponCategory)4934986, WeaponCategory.Greatsword }
            };
            var pairRows = new JObject();
            Record["pairings"] = pairRows;
            foreach (WeaponCategory[] pair in pairs)
            {
                BlueprintItemWeapon own = PlainWeapon(pair[0]), native = PlainWeapon(pair[1]);
                var weapons = new[] { own, native, light };
                JObject none = ModifiersOf(unit, weapons), ownFocus = with(new FeatureParam(pair[0]), weapons), nativeFocus = with(new FeatureParam(pair[1]), weapons),
                    unrelated = with(new FeatureParam(WeaponCategory.Longbow), weapons);
                pairRows[own.name + "+" + native.name] = new JObject { ["none"] = none, ["ownFocus"] = ownFocus, ["nativeFocus"] = nativeFocus, ["longbowFocus"] = unrelated };
                Func<JObject, string, int> gain = (row, name) => (int)row[name]["attack"] - (int)none[name]["attack"];
                int shared = plus ? 1 : 0;
                // A character who took the feat for both weapons before they shared a group.
                Feature other = unit.Descriptor.Progression.Features.AddFeature(focusBlueprint, null);
                other.Param = new FeatureParam(pair[1]);
                other.Deactivate();
                other.Activate();
                JObject twice;
                try { twice = with(new FeatureParam(pair[0]), weapons); }
                finally { unit.Descriptor.RemoveFact(other); }
                pairRows[own.name + "+" + native.name]["bothFocus"] = twice;
                Judge(gain(twice, own.name) == 1 && gain(twice, native.name) == 1, own.name + " and " + native.name + ": two Weapon Focus feats add up");
                Judge(gain(ownFocus, own.name) == 1 && gain(ownFocus, native.name) == shared && gain(nativeFocus, native.name) == 1 &&
                    gain(nativeFocus, own.name) == shared && gain(ownFocus, light.name) == 0 && gain(unrelated, own.name) == 0,
                    own.name + " and " + native.name + ": wrong Weapon Focus sharing");
            }
            var map = AppDomain.CurrentDomain.GetAssemblies().Where(a => a.GetName().Name == "WeaponFocusPlus")
                .Select(a => a.GetType("WeaponFocusPlus.WeaponFocus").GetProperty("WeaponGroupsMap", Any).GetValue(null, null) as Dictionary<string, string>).FirstOrDefault();
            if (map != null) Record["groupMap"] = new JObject(map.Where(p => p.Key.StartsWith("49349")).Select(p => new JProperty(p.Key, p.Value)));

            var finesse = new JObject();
            Record["finesseTraining"] = finesse;
            var selection = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>("b78d146cea711a84598f0acef69462ea");
            foreach (int category in new[] { 4934983, 4934984 })
            {
                BlueprintItemWeapon own = PlainWeapon((WeaponCategory)category);
                BlueprintFeature[] choices = selection.AllFeatures.Where(f => f.ComponentsArray.Any(c => c.GetType().GetFields(Any)
                    .Any(x => x.FieldType == typeof(WeaponCategory) && Convert.ToInt32(x.GetValue(c)) == category))).ToArray();
                var row = new JObject { ["choices"] = new JArray(choices.Select(c => c.Name)), ["before"] = ModifiersOf(unit, new[] { own })[own.name] };
                finesse[own.name] = row;
                if (choices.Length == 0) continue;
                Feature feature = AddFeat(unit, choices[0].AssetGuid);
                row["after"] = ModifiersOf(unit, new[] { own })[own.name];
                unit.Descriptor.RemoveFact(feature);
                Judge(choices.Length == 1 && (string)row["after"]["damageStat"] == "Dexterity", own.name + ": Finesse Training does not give Dexterity to damage");
            }
            yield return null;
        }

        // ---- repairs 3 and 4 ----

        private IEnumerator<object> ReporterPresentation()
        {
            Game.Instance.IsPaused = true;
            Record["locale"] = Kingmaker.Localization.LocalizationManager.CurrentLocale.ToString();
            var heirlooms = new JArray();
            Record["heirlooms"] = heirlooms;
            BlueprintFeatureSelection[] selections = ResourcesLibrary.GetBlueprints<BlueprintFeatureSelection>().ToArray();
            // Each heirloom's own three-way entry; its three choices belong to that entry and are listed with it.
            var expected = new Dictionary<string, string> { ["Nodachi"] = "5ae9f898e45846d19d3802caf91e06b6", ["Katana"] = "98b8ced28a554577a4ee6eb08fd661db",
                ["ElvenBranchedSpear"] = "25579f95f6e14efb8f40b0d6d7553856" };
            foreach (var pair in expected)
            {
                var feature = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(pair.Value);
                var row = new JObject { ["weapon"] = pair.Key, ["registered"] = feature != null };
                heirlooms.Add(row);
                if (feature == null)
                {
                    Judge(false, "Heirloom Weapon (" + pair.Key + ") is not registered");
                    continue;
                }
                BlueprintFeatureSelection[] owners = selections.Where(s => s.AllFeatures != null && s.AllFeatures.Contains(feature)).ToArray();
                int times = owners.Sum(s => s.AllFeatures.Count(f => ReferenceEquals(f, feature)));
                row["name"] = feature.Name;
                row["icon"] = feature.Icon != null;
                row["offeredBy"] = new JArray(owners.Select(s => s.name));
                row["times"] = times;
                row["choices"] = new JArray(feature.AllFeatures.Select(f => f.name + "|" + f.Name + "|icon=" + (f.Icon != null)));
                if (Id("heirloom") == "offered") Judge(times == 1 && feature.Icon != null && feature.AllFeatures.Length == 3 && feature.AllFeatures.All(f => f.Icon != null),
                    "Heirloom Weapon (" + pair.Key + ") is offered " + times + " times with " + feature.AllFeatures.Length + " choices");
                if (Id("heirloom") == "absent") Judge(times == 0, "Heirloom Weapon (" + pair.Key + ") is offered without its provider");
            }

            if (Id("heirloom") == "offered") Record["translatedProvider"] = TranslatedProvider();

            UnitEntityData unit = Game.Instance.Player.MainCharacter.Value;
            foreach (int category in new[] { 4934984, 4934985 }) unit.Descriptor.Proficiencies.Add((WeaponCategory)category);
            var katana = new ItemEntityWeapon(PlainWeapon((WeaponCategory)4934985));
            var wakizashi = new ItemEntityWeapon(PlainWeapon((WeaponCategory)4934984));
            HandsEquipmentSet set = unit.Body.CurrentHandsEquipmentSet;
            if (set.PrimaryHand.HasItem) set.PrimaryHand.RemoveItem(false);
            if (set.SecondaryHand.HasItem) set.SecondaryHand.RemoveItem(false);
            Record["katanaDonorStyle"] = katana.Blueprint.VisualParameters.AnimStyle.ToString();
            var photos = new JArray();
            Record["photos"] = photos;
            var stances = new JObject();
            Record["stances"] = stances;
            set.PrimaryHand.InsertItem(katana);
            Game.Instance.IsPaused = false;
            foreach (string stage in new[] { "alone", "paired", "off-hand-cleared", "paired-again" })
            {
                if (stage.StartsWith("paired")) set.SecondaryHand.InsertItem(wakizashi);
                if (stage == "off-hand-cleared") set.SecondaryHand.RemoveItem(false);
                yield return GameSeconds(0.5);
                unit.View.HandsEquipment.UpdateAll();
                var row = new JObject();
                stances[stage] = row;
                row["world"] = katana.GetAnimationStyle(false).ToString();
                row["preview"] = katana.GetAnimationStyle(true).ToString();
                row["twoHands"] = katana.HoldInTwoHands;
                row["viewMain"] = unit.View.HandsEquipment.ActiveMainHandWeaponStyle.ToString();
                row["viewOff"] = unit.View.HandsEquipment.ActiveOffHandWeaponStyle.ToString();
                if (stage.StartsWith("paired"))
                    Judge(katana.GetAnimationStyle(false) == WeaponAnimationStyle.SlashingOneHanded && katana.GetAnimationStyle(true) == WeaponAnimationStyle.SlashingOneHanded,
                        stage + ": the Katana still uses a two-handed stance");
                // The game previews a lone weapon in its donor's own style: one-handed natively, two-handed with Call of the Wild.
                else Judge(katana.GetAnimationStyle(false) == WeaponAnimationStyle.SlashingTwoHanded && katana.GetAnimationStyle(true) == katana.Blueprint.VisualParameters.AnimStyle,
                    stage + ": the lone Katana lost its own stance");
                EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
                float opened = Time.realtimeSinceStartup;
                yield return Until("the inventory", () => UnityEngine.Object.FindObjectOfType<Kingmaker.UI.ServiceWindow.Inventory>()?.IsShow == true &&
                    Time.realtimeSinceStartup - opened > 3f, 30);
                foreach (object wait in CaptureGc(photos, Id("product") + "-katana-" + stage)) yield return wait;
                var room = UnityEngine.Object.FindObjectOfType<Kingmaker.UI.ServiceWindow.DollRoom>();
                if (room?.AvatarHands != null)
                {
                    row["dollMain"] = room.AvatarHands.ActiveMainHandWeaponStyle.ToString();
                    row["dollOff"] = room.AvatarHands.ActiveOffHandWeaponStyle.ToString();
                }
                EventBus.RaiseEvent<IServiceWindowUIHandler>(h => h.HandleOpenInventory());
                opened = Time.realtimeSinceStartup;
                yield return Until("the inventory to close", () => Time.realtimeSinceStartup - opened > 1.5f, 10);
            }

            UnitEntityData target = Dummy(unit, unit.Position + unit.OrientationDirection * 1.8f);
            unit.IsBrainActive = false;
            yield return GameSeconds(0.5);
            WatchRepairs(unit);
            unit.CombatState.Cooldown.StandardAction = unit.CombatState.Cooldown.MoveAction = 0f;
            var attack = new UnitAttack(target);
            attack.IgnoreCooldown(null);
            unit.Commands.Run(attack);
            double begin = Now();
            for (int shot = 1; shot <= 3; shot++)
            {
                yield return GameSeconds(0.45);
                foreach (object wait in CaptureGc(photos, Id("product") + "-katana-attack-" + shot)) yield return wait;
            }
            yield return Until("the paired attack", () => attack.IsFinished || Now() - begin > 12, 60);
            Record["pairedAttacks"] = repairWatch.Attacks;
            Judge(repairWatch.Attacks.Any(a => (string)a["weapon"] == katana.Blueprint.name) &&
                repairWatch.Attacks.Any(a => (string)a["weapon"] == wakizashi.Blueprint.name), "both hands did not attack");
            Game.Instance.IsPaused = true;
        }

        /// <summary>
        /// The verified contract asked again while Favored Class's Helpful trait carries a translated name, as in a
        /// translated build of that mod, and then while its structure really differs.
        /// </summary>
        private JObject TranslatedProvider()
        {
            const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var entry = UnityModManagerNet.UnityModManager.modEntries.Single(m => m.Info.Id == "ZFavoredClass");
            var helpful = (BlueprintFeature)entry.Assembly.GetType("ZFavoredClass.Traits").GetField("helpful", any).GetValue(null);
            MethodInfo resolve = Product("KingmakerGunslinger.AidAnotherCompatibility.FavoredClassTraitResolver").GetMethod("Resolve", any);
            var own = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("e4b29a7c8d5f4c1796ab03e1f72d8456");
            Func<string> ask = () =>
            {
                object answer = resolve.Invoke(null, new object[] { entry, own });
                return Member(answer, "Availability") + ":" + Member(answer, "FailedCheck");
            };
            string key = ((Kingmaker.Localization.LocalizedString)typeof(Kingmaker.Blueprints.Facts.BlueprintUnitFact).GetField("m_DisplayName", any).GetValue(helpful)).Key;
            var strings = Kingmaker.Localization.LocalizationManager.CurrentPack.Strings;
            string name = strings[key];
            int ranks = helpful.Ranks;
            var row = new JObject { ["shippedName"] = helpful.Name, ["shipped"] = ask() };
            try { strings[key] = "\u4e50\u4e8e\u52a9\u4eba"; row["translatedName"] = helpful.Name; row["translated"] = ask(); }
            finally { strings[key] = name; }
            try { helpful.Ranks = 2; row["differentStructure"] = ask(); }
            finally { helpful.Ranks = ranks; }
            row["restored"] = ask();
            Judge((string)row["translated"] == (string)row["shipped"], "a translated Favored Class is refused: " + row["translated"]);
            Judge((string)row["differentStructure"] != (string)row["shipped"], "a really different Favored Class is accepted");
            Judge((string)row["restored"] == (string)row["shipped"], "the provider was not restored");
            return row;
        }

        // ---- repair 6 ----

        // The game keeps gloves and rings on during combat, and a refused removal would leave their effects behind.
        private static void TakeOff(ItemSlot slot)
        {
            ItemSlot.IgnoreLock.Retain();
            try { slot.RemoveItem(false); }
            finally { ItemSlot.IgnoreLock.Release(); }
            if (slot.HasItem) throw new InvalidOperationException("the worn item was not taken off");
        }

        private IEnumerator<object> ReporterOrdnance()
        {
            Game.Instance.IsPaused = true;
            var alchemist = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid);
            var archetype = ChemistArchetype();
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var resource = (BlueprintAbilityResource)Member(set, "Resource");
            var toggles = (IDictionary)Member(set, "ConversionToggles");
            var force = (BlueprintFeature)((IDictionary)Member(set, "ConversionFeatures"))["force-bomb"];
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 18;
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, alchemist, archetype, 8);
            chemist.Descriptor.AddFact(force);
            chemist.IsBrainActive = false;
            chemist.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            var focus = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("f864101ab0cdb4b418c7d62d2b24eee5");
            var feats = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>("247a4068296e8be42890143f451b4b45");
            Func<UnitEntityData, bool> eligible = u => focus.MeetsPrerequisites(null, u.Descriptor, null);
            UnitEntityData fighter = SpawnFriendly("Fighter", Near(-4f, 0f));
            Level(fighter, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("48ac8db94d5de7645906c7d0ad3bcfbd"), null, 8);
            fighter.IsBrainActive = false;
            UnitEntityData bomber = SpawnFriendly("Bomber", Near(-4f, 2f));
            Level(bomber, alchemist, null, 8);
            bomber.IsBrainActive = false;
            Record["feat"] = new JObject { ["name"] = focus.Name, ["offered"] = feats.AllFeatures.Count(f => ReferenceEquals(f, focus)),
                ["gunChemist"] = eligible(chemist), ["bombAlchemist"] = eligible(bomber), ["fighter"] = eligible(fighter),
                ["prerequisites"] = new JArray(focus.ComponentsArray.OfType<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteFeature>().Select(p => p.Feature?.name + ":" + p.Group)) };
            Judge(eligible(chemist) && eligible(bomber) && !eligible(fighter), "Ability Focus (Bombs) eligibility is wrong");

            var ammo = new AmmunitionScope();
            repairReleases.Add(ammo.Dispose);
            ammo.Exactly(60, 60, 0);
            ItemEntityWeapon pistol = new ItemEntityWeapon(Firearm("Pistol"));
            chemist.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(pistol);
            chemist.Body.CurrentHandEquipmentSetIndex = 0;
            ActivatableAbility intent = Toggle(chemist), forceToggle = Owned(chemist, (BlueprintActivatableAbility)toggles[3]);
            Game.Instance.IsPaused = false;
            var shots = new JObject();
            Record["shots"] = shots;
            UnitEntityData warmup = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 6f + new Vector3(0f, 0f, 4f));
            yield return GameSeconds(0.3);
            intent.IsOn = false;
            ProductReload(chemist, ammo.Powder, ammo.Ball);
            foreach (object wait in FireHeld(chemist, warmup, shots, "warmup")) yield return wait;
            yield return GameSeconds(6.5);
            WatchRepairs(chemist);
            Func<string, ItemEntity> gear = guid =>
            {
                ItemEntity made = Kingmaker.Items.ItemsEntityFactory.CreateEntity(ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipment>(guid));
                made.Identify();
                return made;
            };
            // name, feat, worn when infused, worn when fired, force, expected DC, dice, separate direct damage
            var cases = new[]
            {
                new { Name = "plain", Feat = false, Item = (string)null, Off = false, Force = true, Dc = 18, Dice = 4, Direct = 0 },
                new { Name = "ability-focus", Feat = true, Item = (string)null, Off = false, Force = true, Dc = 20, Dice = 4, Direct = 0 },
                new { Name = "gloves", Feat = false, Item = "7cd1af0658cea0348b9ee109b8a36f24", Off = false, Force = true, Dc = 20, Dice = 4, Direct = 0 },
                new { Name = "gloves+feat", Feat = true, Item = "7cd1af0658cea0348b9ee109b8a36f24", Off = false, Force = true, Dc = 22, Dice = 4, Direct = 0 },
                new { Name = "gloves-removed-before-firing", Feat = false, Item = "7cd1af0658cea0348b9ee109b8a36f24", Off = true, Force = true, Dc = 20, Dice = 4, Direct = 0 },
                new { Name = "acerbic-ring", Feat = false, Item = "1f34a6b309907a44681c689709976bff", Off = false, Force = false, Dc = 18, Dice = 5, Direct = 0 },
                new { Name = "explosion-ring", Feat = false, Item = "a4aa862b9e7771d4fae3402aa905ae3b", Off = false, Force = false, Dc = 18, Dice = 4, Direct = 12 },
                new { Name = "plain-after", Feat = false, Item = (string)null, Off = false, Force = false, Dc = 18, Dice = 4, Direct = 0 }
            };
            foreach (var test in cases)
            {
                UnitEntityData target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 5f);
                target.Descriptor.Stats.Dexterity.BaseValue = 1;
                yield return GameSeconds(0.3);
                Feature feat = test.Feat ? AddFeat(chemist, focus.AssetGuid) : null;
                ItemEntity item = test.Item == null ? null : gear(test.Item);
                ItemSlot slot = item == null ? null : item is ItemEntity && item.Blueprint is BlueprintItemEquipmentGloves ? (ItemSlot)chemist.Body.Gloves : chemist.Body.Ring1;
                if (item != null) slot.InsertItem(item);
                JObject shot = null;
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    if ((int)FullState(pistol)["loadedRounds"] > 0) SetState(pistol, EmptyNormal());
                    chemist.Descriptor.Resources.Restore(resource);
                    forceToggle.IsOn = test.Force;
                    intent.IsOn = true;
                    int uses = Uses(chemist);
                    if (item != null && !slot.HasItem) slot.InsertItem(item);
                    JObject reload = ProductReload(chemist, ammo.Powder, ammo.Ball);
                    JObject layer = ItemProof(pistol);
                    if (test.Off) TakeOff(slot);
                    repairWatch.Clear();
                    foreach (object wait in FireHeld(chemist, target, shots, test.Name)) yield return wait;
                    shot = (JObject)shots[test.Name];
                    shot["reload"] = reload["status"];
                    shot["usesSpent"] = uses - Uses(chemist);
                    shot["layer"] = layer;
                    shot["saves"] = repairWatch.Saves;
                    shot["packets"] = repairWatch.Damage;
                    if ((int)shot["deliveriesDelta"] == 1) break;
                    yield return GameSeconds(6.5);
                }
                string record = (string)shot["layer"]["record"] ?? "";
                string delivery = (string)shot["lastDelivery"] ?? "";
                int direct = ((JArray)shot["packets"]).Count(p => ((JArray)p["packets"]).Any(x => ((string)x).StartsWith("ForceDamage:0d6") || ((string)x).StartsWith("ForceDamage") && ((string)x).EndsWith("=" + test.Direct)));
                Judge((int)shot["deliveriesDelta"] == 1 && (int)shot["usesSpent"] == 1, test.Name + ": not exactly one delivery for one use");
                Judge(record.Contains("dc=" + test.Dc) || record.Contains("saveDc=" + test.Dc) || record.Contains("DC " + test.Dc), test.Name + ": record " + record);
                // The companions fight as well and may hit this target with something of their own.
                int[] forced = repairWatch.Saves.OfType<JObject>().Where(save => (string)save["who"] == target.UniqueId && (string)save["type"] == "Reflex" &&
                    (string)save["from"] == chemist.UniqueId).Select(save => (int)save["dc"]).ToArray();
                if (test.Force) Judge(forced.Length == 1 && forced[0] == test.Dc, test.Name + ": the target's own save is not one at DC " + test.Dc);
                Judge(delivery.Contains(test.Dice + "d" + (test.Force ? 4 : 6)) || delivery.Contains("dice=" + test.Dice), test.Name + ": delivery " + delivery);
                if (Candidate) Judge(delivery.Contains(";gear=" + test.Direct + ";") || test.Direct > 0 && delivery.Contains(";gear=") && !delivery.Contains(";gear=0;"), test.Name + ": direct gear damage in " + delivery);
                if (item != null && slot.HasItem) TakeOff(slot);
                if (feat != null) chemist.Descriptor.RemoveFact(feat);
                RemoveWitness(target);
                for (int frame = 0; frame < 5; frame++) yield return null;
                yield return GameSeconds(6.5);
            }
            Game.Instance.IsPaused = true;
        }

        // ---- a save written with the repaired state, read in a fresh process ----

        private const string SavedChemist = "Reporter Chemist", SavedWielder = "Reporter Wielder";

        private IEnumerator<object> ReporterSaveSetup()
        {
            Game.Instance.IsPaused = true;
            object set = ProductStatic(GunChemistRuntimeType, "Blueprints");
            var toggles = (IDictionary)Member(set, "ConversionToggles");
            UnitEntityData chemist = PersistentWitness(Near(3f, 0f)), wielder = PersistentWitness(Near(3f, 2f));
            chemist.Descriptor.Stats.Intelligence.BaseValue = 30; // DC 24 and a ten-round infusion, long enough for the check
            chemist.Descriptor.Stats.Dexterity.BaseValue = 18;
            Level(chemist, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(AlchemistClassGuid),
                ChemistArchetype(), 8);
            chemist.Descriptor.AddFact((BlueprintFeature)((IDictionary)Member(set, "ConversionFeatures"))["force-bomb"]);
            chemist.Descriptor.AddFact((BlueprintFeature)Member(set, "ExplodingBullet"));
            AddFeat(chemist, "f864101ab0cdb4b418c7d62d2b24eee5");
            ItemEntity gloves = Kingmaker.Items.ItemsEntityFactory.CreateEntity(ResourcesLibrary.TryGetBlueprint<BlueprintItemEquipment>("7cd1af0658cea0348b9ee109b8a36f24"));
            gloves.Identify();
            chemist.Body.Gloves.InsertItem(gloves);
            foreach (UnitEntityData unit in new[] { chemist, wielder }) WearRing(unit);
            Level(wielder, Blueprint<BlueprintCharacterClass>("class"), null, 1);
            chemist.Descriptor.CustomName = SavedChemist;
            wielder.Descriptor.CustomName = SavedWielder;
            chemist.IsBrainActive = wielder.IsBrainActive = false;
            var ammo = new AmmunitionScope();
            ammo.Exactly(20, 20, 0);
            chemist.Descriptor.Resources.Restore((BlueprintAbilityResource)Member(set, "Resource"));
            ActivatableAbility intent = Toggle(chemist), force = Owned(chemist, (BlueprintActivatableAbility)toggles[3]),
                exploding = Owned(chemist, (BlueprintActivatableAbility)Member(set, "ExplodingBulletToggle"));
            var rows = new JObject();
            Record["infused"] = rows;
            var made = new List<ItemEntityWeapon>();
            Game.Instance.IsPaused = false;
            foreach (UnitEntityData unit in new[] { chemist, wielder }) RingOption(unit, RingDcOption).IsOn = true;
            yield return GameSeconds(0.4);
            Record["ringOptions"] = new JObject { ["creator"] = RingDcOn(chemist), ["wielder"] = RingDcOn(wielder) };
            Judge(RingDcOn(chemist) && RingDcOn(wielder), "the ring's option is not on");
            foreach (string kind in new[] { "force", "exploding", "transferred" })
            {
                // One infused reload a round.
                if (made.Count > 0) yield return GameSeconds(6.5);
                int index = made.Count;
                HandsEquipmentSet hands = chemist.Body.HandsEquipmentSets[index];
                if (hands.PrimaryHand.HasItem) hands.PrimaryHand.RemoveItem(false);
                if (hands.SecondaryHand.HasItem) hands.SecondaryHand.RemoveItem(false);
                chemist.Body.CurrentHandEquipmentSetIndex = index;
                var pistol = new ItemEntityWeapon(Firearm("Pistol"));
                hands.PrimaryHand.InsertItem(pistol);
                SetState(pistol, EmptyNormal());
                force.IsOn = kind != "exploding";
                exploding.IsOn = kind == "exploding";
                intent.IsOn = true;
                ProductReload(chemist, ammo.Powder, ammo.Ball);
                rows[kind] = ItemProof(pistol);
                Judge(((string)rows[kind]["record"] ?? "").Contains("dc=29;") && ((string)rows[kind]["record"]).Contains("bombBonuses=dc+5"),
                    kind + ": record at save " + rows[kind]["record"]);
                made.Add(pistol);
            }
            intent.IsOn = false;
            chemist.Body.HandsEquipmentSets[2].PrimaryHand.RemoveItem(false);
            foreach (HandsEquipmentSet hands in wielder.Body.HandsEquipmentSets.Take(1))
            {
                if (hands.PrimaryHand.HasItem) hands.PrimaryHand.RemoveItem(false);
                if (hands.SecondaryHand.HasItem) hands.SecondaryHand.RemoveItem(false);
                hands.PrimaryHand.InsertItem(made[2]);
            }
            wielder.Body.CurrentHandEquipmentSetIndex = 0;
            chemist.Body.CurrentHandEquipmentSetIndex = 0;

            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            foreach (int category in new[] { 4934984, 4934985 }) main.Descriptor.Proficiencies.Add((WeaponCategory)category);
            for (int index = 0; index < 2; index++)
            {
                HandsEquipmentSet hands = main.Body.HandsEquipmentSets[index];
                if (hands.PrimaryHand.HasItem) hands.PrimaryHand.RemoveItem(false);
                if (hands.SecondaryHand.HasItem) hands.SecondaryHand.RemoveItem(false);
            }
            main.Body.CurrentHandEquipmentSetIndex = 0;
            main.Body.HandsEquipmentSets[0].PrimaryHand.InsertItem(new ItemEntityWeapon(PlainWeapon((WeaponCategory)4934985)));
            main.Body.HandsEquipmentSets[0].SecondaryHand.InsertItem(new ItemEntityWeapon(PlainWeapon((WeaponCategory)4934984)));
            main.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(new ItemEntityWeapon(PlainWeapon(WeaponCategory.Greatsword)));
            Record["savedPair"] = Stance(main);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.2);
        }

        private static JObject Stance(UnitEntityData unit)
        {
            ItemEntityWeapon held = unit.Body.PrimaryHand.MaybeWeapon;
            return new JObject { ["set"] = unit.Body.CurrentHandEquipmentSetIndex, ["main"] = held?.Blueprint.name, ["off"] = unit.Body.SecondaryHand.MaybeWeapon?.Blueprint.name,
                ["world"] = held?.GetAnimationStyle(false).ToString(), ["preview"] = held?.GetAnimationStyle(true).ToString(),
                ["viewMain"] = unit.View.HandsEquipment.ActiveMainHandWeaponStyle.ToString(), ["viewOff"] = unit.View.HandsEquipment.ActiveOffHandWeaponStyle.ToString() };
        }

        /// <summary>Each hold is rolled without and with the exact proficiency, so any other penalty cancels out.</summary>
        private IEnumerator<object> ReporterProficiency()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData unit = Game.Instance.Player.MainCharacter.Value;
            UnitEntityData target = Dummy(unit, unit.Position + unit.OrientationDirection * 1.5f);
            var other = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("cba13eb341a44bb2ae7742b7fe0f0a1f");
            if (other != null && !unit.Descriptor.HasFact(other)) unit.Descriptor.AddFact(other);
            Record["armsArmorPenalty"] = other != null && unit.Descriptor.HasFact(other);
            Record["playerFaction"] = unit.Descriptor.IsPlayerFaction;
            HandsEquipmentSet hands = unit.Body.CurrentHandsEquipmentSet;
            var rows = new JObject();
            Record["proficiency"] = rows;
            var cases = new[]
            {
                new { Name = "katana-two-hands", Category = 4934985, Paired = false, OffHand = false, Delta = 0 },
                new { Name = "katana-one-hand", Category = 4934985, Paired = true, OffHand = false, Delta = 4 },
                new { Name = "wakizashi-main-hand", Category = 4934984, Paired = false, OffHand = false, Delta = 4 },
                new { Name = "wakizashi-off-hand", Category = 4934984, Paired = true, OffHand = true, Delta = 4 },
                new { Name = "nodachi", Category = 4934986, Paired = false, OffHand = false, Delta = 0 },
                new { Name = "elven-branched-spear", Category = 4934983, Paired = false, OffHand = false, Delta = 4 }
            };
            foreach (var test in cases)
            {
                if (hands.PrimaryHand.HasItem) hands.PrimaryHand.RemoveItem(false);
                if (hands.SecondaryHand.HasItem) hands.SecondaryHand.RemoveItem(false);
                var weapon = new ItemEntityWeapon(PlainWeapon((WeaponCategory)test.Category));
                var beside = new ItemEntityWeapon(PlainWeapon(WeaponCategory.Dagger));
                (test.OffHand ? hands.SecondaryHand : hands.PrimaryHand).InsertItem(weapon);
                if (test.Paired) (test.OffHand ? hands.PrimaryHand : hands.SecondaryHand).InsertItem(beside);
                yield return null;
                var category = (WeaponCategory)test.Category;
                bool already = unit.Descriptor.Proficiencies.Contains(category);
                int without = Rulebook.Trigger(new RuleAttackRoll(unit, target, weapon, 0)).AttackBonus;
                unit.Descriptor.Proficiencies.Add(category);
                int with = Rulebook.Trigger(new RuleAttackRoll(unit, target, weapon, 0)).AttackBonus;
                unit.Descriptor.Proficiencies.Remove(category);
                rows[test.Name] = new JObject { ["weapon"] = weapon.Blueprint.name, ["twoHands"] = weapon.HoldInTwoHands, ["exactAlready"] = already,
                    ["without"] = without, ["with"] = with, ["penalty"] = with - without };
                Judge(with - without == test.Delta, test.Name + ": the proficiency penalty is " + (with - without) + ", not " + test.Delta);
            }
            foreach (object wait in HeirloomKatanaOnly(other, rows)) yield return wait;
        }

        /// <summary>
        /// Recorded, not judged: a wizard whose only katana training is the Heirloom Weapon: Katana proficiency choice, with the
        /// katana in two hands. The rules expect 0. Arms and Armor's own component knows only the exact category and Martial
        /// Weapon Proficiency, so the same roll is repeated without that component.
        /// </summary>
        private IEnumerable<object> HeirloomKatanaOnly(BlueprintFeature armsArmor, JObject rows)
        {
            UnitEntityData wizard = SpawnFriendly("HeirloomKatana", Near(3f, 0f));
            wizard.IsBrainActive = false;
            Level(wizard, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>("ba34257984f4c41408ce1dc2004e342e"), null, 1);
            UnitEntityData target = Dummy(wizard, wizard.Position + wizard.OrientationDirection * 1.5f);
            var martial = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("203992ef5b35c864390b4e4a1e200629");
            var heirloom = (BlueprintFeature)Member(ProductStatic("KingmakerGunslinger.HeirloomWeapons.HeirloomWeaponModule", "Katana"), "Proficiency");
            var category = (WeaponCategory)4934985;
            var weapon = new ItemEntityWeapon(PlainWeapon(category));
            HandsEquipmentSet hands = wizard.Body.CurrentHandsEquipmentSet;
            if (hands.PrimaryHand.HasItem) hands.PrimaryHand.RemoveItem(false);
            if (hands.SecondaryHand.HasItem) hands.SecondaryHand.RemoveItem(false);
            hands.PrimaryHand.InsertItem(weapon);
            yield return null;
            Func<int> penalty = () =>
            {
                int without = Rulebook.Trigger(new RuleAttackRoll(wizard, target, weapon, 0)).AttackBonus;
                wizard.Descriptor.Proficiencies.Add(category);
                int with = Rulebook.Trigger(new RuleAttackRoll(wizard, target, weapon, 0)).AttackBonus;
                wizard.Descriptor.Proficiencies.Remove(category);
                return with - without;
            };
            var row = new JObject { ["weapon"] = weapon.Blueprint.name, ["playerFaction"] = wizard.Descriptor.IsPlayerFaction,
                ["martialProficiency"] = wizard.Descriptor.HasFact(martial), ["exactAlready"] = wizard.Descriptor.Proficiencies.Contains(category), ["expected"] = 0 };
            rows["katana-two-hands-heirloom-only"] = row;
            wizard.Descriptor.AddFact(heirloom);
            wizard.Descriptor.Progression.Features.RemoveFact(armsArmor);
            row["twoHands"] = weapon.HoldInTwoHands;
            row["penaltyWithoutArmsArmorComponent"] = penalty();
            wizard.Descriptor.AddFact(armsArmor);
            row["armsArmorPenalty"] = wizard.Descriptor.HasFact(armsArmor);
            row["penalty"] = penalty();
            wizard.Descriptor.RemoveFact(heirloom);
            row["penaltyWithoutHeirloom"] = penalty();
        }

        private IEnumerator<object> ReporterSaveCheck()
        {
            UnitEntityData chemist = NamedUnit(SavedChemist), wielder = NamedUnit(SavedWielder), main = Game.Instance.Player.MainCharacter.Value;
            if (chemist == null || wielder == null) { findings.Add("the saved units were not found"); yield break; }
            Game.Instance.IsPaused = true;
            var rows = new JObject();
            Record["loaded"] = rows;
            rows["force"] = ItemProof(chemist.Body.HandsEquipmentSets[0].PrimaryHand.MaybeWeapon);
            rows["exploding"] = ItemProof(chemist.Body.HandsEquipmentSets[1].PrimaryHand.MaybeItem as ItemEntityWeapon); // an inactive set reports the empty hand as its weapon
            rows["transferred"] = ItemProof(wielder.Body.HandsEquipmentSets[0].PrimaryHand.MaybeWeapon);
            foreach (var row in rows.Properties())
                Judge(((string)row.Value["record"] ?? "").Contains("dc=29;") && ((string)row.Value["record"]).Contains("bombBonuses=dc+5"), row.Name + ": record after load " + row.Value["record"]);
            // The bonuses belong to the round: the creator gives all of them up before firing. The other wielder's own ring stays on.
            Record["ringOptions"] = new JObject { ["creator"] = RingDcOn(chemist), ["wielder"] = RingDcOn(wielder) };
            Judge(RingDcOn(chemist) && RingDcOn(wielder), "the ring's option was not on after loading");
            TakeOff(chemist.Body.Ring1);
            TakeOff(chemist.Body.Gloves);
            chemist.Descriptor.RemoveFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>("f864101ab0cdb4b418c7d62d2b24eee5"));
            chemist.Stats.AdditionalAttackBonus.BaseValue = wielder.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(chemist);
            observer.Shooters.Add(wielder);
            UnitEntityData target = Dummy(chemist, chemist.Position + chemist.OrientationDirection * 6f);
            UnitEntityData beside = Dummy(chemist, target.Position + new Vector3(1f, 0f, 0f));
            // Companions in the room attack the targets, and some of their attacks ask for a Reflex save of their own.
            var silenced = SilenceOthers();
            repairReleases.Add(() => Restore(silenced));
            WatchRepairs(chemist);
            Game.Instance.IsPaused = false;
            yield return GameSeconds(0.4);
            var shots = new JObject();
            Record["shots"] = shots;
            foreach (string kind in new[] { "force", "exploding", "transferred" })
            {
                UnitEntityData shooter = kind == "transferred" ? wielder : chemist;
                int index = kind == "exploding" ? 1 : 0;
                if (shooter.Body.CurrentHandEquipmentSetIndex != index)
                {
                    shooter.Body.CurrentHandEquipmentSetIndex = index;
                    yield return GameSeconds(2.5);
                }
                repairWatch.Clear();
                foreach (object wait in FireHeld(shooter, target, shots, kind)) yield return wait;
                string who = kind == "exploding" ? beside.UniqueId : target.UniqueId;
                // As judged here: what is rolled after this moment belongs to no shot.
                shots[kind]["saves"] = repairWatch.Saves.DeepClone();
                shots[kind]["judged"] = who;
                Judge((int)shots[kind]["deliveriesDelta"] == 1, kind + ": not delivered exactly once after loading");
                int[] saves = repairWatch.Saves.Where(s => (string)s["who"] == who && (string)s["type"] == "Reflex").Select(s => (int)s["dc"]).ToArray();
                Judge(saves.Length == 1 && saves[0] == 29, kind + ": not one save at DC 29 after loading: " + string.Join(",", saves));
                if (kind == "transferred") Judge(((string)shots[kind]["lastDelivery"] ?? "").Contains("creator=" + chemist.UniqueId), "the transferred round lost its creator");
            }
            // The other saves of this room: nobody of the test shoots, the companions may act again.
            repairWatch.Clear();
            Restore(silenced);
            double free = Now();
            yield return Until("a save that a companion asks for", () => repairWatch.Saves.Count > 0 || Now() > free + 20d, 60);
            Record["savesByCompanions"] = repairWatch.Saves.DeepClone();
            Judge(repairWatch.Saves.All(value => (string)value["from"] != chemist.UniqueId && (string)value["from"] != wielder.UniqueId), "a save without a shot names one of the shooters");
            SilenceOthers();

            var stances = new JObject();
            Record["stances"] = stances;
            var photos = new JArray();
            Record["photos"] = photos;
            stances["loaded"] = Stance(main);
            foreach (object wait in CaptureGc(photos, Id("product") + "-katana-loaded")) yield return wait;
            main.Body.CurrentHandEquipmentSetIndex = 1;
            yield return GameSeconds(3);
            stances["other-set"] = Stance(main);
            main.Body.CurrentHandEquipmentSetIndex = 0;
            yield return GameSeconds(3);
            stances["back"] = Stance(main);
            foreach (string stage in new[] { "loaded", "back" })
                Judge((string)stances[stage]["world"] == "SlashingOneHanded" && (string)stances[stage]["preview"] == "SlashingOneHanded" &&
                    (string)stances[stage]["viewMain"] == "SlashingOneHanded", stage + ": the paired Katana is not held in one hand");
            Judge((string)stances["other-set"]["world"] == "SlashingTwoHanded", "the greatsword set lost its own stance");
            main.Body.SecondaryHand.RemoveItem(false);
            yield return GameSeconds(1);
            stances["off-hand-cleared"] = Stance(main);
            Judge((string)stances["off-hand-cleared"]["world"] == "SlashingTwoHanded", "the lone Katana lost its two-handed stance after loading");
            Game.Instance.IsPaused = true;
        }
    }
}
