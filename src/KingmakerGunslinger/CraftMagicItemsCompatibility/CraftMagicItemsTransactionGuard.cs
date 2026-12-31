using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.UI.Common;
using Kingmaker.UI.Log;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;

namespace KingmakerGunslinger.CraftMagicItemsCompatibility
{
    /// <summary>
    /// CMI takes payment first, replaces the item in a method that reports
    /// nothing, and then forgets a finished project. For items of this mod the
    /// guard refuses an unsafe operation before payment and afterwards looks at
    /// what is really there. A finished item or a complete project stays, also
    /// if an error followed. Anything less is undone: the original goes back to
    /// its place and the cost is returned. A finished project whose result
    /// cannot be handed over is kept. Other crafting is left alone.
    /// </summary>
    internal static class CraftMagicItemsTransactionGuard
    {
        private const BindingFlags Any = BindingFlags.Static |
            BindingFlags.Instance | BindingFlags.Public |
            BindingFlags.NonPublic;
        private const string RitualType = "bondedItemRitual";

        private static CraftMagicItemsContract _contract;
        private static FieldInfo _upgradeProjects;
        private static FieldInfo _creationProjects;
        private static FieldInfo _lastUpdated;
        private static FieldInfo _lastMessage;
        private static FieldInfo _bondOwnerItem;
        private static MethodInfo _playerInCapital;
        private static MethodInfo _getBond;
        private static PaymentScope _payment;
        private static ProjectScope _work;

        internal static MethodInfo WorkOnProjects { get; private set; }

        /// <summary>The provider's own log line, or null.</summary>
        internal static MethodInfo BattleLog { get; private set; }

        /// <summary>The first member the guard needs and this provider lacks,
        /// or null.</summary>
        internal static string Missing { get; private set; }

        internal static void Configure(CraftMagicItemsContract contract)
        {
            _contract = contract;
            Type main = contract.MainType;
            _upgradeProjects = main.GetField("ItemUpgradeProjects", Any);
            _creationProjects = main.GetField("ItemCreationProjects", Any);
            _playerInCapital = main.GetMethod("IsPlayerInCapital", Any, null,
                Type.EmptyTypes, null);
            _getBond = main.GetMethod("GetBondedItemComponentForCaster", Any,
                null, new[] { typeof(UnitDescriptor), typeof(bool) }, null);
            _bondOwnerItem = _getBond == null ? null :
                _getBond.ReturnType.GetField("ownerItem", Any);
            _lastUpdated = contract.CraftingTimerComponentType.GetField(
                "LastUpdated", Any);
            _lastMessage = contract.CraftingProjectDataType.GetField(
                "LastMessage", Any);
            MethodInfo[] work = main.GetMethods(Any).Where(value =>
                value.Name == "WorkOnProjects" && value.IsStatic &&
                value.GetParameters().Length == 2 &&
                value.GetParameters()[0].ParameterType ==
                    typeof(UnitDescriptor)).ToArray();
            WorkOnProjects = work.Length == 1 ? work[0] : null;
            MethodInfo[] log = main.GetMethods(Any).Where(value =>
                value.Name == "AddBattleLogMessage" && value.IsStatic &&
                value.ReturnType == typeof(void) &&
                value.GetParameters().Length >= 2).ToArray();
            BattleLog = log.Length == 1 ? log[0] : null;
            Missing = WorkOnProjects == null ? "WorkOnProjects"
                : _upgradeProjects == null ||
                    !typeof(IDictionary).IsAssignableFrom(
                        _upgradeProjects.FieldType) ? "ItemUpgradeProjects"
                : _creationProjects == null ||
                    !typeof(IList).IsAssignableFrom(
                        _creationProjects.FieldType) ? "ItemCreationProjects"
                : _lastUpdated == null || _lastUpdated.FieldType !=
                    typeof(TimeSpan) ? "CraftingTimerComponent.LastUpdated"
                : _lastMessage == null || _lastMessage.FieldType !=
                    typeof(string) ? "CraftingProjectData.LastMessage"
                : _bondOwnerItem == null || _bondOwnerItem.FieldType !=
                    typeof(ItemEntity) ? "BondedItemComponent.ownerItem"
                : _playerInCapital == null || _playerInCapital.ReturnType !=
                    typeof(bool) ? "IsPlayerInCapital" : null;
        }

