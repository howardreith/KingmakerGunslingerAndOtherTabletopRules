using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules.Abilities;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Spells.Teleportation
{
    // Inventory-backed strategic sources. Genuine scroll items — including
    // compatible crafted variants — are discovered through verified item type
    // and canonical spell association, never display names. Native player
    // characters share one party inventory; stock is counted once per distinct
    // collection. Reader eligibility is evaluated per reader and per spell
    // through the native scroll pathway: the spell appearing in one of the
    // reader's class spell lists (no knowledge/preparation/slot requirement),
    // or a trained Use Magic Device skill for a legitimate uncertain attempt.
    internal static class TeleportationScrollAdapter
    {
        internal sealed class ScrollGroup
        {
            internal string Id;
            internal TeleportSpellKind Spell;
            internal int CasterLevel;
            internal int SpellLevel;
            internal BlueprintItemEquipmentUsable Representative;
            internal readonly List<ItemEntity> Items = new List<ItemEntity>();
            // Summed when the group is collected; a group never outlives the call that collected it.
            internal int Stock;
        }

        internal static IReadOnlyList<TeleportCastSourceSnapshot> Enumerate(Player player)
        {
            var result = new List<TeleportCastSourceSnapshot>();
            if (player == null || BlueprintBootstrap.Teleportation == null ||
                !ModContext.TryGet(out var context) || !context.FeatureModules.Active.TeleportationSpells)
                return result;
            var party = player.Party.ToArray();
            var groups = CollectGroups(player);
            foreach (var reader in party)
            {
                int order = Array.IndexOf(party, reader);
                foreach (var group in groups)
                {
                    // Per-reader, per-spell native eligibility.
                    if (!IsReader(reader, group)) continue;
                    result.Add(new TeleportCastSourceSnapshot(reader.UniqueId, order,
                        reader.CharacterName,
                        group.Representative.AssetGuid, "Scroll", group.Spell, TeleportCastSourceKind.Scroll,
                        group.SpellLevel, group.CasterLevel, group.Stock,
                        TeleportCastSourceFacts.ActiveParty | TeleportCastSourceFacts.LivingAvailableCaster |
                        TeleportCastSourceFacts.ScrollStock | TeleportCastSourceFacts.ExactSpell |
                        TeleportCastSourceFacts.RealResource,
                        TeleportScrollReaderAdapter.Read(reader, group.Items[0]), group.Id,
                        !group.Items[0].IsSpendCharges ? TeleportScrollCostKind.Reusable :
                            group.Items[0].Charges > 1 || group.Representative.RestoreChargesOnRest ? TeleportScrollCostKind.Charge : TeleportScrollCostKind.Scroll,
                        group.Items[0].Charges, reader.Descriptor.State.Features.HandOfMagusDan));
                }
            }
            return result;
        }

        // The verified association a genuine scroll ACTIVATES: the item's actual
        // Ability must be one of the canonical strategic spells. A CopyScroll
        // teaching association is accepted only when it teaches the exact same
        // canonical spell the item activates — a teaching-only or mismatched
        // association never authorizes an unrelated native effect followed by
        // teleportation. Any other charged item type is ignored.
        internal static TeleportSpellKind? AssociatedSpell(BlueprintItem item)
        {
            var usable = item as BlueprintItemEquipmentUsable;
            if (usable == null || usable.Type != UsableItemType.Scroll || usable.Ability == null) return null;
            var spells = BlueprintBootstrap.Teleportation;
            if (spells == null) return null;
            var activated = KindFor(usable.Ability, spells);
            if (activated == null) return null;
            foreach (var copy in usable.ComponentsArray.OfType<Kingmaker.Blueprints.Items.Components.CopyScroll>())
            {
                var taught = KindFor(copy.CustomSpell, spells);
                if (taught != null && taught != activated) return null;
            }
            return activated;
        }

        // The material equivalence contract between scroll variants: two items
        // aggregate into one choice only when their native activation behavior
        // is identical — same canonical spell, caster level, item spell level
        // and charge/consumption model. Anything else is a materially different
        // variant.
        private static bool SameContract(BlueprintItemEquipmentUsable left, BlueprintItemEquipmentUsable right)
        {
            return left.CasterLevel == right.CasterLevel && left.SpellLevel == right.SpellLevel &&
                left.SpendCharges == right.SpendCharges && left.Charges == right.Charges &&
                left.RestoreChargesOnRest == right.RestoreChargesOnRest &&
                left.RequireUMDIfCasterHasNoSpellInSpellList == right.RequireUMDIfCasterHasNoSpellInSpellList &&
                string.Equals(BlueprintContract(left), BlueprintContract(right), StringComparison.Ordinal);
        }

        private static string BlueprintContract(BlueprintItemEquipmentUsable scroll)
        {
            // Unknown item components retain their own blueprint identity.
            // CopyScroll is teaching metadata, already checked against Ability.
            bool ordinary = scroll.ComponentsArray.All(value => value is Kingmaker.Blueprints.Items.Components.CopyScroll);
            return string.Join(":", new[] { scroll.Ability.AssetGuid, scroll.CasterLevel.ToString(System.Globalization.CultureInfo.InvariantCulture),
                scroll.SpellLevel.ToString(System.Globalization.CultureInfo.InvariantCulture), scroll.SpendCharges.ToString(),
                scroll.Charges.ToString(System.Globalization.CultureInfo.InvariantCulture), scroll.RestoreChargesOnRest.ToString(),
                scroll.RequireUMDIfCasterHasNoSpellInSpellList.ToString(), ordinary ? "ordinary" : scroll.AssetGuid });
        }
        private static string ItemContract(ItemEntity item)
        {
            bool enchanted = item.EnchantmentsCollection != null && item.EnchantmentsCollection.Enumerable.Any();
            return "scroll:" + BlueprintContract((BlueprintItemEquipmentUsable)item.Blueprint) + ":" +
                item.Charges.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + item.IsIdentified +
                (enchanted ? ":item:" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(item).ToString("X8") : "");
        }

        internal static bool MatchesContract(BlueprintItemEquipmentUsable item, ScrollGroup group)
        {
            return SameContract(item, group.Representative);
        }

        private static TeleportSpellKind? KindFor(Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility ability, TeleportationSpellBlueprintSet spells)
        {
            if (ability == null) return null;
            if (ReferenceEquals(ability, spells.Teleport)) return TeleportSpellKind.Teleport;
            if (ReferenceEquals(ability, spells.GreaterTeleport)) return TeleportSpellKind.GreaterTeleport;
            if (ReferenceEquals(ability, spells.WordOfRecall)) return TeleportSpellKind.WordOfRecall;
            return null;
        }

        // Equivalent variants (same spell and caster level) aggregate into one
        // row; materially different caster levels stay distinguishable. The
        // representative identity is stable: the project's standard scroll when
        // present, otherwise the lowest blueprint GUID in the group.
        private static List<ScrollGroup> CollectGroups(Player player)
        {
            var groups = new List<ScrollGroup>();
            var seen = new HashSet<ItemsCollection>();
            foreach (var unit in player.Party)
            {
                if (unit == null || unit.Inventory == null || !seen.Add(unit.Inventory)) continue;
                foreach (var entity in unit.Inventory)
                {
                    if (entity == null || entity.Count <= 0) continue;
                    var kind = AssociatedSpell(entity.Blueprint);
                    if (kind == null) continue;
                    var usable = (BlueprintItemEquipmentUsable)entity.Blueprint;
                    if (usable.SpendCharges && entity.Charges <= 0) continue;
                    string contract = ItemContract(entity);
                    var group = groups.FirstOrDefault(value => value.Spell == kind.Value && value.Id == contract && MatchesContract(usable, value));
                    if (group == null)
                    {
                        group = new ScrollGroup { Id = contract, Spell = kind.Value, CasterLevel = usable.CasterLevel,
                            SpellLevel = usable.SpellLevel, Representative = usable };
                        groups.Add(group);
                    }
                    if (!group.Items.Contains(entity)) group.Items.Add(entity);
                }
            }
            foreach (var group in groups)
            {
                var blueprints = group.Items.Select(value => value.Blueprint).OfType<BlueprintItemEquipmentUsable>().Distinct().ToArray();
                group.Representative = blueprints.FirstOrDefault(value => IsStandardScroll(value, group.Spell)) ??
                    blueprints.OrderBy(value => value.AssetGuid, StringComparer.Ordinal).First();
                group.SpellLevel = group.Representative.SpellLevel;
                group.Stock = group.Items.Sum(value => value.Count);
            }
            return groups;
        }

        private static bool IsStandardScroll(BlueprintItem item, TeleportSpellKind kind)
        {
            var scrolls = BlueprintBootstrap.TeleportationScrolls;
            return scrolls != null && ReferenceEquals(item,
                kind == TeleportSpellKind.Teleport ? scrolls.Teleport :
                kind == TeleportSpellKind.GreaterTeleport ? scrolls.GreaterTeleport : scrolls.WordOfRecall);
        }

        internal static int GroupStock(Player player, TeleportCastSourceSnapshot snapshot)
        {
            if (player == null || snapshot == null) return 0;
            var group = CollectGroups(player).SingleOrDefault(value => snapshot.ScrollGroupId != null ? value.Id == snapshot.ScrollGroupId :
                value.Spell == snapshot.Spell && value.Representative.AssetGuid == snapshot.BookId);
            return group == null ? 0 : group.Stock;
        }

        internal static TeleportationScrollCastSource Resolve(TeleportCastSourceSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Kind != TeleportCastSourceKind.Scroll) return null;
            var player = Game.Instance == null ? null : Game.Instance.Player;
            if (player == null) return null;
            var groups = CollectGroups(player);
            var group = groups.FirstOrDefault(value => value.Spell == snapshot.Spell &&
                (snapshot.ScrollGroupId != null ? value.Id == snapshot.ScrollGroupId :
                    string.Equals(value.Representative.AssetGuid, snapshot.BookId, StringComparison.Ordinal)));
            if (group == null || !group.Items.Any(value => value.Count > 0)) return null;
            // Deterministic binding: first item in traveling-party order, then
            // collection order. Equivalent stacks aggregate; the choice stays
            // within the aggregated variant group.
            var seen = new HashSet<ItemsCollection>();
            foreach (var unit in player.Party)
            {
                if (unit == null || unit.Inventory == null || !seen.Add(unit.Inventory)) continue;
                foreach (var entity in unit.Inventory)
                {
                    if (entity == null || entity.Count <= 0) continue;
                    var usable = entity.Blueprint as BlueprintItemEquipmentUsable;
                    if (usable == null || AssociatedSpell(usable) != snapshot.Spell || !MatchesContract(usable, group))
                        continue;
                    // The bound item's material metadata must match what the
                    // snapshot promised: the exact variant group, never a
                    // silent substitution.
                    if (usable.CasterLevel != snapshot.CasterLevel || usable.SpellLevel != snapshot.SpellLevel ||
                        ItemContract(entity) != group.Id) continue;
                    return new TeleportationScrollCastSource(snapshot, entity);
                }
            }
            return null;
        }

        // Native reader eligibility for one spell group: the spell appears in
        // one of the reader's class spell lists (the same check the native
        // inventory UI performs), or the reader has the native UMD skill for a
        // legitimate uncertain attempt. No knowledge, preparation, slot or
        // spellbook is required beyond what native activation itself needs.
        internal static bool IsReader(Kingmaker.EntitySystem.Entities.UnitEntityData unit, ScrollGroup group)
        {
            return group != null && group.Items.Count > 0 && TeleportScrollReaderAdapter.Eligible(unit, group.Items[0]);
        }

        internal static Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbility AbilityFor(ScrollGroup group)
        {
            var spells = BlueprintBootstrap.Teleportation;
            return spells == null ? null :
                group.Spell == TeleportSpellKind.Teleport ? spells.Teleport :
                group.Spell == TeleportSpellKind.GreaterTeleport ? spells.GreaterTeleport : spells.WordOfRecall;
        }

        // Counted once per distinct collection; blueprint-association based so
        // crafted variants aggregate with the standard stock.
        internal static int Stock(IReadOnlyList<Kingmaker.EntitySystem.Entities.UnitEntityData> party, BlueprintItem blueprint)
        {
            int total = 0;
            var counted = new HashSet<ItemsCollection>();
            foreach (var unit in party)
            {
                if (unit == null || unit.Inventory == null || !counted.Add(unit.Inventory)) continue;
                foreach (var entity in unit.Inventory)
                    if (entity != null && entity.Count > 0 && ReferenceEquals(entity.Blueprint, blueprint))
                        total += entity.Count;
            }
            return total;
        }
    }

    internal sealed class TeleportationScrollCastSource
    {
        private readonly TeleportCastSourceSnapshot _snapshot;
        private readonly ItemEntity _item;
        internal TeleportCastSourceSnapshot Snapshot { get { return _snapshot; } }
        internal ItemEntity Item { get { return _item; } }
        internal TeleportationScrollCastSource(TeleportCastSourceSnapshot snapshot, ItemEntity item)
        {
            if (snapshot == null || item == null) throw new ArgumentNullException("snapshot/item");
            _snapshot = snapshot; _item = item;
        }
        internal BlueprintItemEquipmentUsable Scroll { get { return (BlueprintItemEquipmentUsable)_item.Blueprint; } }
        internal Kingmaker.EntitySystem.Entities.UnitEntityData Reader
        {
            get
            {
                var player = Game.Instance == null ? null : Game.Instance.Player;
                return player == null ? null : player.AllCharacters.SingleOrDefault(value =>
                    value != null && value.UniqueId == _snapshot.CasterId);
            }
        }
        internal ITeleportCastResource Capture() { return new TeleportationScrollCastResource(this); }
    }

    // One component owns consumption through the native activation boundary:
    // ItemEntity.TryUseFromInventory binds the actual reader and item, runs the
    // native eligibility checks and the RuleCastSpell rulebook event (including
    // a genuine UMD roll when the reader needs one), and consumes exactly one
    // scroll through the native Spend path on a successful activation. The
    // adapter never removes items itself.
    internal sealed class TeleportationScrollCastResource : ITeleportCastResource
    {
        private readonly TeleportationScrollCastSource _source;
        private readonly ItemEntity _item;
        private readonly ItemsCollection _collection;
        private readonly int _beforeCharges;
        private readonly int _beforeCount;
        private readonly int _beforeStock;
        private int _spendAttempted;
        private int _restoreAttempted;
        private TeleportActivationOutcome _activation = TeleportActivationOutcome.NotAttempted;
        private object _activationEvidence;
        private bool _attributedNativeOutcome;

        internal TeleportationScrollCastResource(TeleportationScrollCastSource source)
        {
            _source = source ?? throw new ArgumentNullException("source");
            _item = source.Item;
            _collection = _item.Collection;
            if (_collection == null) throw new InvalidOperationException("The bound scroll item left its inventory.");
            _beforeCharges = _item.Charges;
            _beforeCount = _item.Count;
            _beforeStock = CurrentStock();
        }

        internal TeleportActivationOutcome Activation { get { return _activation; } }
        internal object ActivationEvidence { get { return _activationEvidence; } }
        internal int NativeEventCount { get; private set; }
        internal string ActualReaderId { get; private set; }
        internal bool RequiredUmd { get; private set; }

        internal bool ChargeOnlySpent { get { return _beforeStock == CurrentStock() && ObserveExpenditure() == TeleportExpenditure.ExactlyOne; } }
        public TeleportActivationOutcome ActivationOutcome { get { return _activation; } }

        public void Spend()
        {
            if (_spendAttempted > 0) throw new InvalidOperationException("One scroll can be activated once per request.");
            _spendAttempted++;
            var reader = _source.Reader;
            if (reader == null || !reader.Descriptor.State.CanAct || _item.Count <= 0 || _item.Collection == null)
            {
                _activation = TeleportActivationOutcome.RefusedUnspent;
                _activationEvidence = new { stage = "pre-activation", readerPresent = reader != null };
                return;
            }
            var observer = new TeleportScrollActivationObserver();
            Kingmaker.PubSubSystem.EventBus.Subscribe(observer);
            bool attempted;
            bool preservationPossible = reader.Descriptor.State.Features.HandOfMagusDan && _item is ItemEntityUsable;
            using (var authorization = TeleportationScrollActivationGate.Authorization.TryOpen(reader, _item))
            {
                try
                {
                    // The exact native boundary the inventory context action
                    // reaches: temporary SourceItem fact, native availability
                    // checks (the strategic caster checker passes ONLY inside
                    // this authorization), the RuleCastSpell event (with the UMD
                    // roll when required), native delivery and native
                    // consumption on success. The authorization is released on
                    // every path, including exceptions.
                    attempted = _item.TryUseFromInventory(reader, new Kingmaker.Utility.TargetWrapper(reader));
                }
                finally
                {
                    Kingmaker.PubSubSystem.EventBus.Unsubscribe(observer);
                    _attributedNativeOutcome = observer.Event != null &&
                        ReferenceEquals(observer.Event.Spell.Caster, reader.Descriptor) && ReferenceEquals(observer.Event.Spell.SourceItem, _item);
                }
            }
            TeleportExpenditure expenditure = ObserveExpenditure();
            // Attribution: the observed rulebook event must belong to THIS
            // reader activating THIS item; an unrelated nested RuleCastSpell is
            // never accepted as this request's result.
            bool attributed = observer.Event != null &&
                ReferenceEquals(observer.Event.Spell.Caster, reader.Descriptor) &&
                ReferenceEquals(observer.Event.Spell.SourceItem, _item);
            if (!attributed) observer.MarkUnattributed();
            if (observer.Event == null || !attributed)
            {
                // The native path refused the activation before any rulebook event.
                _activation = expenditure == TeleportExpenditure.None ?
                    TeleportActivationOutcome.RefusedUnspent : TeleportActivationOutcome.FailedSpent;
            }
            else if (observer.Event.IsUMDFailed)
            {
                // A failed UMD check is a rules failure: no consumption, no teleport.
                _activation = expenditure == TeleportExpenditure.None ? TeleportActivationOutcome.RefusedUnspent : TeleportActivationOutcome.FailedSpent;
            }
            else if (!observer.Event.Success)
            {
                // A failed cast keeps the native consumption; no teleport, no refund.
                _activation = TeleportActivationOutcome.FailedSpent;
            }
            else if (attempted && observer.EventCount == 1 && expenditure == TeleportExpenditure.None &&
                (!_item.IsSpendCharges || preservationPossible && observer.PreservationRollCount == 1 && observer.PreservationRoll <= 25))
                _activation = TeleportActivationOutcome.SucceededPreserved;
            else _activation = TeleportActivationOutcome.Succeeded;
            NativeEventCount = observer.EventCount;
            ActualReaderId = observer.Event == null ? null : observer.Event.Initiator.UniqueId;
            RequiredUmd = observer.Event != null && observer.Event.UseMagicDeviceCheck != null;
            _activationEvidence = new { attempted, observer.Success, observer.IsUMDFailed,
                observer.UmdRoll, umdDC = observer.UmdDc, nativeEvents = observer.EventCount,
                actualReaderId = observer.Event == null ? null : observer.Event.Initiator.UniqueId,
                actualScrollId = observer.Event == null || observer.Event.Spell.SourceItem == null ? null : observer.Event.Spell.SourceItem.Blueprint.AssetGuid,
                preservationPossible, observer.PreservationRollCount, observer.PreservationRoll,
                expenditure = expenditure.ToString() };
        }

        public TeleportExpenditure ObserveExpenditure()
        {
            int delta = _beforeStock - CurrentStock();
            if (delta == 1 && _beforeCharges == 1 &&
                (_beforeCount == 1 && _item.Collection == null && _item.Charges == 0 ||
                 ReferenceEquals(_collection, _item.Collection) && _item.Count == _beforeCount - 1 && _item.Charges == 1))
                return TeleportExpenditure.ExactlyOne;
            if (delta != 0 || !ReferenceEquals(_collection, _item.Collection) || _item.Count != _beforeCount)
                return TeleportExpenditure.Ambiguous;
            int charges = _beforeCharges - _item.Charges;
            return charges == 1 ? TeleportExpenditure.ExactlyOne : charges == 0 ? TeleportExpenditure.None : TeleportExpenditure.Ambiguous;
        }

        public bool RestoreAndVerifyExactResource()
        {
            if (_restoreAttempted > 0) return ObserveExpenditure() == TeleportExpenditure.None;
            // A native activation already attributed its consumption; a later
            // technical exception never refunds a legitimate native debit.
            if (_attributedNativeOutcome || _activation == TeleportActivationOutcome.Succeeded ||
                _activation == TeleportActivationOutcome.SucceededPreserved || _activation == TeleportActivationOutcome.FailedSpent)
                return false;
            if (_spendAttempted == 0 || ObserveExpenditure() != TeleportExpenditure.ExactlyOne) return false;
            _restoreAttempted++;
            if (ChargeOnlySpent) _item.Charges = _beforeCharges;
            else if (_item.Collection == null && _beforeCount == 1 && _item.Count == 1)
            { _item.Charges = _beforeCharges; _collection.Add(_item, true); }
            else if (ReferenceEquals(_collection, _item.Collection) && _item.Count == _beforeCount - 1)
            { _item.IncrementCount(1); _item.Charges = _beforeCharges; }
            else return false;
            // Reuse the exact captured item, preserving its remaining charges,
            // enchantments and other metadata; never grant a fresh blueprint copy.
            return ObserveExpenditure() == TeleportExpenditure.None;
        }

        public object Evidence()
        {
            return new { kind = "scroll", scrollId = _item.Blueprint.AssetGuid, readerId = _source.Snapshot.CasterId,
                boundChargesBefore = _beforeCharges, boundChargesNow = _item.Charges, boundCountBefore = _beforeCount, boundCountNow = _item.Count,
                stockBefore = _beforeStock, stockNow = CurrentStock(),
                spendAttempted = _spendAttempted, restoreAttempted = _restoreAttempted,
                activation = _activation.ToString(), activationEvidence = _activationEvidence };
        }

        private int CurrentStock()
        {
            var player = Game.Instance == null ? null : Game.Instance.Player;
            return player == null ? 0 : TeleportationScrollAdapter.Stock(player.Party, _item.Blueprint);
        }
    }

    // Request-local rulebook observer around exactly one native activation.
    internal sealed class TeleportScrollActivationObserver :
        Kingmaker.PubSubSystem.IGlobalRulebookHandler<RuleCastSpell>,
        Kingmaker.PubSubSystem.IGlobalRulebookHandler<Kingmaker.RuleSystem.Rules.RuleRollDice>
    {
        internal RuleCastSpell Event { get; private set; }
        internal int EventCount { get; private set; }
        internal bool Attributed { get; private set; }
        internal void MarkUnattributed() { Attributed = false; }
        internal bool? Success { get { return Event == null ? (bool?)null : Event.Success; } }
        internal bool IsUMDFailed { get { return Event != null && Event.IsUMDFailed; } }
        internal int? UmdRoll
        { get { return Event == null || Event.UseMagicDeviceCheck == null ? (int?)null : Event.UseMagicDeviceCheck.RollResult; } }
        internal int? UmdDc
        { get { return Event == null || Event.UseMagicDeviceCheck == null ? (int?)null : (int)Event.UseMagicDeviceCheck.DC; } }
        internal int PreservationRollCount { get; private set; }
        internal int? PreservationRoll { get; private set; }
        public void OnEventAboutToTrigger(Kingmaker.RuleSystem.Rules.RuleRollDice evt) { }
        public void OnEventDidTrigger(Kingmaker.RuleSystem.Rules.RuleRollDice evt)
        {
            // SpendCharges runs after the completed native cast, as its own
            // top-level d100 event. Nested spell-effect dice cannot authorize a waiver.
            if (Event == null || !ReferenceEquals(evt.Initiator, Event.Initiator) || EventCount != 1 ||
                evt.DiceFormula.Rolls != 1 || evt.DiceFormula.Dice != Kingmaker.RuleSystem.DiceType.D100 ||
                Game.Instance.Rulebook.Context.EventStack.Count() != 1) return;
            PreservationRollCount++; PreservationRoll = (int)evt.Result;
        }
        public void OnEventAboutToTrigger(RuleCastSpell evt) { }
        public void OnEventDidTrigger(RuleCastSpell evt)
        { EventCount++; if (Event == null) { Event = evt; Attributed = true; } }
    }
}
