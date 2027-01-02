using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Items;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.EasternWeapons;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.WeaponIdentity;

namespace KingmakerGunslinger.CraftMagicItemsCompatibility
{
    /// <summary>
    /// The Supplement can also change an item's look and reforge it into
    /// another type. Both replace the item at once, and reforging takes the
    /// gold first. This guard says no before anything is paid, keeps the
    /// abilities and the history of a named weapon, and lets its preview name
    /// what the new type cannot use. An operation whose panel or members are
    /// not the known ones is declined for items of this mod before anything is
    /// paid; the other one and all other items are not affected. The original
    /// mod has neither operation, so nothing here is installed for it.
    /// </summary>
    internal static class CraftMagicItemsConversionGuard
    {
        private const BindingFlags Any = BindingFlags.Static |
            BindingFlags.Instance | BindingFlags.Public |
            BindingFlags.NonPublic;
        private const string KeepsLabel = "Keeps enchantments: ";
        private const string ReforgeKeepsLabel = "Keeps: ";
        private const string Unnamed = "(unnamed)";
        // The provider's own word for "write no description".
        private const string NoDescription = "null";

        private static MethodInfo _label;
        private static ConversionScope _reforge;
        private static bool _reforgePreview;
        private static bool _abilityFailureLogged;

        internal static MethodInfo Reforge { get; private set; }
        internal static MethodInfo Transmute { get; private set; }
        internal static MethodInfo RenderReforge { get; private set; }
        internal static MethodInfo RenderTransmute { get; private set; }
        internal static MethodInfo TransmuteGroup { get; private set; }
        internal static MethodInfo FindSourceRecipe { get; private set; }
        internal static MethodInfo BuildBlueprint { get; private set; }
        internal static MethodInfo Button { get; private set; }

        /// <summary>Every method of the provider that may be one of the two
        /// operations, also when its shape is not the known one.</summary>
        internal static MethodInfo[] Operations { get; private set; }

        /// <summary>Why reforging, or changing the look, is declined for items
        /// of this mod: the first missing member or changed panel, or null.
        /// </summary>
        internal static string ReforgeOff { get; private set; }
        internal static string TransmuteOff { get; private set; }

        /// <summary>A panel could not be guarded after all.</summary>
        internal static void TurnOff(bool reforge, string reason)
        {
            if (reforge) ReforgeOff = ReforgeOff ?? reason;
            else TransmuteOff = TransmuteOff ?? reason;
        }

        /// <summary>The provider's identity builder takes a description.
        /// </summary>
        internal static bool KeepsDescriptions { get; private set; }

        internal static bool IsReforging { get { return _reforge != null; } }

        internal sealed class ConversionScope
        {
            internal BlueprintItemEquipment Target;
            internal string DescriptionKey;
            internal bool OwnSource;
            internal CraftMagicItemsTransactionGuard.PaymentScope Payment;
        }