        /// <summary>One press of a button that takes gold.</summary>
        internal sealed class PaymentScope
        {
            internal string Failure;
            internal long Money;
            internal readonly Dictionary<BlueprintItem, int> Materials =
                new Dictionary<BlueprintItem, int>();
            internal bool Delivered;
            internal bool Refused;
            // Only for an operation that can start a timed project.
            internal UnitEntityData Crafter;
            internal ItemEntity Upgrade;
            internal object[] Projects = new object[0];
            internal object ReplacedProject;
        }

        internal sealed class ProjectScope
        {
            internal object Timer;
            internal object[] Original;
            internal object[] Creations;
            internal readonly List<object> Held = new List<object>();
            internal readonly List<ItemEntity> Failed = new List<ItemEntity>();
            internal bool ResetClock;
            // "Finished" is said before the item is handed over. It waits here
            // until that has happened.
            internal object[] Announcement;
        }

        /// <summary>One item taking the place of another.</summary>
        internal sealed class ReplacementScope
        {
            internal ItemEntity Result;
            internal ItemEntity Source;
            internal ItemEnchantment[] ResultLayers;
            internal int ResultCount;
            internal int Owned;
            internal ItemsCollection Home;
            internal int Place;
            internal int SlotIndex;
            internal TimeSpan Time;
            internal ItemSlot Slot;
            internal readonly List<object> Bonds = new List<object>();
            internal bool Refused;
        }

        // ---- A button that takes gold ---------------------------------

        /// <summary>
        /// Before CMI shows its craft button. False means the button must not
        /// appear; the reason is shown in its place, so nothing is charged.
        /// </summary>
        internal static bool BeforeCraftControl(object[] arguments,
            out PaymentScope scope)
        {
            scope = null;
            BlueprintItem result = Argument<BlueprintItem>(arguments, 4);
            ItemEntity upgrade = Argument<ItemEntity>(arguments, 5);
            string refusal = CraftMagicItemsReflectionBridge.CraftRefusal(
                result as BlueprintItemWeapon, upgrade as ItemEntityWeapon,
                Missing);
            if (refusal != null)
            {
                _contract.MundaneUiAnchor.LabelRenderer.Invoke(null,
                    new object[] { refusal });
                return false;
            }
            if (Missing != null || !CraftMagicItemsReflectionBridge.Concerns(
                    upgrade, result)) return true;
            var current = new PaymentScope {
                Crafter = Argument<UnitEntityData>(arguments, 0),
                Upgrade = upgrade };
            current.Projects = Projects(current.Crafter);
            current.ReplacedProject = upgrade == null ? null :
                Upgrades()[upgrade];
            foreach (BlueprintItem material in Materials(arguments[2]))
                current.Materials[material] = Game.Instance.Player.Inventory
                    .Count(material);
            scope = BeginPayment(current, upgrade == null ? result.Name +
                " could not be crafted. The cost was returned." :
                upgrade.Name + " could not be upgraded safely. It is unchanged and the cost was returned.");
            return true;
        }

        /// <summary>Ends with <see cref="AfterPayment"/>.</summary>
        internal static PaymentScope BeginPayment(PaymentScope scope,
            string failure)
        {
            scope.Failure = failure;
            scope.Money = Game.Instance.Player.Money;
            return _payment = scope;
        }

        /// <summary>The operation was stopped or undone, so the provider must
        /// not announce it as done.</summary>
        internal static bool HasFailed
        { get { return _payment != null && _payment.Refused; } }

