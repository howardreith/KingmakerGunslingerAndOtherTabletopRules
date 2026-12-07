using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Remaining budget, ammunition and feat boundaries (R1-F16, R1-F17, ledger rows 19 and 23): Twin Shot Knockdown hit
    /// counts with two pistols, one pistol and a miss; a paper round that survives a preference change and a hand swap and
    /// then misfires in its new hand; auto-use removed after the first shot; one shared cartridge with a misfire; haste
    /// with a Speed weapon (one extra attack); Manyshot with pistols versus a longbow.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string TwinShotFeatureGuid = "cd4b145b016d4db6ac60dc3c8aa8e396";

        private IEnumerator<object> DualPistolRound5()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["round5"] = rows;
            var silenced = SilenceOthers();
            try
            {
                foreach (string mode in new[] { "two-pistols-both-hit", "one-pistol-two-hits", "two-pistols-one-miss" })
                    foreach (object w in Round2Step("twinShot-" + mode, rows, () => TwinShotCase(mode, from, to, rows))) yield return w;
                foreach (object w in Round2Step("paperSwapMisfire", rows, () => PaperSwapMisfire(from, to, rows))) yield return w;
                foreach (object w in Round2Step("autoUseLost", rows, () => AutoUseLostCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("scarceCartridgeMisfire", rows, () => ScarceCartridgeMisfire(from, to, rows))) yield return w;
                foreach (object w in Round2Step("hasteSpeed", rows, () => HasteSpeedCase(from, to, rows))) yield return w;
                foreach (object w in Round2Step("manyshot", rows, () => ManyshotCase(from, to, rows))) yield return w;
            }
            finally
            {
                Restore(silenced);
            }
        }

        private IEnumerable<object> FullAttackRecorded(UnitEntityData actor, UnitEntityData target, JObject row, Action afterFirst = null)
        {
            Fight(actor, target);
            yield return GameSeconds(0.3);
            int before = observer.Shots.Count;
            actor.CombatState.Cooldown.StandardAction = 0f;
            actor.CombatState.Cooldown.MoveAction = 0f;
            var command = new UnitAttack(target) { ForceFullAttack = true };
            actor.Commands.Run(command);
            bool acted = false;
            double started = Now();
            yield return Until("full attack", () =>
            {
                if (!acted && observer.Shots.Count > before) { acted = true; afterFirst?.Invoke(); }
                return command.IsFinished || Now() > started + 14d;
            }, 60);
            yield return GameSeconds(0.5);
            row["commandResult"] = command.Result.ToString();
            row["plannedAttacks"] = new JArray(command.AllAttacks.Select(a => Hand(actor, a.Weapon)));
            row["attackRolls"] = new JArray(observer.Shots.Skip(before).Select(s => new JObject
            {
                ["hand"] = Hand(actor, s.Key.Weapon), ["natural"] = (int)s.Key.Roll, ["result"] = s.Key.Result.ToString(),
                ["completedWithoutMisfire"] = s.Value["completedWithoutMisfire"]
            }));
        }

        private IEnumerable<object> TwinShotCase(string mode, Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["twinShot-" + mode] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("TwinShotWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 6);
            try
            {
                actor.Descriptor.Progression.Features.AddFeature(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(TwinShotFeatureGuid));
                if (mode == "one-pistol-two-hits")
                {
                    actor.Body.SecondaryHand.RemoveItem(false);
                    secondary.Dispose();
                    secondary = null;
                    AddFeat(actor, RapidReloadPistolChoice);
                    PaperMode(actor, true);
                    AutoUseReload(actor);
                }
                var ammunition = new AmmunitionScope();
                try
                {
                    ammunition.Exactly(0, 0, 4);
                    SetRounds(primary, true);
                    if (secondary != null) SetRounds(secondary, true);
                    if (mode == "two-pistols-one-miss") actor.Stats.AdditionalAttackBonus.BaseValue = 0;
                    if (mode == "two-pistols-one-miss") QueueNatural(1);
                    foreach (object w in FullAttackRecorded(actor, target, row, () => CancelNatural())) yield return w;
                    CancelNatural();
                    row["hitCountOnTarget"] = JToken.FromObject(Product("KingmakerGunslinger.Archetypes.TwinShotKnockdownRuntime")
                        .GetMethod("HitCount", Any).Invoke(null, new object[] { actor, target }));
                    row["ammunitionAfter"] = ammunition.Counts();
                }
                finally { ammunition.Dispose(); }
            }
            finally { CancelNatural(); }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> PaperSwapMisfire(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["paperSwapMisfire"] = row;
            row["fixture"] = "the main pistol is loaded with a paper cartridge (paper mode), the preference is switched to loose ammunition, the two pistols swap hands, then the paper-loaded pistol fires from the off hand with a forced natural 2 (paper misfire range 1-2, loose 1)";
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("PaperSwapWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            var ammunition = new AmmunitionScope();
            try
            {
                ammunition.Exactly(4, 4, 4);
                SetState(primary, PaperLoaded());
                SetRounds(secondary, false);
                PaperMode(actor, true);
                row["paperLoadedBefore"] = FullState(primary);
                PaperMode(actor, false);
                actor.Body.PrimaryHand.RemoveItem(false);
                actor.Body.SecondaryHand.RemoveItem(false);
                actor.Body.PrimaryHand.InsertItem(secondary);
                actor.Body.SecondaryHand.InsertItem(primary);
                actor.View.HandsEquipment.UpdateAll();
                row["afterSwap"] = new JObject { ["paperPistolInOffHand"] = ReferenceEquals(actor.Body.SecondaryHand.MaybeWeapon, primary), ["state"] = FullState(primary) };
                SetRounds(secondary, false);
                QueueNatural(2);
                foreach (object w in SingleShot(actor, target, row)) yield return w;
                CancelNatural();
                row["paperPistolAfter"] = FullState(primary);
                row["ammunitionAfter"] = ammunition.Counts();
            }
            finally { CancelNatural(); ammunition.Dispose(); }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> AutoUseLostCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["autoUseLost"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("AutoUseLossWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            var ammunition = new AmmunitionScope();
            try
            {
                actor.Descriptor.Stats.BaseAttackBonus.AddModifier(5, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
                HandlingFeats(actor);
                AddFeat(actor, RapidReloadPistolChoice);
                PaperMode(actor, true);
                AutoUseReload(actor);
                ammunition.Exactly(0, 0, 6);
                SetRounds(primary, true);
                SetRounds(secondary, true);
                foreach (object w in FullAttackRecorded(actor, target, row, () => actor.AutoUseAbility = null)) yield return w;
                row["after"] = Pair(primary, secondary);
                row["ammunitionAfter"] = ammunition.Counts();
            }
            finally { ammunition.Dispose(); }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> ScarceCartridgeMisfire(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["scarceCartridgeMisfire"] = row;
            Game.Instance.IsPaused = true;
            UnitEntityData actor = DualWitness("ScarceWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            var ammunition = new AmmunitionScope();
            try
            {
                HandlingFeats(actor);
                AddFeat(actor, RapidReloadPistolChoice);
                PaperMode(actor, true);
                AutoUseReload(actor);
                ammunition.Exactly(0, 0, 1);
                SetRounds(primary, false);
                SetRounds(secondary, false);
                QueueNatural(1);
                foreach (object w in FullAttackRecorded(actor, target, row, () => CancelNatural())) yield return w;
                row["after"] = Pair(primary, secondary);
                row["ammunitionAfter"] = ammunition.Counts();
            }
            finally { CancelNatural(); ammunition.Dispose(); }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> HasteSpeedCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["hasteSpeed"] = row;
            Game.Instance.IsPaused = true;
            var speed = ResourcesLibrary.GetBlueprints<BlueprintWeaponEnchantment>().FirstOrDefault(e => e != null && e.name == "Speed");
            row["speedEnchantment"] = speed == null ? null : speed.name;
            UnitEntityData actor = DualWitness("HasteSpeedWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
            try
            {
                SetRounds(primary, true);
                SetRounds(secondary, true);
                var counts = new JObject();
                row["plannedAttackCounts"] = counts;
                counts["plain"] = new UnitAttack(target) { ForceFullAttack = true }.Let(c => { c.Init(actor); return c.AllAttacks.Count; });
                actor.Descriptor.AddBuff(ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(NativeHasteBuff), actor, TimeSpan.FromMinutes(1));
                counts["haste"] = new UnitAttack(target) { ForceFullAttack = true }.Let(c => { c.Init(actor); return c.AllAttacks.Count; });
                if (speed != null)
                {
                    primary.AddEnchantment(speed, null, null);
                    counts["hastePlusSpeedWeapon"] = new UnitAttack(target) { ForceFullAttack = true }.Let(c => { c.Init(actor); return c.AllAttacks.Count; });
                    foreach (var buff in actor.Descriptor.Buffs.RawFacts.Where(b => b.Blueprint.AssetGuid == NativeHasteBuff).ToArray()) actor.Descriptor.RemoveFact(buff);
                    counts["speedWeaponOnly"] = new UnitAttack(target) { ForceFullAttack = true }.Let(c => { c.Init(actor); return c.AllAttacks.Count; });
                }
                foreach (object w in FullAttackRecorded(actor, target, row)) yield return w;
            }
            finally { }
            ReleaseWitness(actor, target);
        }

        private IEnumerable<object> ManyshotCase(Vector3 from, Vector3 to, JObject rows)
        {
            var row = new JObject();
            rows["manyshot"] = row;
            Game.Instance.IsPaused = true;
            var manyshot = ResourcesLibrary.GetBlueprints<BlueprintFeature>().FirstOrDefault(f => f != null && f.name == "Manyshot");
            row["manyshotFeature"] = manyshot == null ? null : manyshot.name;
            UnitEntityData actor = DualWitness("ManyshotWitness", from, to, out UnitEntityData target,
                out ItemEntityWeapon primary, out ItemEntityWeapon secondary, 6);
            try
            {
                if (manyshot != null) actor.Descriptor.Progression.Features.AddFeature(manyshot);
                SetRounds(primary, true);
                SetRounds(secondary, true);
                var pistols = new JObject();
                row["pistols"] = pistols;
                foreach (object w in FullAttackRecorded(actor, target, pistols)) yield return w;
                var bow = ResourcesLibrary.GetBlueprints<BlueprintItemWeapon>().FirstOrDefault(b => b != null && b.name == "StandardLongbow");
                row["bowBlueprint"] = bow == null ? null : bow.name;
                if (bow != null)
                {
                    Equip(actor, bow);
                    actor.View.HandsEquipment.UpdateAll();
                    yield return GameSeconds(0.5);
                    var longbow = new JObject();
                    row["longbow"] = longbow;
                    foreach (object w in FullAttackRecorded(actor, target, longbow)) yield return w;
                }
            }
            finally { }
            ReleaseWitness(actor, target);
        }
    }

    internal static class ProbeLetExtension
    {
        internal static TResult Let<T, TResult>(this T value, Func<T, TResult> map) => map(value);
    }
}