        internal static void Configure(CraftMagicItemsContract contract)
        {
            Type main = contract.MainType;
            Operations = main.GetMethods(Any).Where(value => value.IsStatic &&
                !value.ContainsGenericParameters && (value.Name ==
                    "ReforgeItem" || value.Name == "TransmuteItemAppearance"))
                .ToArray();
            ReforgeOff = TransmuteOff = null;
            Reforge = Transmute = BuildBlueprint = null;
            KeepsDescriptions = contract.BuildCustomRecipeGuid.GetParameters()
                .Any(value => value.Name == "descriptionId" &&
                    value.ParameterType == typeof(string));
            if (Operations.Length == 0) return;
            _label = contract.MundaneUiAnchor.LabelRenderer;
            Reforge = Find(main, "ReforgeItem", typeof(void),
                typeof(ItemEntity), typeof(BlueprintItemEquipment),
                typeof(List<BlueprintItemEnchantment>), typeof(int));
            Transmute = Find(main, "TransmuteItemAppearance", typeof(void),
                typeof(ItemEntity), typeof(BlueprintItemEquipment));
            RenderReforge = Find(main, "RenderReforgeSection", typeof(void));
            RenderTransmute = Find(main, "RenderTransmuteSection",
                typeof(void));
            TransmuteGroup = Find(main, "GetTransmuteGroup", typeof(string),
                typeof(BlueprintItemEquipment));
            FindSourceRecipe = Find(main, "FindSourceRecipe",
                contract.RecipeDataType, typeof(string),
                typeof(BlueprintItem));
            Button = Find(_label.DeclaringType, "RenderButton", typeof(bool),
                typeof(string), typeof(bool));
            BuildBlueprint = Only(contract.BlueprintPatcherType, value =>
                value.Name == "ApplyRecipeItemBlueprintPatch" &&
                value.ReturnType == typeof(string) &&
                value.GetParameters().Length == 2 &&
                value.GetParameters()[0].ParameterType ==
                    typeof(BlueprintItemEquipment));
            string shared = Button == null ? "RenderButton" :
                CraftMagicItemsTransactionGuard.BattleLog == null ?
                    "AddBattleLogMessage" :
                CraftMagicItemsTransactionGuard.BondsOff;
            ReforgeOff = Reforge == null ? "ReforgeItem"
                : RenderReforge == null ? "RenderReforgeSection"
                : FindSourceRecipe == null ? "FindSourceRecipe"
                : BuildBlueprint == null ? "ApplyRecipeItemBlueprintPatch"
                : KeepsDescriptions ? shared
                : "BuildCustomRecipeItemGuid.descriptionId";
            TransmuteOff = Transmute == null ? "TransmuteItemAppearance"
                : RenderTransmute == null ? "RenderTransmuteSection"
                : TransmuteGroup == null ? "GetTransmuteGroup" : shared;
        }

        private static MethodInfo Find(Type owner, string name, Type result,
            params Type[] parameters)
        {
            MethodInfo value = owner.GetMethod(name, Any, null, parameters,
                null);
            return value != null && value.IsStatic && value.ReturnType ==
                result ? value : null;
        }

        private static MethodInfo Only(Type owner,
            Func<MethodInfo, bool> match)
        {
            MethodInfo[] values = owner.GetMethods(Any).Where(match).Take(2)
                .ToArray();
            return values.Length == 1 ? values[0] : null;
        }

        // ---- Before anything is paid ----------------------------------

        /// <summary>
        /// Without every member the guard needs, a weapon of this mod could
        /// lose its history or its round, so the operation is declined whole.
        /// </summary>
        private static string ReforgeRefusal(ItemEntity item,
            BlueprintItemEquipment target)
        {
            if (ReforgeOff != null && CraftMagicItemsReflectionBridge.Concerns(
                    item, target))
                return item.Name + " cannot be reforged with this version of the crafting mod.";
            return CraftMagicItemsReflectionBridge.ReforgeRefusal(
                item as ItemEntityWeapon, target as BlueprintItemWeapon);
        }

        /// <summary>Stands in for the reforge button. The refusal takes its
        /// place, so the reason is read before any gold is spent.</summary>
        internal static bool ReforgeButton(string label, bool expandWidth,
            ItemEntity item, BlueprintItemEquipment target)
        {
            string refusal = ReforgeRefusal(item, target);
            if (refusal != null)
            {
                Label(refusal);
                return false;
            }
            BlueprintItemWeapon named = CraftMagicItemsReflectionBridge
                .NamedAncestor(item);
            if (named != null && Grants(named).Any())
                Label("Keeps: the ability of " + named.Name);
            return (bool)Button.Invoke(null,
                new object[] { label, expandWidth });
        }

        internal static bool TransmuteButton(string label, bool expandWidth,
            ItemEntity item, BlueprintItemEquipment target)
        {
            string refusal = TransmuteRefusal(item);
            if (refusal == null) return (bool)Button.Invoke(null,
                new object[] { label, expandWidth });
            Label(refusal);
            return false;
        }