        /// <summary>Runs even if CMI throws. What was paid for is there, or the
        /// payment is returned.</summary>
        internal static void AfterPayment(PaymentScope scope)
        {
            if (scope == null) return;
            _payment = null;
            Player player = Game.Instance.Player;
            object[] started = Projects(scope.Crafter).Except(scope.Projects)
                .ToArray();
            bool complete = started.Length != 0 && started.All(project =>
                IsComplete(project, scope.Upgrade));
            long paid = scope.Money - player.Money;
            var used = scope.Materials.Select(value =>
                new KeyValuePair<BlueprintItem, int>(value.Key, value.Value -
                    player.Inventory.Count(value.Key))).Where(value =>
                        value.Value > 0).ToArray();
            if (CraftMagicItemsProjectPolicy.Settle(scope.Delivered, complete,
                    started.Length != 0, paid > 0 || used.Length != 0,
                    scope.Refused) != CraftMagicItemsPaymentOutcome.Undo)
                return;
            foreach (object project in started) Forget(project, scope);
            if (paid > 0) player.GainMoney(paid);
            foreach (KeyValuePair<BlueprintItem, int> material in used)
                player.Inventory.Add(material.Key, material.Value);
            Tell(scope.Failure);
        }

        private static bool IsComplete(object project, ItemEntity upgrade)
        {
            return _contract.ProjectResultItemField.GetValue(project) != null &&
                ReferenceEquals(_contract.ProjectUpgradeItemField.GetValue(
                    project), upgrade) && (upgrade == null ?
                Creations().Contains(project) :
                ReferenceEquals(Upgrades()[upgrade], project));
        }

        private static void Forget(object project, PaymentScope scope)
        {
            object timer = Timer(scope.Crafter);
            ((IList)_contract.TimerProjectsField.GetValue(timer)).Remove(
                project);
            Creations().Remove(project);
            if (scope.Upgrade == null || !ReferenceEquals(Upgrades()[
                    scope.Upgrade], project)) return;
            if (scope.ReplacedProject == null)
                Upgrades().Remove(scope.Upgrade);
            else Upgrades()[scope.Upgrade] = scope.ReplacedProject;
        }

        // ---- The replacement itself -----------------------------------

        /// <summary>
        /// Moves the records of this mod to the result and remembers where the
        /// original is. False means the provider must not replace anything.
        /// </summary>
        internal static bool BeforeReplacement(ItemEntity result,
            ItemEntity source, out ReplacementScope scope)
        {
            scope = null;
            if (!CraftMagicItemsReflectionBridge.Concerns(source,
                    result == null ? null : result.Blueprint)) return true;
            Player player = Game.Instance.Player;
            var current = new ReplacementScope { Result = result,
                Source = source };
            scope = current;
            try
            {
                if (result == null) throw new InvalidOperationException(
                    "The crafting mod made no item.");
                current.ResultLayers = result.Enchantments.ToArray();
                current.ResultCount = result.Count;
                current.Owned = player.Inventory.Count(result.Blueprint);
                // The provider also binds a new item to a caster whose bonded
                // item is missing, so this matters without an original too.
                if (Missing == null)
                    foreach (UnitEntityData unit in UIUtility.GetGroup(true))
                    {
                        object bond = _getBond.Invoke(null, new object[] {
                            unit.Descriptor, false });
                        if (bond != null && ReferenceEquals(
                                _bondOwnerItem.GetValue(bond), source))
                            current.Bonds.Add(bond);
                    }
                if (source == null) return true;
                string refusal = CraftMagicItemsReflectionBridge.ResultRefusal(
                    source.Blueprint as BlueprintItemWeapon,
                    result.Blueprint as BlueprintItemWeapon,
                    CraftMagicItemsConversionGuard.IsReforging ?
                        CraftedResultStage.Reforged :
                        CraftedResultStage.Crafted);
                if (refusal != null)
                    throw new InvalidOperationException(refusal);
                // In the capital the provider also finishes work on an item that
                // is no longer there. That would leave the original as well.
                if (_work != null && !IsReachable(source))
                    throw new InvalidOperationException(
                        "The original item is out of reach.");
                current.Home = source.Collection;
                current.Place = current.Home == null ? -1 :
                    current.Home.Items.IndexOf(source);
                current.SlotIndex = source.InventorySlotIndex;
                current.Time = source.Time;
                current.Slot = source.HoldingSlot;
                CraftMagicItemsReflectionBridge.TransferOwnedFirearmState(
                    result, source);
                return true;
            }
            catch (Exception exception)
            {
                current.Refused = true;
                RemoveTransferred(current);
                Fail(current, exception, true);
                return false;
            }
        }

