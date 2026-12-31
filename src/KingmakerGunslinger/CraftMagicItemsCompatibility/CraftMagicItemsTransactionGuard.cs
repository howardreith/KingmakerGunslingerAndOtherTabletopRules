using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Diagnostics;

namespace KingmakerGunslinger.CraftMagicItemsCompatibility
{
    /// <summary>
    /// CMI takes payment first, replaces the item in a method that reports
    /// nothing, and then forgets a finished project. This guard refuses an
    /// unsafe firearm upgrade before payment, returns the payment if the final
    /// transfer still fails, and keeps a timed project whose own firearm is out
    /// of reach or cannot be replaced safely. Only firearms are affected.
    /// </summary>
    internal static class CraftMagicItemsTransactionGuard
    {
        private const BindingFlags Any = BindingFlags.Static |
            BindingFlags.Instance | BindingFlags.Public |
            BindingFlags.NonPublic;

        private static CraftMagicItemsContract _contract;
        private static FieldInfo _upgradeProjects;
        private static FieldInfo _lastUpdated;
        private static FieldInfo _lastMessage;
        private static MethodInfo _playerInCapital;
        private static PaymentScope _payment;
        private static ProjectScope _work;

        internal static MethodInfo WorkOnProjects { get; private set; }

        /// <summary>The first member the timed-project guard needs and this
        /// provider lacks, or null.</summary>
        internal static string Missing { get; private set; }

        internal static void Configure(CraftMagicItemsContract contract)
        {
            _contract = contract;
            Type main = contract.MainType;
            _upgradeProjects = main.GetField("ItemUpgradeProjects", Any);
            _playerInCapital = main.GetMethod("IsPlayerInCapital", Any, null,
                Type.EmptyTypes, null);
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
            Missing = WorkOnProjects == null ? "WorkOnProjects"
                : _upgradeProjects == null ||
                    !typeof(IDictionary).IsAssignableFrom(
                        _upgradeProjects.FieldType) ? "ItemUpgradeProjects"
                : _lastUpdated == null || _lastUpdated.FieldType !=
                    typeof(TimeSpan) ? "CraftingTimerComponent.LastUpdated"
                : _lastMessage == null || _lastMessage.FieldType !=
                    typeof(string) ? "CraftingProjectData.LastMessage"
                : _playerInCapital == null || _playerInCapital.ReturnType !=
                    typeof(bool) ? "IsPlayerInCapital" : null;
        }

        internal sealed class PaymentScope
        {
            internal long Money;
            internal readonly Dictionary<BlueprintItem, int> Materials =
                new Dictionary<BlueprintItem, int>();
            internal bool TransferFailed;
            internal string Failure;
        }

        internal sealed class ProjectScope
        {
            internal object Timer;
            internal object[] Original;
            internal readonly List<object> Held = new List<object>();
            internal readonly List<ItemEntity> Failed = new List<ItemEntity>();
            internal bool ResetClock;
        }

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
            if (!CraftMagicItemsReflectionBridge.IsAnyFirearm(upgrade))
                return true;
            scope = BeginPayment("The firearm could not be upgraded safely. It is unchanged and the cost was returned.");
            foreach (BlueprintItem material in Materials(arguments[2]))
                scope.Materials[material] = Game.Instance.Player.Inventory
                    .Count(material);
            return true;
        }

        /// <summary>Ends with <see cref="AfterCraftControl"/>, which returns
        /// the payment and shows the message if the transfer failed.</summary>
        internal static PaymentScope BeginPayment(string failure)
        {
            return _payment = new PaymentScope {
                Money = Game.Instance.Player.Money, Failure = failure };
        }

        /// <summary>The replacement was stopped, so the provider must not
        /// announce it as done.</summary>
        internal static bool HasFailedTransfer
        { get { return _payment != null && _payment.TransferFailed; } }

        /// <summary>Runs even if CMI throws, so a scope never leaks.</summary>
        internal static void AfterCraftControl(PaymentScope scope)
        {
            if (scope == null) return;
            _payment = null;
            if (!scope.TransferFailed) return;
            long paid = scope.Money - Game.Instance.Player.Money;
            if (paid > 0) Game.Instance.Player.GainMoney(paid);
            foreach (KeyValuePair<BlueprintItem, int> material in
                scope.Materials)
            {
                int used = material.Value - Game.Instance.Player.Inventory
                    .Count(material.Key);
                if (used > 0) Game.Instance.Player.Inventory.Add(material.Key,
                    used);
            }
            Tell(scope.Failure);
        }