        /// <summary>The provider lists every enchantment on the item, also
        /// the hidden ones that hold a firearm's round, damage and owner.
        /// </summary>
        internal static void EnchantmentLabel(string label, ItemEntity item)
        {
            if (item != null && item.Enchantments.Any(value => IsHidden(
                    value.Blueprint)))
                label = KeepsLabel + string.Join(", ", item.Enchantments
                    .Where(value => !IsHidden(value.Blueprint))
                    .Select(value => string.IsNullOrEmpty(
                        value.Blueprint.Name) ? Unnamed :
                        value.Blueprint.Name).ToArray());
            Label(label);
        }

        /// <summary>The same list for reforging. There the provider reads the
        /// blueprint, whose only hidden entry is the eastern proficiency rule.
        /// It does nothing on another type.</summary>
        internal static void ReforgeLabel(string label, ItemEntity item)
        {
            var weapon = item == null ? null :
                item.Blueprint as BlueprintItemWeapon;
            int at = weapon != null && weapon.Enchantments.Any(IsHidden) ?
                label.IndexOf(Unnamed, StringComparison.Ordinal) : -1;
            if (at >= 0)
            {
                string rest = label.Remove(at, Unnamed.Length);
                label = rest.Substring(at).StartsWith(", ",
                        StringComparison.Ordinal) ? rest.Remove(at, 2) :
                    at == ReforgeKeepsLabel.Length ? rest.Insert(at,
                        "no enchantments") : rest.Remove(at - 2, 2);
            }
            Label(label);
        }

        private static bool IsHidden(BlueprintItemEnchantment value)
        {
            return FirearmInternalEnchantmentPresentation.IsInternalMarker(
                    value) || value != null && value.ComponentsArray != null &&
                value.ComponentsArray.Any(component => component is
                    EasternWeaponProficiencyPenaltyComponent);
        }

        private static string TransmuteRefusal(ItemEntity item)
        {
            if (TransmuteOff != null && CraftMagicItemsReflectionBridge
                    .Concerns(item, null))
                return item.Name + " cannot change its look with this version of the crafting mod.";
            return CraftMagicItemsReflectionBridge.IsAnyFirearm(item) ?
                CraftMagicItemsReflectionBridge.TransferRefusal(
                    (ItemEntityWeapon)item) : null;
        }

        /// <summary>An operation of an unknown shape: nothing of this mod may
        /// go in.</summary>
        internal static bool MayRunUnknown(string operation,
            object[] arguments)
        {
            object known = (arguments ?? new object[0]).FirstOrDefault(value =>
                CraftMagicItemsReflectionBridge.Concerns(value as ItemEntity,
                    value as BlueprintItem));
            if (known == null) return true;
            var item = known as ItemEntity;
            CraftMagicItemsTransactionGuard.Tell((item == null ?
                ((BlueprintItem)known).Name : item.Name) + (operation ==
                "ReforgeItem" ? " cannot be reforged" :
                " cannot change its look") +
                " with this version of the crafting mod.");
            return false;
        }

        private static void Label(string text)
        { _label.Invoke(null, new object[] { text }); }

        // ---- Around the change itself ---------------------------------

        internal static bool BeforeReforge(ItemEntity item,
            BlueprintItemEquipment target, out ConversionScope scope)
        {
            scope = null;
            string refusal = ReforgeRefusal(item, target);
            if (refusal != null)
            {
                CraftMagicItemsTransactionGuard.Tell(refusal);
                return false;
            }
            if (!CraftMagicItemsReflectionBridge.Concerns(item, target))
                return true;
            BlueprintItemWeapon named = CraftMagicItemsReflectionBridge
                .NamedAncestor(item);
            scope = new ConversionScope { Target = target,
                DescriptionKey = named == null ? null :
                    ReforgedWeaponIdentity.KeyFor(named.AssetGuid),
                OwnSource = named != null || CraftMagicItemsReflectionBridge
                    .IsOwnType(item),
                Payment = CraftMagicItemsTransactionGuard.BeginPayment(
                    new CraftMagicItemsTransactionGuard.PaymentScope(),
                    item.Name + " could not be reforged safely.") };
            _reforge = scope;
            return true;
        }