        /// <summary>
        /// Runs even if the provider throws. A replacement that is complete
        /// counts, so the provider can finish its own bookkeeping and never
        /// hands the same item over twice. Anything less is put back. Returns
        /// the error the provider still has to see.
        /// </summary>
        internal static Exception AfterReplacement(ReplacementScope scope,
            Exception exception)
        {
            if (scope == null || scope.Refused) return exception;
            bool observed = _payment != null || _work != null;
            if (IsDelivered(scope))
            {
                if (_payment != null) _payment.Delivered = true;
                Announce();
                if (exception == null || !observed) return exception;
                Log("replacement.completed-after-error", "itemDelivered=true",
                    exception);
                return null;
            }
            bool restored = Restore(scope);
            Fail(scope, exception ?? new InvalidOperationException(
                "The crafting mod did not hand the new item over."), restored);
            return observed ? null : exception;
        }

        private static bool IsDelivered(ReplacementScope scope)
        {
            Player player = Game.Instance.Player;
            if (scope.Source == null)
                return player.Inventory.Count(scope.Result.Blueprint) >=
                    scope.Owned + scope.ResultCount;
            ItemsCollection now = scope.Result.Collection;
            return now != null && now.Contains(scope.Result) &&
                (ReferenceEquals(now, player.Inventory) ||
                    ReferenceEquals(now, player.SharedStash)) &&
                (scope.Home == null || !scope.Home.Contains(scope.Source)) &&
                (scope.Slot == null || ReferenceEquals(scope.Slot.MaybeItem,
                    scope.Result));
        }

        /// <summary>Puts the original back exactly where it was. The steps do
        /// not depend on each other's success, because the error may come from
        /// a listener that answers every change. The player reads one line
        /// about it, not each step.</summary>
        private static bool Restore(ReplacementScope scope)
        {
            using (new DisableBattleLog()) return RestoreSilently(scope);
        }

        private static bool RestoreSilently(ReplacementScope scope)
        {
            ItemEntity result = scope.Result, source = scope.Source;
            RemoveTransferred(scope);
            foreach (object bond in scope.Bonds)
                _bondOwnerItem.SetValue(bond, source);
            if (source == null) return true;
            ItemSlot.IgnoreLock.Retain();
            try
            {
                if (result.Collection != null)
                    Try(() => result.Collection.Remove(result));
                if (scope.Home != null && !scope.Home.Contains(source))
                    Try(() => scope.Home.Add(source, true));
                // Something else refuses the ordinary way. The item must not
                // be lost over that.
                if (scope.Home != null && !scope.Home.Contains(source))
                {
                    scope.Home.Items.Add(source);
                    source.Collection = scope.Home;
                }
                if (scope.Slot != null && !ReferenceEquals(
                        scope.Slot.MaybeItem, source))
                    Try(() => scope.Slot.InsertItem(source));
            }
            finally { ItemSlot.IgnoreLock.Release(); }
            if (scope.Home != null && scope.Home.Items.Remove(source))
                scope.Home.Items.Insert(Math.Min(scope.Place,
                    scope.Home.Items.Count), source);
            source.Time = scope.Time;
            if (scope.Slot == null) Try(() => source.SetSlotIndex(
                scope.SlotIndex));
            return result.Collection == null && ReferenceEquals(
                    source.Collection, scope.Home) &&
                (scope.Home == null || scope.Home.Contains(source)) &&
                (scope.Slot == null || ReferenceEquals(scope.Slot.MaybeItem,
                    source));
        }

        // A kept project tries again later. By then the original may have been
        // fired, so its result must not hold what was moved this time.
        private static void RemoveTransferred(ReplacementScope scope)
        {
            if (scope.Result == null || scope.ResultLayers == null) return;
            foreach (ItemEnchantment layer in scope.Result.Enchantments
                .Except(scope.ResultLayers).ToArray())
                Try(() => scope.Result.RemoveEnchantment(layer));
        }

