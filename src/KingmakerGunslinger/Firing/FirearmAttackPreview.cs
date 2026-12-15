using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.Firing
{
    // Observe the engine's actual hand order. Never trigger a second rule, create
    // a command, reserve a reload, consume an allowance or remove an expired layer.
    internal static class FirearmAttackPreview
    {
        // Register localized source strings at blueprint initialization, never during targeting.
        private static readonly Dictionary<string, Kingmaker.Localization.LocalizedString> Text =
            new Dictionary<string, Kingmaker.Localization.LocalizedString>();

        internal static void RegisterText()
        {
            foreach (string value in new[] { "Automatic reload is off.", "Reloading takes a move action.",
                "Reloading takes a standard action.", "Reloading takes a full round.", "No further free reloads.",
                "No further shots.", "Reload unavailable.", "One infused shot per round.", "Dragon’s Breath requires the cone action.",
                "No area dispel or alchemical damage. Only the splash rider applies.",
                "No ordnance effect on a cone. Dispelling requires a direct hit.", "1 shot", "1 attack",
                "Basic", "Infused", "Ordinary", "Expired", "Empty", "Off hand", "Free", "Move", "Standard",
                "Full round", "Unavailable", "Flare", "Paper", "Dragon’s Breath", "Free once", "No loose ammunition.",
                "No paper cartridges.", "No flare cartridges.", "No dragon's breath cartridges." })
                Text[value] = LocalizationService.Create("KMG.Firearm.Preview." +
                    new string(value.Where(char.IsLetterOrDigit).ToArray()), value);
        }

        private static string T(string value)
        {
            Kingmaker.Localization.LocalizedString translated;
            return value != null && Text.TryGetValue(value, out translated) ? translated.ToString() : value;
        }

        private static bool Hydrated(ItemEntityWeapon item)
        {
            FirearmItemStateSnapshot snapshot;
            string reason;
            return FirearmRuntimeState.Service.TryGetExisting(item, out snapshot, out reason);
        }

        private sealed class Progress
        {
            internal int Completed;
            internal bool LastPaid, Notified;
        }

        private static readonly ConditionalWeakTable<UnitAttack, Progress> Events =
            new ConditionalWeakTable<UnitAttack, Progress>();

        // A roll is not proof of a committed discharge. Bind the receipt to this
        // exact native roll after the item transition has verified, including misses.
        private static readonly ConditionalWeakTable<RuleAttackRoll, string> Discharges =
            new ConditionalWeakTable<RuleAttackRoll, string>();

        internal static string Committed(RuleAttackRoll roll)
        {
            string value;
            return roll != null && Discharges.TryGetValue(roll, out value) ? value : null;
        }

        internal static void Record(RuleAttackRoll roll, bool paid, int before, int after)
        {
            Discharges.GetValue(roll, _ => (paid ? "live" : "ordinary") + "/" + before + "/" + after);
            UnitAttack command = GunChemistRuntime.FullAttackOf(roll);
            if (command == null) return;
            var entry = Events.GetValue(command, _ => new Progress());
            entry.Completed++;
            entry.LastPaid = paid;
        }

        // The engine may still report command success after a partial volley.
        // Notify once on a real early stop, never while hovering or skipping a hand.
        internal static void ExplainStop(UnitAttack command)
        {
            try
            {
                Progress entry;
                if (!Events.TryGetValue(command, out entry) || entry.Notified || entry.Completed == 0 ||
                    command.Executor == null || !command.Executor.IsPlayerFaction) return;
                entry.Notified = true;
                var item = command.PlannedAttack?.Weapon;
                var reason = item == null ? null : Describe(command.Executor, item).Reason;
                Diagnostics.NativeCombatLog.Publish("firearm", "attack-stop-log", command.Executor.CharacterName +
                    " — " + T("No further shots.") + (reason == null ? "" : " " + T(reason)), "partial attack");
            }
            catch (Exception) { /* The command already ended. */ }
        }

        internal static string Detail(UnitAttack command, ItemEntityWeapon item = null)
        {
            try
            {
                var actor = command.Executor;
                if (item == null && command.PlannedAttack != null) item = command.PlannedAttack.Weapon;
                Progress entry;
                Events.TryGetValue(command, out entry);
                string detail = "command=" + RuntimeHelpers.GetHashCode(command) + ";shooter=" + actor.UniqueId +
                    ";planned=" + command.AllAttacks.Count + ";completed=" + (entry == null ? 0 : entry.Completed) +
                    ";priorLive=" + (entry != null && entry.LastPaid);
                if (item == null) return detail + ";item=missing";
                var info = Describe(actor, item);
                return detail + ";itemId=" + RuntimeHelpers.GetHashCode(item) + ";slot=" +
                    (ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, item) ? "main" : "off") +
                    ";profile=" + info.Supply + ";available=" + info.Available + ";cost=" + info.Action +
                    ";auto=" + info.Auto + ";freeLightning=" + info.Lightning + ";limit=" + info.Reason;
            }
            catch (Exception) { return "details=unavailable"; }
        }

        internal sealed class Hand
        {
            internal SelectedCartridgeSupply Supply;
            internal EffectiveReloadAction Action;
            internal bool Auto, Lightning, Available;
            internal string Reason, Layer;
            internal string Label
            {
                get
                {
                    string supply = Supply == SelectedCartridgeSupply.Loose ? "Basic" :
                        Supply == SelectedCartridgeSupply.DragonsBreath ? "Dragon’s Breath" : Supply.ToString();
                    string cost = Action == EffectiveReloadAction.FullRound ? "Full round" :
                        Action == EffectiveReloadAction.Unknown ? "Unavailable" : Action.ToString();
                    return T(Layer) + " · " + T(supply) + " · " + (Lightning && Action != EffectiveReloadAction.Free ?
                        T("Free once") + " (" + T(cost) + ")" : T(cost));
                }
            }
        }

        internal static Hand Describe(UnitEntityData actor, ItemEntityWeapon item)
        {
            var unit = actor.Descriptor;
            var ammo = BlueprintBootstrap.BasicAmmunition;
            var next = ReloadTestMusketRuntime.EvaluateItem(unit, item, ammo.BlackPowder, ammo.LeadBall, true);
            var info = new Hand
            {
                Supply = AlchemicalCartridgeRuntime.SelectedSupply(unit),
                Auto = DualFirearmAttackRuntime.AutoUseReload(actor),
                Available = next.IsAvailable,
                Action = next.Plan == null ? EffectiveReloadAction.Unknown : next.Plan.Action,
                Lightning = DualFirearmAttackRuntime.FreeLightning(actor, item, true) != null
            };
            var live = GunChemistRuntime.PreviewLayer(item);
            info.Layer = live != null ? "Infused" : GunChemistRuntime.HasExpiredLayer(item) ? "Expired" :
                next.Firearm == null || next.Firearm.Repository.State.IsEmpty ? "Empty" : "Ordinary";
            info.Reason = FirearmUseEligibility.ItemShotRefusal(actor, item) ??
                (info.Supply == SelectedCartridgeSupply.DragonsBreath ? "Dragon’s Breath requires the cone action." :
                !info.Auto ? "Automatic reload is off." : !info.Available ? next.Reason :
                info.Lightning || info.Action == EffectiveReloadAction.Free ? null :
                info.Action == EffectiveReloadAction.Move ? "Reloading takes a move action." :
                info.Action == EffectiveReloadAction.Standard ? "Reloading takes a standard action." :
                "Reloading takes a full round.");
            return info;
        }

        internal static int Count(UnitEntityData actor, IList<ItemEntityWeapon> order, out string label)
        {
            label = null;
            if (actor == null || actor.Descriptor == null || BlueprintBootstrap.BasicAmmunition == null)
                return order.Count;
            var items = FirearmUseEligibility.HeldFirearms(actor);
            if (items.Count == 0 || !order.Any(items.Contains) || !items.All(Hydrated)) return order.Count;
            if (!FirearmUseEligibility.MayFire(actor)) return order.Count(x => !items.Contains(x));
            var main = items[0];
            var off = items.Count > 1 ? items[1] : null;
            var hands = order.Select(item => ReferenceEquals(item, main) ? PlannedAttackHand.Primary :
                off != null && ReferenceEquals(item, off) ? PlannedAttackHand.Secondary : PlannedAttackHand.Other).ToList();
            int stock = 0;
            var first = DualFirearmAttackRuntime.Resources(actor, main, false, false, false, ref stock);
            var second = DualFirearmAttackRuntime.Resources(actor, off, false, false, false, ref stock);
            bool firstPaid = GunChemistRuntime.PreviewLayer(main) != null;
            bool secondPaid = GunChemistRuntime.PreviewLayer(off) != null;
            bool repeat = GunChemistRuntime.HasFastOrdnance(actor.Descriptor);
            var plan = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, first, second, stock,
                first.LightningEligible || second.LightningEligible, firstPaid, secondPaid, repeat);
            var info = Describe(actor, main);
            var other = off == null ? null : Describe(actor, off);
            int count = plan.AvailableCount;
            bool mixed = hands.Contains(PlannedAttackHand.Other);
            label = (count == 1 ? (T(mixed ? "1 attack" : "1 shot")) : "×" + count) + " · " + info.Label;
            if (other != null) label += "\n" + T("Off hand") + " · " + other.Label;
            if (count < order.Count)
            {
                string why = firstPaid && secondPaid && !repeat ? "One infused shot per round." :
                    info.Reason ?? (other == null ? null : other.Reason) ??
                    (stock == 0 ? "Reload unavailable." : "No further free reloads.");
                label += "\n" + T(why);
            }
            return count;
        }

        internal static string AreaWarning(int code)
        {
            return OrdnanceConversionCatalog.For(code).Splash != OrdnanceSplashRider.None ?
                "No area dispel or alchemical damage. Only the splash rider applies." :
                "No ordnance effect on a cone. Dispelling requires a direct hit.";
        }

        [HarmonyPatch(typeof(AbilityData), "get_Description")]
        private static class Tooltip
        {
            private static void Postfix(AbilityData __instance, ref string __result)
            {
                var bp = __instance.Blueprint;
                if (bp == null || __instance.Caster == null || BlueprintBootstrap.BasicAmmunition == null) return;
                bool reload = ReferenceEquals(bp, BlueprintBootstrap.ReloadTestMusketAbility);
                if (!reload && !bp.ComponentsArray.Any(c => c is Scatter.ScatterShotAbilityLogic ||
                        c is DragonsBreathConeAbilityLogic)) return;
                var actor = __instance.Caster.Unit;
                foreach (var item in FirearmUseEligibility.HeldFirearms(actor))
                {
                    if (!Hydrated(item)) continue;
                    var info = Describe(actor, item);
                    __result += "\n" + item.Name + " · " + info.Label;
                    if (info.Reason != null) __result += " " + T(info.Reason);
                    var live = GunChemistRuntime.PreviewLayer(item);
                    if (!reload && live != null && OrdnanceConversionDamage.ExchangesDamage(live.RiderFlags))
                        __result += "\n" + T(AreaWarning(live.ModifierCode));
                    if (reload && GunChemistRuntime.DispellingArmed(actor.Descriptor) &&
                        (GunChemistRuntime.IntentArmed(actor.Descriptor) || GunChemistRuntime.InfuseFullAttackArmed(actor.Descriptor)))
                        __result += "\n" + T(AreaWarning(GunChemistRuntime.ArmedModifier(actor.Descriptor)));
                }
            }
        }

        private sealed class Estimate
        {
            internal UnitEntityData Actor;
            internal IEnumerable Attacks;
            internal string Label;
            internal List<ItemEntityWeapon> Order;
            internal ItemEntityWeapon Primary, Secondary;
        }

        [ThreadStatic] private static Estimate _reading;
        private static readonly ConditionalWeakTable<UnitEntityData, Estimate> Recent =
            new ConditionalWeakTable<UnitEntityData, Estimate>();
        private static readonly FieldInfo Slot = AccessTools.Field(
            typeof(UnitAttack).GetNestedType("AttackInfo", BindingFlags.NonPublic | BindingFlags.Public), "Hand");

        // EstimateFullAttacks calls the private combined-hands iterator. The
        // public per-hand overload and the nested count iterator are distinct.
        [HarmonyPatch(typeof(UnitAttack), "EnumerateAttacks", new[] { typeof(RuleCalculateAttacksCount) })]
        private static class ObserveOrder
        {
            private static void Postfix(object __result)
            {
                if (_reading != null) _reading.Attacks = __result as IEnumerable;
            }
        }

        [HarmonyPatch(typeof(UnitAttack), "EstimateFullAttacks")]
        private static class EstimateCount
        {
            private static void Prefix(UnitEntityData executor)
            {
                _reading = FirearmUseEligibility.HeldFirearm(executor) == null ? null : new Estimate { Actor = executor };
            }

            private static void Postfix(ref int __result)
            {
                var reading = _reading;
                _reading = null;
                if (reading != null) Recent.Remove(reading.Actor);
                if (reading == null || reading.Attacks == null || Slot == null) return;
                var order = new List<ItemEntityWeapon>();
                foreach (var attack in reading.Attacks)
                {
                    var hand = Slot.GetValue(attack) as WeaponSlot;
                    order.Add(hand == null ? null : hand.MaybeWeapon);
                }
                reading.Attacks = null;
                if (order.Count > __result) return;
                while (order.Count < __result) order.Add(null); // other limbs
                reading.Order = order;
                reading.Primary = reading.Actor.Body.PrimaryHand.MaybeWeapon;
                reading.Secondary = reading.Actor.Body.SecondaryHand.MaybeWeapon;
                __result = Count(reading.Actor, order, out reading.Label);
                Recent.Add(reading.Actor, reading);
            }
        }

        [HarmonyPatch(typeof(CursorController), "SetCursor")]
        private static class Cursor
        {
            private static void Prefix(UnityEngine.Texture2D texture, ref string text)
            {
                var game = Game.Instance;
                if (game == null || game.BlueprintRoot == null || texture == null ||
                    texture != game.BlueprintRoot.Cursors.AttackCursor) return;
                var selected = game.UI == null || game.UI.SelectionManagerPC == null ?
                    null : game.UI.SelectionManagerPC.SelectedUnits;
                var actor = TurnBased.Controllers.CombatController.IsInTurnBasedCombat() ?
                    TurnBased.Controllers.CombatController.CurrentUnit :
                    selected != null && selected.Count == 1 ? selected.First() : null;
                var item = FirearmUseEligibility.HeldFirearm(actor);
                if (item == null || !Hydrated(item) || BlueprintBootstrap.BasicAmmunition == null) return;
                Estimate last;
                bool turn = TurnBased.Controllers.CombatController.IsInTurnBasedCombat();
                bool single = turn && game.TurnBasedCombatController.CurrentTurn != null &&
                    !game.TurnBasedCombatController.CurrentTurn.EnabledFullAttack;
                if (!Recent.TryGetValue(actor, out last) ||
                    !ReferenceEquals(last.Primary, actor.Body.PrimaryHand.MaybeWeapon) ||
                    !ReferenceEquals(last.Secondary, actor.Body.SecondaryHand.MaybeWeapon))
                {
                    // RTwP normally skips the turn controller's initial estimate. Ask the engine
                    // once on acquisition of a new weapon, using its ordinary estimate path.
                    UnitAttack.EstimateFullAttacks(actor);
                    if (!Recent.TryGetValue(actor, out last)) return;
                }
                string label;
                int count = Count(actor, last.Order, out label);
                if (single && count > 1) return;
                if (label != null) text = label;
            }
        }

        [HarmonyPatch(typeof(UnitAttack), "CreateFullAttack")]
        private static class StandardWhenLimited
        {
            private static readonly MethodInfo Single = AccessTools.Property(typeof(UnitAttack), "IsFullAttack").GetSetMethod(true);

            [HarmonyPriority(Priority.Last)]
            private static void Postfix(UnitAttack __instance, ref List<AttackHandInfo> __result)
            {
                if (__instance.ForceFullAttack || !__instance.IsFullAttack || __result == null || __result.Count < 2) return;
                var item = __result[0].Weapon;
                if (item == null || !ExactEquippedFirearmResolver.IsMarkedFirearm(item) ||
                    ExactEquippedFirearmResolver.IsDualEarlyPistols(__instance.Executor.Descriptor) ||
                    __result.Any(a => !ReferenceEquals(a.Weapon, item))) return;
                string ignored;
                if (Count(__instance.Executor, __result.Select(a => a.Weapon).ToList(), out ignored) != 1) return;
                Single.Invoke(__instance, new object[] { false });
                __result = new List<AttackHandInfo> { __result[0] };
            }
        }
    }
}