        /// <summary>Runs even if the provider throws.</summary>
        internal static void AfterReforge(ConversionScope scope)
        {
            if (scope == null) return;
            _reforge = null;
            CraftMagicItemsTransactionGuard.AfterPayment(scope.Payment);
        }

        internal static bool BeforeTransmute(ItemEntity item,
            out CraftMagicItemsTransactionGuard.PaymentScope scope)
        {
            scope = null;
            string refusal = TransmuteRefusal(item);
            if (refusal != null)
            {
                CraftMagicItemsTransactionGuard.Tell(refusal);
                return false;
            }
            if (CraftMagicItemsReflectionBridge.Concerns(item, null))
                scope = CraftMagicItemsTransactionGuard.BeginPayment(
                    new CraftMagicItemsTransactionGuard.PaymentScope(),
                    item.Name + " could not change its look safely.");
            return true;
        }

        /// <summary>
        /// The provider hands on the description of the source item. A named
        /// weapon hands on the key that names it instead, which stays readable
        /// after upgrades replaced its text. Other weapons of this mod describe
        /// the rules of their own type, so they take the new type's text. Later
        /// the provider's window leaves the description off for every further
        /// quality, and the key with it, so the key is handed on there too.
        /// </summary>
        internal static void ReforgedDescription(string originalGuid,
            ref string descriptionId)
        {
            if (descriptionId == NoDescription)
            {
                BlueprintItemWeapon named = CraftMagicItemsReflectionBridge
                    .ReforgedFrom(originalGuid);
                if (named != null) descriptionId = ReforgedWeaponIdentity
                    .KeyFor(named.AssetGuid);
                return;
            }
            ConversionScope scope = _reforge;
            if (scope != null && scope.OwnSource &&
                scope.Target.AssetGuid == originalGuid)
                descriptionId = scope.DescriptionKey;
        }

        /// <summary>
        /// Two named weapons grant their ability through the item instead of
        /// an enchantment, and a reforged item is built from the plain new
        /// type. It gets the original's own grant back whenever it is built,
        /// also after a load.
        /// </summary>
        internal static void RestoreNamedAbility(
            BlueprintItemEquipment blueprint, string craftedGuid)
        {
            try
            {
                var weapon = blueprint as BlueprintItemWeapon;
                BlueprintItemWeapon named = weapon == null ? null :
                    CraftMagicItemsReflectionBridge.ReforgedFrom(craftedGuid);
                if (named == null) return;
                BlueprintComponent[] current = weapon.ComponentsArray ??
                    new BlueprintComponent[0];
                BlueprintComponent[] missing = Grants(named)
                    .Where(value => !current.Contains(value)).ToArray();
                if (missing.Length != 0) weapon.ComponentsArray =
                    current.Concat(missing).ToArray();
            }
            catch (Exception exception)
            {
                // An item must still load without its named ability.
                ModContext context;
                if (_abilityFailureLogged || !ModContext.TryGet(out context))
                    return;
                _abilityFailureLogged = true;
                context.Logger.Failure("craft-magic-items",
                    "reforged-ability.failed", "itemKept=true", exception);
            }
        }

        private static IEnumerable<BlueprintComponent> Grants(
            BlueprintItemWeapon named)
        {
            return (named.ComponentsArray ?? new BlueprintComponent[0])
                .Where(value => value is AddFactToEquipmentWielder);
        }

        // ---- The provider's preview -----------------------------------

        internal static void EnterReforgePreview() { _reforgePreview = true; }
        internal static void ExitReforgePreview() { _reforgePreview = false; }