        private static void Try(Action step)
        {
            try { step(); }
            catch (Exception exception)
            { Log("replacement.restore-step", "continued=true", exception); }
        }

        private static void Fail(ReplacementScope scope, Exception exception,
            bool restored)
        {
            if (_payment != null) _payment.Refused = true;
            else if (_work != null && scope.Result != null)
                _work.Failed.Add(scope.Result);
            if (_work != null) _work.Announcement = null;
            CraftMagicItemsReflectionBridge.ReportTransferFailure(exception,
                restored);
        }

        // ---- The provider's messages ----------------------------------

        /// <summary>False keeps a line back that is not true, or not yet.
        /// </summary>
        internal static bool MaySay(object[] arguments)
        {
            if (HasFailed) return false;
            if (_work == null || arguments == null || arguments.Length < 2 ||
                !(arguments[1] is ItemEntity) || !_work.Original.Any(project =>
                    ReferenceEquals(arguments[1], _contract
                        .ProjectResultItemField.GetValue(project)) &&
                    IsHandedOver(project))) return true;
            _work.Announcement = arguments.ToArray();
            return false;
        }

        private static bool IsHandedOver(object project)
        {
            return Concerns(project) && (int)_contract.ProjectProgressField
                    .GetValue(project) >= (int)_contract.ProjectTargetCostField
                    .GetValue(project) && !string.Equals(_contract
                        .ProjectItemTypeField.GetValue(project) as string,
                    RitualType, StringComparison.Ordinal);
        }

        private static void Announce()
        {
            object[] line = _work == null ? null : _work.Announcement;
            if (line == null) return;
            ProjectScope work = _work;
            work.Announcement = null;
            // The same call again, this time past the check above.
            _work = null;
            try { BattleLog.Invoke(null, line); }
            catch (Exception exception)
            { Log("completion-message", "itemDelivered=true", exception); }
            finally { _work = work; }
        }

        // ---- Timed projects -------------------------------------------

        /// <summary>
        /// Takes the projects that must wait out of the timer for one pass.
        /// CMI works on a copy of the list, so its other projects are normal.
        /// </summary>
        internal static void BeforeWork(UnitDescriptor caster,
            out ProjectScope scope)
        {
            scope = null;
            if (caster == null || caster.Unit == null) return;
            object timer = Timer(caster.Unit);
            IList projects = timer == null ? null :
                _contract.TimerProjectsField.GetValue(timer) as IList;
            if (projects == null || projects.Count == 0) return;
            var current = new ProjectScope { Timer = timer,
                Original = projects.Cast<object>().ToArray(),
                Creations = Creations().Cast<object>().ToArray() };
            foreach (object project in current.Original)
            {
                string message = HoldMessage(project, current.Original);
                if (message == null) continue;
                current.Held.Add(project);
                _lastMessage.SetValue(project, message);
                Tell(message);
            }
            // With nothing left CMI returns before it moves its clock. Waiting
            // days would then be paid out as work once the firearm is back.
            current.ResetClock = current.Held.Count == projects.Count &&
                (Game.Instance.Player.PartyCharacters.Contains(caster.Unit) ||
                    (bool)_playerInCapital.Invoke(null, null));
            // Known to the finalizer before anything leaves the list, so an
            // error from here on still puts every project back.
            scope = current;
            _work = current;
            foreach (object project in current.Held) projects.Remove(project);
        }

