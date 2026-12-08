using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// R1-F2, natively: a shared cartridge left unspent by a misfire is used by a later scheduled attack at that attack's own
    /// penalty; a single shot is decided on the grit the unit has now; a later Lightning Reload in a full attack uses grit
    /// regained by an earlier critical hit of the same attack.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolScarce()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["scarce"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (object w in Round2Step("unspentCartridge", rows, () => UnspentCartridgeCase(from, to, rows, false))) yield return w;
                foreach (object w in Round2Step("fourShotControl", rows, () => UnspentCartridgeCase(from, to, rows, true))) yield return w;
                foreach (int grit in new[] { 0, 1 })
                    foreach (object w in Round2Step("singleShotGrit" + grit, rows, () => SingleShotGritCase(from, to, rows, grit, false))) yield return w;
                foreach (object w in Round2Step("singleShotGrit0-offHandLoaded", rows, () => SingleShotGritCase(from, to, rows, 0, true))) yield return w;
                foreach (object w in Round2Step("lightningOnRegainedGrit", rows, () => LightningRegainedCase(from, to, rows))) yield return w;
            }
            finally
            {
                CancelNatural();
                Restore(silenced);
            }
        }

        private JArray ScarceRolls(UnitEntityData actor, int before)
        {
            return new JArray(observer.Shots.Skip(before).Select(s => new JObject
            {
                ["hand"] = Hand(actor, s.Key.Weapon), ["natural"] = (int)s.Key.Roll, ["attackBonus"] = s.Key.AttackBonus,
                ["result"] = s.Key.Result.ToString(), ["completedWithoutMisfire"] = s.Value["completedWithoutMisfire"]
            }));
        }

        private IEnumerable<object> ScarceFullAttack(UnitEntityData actor, UnitEntityData target, JObject row, int? firstNatural)
        {
            Fight(actor, target);
            yield return GameSeconds(0.4);
            int before = observer.Shots.Count;
            if (firstNatural.HasValue) QueueNatural(firstNatural.Value);
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.CombatState.Cooldown.MoveAction = 0f;
            var command = new UnitAttack(target) { ForceFullAttack = true };
            command.IgnoreCooldown(null);
            // Every Interrupt or ForceFinish of this command, with its call path, and each change of its index and result.
            var endings = new JArray();
            var trace = new JArray();
            WatchCommandEndings(command, endings);
            actor.Commands.Run(command);
            double started = Now();
            bool released = false;
            string last = null;
            yield return Until("scarce full attack", () =>
            {
                if (!released && observer.Shots.Count > before) { CancelNatural(); released = true; }
                string now = "index=" + AttackIndexOf(command) + ";result=" + command.Result + ";finished=" + command.IsFinished +
                    ";acted=" + command.IsActed + ";shots=" + (observer.Shots.Count - before);
                if (now != last && trace.Count < 40) { trace.Add("f" + Time.frameCount + " " + now); last = now; }
                return command.IsFinished || Now() > started + 14;
            }, 60);
            WatchCommandEndings(null, null);
            CancelNatural();
            yield return GameSeconds(0.4);
            row["commandResult"] = command.Result.ToString();
            row["commandTrace"] = trace;
            row["commandEndings"] = endings;
            row["plannedAttacks"] = new JArray(command.AllAttacks.Select(a => Hand(actor, a.Weapon)));
            row["attackRolls"] = ScarceRolls(actor, before);
        }

        private static UnitCommand _endingsWatched;
        private static JArray _endings;
        private static HarmonyInstance _endingsHarmony;
        private static readonly FieldInfo UnitAttackIndex = typeof(UnitAttack).GetField("m_AttackIndex", BindingFlags.Instance | BindingFlags.NonPublic);

        private static int AttackIndexOf(UnitCommand command)
        {
            return command is UnitAttack && UnitAttackIndex != null ? (int)UnitAttackIndex.GetValue(command) : -1;
        }

        private static void RecordEnding(UnitCommand command, string kind)
        {
            if (!ReferenceEquals(command, _endingsWatched) || _endings == null || _endings.Count >= 8) return;
            _endings.Add(new JObject
            {
                ["frame"] = Time.frameCount, ["kind"] = kind, ["resultBefore"] = command.Result.ToString(), ["finishedBefore"] = command.IsFinished,
                ["attackIndex"] = AttackIndexOf(command),
                ["callPath"] = new JArray(new System.Diagnostics.StackTrace(2, false).GetFrames().Take(12).Select(f =>
                    f.GetMethod() == null ? "?" : (f.GetMethod().DeclaringType == null ? "" : f.GetMethod().DeclaringType.Name + ".") + f.GetMethod().Name))
            });
        }

        private static void InterruptEndingPrefix(UnitCommand __instance) { RecordEnding(__instance, "Interrupt"); }

        private static void ForceFinishEndingPrefix(UnitCommand __instance, UnitCommand.ResultType result) { RecordEnding(__instance, "ForceFinish:" + result); }

        /// <summary>Observation only: records how the watched command is ended (harness Harmony prefixes that change nothing).</summary>
        private static void WatchCommandEndings(UnitCommand command, JArray endings)
        {
            if (_endingsHarmony == null)
            {
                _endingsHarmony = HarmonyInstance.Create("kmg.loadercompat.scarce.endings");
                _endingsHarmony.Patch(typeof(UnitCommand).GetMethod("Interrupt", BindingFlags.Instance | BindingFlags.Public),
                    new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod(nameof(InterruptEndingPrefix), BindingFlags.Static | BindingFlags.NonPublic)), null, null);
                _endingsHarmony.Patch(typeof(UnitCommand).GetMethod("ForceFinish", BindingFlags.Instance | BindingFlags.NonPublic),
                    new HarmonyMethod(typeof(DeedLifecycleProbe).GetMethod(nameof(ForceFinishEndingPrefix), BindingFlags.Static | BindingFlags.NonPublic)), null, null);
            }
            _endingsWatched = command;
            _endings = endings;
        }

        // ---- an unspent shared cartridge reaches a later scheduled attack ----

        private IEnumerable<object> UnspentCartridgeCase(Vector3 from, Vector3 to, JObject rows, bool control)
        {
            var row = new JObject();
            rows[control ? "fourShotControl" : "unspentCartridge"] = row;
            row["fixture"] = "synthetic level-1 Gunslinger with +5 base attack bonus (BAB 6), Two-Weapon Fighting and Improved Two-Weapon Fighting (two attacks with each pistol), Gun Twirling, Quick Draw, Rapid Reload (Pistol), paper mode, auto-use; both pistols loaded and exactly one paper cartridge shared; the first shot is a forced natural 1 (a misfire that breaks the main pistol), so the main pistol's later attack, which the plan gave the cartridge, is skipped and the cartridge stays unspent for the off hand's second attack (kept as contingent)";
            if (control)
                row["fixture"] = "control for how the native command ends: the same witness, feats and plan (two attacks with each pistol), both pistols " +
                    "loaded and two paper cartridges, the first shot a forced natural 10 (no misfire); every planned attack is made, none skipped (both " +
                    "later shots use an ordinary free paper reload)";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("UnspentWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("dual.");
            try
            {
                actor.Descriptor.Stats.BaseAttackBonus.AddModifier(5, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                // The engine adds the second off-hand attack only at two-weapon mechanics rank 3, which needs both feats.
                AddFeat(actor, TwoWeaponFightingFeat);
                AddFeat(actor, ImprovedTwoWeaponFightingFeat);
                HandlingFeats(actor);
                AddFeat(actor, RapidReloadPistolChoice);
                PaperMode(actor, true);
                AutoUseReload(actor);
                ammunition.Exactly(0, 0, control ? 2 : 1);
                SetRounds(primary, true);
                SetRounds(secondary, true);
                row["ammunitionBefore"] = ammunition.Counts();
                foreach (object w in ScarceFullAttack(actor, target, row, control ? 10 : 1)) yield return w;
                row["after"] = Pair(primary, secondary);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                CancelNatural();
                ammunition.Dispose();
            }
            ReleaseWitness(actor, target);
        }

        // ---- a single shot uses the grit the unit has now ----

        private void LightningOnly(UnitEntityData actor)
        {
            // Lightning Reload is the only route: paper mode makes it Free, and without Rapid Reload the ordinary paper
            // reload is not free.
            object lightning = Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload");
            actor.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Member(lightning, "Feature"));
            HandlingFeats(actor);
            PaperMode(actor, true);
            AutoUseReload(actor);
        }

        private IEnumerable<object> SingleShotGritCase(Vector3 from, Vector3 to, JObject rows, int grit, bool offHandLoaded)
        {
            var row = new JObject();
            rows["singleShot-grit" + grit + (offHandLoaded ? "-offHandLoaded" : "")] = row;
            row["fixture"] = "synthetic level-1 Gunslinger, " + (offHandLoaded ? "an empty main pistol and a loaded off-hand pistol" : "two empty pistols") +
                ", Lightning Reload granted and its only route (paper mode, no Rapid Reload), Gun Twirling and Quick Draw, auto-use; grit set to exactly " + grit + "; one single attack";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("SingleGritWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("dual.", "lightning");
            try
            {
                LightningOnly(actor);
                ammunition.Exactly(0, 0, 4);
                SetRounds(primary, false);
                SetRounds(secondary, offHandLoaded);
                var pool = Blueprint<BlueprintAbilityResource>("grit");
                actor.Descriptor.Resources.Spend(pool, actor.Descriptor.Resources.GetResourceAmount(pool));
                if (grit > 0) actor.Descriptor.Resources.Restore(pool, grit);
                Fight(actor, target);
                yield return GameSeconds(0.4);
                row["gritBefore"] = GritOf(actor);
                string reason = null;
                object[] args = { actor, reason };
                row["factoryAllows"] = (bool)Product("KingmakerGunslinger.Firing.DualFirearmAttackRuntime").GetMethods(Any)
                    .Single(m => m.Name == "MayConstructAttack" && m.GetParameters().Length == 2).Invoke(null, args);
                row["factoryReason"] = (string)args[1];
                int before = observer.Shots.Count;
                actor.CombatState.Cooldown.StandardAction = 0f;
                var command = new UnitAttack(target) { IsSingleAttack = true };
                command.IgnoreCooldown(null);
                actor.Commands.Run(command);
                double started = Now();
                yield return Until("single shot", () => command.IsFinished || Now() > started + 10, 30);
                yield return GameSeconds(0.4);
                row["commandResult"] = command.Result.ToString();
                row["attackRolls"] = ScarceRolls(actor, before);
                row["gritAfter"] = GritOf(actor);
                row["after"] = Pair(primary, secondary);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                ammunition.Dispose();
            }
            ReleaseWitness(actor, target);
        }

        // ---- a later Lightning Reload uses grit regained in the same full attack ----

        private IEnumerable<object> LightningRegainedCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["lightningOnRegainedGrit"] = row;
            row["fixture"] = "synthetic level-1 Gunslinger, main pistol loaded, off-hand pistol empty with Lightning Reload as its only route (paper mode, no Rapid Reload), Gun Twirling and Quick Draw, auto-use; grit emptied; the target has four Fighter levels (a qualifying foe for grit regain); the first shot is a forced natural 20 (a confirmed critical regains grit)";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("RegainLightningWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            var ammunition = new AmmunitionScope();
            var log = new ProductLogTap("dual.", "lightning");
            try
            {
                Level(target, ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(FighterClass), null, 4);
                row["targetCharacterLevel"] = target.Descriptor.Progression.CharacterLevel;
                LightningOnly(actor);
                ammunition.Exactly(0, 0, 4);
                SetRounds(primary, true);
                SetRounds(secondary, false);
                var pool = Blueprint<BlueprintAbilityResource>("grit");
                actor.Descriptor.Resources.Spend(pool, actor.Descriptor.Resources.GetResourceAmount(pool));
                row["gritBefore"] = GritOf(actor);
                var used = (BlueprintBuff)Member(Member(ProductStatic(Bootstrap, "GunslingerClass"), "LightningReload"), "UsedMarker");
                foreach (object w in ScarceFullAttack(actor, target, row, 20)) yield return w;
                row["gritAfter"] = GritOf(actor);
                row["lightningUsedMarker"] = OnUnit(actor, used) != null;
                row["after"] = Pair(primary, secondary);
                row["ammunitionAfter"] = ammunition.Counts();
                row["productLog"] = log.Lines;
            }
            finally
            {
                log.Dispose();
                CancelNatural();
                ammunition.Dispose();
            }
            ReleaseWitness(actor, target);
        }
    }
}