        /// <summary>
        /// The provider leaves off an enchantment whose recipe does not fit
        /// the new type. Its lookup returns no recipe at all for a quality of
        /// this mod, and no recipe means "keep". The firearm-only recipe never
        /// fits such a type, so the provider lists the quality as left off.
        /// </summary>
        internal static void PreviewRecipe(string enchantmentId,
            BlueprintItem target, ref object recipe)
        {
            if (_reforgePreview && recipe == null)
                recipe = CraftMagicItemsReflectionBridge.RecipeThatDoesNotFit(
                    enchantmentId, target as BlueprintItemWeapon);
        }

        /// <summary>
        /// Firearms borrow the engine category of crossbows. By category the
        /// provider would give a crossbow a musket's look and sounds, and the
        /// other way round. Its own rule is "the same type", so a firearm is
        /// grouped by its exact type.
        /// </summary>
        internal static string AppearanceGroup(
            BlueprintItemEquipment blueprint, string group)
        {
            var weapon = blueprint as BlueprintItemWeapon;
            // The blow with a pistol's butt is a rule item, never a look.
            if (Feats.FirearmCrossbowFeatIsolation.IsMeleeStandIn(weapon))
                return null;
            return group != null && CraftMagicItemsRegistrationCatalog
                .IsFirearm(weapon) ? group + ":" + weapon.Type.AssetGuid :
                group;
        }

        // ---- Seams in the provider's two panels -----------------------

        /// <summary>Hands the selected item and target of a panel to this
        /// guard's own button. Nothing else in the panel changes.</summary>
        internal static IEnumerable<CodeInstruction> ReforgePanel(
            IEnumerable<CodeInstruction> source)
        {
            return Transpile(source, Reforge, "ReforgeButton",
                ReforgeKeepsLabel, "ReforgeLabel");
        }

        internal static IEnumerable<CodeInstruction> TransmutePanel(
            IEnumerable<CodeInstruction> source)
        {
            return Transpile(source, Transmute, "TransmuteButton", KeepsLabel,
                "EnchantmentLabel");
        }

        private static IEnumerable<CodeInstruction> Transpile(
            IEnumerable<CodeInstruction> source, MethodInfo action,
            string buttonName, string keeps, string labelName)
        {
            List<CodeInstruction> values = source.ToList();
            int call = Single(values, value =>
                CraftMagicItemsMundaneUiTranspiler.IsCallTo(value, action),
                "action");
            int first = call - action.GetParameters().Length;
            int button = Single(values, value =>
                CraftMagicItemsMundaneUiTranspiler.IsCallTo(value, Button),
                "button");
            if (first <= button || Enumerable.Range(first, call - first).Any(
                    index => CraftMagicItemsMundaneUiTranspiler.LocalIndex(
                        values[index], true) < 0))
                throw Changed("arguments");
            CodeInstruction item = values[first], target = values[first + 1];
            int text = Single(values, value => value.opcode ==
                OpCodes.Ldstr && string.Equals(value.operand as string,
                    keeps, StringComparison.Ordinal), "label");
            int render = values.FindIndex(text, value =>
                CraftMagicItemsMundaneUiTranspiler.IsCallTo(value, _label));
            if (render < 0 || render >= button) throw Changed("label");
            values[render].operand = Own(labelName);
            values.Insert(render, Copy(item));
            button++;
            values[button].operand = Own(buttonName);
            values.Insert(button, Copy(target));
            values.Insert(button, Copy(item));
            return values;
        }

        private static MethodInfo Own(string name)
        { return typeof(CraftMagicItemsConversionGuard).GetMethod(name, Any); }

        private static CodeInstruction Copy(CodeInstruction source)
        { return new CodeInstruction(source.opcode, source.operand); }

        private static int Single(List<CodeInstruction> values,
            Predicate<CodeInstruction> match, string check)
        {
            int index = values.FindIndex(match);
            if (index < 0 || values.FindLastIndex(match) != index)
                throw Changed(check);
            return index;
        }

        private static InvalidOperationException Changed(string check)
        {
            return new InvalidOperationException(
                "Craft Magic Items conversion panel changed: " + check);
        }
    }
}