        /// <summary>Runs even if CMI throws, so no paid project is lost.</summary>
        internal static void AfterWork(ProjectScope scope)
        {
            if (scope == null) return;
            _work = null;
            IList projects = (IList)_contract.TimerProjectsField.GetValue(
                scope.Timer);
            foreach (object project in scope.Original)
            {
                bool failed = scope.Failed.Any(value => ReferenceEquals(value,
                    _contract.ProjectResultItemField.GetValue(project)));
                if (!failed && !scope.Held.Contains(project)) continue;
                // Back to its own place: CMI works through them in order.
                PutBack(projects, project, scope.Original);
                object input = _contract.ProjectUpgradeItemField.GetValue(
                    project);
                if (input != null) Upgrades()[input] = project;
                else PutBack(Creations(), project, scope.Creations);
                if (!failed) continue;
                string message = input == null ?
                    "The finished item could not be handed over. The project is kept; you can cancel it for a refund." :
                    "The finished item could not replace the original safely. The original is unchanged and the project is kept; you can cancel it for a refund.";
                _lastMessage.SetValue(project, message);
                Tell(message);
            }
            TimeSpan now = Game.Instance.Player.GameTime;
            if (scope.ResetClock &&
                (TimeSpan)_lastUpdated.GetValue(scope.Timer) < now)
                _lastUpdated.SetValue(scope.Timer, now);
        }

        private static void PutBack(IList list, object project,
            object[] original)
        {
            if (list.Contains(project)) return;
            int place = original.TakeWhile(value => !ReferenceEquals(value,
                project)).Count(list.Contains);
            list.Insert(place, project);
        }

        // ---- Saving and loading ---------------------------------------

        /// <summary>
        /// The stash is saved apart from the party, so a load gives a project
        /// for a stashed firearm a copy of it. Before each save the crafter
        /// writes down which stash item is meant.
        /// </summary>
        internal static void BeforePlayerSave()
        {
            ItemsCollection stash = Game.Instance.Player.SharedStash;
            foreach (UnitEntityData unit in UIUtility.GetGroup(true))
            {
                object[] projects = Projects(unit);
                var inputs = new List<StashedProjectInput>();
                for (int index = 0; index < projects.Length; index++)
                {
                    var input = _contract.ProjectUpgradeItemField.GetValue(
                        projects[index]) as ItemEntity;
                    if (CraftMagicItemsReflectionBridge.IsAnyFirearm(input) &&
                        ReferenceEquals(input.Collection, stash))
                        inputs.Add(new StashedProjectInput { Project = index,
                            Place = stash.Items.IndexOf(input),
                            StashCount = stash.Items.Count,
                            Blueprint = input.Blueprint.AssetGuid });
                }
                UnitPartStashedCraftingInputs part = inputs.Count != 0 ?
                    unit.Descriptor.Ensure<UnitPartStashedCraftingInputs>() :
                    unit.Descriptor.Get<UnitPartStashedCraftingInputs>();
                if (part != null) part.Record(inputs);
            }
        }

        /// <summary>
        /// After a load, points a project for a stashed firearm at the live
        /// item again. Runs once, before anything can be moved. Without a clear
        /// record the project waits and can be cancelled.
        /// </summary>
        internal static void AfterPlayerLoad()
        {
            ItemsCollection stash = Game.Instance.Player.SharedStash;
            UnitEntityData[] units = UIUtility.GetGroup(true).ToArray();
            object[] all = units.SelectMany(Projects).ToArray();
            var claims = new List<StashedInputClaim>();
            foreach (UnitEntityData unit in units)
            {
                var part = unit.Descriptor.Get<UnitPartStashedCraftingInputs>();
                if (part == null) continue;
                object[] projects = Projects(unit);
                foreach (StashedProjectInput saved in part.Take())
                {
                    if (saved.Project < 0 || saved.Project >= projects.Length)
                        continue;
                    var input = _contract.ProjectUpgradeItemField.GetValue(
                        projects[saved.Project]) as ItemEntity;
                    if (input != null && input.Collection != null &&
                        !IsReachable(input))
                        claims.Add(new StashedInputClaim(projects[
                            saved.Project], input, saved.Place,
                            saved.StashCount, saved.Blueprint));
                }
            }
            object[] found = CraftMagicItemsProjectPolicy.ResolveStashedInputs(
                claims, stash.Items.Cast<object>().ToArray(), value =>
                    ((ItemEntity)value).Blueprint.AssetGuid, value =>
                    all.FirstOrDefault(project => ReferenceEquals(value,
                        _contract.ProjectUpgradeItemField.GetValue(project))));
            for (int index = 0; index < found.Length; index++)
            {
                if (found[index] == null) continue;
                Upgrades().Remove(claims[index].Input);
                Upgrades()[found[index]] = claims[index].Project;
                _contract.ProjectUpgradeItemField.SetValue(
                    claims[index].Project, found[index]);
            }
        }

