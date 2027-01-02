using System;
using System.Collections.Generic;
using System.Linq;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;
using UnityEngine;

namespace KingmakerGunslinger.Graveslinger
{
    /// <summary>
    /// The Ghostbane Bullets in a collection of items. A stack holds the bullets of one maker and one preparation. Bullets whose
    /// time is over are Lead Balls again, the same number.
    /// </summary>
    internal static class GhostbaneStock
    {
        private const float SweepSeconds = 1f;
        private static float _nextSweep;

        internal static bool Is(ItemEntity item)
        {
            return item != null && GraveslingerBlueprints.Bullet != null && ReferenceEquals(item.Blueprint, GraveslingerBlueprints.Bullet);
        }

        private static ItemEntity[] Stacks(ItemsCollection collection)
        {
            return collection == null || GraveslingerBlueprints.Bullet == null ? new ItemEntity[0] : collection.Items.Where(Is).ToArray();
        }

        /// <summary>This shooter's own live bullets.</summary>
        internal static int Count(ItemsCollection collection, UnitDescriptor shooter)
        {
            return GhostbaneRuntime.HasDeed(shooter) ? Own(collection, shooter).Sum(stack => stack.Count) : 0;
        }

        /// <summary>The preparation that ends first is used first.</summary>
        private static IEnumerable<ItemEntity> Own(ItemsCollection collection, UnitDescriptor shooter)
        {
            long now = GhostbaneRuntime.Now;
            return Stacks(collection).Select(stack => new { stack, record = GhostbaneMark.Stack.Read(stack) })
                .Where(value => GhostbaneRules.IsLive(value.record, shooter.Unit.UniqueId, true, now))
                .OrderBy(value => value.record.ExpiryTicks).Select(value => value.stack);
        }

        internal static GhostbaneRecord TakeOne(ItemsCollection collection, UnitDescriptor shooter)
        {
            ItemEntity stack = Own(collection, shooter).First();
            GhostbaneRecord record = GhostbaneMark.Stack.Read(stack);
            collection.Remove(stack, 1);
            return record;
        }

        /// <summary>Adds bullets with this exact record. They join a stack only when its record is the same.</summary>
        internal static ItemEntity Add(ItemsCollection collection, GhostbaneRecord record, int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException("count");
            ItemEntity bullets = ItemsEntityFactory.CreateEntity(GraveslingerBlueprints.Bullet);
            if (count > 1) bullets.IncrementCount(count - 1, collection.ForceStackable);
            GhostbaneMark.Stack.Write(bullets, record);
            return collection.Add(bullets, false);
        }

        /// <summary>Turns the stacks that this rule picks back into Lead Balls. Returns how many bullets.</summary>
        internal static int MakeOrdinary(ItemsCollection collection, Func<GhostbaneRecord, bool> which)
        {
            int changed = 0;
            foreach (ItemEntity stack in Stacks(collection))
            {
                if (!which(GhostbaneMark.Stack.Read(stack))) continue;
                int count = stack.Count;
                BlueprintItem lead = BlueprintBootstrap.BasicAmmunition.LeadBall;
                int before = collection.Count(lead);
                collection.Add(lead, count);
                if (collection.Count(lead) != before + count) throw new InvalidOperationException("The Lead Balls were not returned.");
                collection.Remove(stack, count);
                changed += count;
            }
            return changed;
        }

        /// <summary>About once a second: what the party carries or stores and is past its time.</summary>
        internal static void Update()
        {
            if (GraveslingerBlueprints.Bullet == null || Time.realtimeSinceStartup < _nextSweep) return;
            _nextSweep = Time.realtimeSinceStartup + SweepSeconds;
            Sweep();
        }

        internal static int Sweep()
        {
            Player player = Game.Instance == null ? null : Game.Instance.Player;
            if (player == null || player.Inventory == null) return 0;
            long now = GhostbaneRuntime.Now;
            int expired = MakeOrdinary(player.Inventory, record => record == null || !record.IsLiveAt(now)) +
                MakeOrdinary(player.SharedStash, record => record == null || !record.IsLiveAt(now));
            if (expired > 0)
                NativeCombatLog.Publish("graveslinger", "expiry-log.failed", expired == 1
                    ? "A Ghostbane Bullet lost its preparation. It is a Lead Ball again."
                    : expired + " Ghostbane Bullets lost their preparation. They are Lead Balls again.", "The bullets were converted.");
            return expired;
        }

        /// <summary>
        /// A character who retrained out of Ghostbane Shot has no prepared bullets any more. The bullets stay as Lead Balls, and a
        /// loaded one stays in its barrel as an ordinary round.
        /// </summary>
        internal static void Forfeit(UnitEntityData maker)
        {
            Player player = Game.Instance.Player;
            Func<GhostbaneRecord, bool> own = record => record != null && record.MakerId == maker.UniqueId;
            foreach (ItemsCollection collection in new[] { player.Inventory, player.SharedStash })
            {
                if (collection == null) continue;
                MakeOrdinary(collection, own);
                foreach (ItemEntityWeapon weapon in collection.Items.OfType<ItemEntityWeapon>())
                    for (int barrel = 0; barrel < 2; barrel++)
                        if (own(GhostbaneMark.Barrel(barrel).Read(weapon))) GhostbaneMark.Barrel(barrel).Remove(weapon);
            }
        }
    }

    /// <summary>Two stacks are one only when maker and expiry are the same.</summary>
    [HarmonyPatch(typeof(ItemEntity), "CanBeMerged")]
    internal static class GhostbaneMergePatch
    {
        private static void Postfix(ItemEntity __instance, ItemEntity __0, ref bool __result)
        {
            if (__result && GhostbaneStock.Is(__instance))
                __result = Equals(GhostbaneMark.Stack.Read(__instance), GhostbaneMark.Stack.Read(__0));
        }
    }

    /// <summary>The part that is split off keeps maker and expiry.</summary>
    [HarmonyPatch(typeof(ItemEntity), "Split")]
    internal static class GhostbaneSplitPatch
    {
        private static void Postfix(ItemEntity __instance, ItemEntity __result)
        {
            if (!GhostbaneStock.Is(__instance) || __result == null || ReferenceEquals(__instance, __result)) return;
            GhostbaneRecord record = GhostbaneMark.Stack.Read(__instance);
            if (record != null) GhostbaneMark.Stack.Write(__result, record);
        }
    }

    /// <summary>The bullet's own text, and who made these and how long they last.</summary>
    [HarmonyPatch(typeof(ItemEntity), "get_Description")]
    internal static class GhostbaneDescriptionPatch
    {
        private static void Postfix(ItemEntity __instance, ref string __result)
        {
            if (!GhostbaneStock.Is(__instance)) return;
            string text = GhostbaneRuntime.Describe(GhostbaneMark.Stack.Read(__instance));
            __result = __result + "\n\n" + (text == null ? "These bullets have lost their preparation." : text + ".");
        }
    }
}
