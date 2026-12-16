using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Kingmaker.UI.AbilityTarget;
using Kingmaker.UI.Tooltip;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using KingmakerGunslinger.Ammunition;
using Kingmaker.UnitLogic;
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
            foreach (string value in new[] {
                AutomaticAttackPolicy.Refusal(EmptyFirearmCommandDisposition.RejectInterrupted),
                AutomaticAttackPolicy.Refusal(EmptyFirearmCommandDisposition.RejectUnloaded),
                AutomaticAttackPolicy.Refusal(EmptyFirearmCommandDisposition.RejectWrecked),
                AutomaticAttackPolicy.Refusal(EmptyFirearmCommandDisposition.RejectNoClassGrit),
                "Automatic reload is off.", "Reloading takes a move action.",
                "Reloading takes a standard action.", "Reloading takes a full round.", "No further free reloads.",
                "No further shots.", "Reload unavailable.", "One infused shot per round.", "Dragon’s Breath requires the cone action.",
                "No area dispel or alchemical damage. Only the splash rider applies.",
                "No ordnance effect on a cone. Dispelling requires a direct hit.", "1 shot", "1 attack",
                "Main hand", "Loaded", "Next reload", "Reload, then 1 shot", "Reload only",
                "Both pistols are Wrecked.", "No ammunition left.", "Other attack only.", "Basic", "Infused", "Ordinary", "Expired", "Empty", "Off hand", "Free", "Move", "Standard",
                "Full round", "Unavailable", "Flare", "Paper", "Dragon’s Breath", "Free once", "No loose ammunition.",
                "No paper cartridges.", "No flare cartridges.", "No dragon's breath cartridges." })
                Text[value] = LocalizationService.Create("KMG.Firearm.Preview." +
                    new string(value.Where(char.IsLetterOrDigit).ToArray()), value);
        }

        internal static string T(string value)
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

        private sealed class Binding
        {
            internal UnitAttack Command;
            internal object Slot;
            internal int Index;
            internal object Item, Actor, Target;
            internal long Sequence;
            internal string Contact;
            internal int Applied;
            internal bool Delivered;

        }

        private static long _receipt;
        private static readonly ConditionalWeakTable<RuleAttackRoll, Binding> Bindings =
            new ConditionalWeakTable<RuleAttackRoll, Binding>();

        internal static void RecordContact(RuleAttackRoll roll, UnitEntityData target, int applied, string contact)
        {
            Binding binding;
            if (Bindings.TryGetValue(roll, out binding) && ReferenceEquals(binding.Target, target))
            {
                binding.Delivered = true;
                binding.Applied = applied;
                binding.Contact = contact;
            }
        }

        internal static object CommitBinding(RuleAttackRoll roll)
        {
            Binding binding;
            return Bindings.TryGetValue(roll, out binding) ? binding : null;
        }

        internal static string Committed(RuleAttackRoll roll)
        {
            string value;
            return roll != null && Discharges.TryGetValue(roll, out value) ? value : null;
        }

        internal static void Record(RuleAttackRoll roll, bool paid, int before, int after)
        {
            Discharges.GetValue(roll, _ => (paid ? "live" : "ordinary") + "/" + before + "/" + after);
            var actor = roll.Initiator;
            var attack = roll.RuleAttackWithWeapon;
            if (attack == null || actor == null || actor.Commands == null) return;
            var command = actor.Commands.Raw.OfType<UnitAttack>().FirstOrDefault(c => ReferenceEquals(c.LastAttackRule, attack));
            if (command == null) return;
            var step = command.PlannedAttack;
            if (step != null && ReferenceEquals(step.Weapon, roll.Weapon) && ReferenceEquals(command.Target, roll.Target))
                Bindings.GetValue(roll, _ => new Binding
                {
                    Command = command, Slot = step.Hand, Index = command.GetAttackIndex(),
                    Actor = actor, Item = step.Weapon, Target = roll.Target,
                    Sequence = System.Threading.Interlocked.Increment(ref _receipt)
                });
            if (!command.IsFullAttack) return;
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
            internal string Reason, Layer, Loaded;
            internal string Label
            {
                get
                {
                    string supply = Supply == SelectedCartridgeSupply.Loose ? "Basic" :
                        Supply == SelectedCartridgeSupply.DragonsBreath ? "Dragon’s Breath" : Supply.ToString();
                    string cost = Action == EffectiveReloadAction.FullRound ? "Full round" :
                        Action == EffectiveReloadAction.Unknown ? "Unavailable" : Action.ToString();
                    return (Loaded == null ? T(Layer) : T("Loaded") + " · " + T(Loaded) + " · " + T(Layer)) +
                        "\n" + T("Next reload") + " · " + T(supply) + " · " + (Lightning && Action != EffectiveReloadAction.Free ?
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
            var loaded = CartridgeResolutionRuntime.LoadedProfile(item);
            if (loaded != null)
                info.Loaded = loaded.SourceKind == ReloadAmmunitionSourceKind.PaperCartridge ? "Paper" :
                    loaded.SourceKind == ReloadAmmunitionSourceKind.FlareCartridge ? "Flare" :
                    loaded.SourceKind == ReloadAmmunitionSourceKind.DragonsBreathCartridge ? "Dragon’s Breath" : "Basic";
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

        internal static int Count(UnitEntityData actor, IList<ItemEntityWeapon> order, out string label, bool single = false)
        {
            DualFirearmAttackPlan ignored;
            return CountOrder(actor, order, out label, single, out ignored);
        }

        private static int CountOrder(UnitEntityData actor, IList<ItemEntityWeapon> order, out string label, bool single,
            out DualFirearmAttackPlan evaluated)
        {
            evaluated = null;
            label = null;
            if (actor == null || actor.Descriptor == null || BlueprintBootstrap.BasicAmmunition == null)
                return order.Count;
            var items = FirearmUseEligibility.HeldFirearms(actor);
            if (items.Count == 0 || !order.Any(items.Contains) || !items.All(Hydrated)) return order.Count;
            var main = items[0];
            var off = items.Count > 1 ? items[1] : null;
            var info = Describe(actor, main);
            bool turn = TurnBased.Controllers.CombatController.IsInTurnBasedCombat();
            ExactEquippedFirearmContext firearm;
            string ignored;
            if (off == null && ExactEquippedFirearmResolver.TryResolve(actor.Descriptor, out firearm, out ignored))
            {
                // The cursor describes a new player order. It never claims one.
                var decision = EmptyFirearmAttackCommandPatch.SingleDecision(actor, firearm, true,
                    () => order.Any(item => !items.Contains(item)));
                if (decision == EmptyFirearmCommandDisposition.UseOther ||
                    !AutomaticAttackPolicy.SuppliesCommand(decision))
                {
                    int others = decision == EmptyFirearmCommandDisposition.UseOther ? order.Count(x => !items.Contains(x)) : 0;
                    if (single) others = Math.Min(1, others);
                    label = "×" + others + " · " + info.Label + "\n" +
                        T(AutomaticAttackPolicy.CurrentRefusal(decision, FirearmUseEligibility.MayFire(actor),
                            FirearmUseEligibility.ItemShotRefusal(actor, main) == CartridgeResolutionRuntime.DragonsBreathRouteReason,
                            info.Reason));
                    return others;
                }
                bool free = info.Action == EffectiveReloadAction.Free;
                bool shot = decision == EmptyFirearmCommandDisposition.QueueReload &&
                    info.Supply != SelectedCartridgeSupply.DragonsBreath &&
                    AutomaticAttackPolicy.CanFollowOpeningReload(free, info.Action == EffectiveReloadAction.Move,
                        turn, actor.HasStandardAction(), actor.HasFullRoundAction());
                if (decision == EmptyFirearmCommandDisposition.QueueReload && (!free || !shot))
                {
                    label = T(shot ? "Reload, then 1 shot" : "Reload only") + "\n" + info.Label;
                    return shot ? 1 : 0;
                }
            }
            var other = off == null ? null : Describe(actor, off);
            if (!FirearmUseEligibility.MayFire(actor))
            {
                int others = order.Count(x => !items.Contains(x));
                label = AttackPreviewText.Format(others, others > 0, info.Label, other?.Label,
                    AttackPreviewText.Limit(null, others > 0, false, false, null), T);
                return others;
            }
            var hands = order.Select(item => ReferenceEquals(item, main) ? PlannedAttackHand.Primary :
                off != null && ReferenceEquals(item, off) ? PlannedAttackHand.Secondary : PlannedAttackHand.Other).ToList();
            int stock = 0;
            var first = DualFirearmAttackRuntime.Resources(actor, main, true, false, true, ref stock);
            var second = DualFirearmAttackRuntime.Resources(actor, off, true, false, true, ref stock);
            var plan = DualFirearmAttackPlanPolicy.PlanFullAttack(hands, first, second, stock,
                first.LightningEligible || second.LightningEligible, GunChemistRuntime.Budget(actor, main, off));
            evaluated = plan;
            int count = single ? Math.Min(1, plan.AvailableCount) : plan.AvailableCount;
            string reason = null;
            if (count < order.Count && (!single || count == 0))
            {
                var limiting = plan.LimitedHand == PlannedAttackHand.Secondary ? other : info;
                ExactEquippedFirearmContext primary = null, secondary = null;
                bool dual = off != null && ExactEquippedFirearmResolver.TryResolveDualEarlyPistols(
                    actor.Descriptor, out primary, out secondary);
                reason = AttackPreviewText.Limit(plan, false,
                    dual && primary.EffectiveCondition == FirearmCondition.Wrecked,
                    dual && secondary.EffectiveCondition == FirearmCondition.Wrecked, limiting.Reason);
            }
            label = AttackPreviewText.Format(count, hands.Contains(PlannedAttackHand.Other),
                info.Label, other?.Label, reason, T);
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
                AppendHandDetails(__instance, ref __result);
            }
        }

        // The 2.1.7b palette template reads the blueprint's description directly.
        // Keep these lines on the current tooltip only. Blueprint-only views
        // have no caster and must not inherit the selected character's equipment.
        [HarmonyPatch(typeof(DescriptionTemplatesAbility), "AbilityDescription")]
        private static class PaletteTooltip
        {
            private static void Prefix(DescriptionBricksBox box, TooltipData data)
            {
                if (box == null || data == null) return;
                var ability = data.Ability?.Data ?? data.AbilityData;
                string lines = string.Empty;
                AppendHandDetails(ability, ref lines);
                if (lines.Length != 0)
                    box.Add(DescriptionTemplatesBase.Bricks.SimpleText).SetText(lines.TrimStart('\n'));
            }
        }

        private static void AppendHandDetails(AbilityData ability, ref string text)
        {
            var bp = ability?.Blueprint;
            if (bp == null || ability.Caster?.Unit?.Body == null || BlueprintBootstrap.BasicAmmunition == null) return;
            bool reload = ReferenceEquals(bp, BlueprintBootstrap.ReloadTestMusketAbility);
            bool scatter = bp.ComponentsArray?.Any(c => c is Scatter.ScatterShotAbilityLogic) == true;
            bool breath = bp.ComponentsArray?.Any(c => c is DragonsBreathConeAbilityLogic) == true;
            if (!reload && !scatter && !breath) return;
            var actor = ability.Caster.Unit;
            foreach (var item in FirearmUseEligibility.HeldFirearms(actor))
            {
                if (!Hydrated(item)) continue;
                var info = Describe(actor, item);
                text += "\n" + T(ReferenceEquals(actor.Body.PrimaryHand.MaybeWeapon, item) ?
                    "Main hand" : "Off hand") + " · " + item.Name + " · " + info.Label;
                if (scatter)
                {
                    var refusal = CartridgeResolutionRuntime.ScatterRefusal(item);
                    if (refusal != null) { text += " " + T(refusal); continue; }
                }
                if (breath && !CartridgeResolutionRuntime.HoldsDragonsBreath(item)) continue;
                var live = GunChemistRuntime.PreviewLayer(item);
                if (!reload && live != null && OrdnanceConversionDamage.ExchangesDamage(live.RiderFlags))
                    text += "\n" + T(AreaWarning(live.ModifierCode));
                if (reload && info.Supply == SelectedCartridgeSupply.DragonsBreath &&
                    GunChemistRuntime.DispellingArmed(actor.Descriptor) &&
                    (GunChemistRuntime.IntentArmed(actor.Descriptor) || GunChemistRuntime.InfuseFullAttackArmed(actor.Descriptor)))
                    text += "\n" + T(AreaWarning(GunChemistRuntime.ArmedModifier(actor.Descriptor)));
            }
        }

        private sealed class Estimate
        {
            internal UnitEntityData Actor;
            internal IEnumerable Attacks;
            internal string Label;
            internal List<ItemEntityWeapon> Order;
            internal ItemEntityWeapon Primary, Secondary;
            internal float Read;
            internal int Signature;
        }

        // Cheap invalidation for effects and stance changes. The bounded fallback
        // also covers other providers changing the earned list without a new fact.
        private static int Signature(UnitEntityData actor)
        {
            int value = actor.Body.AdditionalLimbs == null ? 0 : actor.Body.AdditionalLimbs.Count;
            unchecked
            {
                foreach (var buff in actor.Descriptor.Buffs.RawFacts)
                    value = value * 31 + RuntimeHelpers.GetHashCode(buff);
                foreach (var stance in actor.Descriptor.ActivatableAbilities.Enumerable)
                    if (stance.IsOn) value = value * 31 + RuntimeHelpers.GetHashCode(stance);
            }
            return value;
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
                reading.Read = UnityEngine.Time.realtimeSinceStartup;
                reading.Signature = Signature(reading.Actor);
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
                DesktopLabel.Clear();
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
                    AutomaticAttackPolicy.RefreshOrder(last.Signature, Signature(actor), UnityEngine.Time.realtimeSinceStartup, last.Read) ||
                    !ReferenceEquals(last.Primary, actor.Body.PrimaryHand.MaybeWeapon) ||
                    !ReferenceEquals(last.Secondary, actor.Body.SecondaryHand.MaybeWeapon))
                {
                    // RTwP normally skips the turn controller's initial estimate. Ask the engine
                    // once on acquisition of a new weapon, using its ordinary estimate path.
                    UnitAttack.EstimateFullAttacks(actor);
                    if (!Recent.TryGetValue(actor, out last)) return;
                }
                string label;
                Count(actor, last.Order, out label, single);
                if (label == null) return;
                text = label;
                if (!turn && !game.IsControllerGamepad) DesktopLabel.Observe(actor, label);
            }
        }

        // PCCursor.Update deliberately hides CursorTarget in normal real-time play.
        // Keep the hardware pointer and native targeting hierarchy untouched. Show
        // only the attack text that our normal cursor hook actually emitted.
        [HarmonyPatch(typeof(PCCursor), "Update")]
        private static class DesktopLabel
        {
            private static UnitEntityData source;
            private static string emitted;
            private static readonly FieldInfo Unit = AccessTools.Field(typeof(CursorController), "m_UnitData");
            private static RectTransform panel;
            private static TextMeshProUGUI caption;
            private static Canvas canvas;

            internal static void Observe(UnitEntityData actor, string value) { source = actor; emitted = value; }
            internal static void Clear() { source = null; emitted = null; }

            private static bool Visible(PCCursor cursor)
            {
                var game = Game.Instance;
                if (source == null || emitted == null || game == null || cursor.Text == null ||
                    game.IsControllerGamepad || TurnBased.Controllers.CombatController.IsInTurnBasedCombat() ||
                    cursor.Text.gameObject.activeInHierarchy || cursor.Text.text != emitted ||
                    !cursor.Text.gameObject.activeSelf || !Application.isFocused ||
                    game.DefaultPointerController == null || Kingmaker.Controllers.Clicks.PointerController.InGui ||
                    game.UI == null || game.UI.SelectionManagerPC == null ||
                    Kingmaker.UI.Group.GroupController.Instance?.FullScreenEnabled == true ||
                    game.CursorController == null || Unit == null) return false;
                var selected = game.UI.SelectionManagerPC.SelectedUnits;
                if (selected.Count != 1 || !ReferenceEquals(selected.First(), source)) return false;
                var target = Unit.GetValue(game.CursorController) as UnitEntityData;
                var hit = game.DefaultPointerController.PointerOn;
                return target != null && target.View != null && hit != null &&
                    hit.GetComponentInParent<Kingmaker.View.UnitEntityView>() == target.View &&
                    FirearmUseEligibility.HeldFirearm(source) != null;
            }

            private static void Postfix(PCCursor __instance)
            {
                if (source == null && panel == null) return;
                if (!Visible(__instance))
                {
                    if (panel != null && panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
                    return;
                }
                var root = __instance.GetComponentInParent<Canvas>() ?? __instance.Text.GetComponentsInParent<Canvas>(true).FirstOrDefault();
                if (root == null) return;
                root = root.rootCanvas;
                if (panel == null || canvas != root)
                {
                    if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
                    canvas = root;
                    panel = (RectTransform)new GameObject("KMG.AttackPreview", typeof(RectTransform), typeof(Image)).transform;
                    panel.SetParent(canvas.transform, false);
                    var background = panel.GetComponent<Image>();
                    background.raycastTarget = false;
                    background.color = new Color(0.065f, 0.052f, 0.042f, 0.94f);
                    var child = new GameObject("Label", typeof(RectTransform));
                    child.transform.SetParent(panel, false);
                    caption = child.AddComponent<TextMeshProUGUI>();
                    caption.raycastTarget = false;
                    caption.font = __instance.Text.font;
                    caption.fontSize = 18f;
                    caption.color = new Color(1f, .94f, .80f);
                    caption.alignment = TextAlignmentOptions.Left;
                    caption.enableWordWrapping = false;
                    var rect = caption.rectTransform;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = new Vector2(12, 8);
                    rect.offsetMax = -rect.offsetMin;
                }
                if (!panel.gameObject.activeSelf) panel.gameObject.SetActive(true);
                if (caption.text != emitted)
                {
                    caption.text = emitted;
                    panel.sizeDelta = new Vector2(Mathf.Ceil(caption.preferredWidth) + 26, Mathf.Ceil(caption.preferredHeight) + 18);
                }
                Vector2 point;
                var parent = (RectTransform)canvas.transform;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Input.mousePosition,
                    canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out point)) return;
                float w = panel.rect.width * .5f, h = panel.rect.height * .5f;
                var bounds = parent.rect;
                float x = point.x + w * 2 + 26 < bounds.xMax ? point.x + w + 22 : point.x - w - 22;
                panel.localPosition = new Vector3(Mathf.Clamp(x, bounds.xMin + w + 4, bounds.xMax - w - 4),
                    Mathf.Clamp(point.y - h, bounds.yMin + h + 4, bounds.yMax - h - 4), 0);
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
                DualFirearmAttackPlan plan;
                if (CountOrder(__instance.Executor, __result.Select(a => a.Weapon).ToList(), out ignored, false, out plan) != 1 ||
                    plan != null && !plan.Downgrade) return;
                Single.Invoke(__instance, new object[] { false });
                __result = new List<AttackHandInfo> { __result[0] };
            }
        }
    }
}