        // ---- Shared reads ---------------------------------------------

        private static bool IsReachable(ItemEntity item)
        {
            Player player = Game.Instance.Player;
            return ReferenceEquals(item.Collection, player.Inventory) ||
                ReferenceEquals(item.Collection, player.SharedStash);
        }

        private static bool Concerns(object project)
        {
            var result = _contract.ProjectResultItemField.GetValue(project) as
                ItemEntity;
            return CraftMagicItemsReflectionBridge.Concerns(
                _contract.ProjectUpgradeItemField.GetValue(project) as
                    ItemEntity, result == null ? null : result.Blueprint);
        }

        private static IDictionary Upgrades()
        { return (IDictionary)_upgradeProjects.GetValue(null); }

        private static IList Creations()
        { return (IList)_creationProjects.GetValue(null); }

        private static object Timer(UnitEntityData unit)
        {
            return unit == null ? null : _contract.GetCraftingTimer.Invoke(
                null, new object[] { unit.Descriptor, false });
        }

        private static object[] Projects(UnitEntityData unit)
        {
            object timer = Timer(unit);
            IList projects = timer == null ? null :
                _contract.TimerProjectsField.GetValue(timer) as IList;
            return projects == null ? new object[0] :
                projects.Cast<object>().ToArray();
        }

        private static string HoldMessage(object project, object[] all)
        {
            var input = _contract.ProjectUpgradeItemField.GetValue(project)
                as ItemEntityWeapon;
            if (!CraftMagicItemsReflectionBridge.IsAnyFirearm(input))
                return null;
            Player player = Game.Instance.Player;
            bool reachable = IsReachable(input);
            // An earlier project in this pass can also deliver a look-alike.
            bool lookAlike = player.Inventory.Concat(player.SharedStash)
                .Concat(all.Select(value => _contract.ProjectResultItemField
                    .GetValue(value) as ItemEntity))
                .Any(value => value != null && !ReferenceEquals(value, input) &&
                    ReferenceEquals(value.Blueprint, input.Blueprint));
            string refusal = reachable ? CraftMagicItemsReflectionBridge
                .TransferRefusal(input) : null;
            switch (CraftMagicItemsProjectPolicy.DecideProject(true,
                reachable, lookAlike, refusal))
            {
                case CraftMagicItemsProjectDecision.HoldMissingInput:
                    return all.Any(value => ReferenceEquals(input, _contract
                        .ProjectResultItemField.GetValue(value))) ?
                        "Waiting until the earlier work on " + input.Name +
                        " is finished." : "Waiting for the original " + input.Name +
                        ". Another firearm of the same kind is not used in its place. Bring it back, or cancel the project for a refund.";
                case CraftMagicItemsProjectDecision.HoldUnsafeTransfer:
                    return refusal;
                default:
                    return null;
            }
        }

        private static IEnumerable<BlueprintItem> Materials(object recipe)
        {
            FieldInfo spells = recipe == null ? null : recipe.GetType()
                .GetField("PrerequisiteSpells", Any);
            var values = spells == null ? null : spells.GetValue(recipe) as
                BlueprintAbility[];
            return values == null ? new BlueprintItem[0] : values
                .Where(value => value != null && value.MaterialComponent !=
                    null && value.MaterialComponent.Item != null)
                .Select(value => value.MaterialComponent.Item).Distinct()
                .ToArray();
        }

        private static T Argument<T>(object[] arguments, int index)
            where T : class
        {
            return arguments == null || arguments.Length <= index ? null :
                arguments[index] as T;
        }

        internal static void Tell(string message)
        {
            NativeCombatLog.Publish("craft-magic-items",
                "transaction-message.failed", message,
                "The crafting decision stands; only its log line failed.");
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Info(
                "craft-magic-items", "transaction.guarded", message);
        }

        private static void Log(string code, string message,
            Exception exception)
        {
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Failure(
                "craft-magic-items", code, message, exception);
        }
    }
}