        internal static void ReportTransferFailure(ItemEntity result)
        {
            if (_payment != null) _payment.TransferFailed = true;
            else if (_work != null && result != null) _work.Failed.Add(result);
        }

        /// <summary>
        /// Takes the projects that must wait out of the timer for one pass.
        /// CMI works on a copy of the list, so its other projects are normal.
        /// </summary>
        internal static void BeforeWork(UnitDescriptor caster,
            out ProjectScope scope)
        {
            scope = null;
            if (caster == null || caster.Unit == null) return;
            object timer = _contract.GetCraftingTimer.Invoke(null,
                new object[] { caster, false });
            IList projects = timer == null ? null :
                _contract.TimerProjectsField.GetValue(timer) as IList;
            if (projects == null || projects.Count == 0) return;
            var current = new ProjectScope { Timer = timer,
                Original = projects.Cast<object>().ToArray() };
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
            var index = (IDictionary)_upgradeProjects.GetValue(null);
            foreach (object project in scope.Original)
            {
                bool failed = scope.Failed.Any(value => ReferenceEquals(value,
                    _contract.ProjectResultItemField.GetValue(project)));
                if ((!failed && !scope.Held.Contains(project)) ||
                    projects.Contains(project)) continue;
                // Back to its own place: CMI works through them in order.
                int place = scope.Original.TakeWhile(value =>
                    !ReferenceEquals(value, project)).Count(
                        projects.Contains);
                projects.Insert(place, project);
                object input = _contract.ProjectUpgradeItemField.GetValue(
                    project);
                if (input != null) index[input] = project;
                if (!failed) continue;
                const string message = "The finished firearm could not replace the original safely. The project is kept; you can cancel it for a refund.";
                _lastMessage.SetValue(project, message);
                Tell(message);
            }
            TimeSpan now = Game.Instance.Player.GameTime;
            if (scope.ResetClock &&
                (TimeSpan)_lastUpdated.GetValue(scope.Timer) < now)
                _lastUpdated.SetValue(scope.Timer, now);
        }

        /// <summary>
        /// After a load, points a project for a stashed firearm at the live
        /// item again. Runs once, before anything can be moved.
        /// </summary>
        internal static void AfterPlayerLoad()
        {
            var stash = Game.Instance.Player.SharedStash;
            ItemEntity[] live = stash.ToArray();
            var index = (IDictionary)_upgradeProjects.GetValue(null);
            foreach (UnitEntityData unit in UIUtility.GetGroup(true))
            {
                object timer = _contract.GetCraftingTimer.Invoke(null,
                    new object[] { unit.Descriptor, false });
                IList projects = timer == null ? null :
                    _contract.TimerProjectsField.GetValue(timer) as IList;
                if (projects == null) continue;
                foreach (object project in projects)
                {
                    var input = _contract.ProjectUpgradeItemField.GetValue(
                        project) as ItemEntity;
                    if (!CraftMagicItemsReflectionBridge.IsAnyFirearm(input) ||
                        input.Collection == null ||
                        ReferenceEquals(input.Collection, stash) ||
                        ReferenceEquals(input.Collection,
                            Game.Instance.Player.Inventory)) continue;
                    int place = CraftMagicItemsProjectPolicy
                        .FindReloadedPlace(input, input.Collection.ToArray(),
                            live, SameSavedItem);
                    if (place < 0) continue;
                    index.Remove(input);
                    index[live[place]] = project;
                    _contract.ProjectUpgradeItemField.SetValue(project,
                        live[place]);
                }
            }
        }

        private static bool SameSavedItem(ItemEntity left, ItemEntity right)
        {
            return ReferenceEquals(left.Blueprint, right.Blueprint) &&
                left.Count == right.Count && left.Time == right.Time &&
                left.Enchantments.Select(value => value.Blueprint)
                    .SequenceEqual(right.Enchantments.Select(value =>
                        value.Blueprint));
        }

        private static string HoldMessage(object project, object[] all)
        {
            var input = _contract.ProjectUpgradeItemField.GetValue(project)
                as ItemEntityWeapon;
            if (!CraftMagicItemsReflectionBridge.IsAnyFirearm(input))
                return null;
            Player player = Game.Instance.Player;
            bool reachable = ReferenceEquals(input.Collection,
                    player.Inventory) || ReferenceEquals(input.Collection,
                    player.SharedStash);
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
                    return "Waiting for the original " + input.Name +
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
    }
}
