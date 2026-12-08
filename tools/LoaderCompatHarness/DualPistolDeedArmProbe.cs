using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Armed deeds bound to the chosen pistol (owner round 3, item 4), for Stunning Shot and Death's Shot at Gunslinger 19:
    /// the toggle switched between queuing and delivery, a queued arm cancelled, the chosen pistol replaced by an identical
    /// one while queued and after arming, the wrong hand fired first; and (two launches) a save written while armed and
    /// loaded in a fresh process, then each hand fired.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string ActionBindingType = "KingmakerGunslinger.Actions.DualPistolActionBinding";

        /// <summary>A stable label for an item within one run (the engine's object hash); identity is compared by reference.</summary>
        private static string ItemIdentity(ItemEntityWeapon weapon)
        {
            return weapon == null ? null : weapon.Blueprint.name + "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(weapon).ToString("X8");
        }

        private static object PersistedArmedItem(Buff marker)
        {
            object component = marker == null ? null : marker.Components.FirstOrDefault(c => c != null && c.GetType().Name == "DualPistolArmedFirearm");
            return component == null ? null : component.GetType().GetField("Firearm", Any).GetValue(component);
        }

        private static string PersistedArmedId(Buff marker)
        {
            if (marker == null) return null;
            if (!marker.Components.Any(c => c != null && c.GetType().Name == "DualPistolArmedFirearm")) return "no-component";
            return ItemIdentity(PersistedArmedItem(marker) as ItemEntityWeapon);
        }

        private static bool ArmedAllowsWeapon(Buff marker, ItemEntityWeapon weapon)
        {
            return (bool)Product(ActionBindingType).GetMethod("ArmedAllows", Any).Invoke(null, new object[] { marker, weapon });
        }

        private object Deed(string name) => Member(ProductStatic(Bootstrap, "GunslingerClass"), name);

        private JObject ArmedState(UnitEntityData actor, BlueprintBuff marker, ItemEntityWeapon primary, ItemEntityWeapon secondary)
        {
            Buff buff = OnUnit(actor, marker);
            return new JObject
            {
                ["armed"] = buff != null,
                ["persistedId"] = PersistedArmedId(buff),
                ["primaryId"] = ItemIdentity(primary),
                ["secondaryId"] = ItemIdentity(secondary),
                ["persistedIsPrimary"] = buff != null && ReferenceEquals(PersistedArmedItem(buff), primary),
                ["persistedIsSecondary"] = buff != null && ReferenceEquals(PersistedArmedItem(buff), secondary),
                ["primaryAllowed"] = buff != null && ArmedAllowsWeapon(buff, primary),
                ["secondaryAllowed"] = buff != null && ArmedAllowsWeapon(buff, secondary),
                ["grit"] = GritOf(actor)
            };
        }

        private IEnumerable<object> SingleShot(UnitEntityData actor, UnitEntityData target, JObject shot)
        {
            int before = observer.Shots.Count;
            actor.CombatState.Cooldown.StandardAction = 0f;
            var command = new UnitAttack(target) { IsSingleAttack = true };
            command.IgnoreCooldown(null);
            actor.Commands.Run(command);
            double started = Now();
            yield return Until("armed single shot", () => command.IsFinished || Now() > started + 8, 30);
            yield return GameSeconds(0.4);
            shot["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject { ["hand"] = Hand(actor, s.Key.Weapon), ["result"] = s.Key.Result.ToString() }));
        }

        private IEnumerator<object> DualPistolDeedArm()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["deedArm"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (string deed in new[] { "StunningShot", "DeathsShot" })
                    foreach (string mode in new[] { "toggle-switched-while-queued", "queued-arm-cancelled", "identical-replacement-while-queued", "identical-replacement-after-arm" })
                        foreach (object w in Round2Step(deed + "-" + mode, rows, () => DeedArmCase(deed, mode, from, to, rows))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> DeedArmCase(string deed, string mode, Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows[deed + "-" + mode] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("DeedArmWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 19);
            var arm = (BlueprintAbility)Member(Deed(deed), "Ability");
            var marker = (BlueprintBuff)Member(Deed(deed), "ArmedMarker");
            SetRounds(primary, true);
            SetRounds(secondary, true);
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            actor.Descriptor.Resources.Spend(grit, Math.Max(0, actor.Descriptor.Resources.GetResourceAmount(grit) - 4));
            row["granted"] = actor.Descriptor.Abilities.GetAbility(arm) != null;
            if (actor.Descriptor.Abilities.GetAbility(arm) == null) { ReleaseWitness(actor, target); yield break; }
            SelectionToggle(actor).IsOn = true;
            yield return GameSeconds(0.3);
            row["gritBefore"] = GritOf(actor);
            actor.CombatState.Cooldown.SwiftAction = 0f;
            actor.CombatState.Cooldown.StandardAction = 0f;
            UnitUseAbility arming = Use(actor, arm, actor, row);
            ItemEntityWeapon replacement = null;
            // Same frame as the command is queued, before delivery.
            if (mode == "toggle-switched-while-queued") SelectionToggle(actor).IsOn = false;
            else if (mode == "queued-arm-cancelled") actor.Commands.InterruptAll(true);
            else if (mode == "identical-replacement-while-queued")
            {
                actor.Body.SecondaryHand.RemoveItem();
                replacement = new ItemEntityWeapon(Firearm("Pistol"));
                actor.Body.SecondaryHand.InsertItem(replacement);
                SetRounds(replacement, true);
            }
            double started = Now();
            yield return Until("arm", () => arming.IsFinished || Now() > started + 6, 30);
            yield return GameSeconds(0.3);
            row["armResult"] = Used(arming);
            ItemEntityWeapon offNow = actor.Body.SecondaryHand.MaybeWeapon;
            row["afterArm"] = ArmedState(actor, marker, primary, offNow);
            if (mode == "identical-replacement-after-arm")
            {
                actor.Body.SecondaryHand.RemoveItem();
                replacement = new ItemEntityWeapon(Firearm("Pistol"));
                actor.Body.SecondaryHand.InsertItem(replacement);
                SetRounds(replacement, true);
                offNow = replacement;
                row["afterReplacement"] = ArmedState(actor, marker, primary, offNow);
            }
            if (OnUnit(actor, marker) != null)
            {
                SelectionToggle(actor).IsOn = false;
                Fight(actor, target);
                var main = new JObject();
                row["mainHandShotFirst"] = main;
                foreach (object w in SingleShot(actor, target, main)) yield return w;
                main["after"] = ArmedState(actor, marker, primary, offNow);
                var off = new JObject();
                row["offHandShotSecond"] = off;
                SetRounds(primary, false);
                foreach (object w in SingleShot(actor, target, off)) yield return w;
                off["after"] = ArmedState(actor, marker, primary, offNow);
            }
            if (replacement != null && replacement.Wielder == null) replacement.Dispose();
            ReleaseWitness(actor, target);
        }

        // ---- save while armed, fresh-process load ----

        private IEnumerator<object> DualPistolDeedPersistSetup()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var gunslinger = Blueprint<BlueprintCharacterClass>("class");
            main.Descriptor.Stats.Wisdom.BaseValue = 20;
            int levels = Math.Max(0, 19 - main.Descriptor.Progression.GetClassLevel(gunslinger));
            Level(main, gunslinger, null, levels);
            Record["classLevel"] = main.Descriptor.Progression.GetClassLevel(gunslinger);
            Record["characterLevel"] = main.Descriptor.Progression.CharacterLevel;
            if (main.Body.SecondaryHand.HasItem) main.Body.SecondaryHand.RemoveItem();
            if (main.Body.PrimaryHand.HasItem) main.Body.PrimaryHand.RemoveItem();
            var primary = new ItemEntityWeapon(Firearm("Pistol"));
            var secondary = new ItemEntityWeapon(Firearm("Pistol"));
            main.Body.PrimaryHand.InsertItem(primary);
            main.Body.SecondaryHand.InsertItem(secondary);
            main.View.HandsEquipment.UpdateAll();
            SetRounds(primary, true);
            SetRounds(secondary, true);
            var grit = Blueprint<BlueprintAbilityResource>("grit");
            main.Descriptor.Resources.Restore(grit, 100);
            yield return GameSeconds(0.3);
            var arm = (BlueprintAbility)Member(Deed("StunningShot"), "Ability");
            var marker = (BlueprintBuff)Member(Deed("StunningShot"), "ArmedMarker");
            Record["granted"] = main.Descriptor.Abilities.GetAbility(arm) != null;
            if (main.Descriptor.Abilities.GetAbility(arm) == null) yield break;
            SelectionToggle(main).IsOn = true;
            yield return GameSeconds(0.3);
            main.CombatState.Cooldown.SwiftAction = 0f;
            main.CombatState.Cooldown.StandardAction = 0f;
            UnitUseAbility arming = Use(main, arm, main, Record);
            double started = Now();
            yield return Until("arm before save", () => arming.IsFinished || Now() > started + 6, 30);
            yield return GameSeconds(0.3);
            SelectionToggle(main).IsOn = false;
            Record["armResult"] = Used(arming);
            Record["beforeSave"] = ArmedState(main, marker, primary, secondary);
            Game.Instance.IsPaused = true;
        }

        private IEnumerator<object> DualPistolDeedPersistCheck()
        {
            Game.Instance.IsPaused = true;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var marker = (BlueprintBuff)Member(Deed("StunningShot"), "ArmedMarker");
            var stunned = (BlueprintBuff)Member(Deed("StunningShot"), "Stunned");
            ItemEntityWeapon primary = main.Body.PrimaryHand.MaybeWeapon, secondary = main.Body.SecondaryHand.MaybeWeapon;
            Record["afterLoad"] = ArmedState(main, marker, primary, secondary);
            Record["pistolsAfterLoad"] = Pair(primary, secondary);
            Record["toggleOnAfterLoad"] = SelectionToggle(main) != null && SelectionToggle(main).IsOn;
            if (OnUnit(main, marker) == null) yield break;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            UnitEntityData target = SpawnHostile(main, main.Position + (to - from).normalized * 4f);
            target.IsBrainActive = false;
            target.Descriptor.State.AddCondition(UnitCondition.CantMove);
            target.Descriptor.Stats.HitPoints.AddModifier(5000, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            main.Stats.AdditionalAttackBonus.BaseValue = 100;
            observer.Shooters.Add(main);
            var silenced = SilenceOthers();
            try
            {
                Fight(main, target);
                // The shot waits until the character can act in combat (the earlier run shot at once and made no roll).
                yield return Until("able to act in combat", () => main.CombatState.CanActInCombat, 10);
                yield return GameSeconds(0.5);
                var first = new JObject();
                Record["mainHandShotFirst"] = first;
                first["canActInCombat"] = main.CombatState.CanActInCombat;
                first["pistolsBefore"] = Pair(primary, secondary);
                first["before"] = ArmedState(main, marker, primary, secondary);
                // A native single attack uses the main hand when that pistol can fire. If the main pistol came back from the
                // load without its round, that is recorded and its round is set (labeled) so the main-hand shot is made.
                JToken primaryRounds = first["pistolsBefore"]["primary"] == null ? null : first["pistolsBefore"]["primary"]["loadedRounds"];
                bool setRound = primaryRounds == null || primaryRounds.Type != JTokenType.Integer || (int)primaryRounds == 0;
                first["primaryRoundSetForShot"] = setRound;
                if (setRound) SetRounds(primary, true);
                foreach (object w in SingleShot(main, target, first)) yield return w;
                first["after"] = ArmedState(main, marker, primary, secondary);
                first["targetStunned"] = target.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == stunned);
                var second = new JObject();
                Record["offHandShotSecond"] = second;
                SetRounds(primary, false);
                foreach (object w in SingleShot(main, target, second)) yield return w;
                second["after"] = ArmedState(main, marker, primary, secondary);
                second["targetStunned"] = target.Descriptor.Buffs.RawFacts.Any(b => b.Blueprint == stunned);
            }
            finally
            {
                Restore(silenced);
                observer.Shooters.Remove(main);
            }
        }
    }
}
