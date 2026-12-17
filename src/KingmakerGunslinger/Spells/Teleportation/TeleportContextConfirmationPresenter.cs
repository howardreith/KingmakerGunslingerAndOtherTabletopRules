using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Globalmap.Blueprints;
using Kingmaker.PubSubSystem;
using Kingmaker.UI;
using TMPro;
using UnityEngine;

namespace KingmakerGunslinger.Spells.Teleportation
{
    // Diagnostics handle for a synchronously settled direct cast; the presenter
    // component itself is destroyed immediately after settlement.
    internal sealed class TeleportDirectCastOutcome
    {
        internal TeleportCastTransaction Transaction;
        internal TeleportationCastExecution Execution;
        internal int Frame;
    }

    // A component only for the lifetime of one native confirmation. The static
    // reference is an overlap guard, never a spell/ledger/campaign source of truth.
    internal sealed class TeleportContextConfirmationPresenter : MonoBehaviour
    {
        private static TeleportContextConfirmationPresenter _current;
        private TeleportationConfirmationSurface _surface;
        private bool _opened;
        private bool _direct;
        private WorldMapPointSpellAction _action;
        private TeleportationWorldMapContext _openedContext;
        private Kingmaker.UnitLogic.Spellbook _openedBook;
        private Kingmaker.Items.ItemEntity _openedScrollItem;
        private Action<DialogMessageBoxBase.BoxButton> _callback;
        private TeleportFamiliarity _familiarity;
        private bool _settled;
        private readonly List<GameObject> _sectionRules = new List<GameObject>();
        private bool _sectionsDecorated;
        private static readonly FieldInfo MessageLabelField = typeof(DialogMessageBox).GetField("m_Messagelabel", BindingFlags.Instance | BindingFlags.NonPublic);
        internal IReadOnlyList<GameObject> SectionRules { get { return _sectionRules.ToArray(); } }
        internal TeleportCastTransaction Transaction { get; private set; }
        internal TeleportationCastExecution Execution { get; private set; }
        internal string Message { get; private set; }
        internal static bool Pending { get { return _current != null; } }
        internal static TeleportContextConfirmationPresenter Current { get { return _current; } }
        // The most recent settled direct cast, for structured diagnostics only.
        internal static TeleportDirectCastOutcome LastDirectCast { get; private set; }
        // Guarded fixtures reset the diagnostics handle before invoking a row.
        internal static void ResetDirectCastDiagnostics() { LastDirectCast = null; }
        internal static bool CanOpen { get { return !Pending && TeleportationConfirmationSurface.Available() != null; } }
        // Per-action executability: an unrelated active modal blocks everything;
        // a merely unavailable confirmation presenter blocks only confirmed
        // spells, so Greater Teleport stays usable without letting ordinary
        // Teleport bypass its confirmation.
        internal static bool CanExecute(WorldMapPointSpellAction action)
        {
            return action != null && TeleportBeginPolicy.CanExecuteAction(Pending,
                TeleportationConfirmationSurface.UnrelatedModalShown(),
                TeleportationConfirmationSurface.Available() != null, action.Source.Spell);
        }
        // Rows compose when at least one offered action can execute.
        internal static bool CanBegin(IReadOnlyList<WorldMapPointSpellAction> actions)
        {
            if (actions == null) return false;
            return TeleportBeginPolicy.OffersAnyAction(Pending,
                TeleportationConfirmationSurface.UnrelatedModalShown(),
                TeleportationConfirmationSurface.Available() != null,
                actions.Select(value => value == null ? (TeleportSpellKind)(-1) : value.Source.Spell).ToArray());
        }
        // One entry point for every destination action. Greater Teleport and Recall cast
        // immediately; ordinary Teleport opens its owned native confirmation.
        internal static void Begin(WorldMapPointSpellAction action, TeleportationWorldMapContext context, ITeleportationRolls qualificationRolls = null)
        {
            if (!CanExecute(action) || context == null || !context.Usable) return;
            var point = ResourcesLibrary.TryGetBlueprint<BlueprintLocation>(action.Destination.Id);
            var fresh = TeleportationWorldMapAdapter.Compose(context, point).SingleOrDefault(value => value.Key == action.Key);
            if (fresh == null) { Unavailable(action, context); return; }
            if (!fresh.ReaderResolved)
            {
                TeleportationCombatLog.Publish(TeleportationText.Get("ScrollReaderUnsupported",
                    "The party’s current effects make it unclear who has the best chance of using this scroll. Nothing was spent."), TeleportTransactionState.Invalidated);
                return;
            }
            if (TeleportBeginPolicy.IsDirect(fresh.Source.Spell)) OpenDirect(fresh, context, qualificationRolls);
            else Open(fresh, context, qualificationRolls);
        }

        internal static void Unavailable(WorldMapPointSpellAction action, TeleportationWorldMapContext context)
        {
            if (TeleportationConfirmationSurface.UnrelatedModalShown()) return;
            string message = context != null && context.Usable && action.Source.Kind == TeleportCastSourceKind.Scroll &&
                TeleportationScrollAdapter.GroupStock(context.Player, action.Source) > 0 &&
                !TeleportationScrollAdapter.Enumerate(context.Player).Any(value =>
                    WorldMapPointSpellActionComposer.ScrollKey(value) == WorldMapPointSpellActionComposer.ScrollKey(action.Source)) ?
                string.Format(CultureInfo.CurrentCulture, TeleportationText.Get("ScrollNoReader",
                    "No one in the party can use the Scroll of {0}. Nothing was spent."),
                    TeleportContextPresentation.SpellName(action.Source.Spell, TeleportationText.Get)) :
                TeleportationText.Get("SourceUnavailable", "This spell or scroll is no longer available. Nothing was spent.");
            TeleportationCombatLog.Publish(message, TeleportTransactionState.Invalidated);
        }

        internal static void Open(WorldMapPointSpellAction action, TeleportationWorldMapContext context, ITeleportationRolls qualificationRolls = null)
        {
            if (!CanExecute(action) || context == null || !context.Usable) return;
            var surface = TeleportationConfirmationSurface.Available();
            if (surface == null) return;
            Kingmaker.UnitLogic.Spellbook openedBook = null;
            Kingmaker.Items.ItemEntity openedScrollItem = null;
            if (action.Source.Kind == TeleportCastSourceKind.Scroll)
            {
                var scroll = TeleportationScrollAdapter.Resolve(action.Source);
                if (scroll == null || !action.ReaderResolved) return;
                openedScrollItem = scroll.Item;
            }
            else
            {
                var source = TeleportationSpellbookAdapter.Resolve(action.Source);
                if (source == null) return;
                openedBook = source.Book;
            }
            var self = surface.Host.AddComponent<TeleportContextConfirmationPresenter>();
            try
            {
                self._surface = surface;
                self._action = action;
                self._openedContext = context;
                self._openedBook = openedBook;
                self._openedScrollItem = openedScrollItem;
                self._familiarity = TeleportationCastExecution.FamiliarityFor(context, action.Destination.Id);
                self.Transaction = new TeleportCastTransaction(action);
                self.Execution = qualificationRolls == null ? new TeleportationCastExecution() : new TeleportationCastExecution(qualificationRolls);
                self.Message = TeleportContextPresentation.Confirmation(action, self._familiarity, TeleportationText.Get);
                self._callback = self.Closed;
                _current = self;
                EventBus.RaiseEvent<IDialogMessageBoxUIHandler>(handler => handler.HandleOpen(self.Message,
                    DialogMessageBoxBase.BoxType.Dialog, self._callback,
                    action.Source.Kind == TeleportCastSourceKind.Scroll ? TeleportationText.Get("ConfirmScroll", "Use Scroll") :
                        TeleportationText.Get("Confirm", "Cast"), TeleportationText.Get("Cancel", "Cancel"), null, null));
                self._opened = true;
                if (!surface.Shown || !self.OwnsCallback()) self.Cancel(false);
            }
            catch { self.Cancel(true); throw; }
        }
        // The exact-spell direct flow: no confirmation dialog is opened and
        // no confirmation surface is required. The cast revalidates and settles
        // synchronously through the same transaction, execution, reentrancy
        // (Pending) and announcement machinery as a confirmed cast.
        private static void OpenDirect(WorldMapPointSpellAction action, TeleportationWorldMapContext context, ITeleportationRolls qualificationRolls)
        {
            if (Pending || action == null || context == null || !context.Usable) return;
            // A direct cast never needs the confirmation presenter, but an
            // unrelated active modal still blocks it outright.
            if (TeleportationConfirmationSurface.UnrelatedModalShown()) return;
            if (action.Source.Kind == TeleportCastSourceKind.Scroll)
            {
                if (TeleportationScrollAdapter.Resolve(action.Source) == null) return;
            }
            else if (TeleportationSpellbookAdapter.Resolve(action.Source) == null) return;
            var host = new GameObject("KMG_TeleportDirectCast");
            host.SetActive(false);
            var self = host.AddComponent<TeleportContextConfirmationPresenter>();
            try
            {
                self._action = action;
                self._openedContext = context;
                self._familiarity = TeleportationCastExecution.FamiliarityFor(context, action.Destination.Id);
                self.Transaction = new TeleportCastTransaction(action);
                self.Execution = qualificationRolls == null ? new TeleportationCastExecution() : new TeleportationCastExecution(qualificationRolls);
                self._direct = true;
                _current = self;
                self.Settle();
            }
            finally
            {
                if (ReferenceEquals(_current, self)) _current = null;
                // Diagnostics only: the settled request's own objects, kept for
                // structured evidence the same way confirmed casts expose theirs.
                // Never a spell, ledger, or campaign source of truth.
                LastDirectCast = new TeleportDirectCastOutcome { Transaction = self.Transaction, Execution = self.Execution, Frame = Time.frameCount };
                UnityEngine.Object.Destroy(host);
            }
        }
        private bool OwnsCallback()
        { return _surface != null && _surface.Owns(_callback); }
        private bool StillValid()
        {
            var context = TeleportationWorldMapAdapter.Capture(false);
            if (_surface == null || !_surface.ControllerMatches || !context.Usable || context.OriginId != _action.OriginId ||
                !ReferenceEquals(context.Player, _openedContext.Player) || !ReferenceEquals(context.Map, _openedContext.Map) ||
                !ReferenceEquals(context.Rules, _openedContext.Rules)) return false;
            var point = ResourcesLibrary.TryGetBlueprint<BlueprintLocation>(_action.Destination.Id);
            var fresh = TeleportationWorldMapAdapter.Compose(context, point).SingleOrDefault(value => value.Key == _action.Key);
            var source = fresh == null ? null : TeleportationSpellbookAdapter.Resolve(fresh.Source);
            if (fresh != null && fresh.Source.Kind == TeleportCastSourceKind.Scroll)
            {
                // Confirmation binds this reader and physical item. A changed
                // winner cancels before expenditure, preserving the risk consent.
                var scroll = TeleportationScrollAdapter.Resolve(fresh.Source);
                return fresh.ReaderResolved && fresh.Source.Key == _action.Source.Key && scroll != null &&
                    ReferenceEquals(scroll.Item, _openedScrollItem) &&
                    fresh.Source.Uses == _action.Source.Uses && fresh.Source.Kind == _action.Source.Kind &&
                    fresh.Source.SpellLevel == _action.Source.SpellLevel &&
                    fresh.Source.ScrollCost == _action.Source.ScrollCost && fresh.Source.ScrollPreservationPossible == _action.Source.ScrollPreservationPossible &&
                    fresh.Destination.OrdinaryArrivals == _action.Destination.OrdinaryArrivals &&
                    TeleportationCastExecution.FamiliarityFor(context, point.AssetGuid) == _familiarity;
            }
            return source != null && ReferenceEquals(source.Book, _openedBook) && fresh.Source.Uses == _action.Source.Uses && fresh.Source.Kind == _action.Source.Kind &&
                fresh.Source.SpellLevel == _action.Source.SpellLevel && fresh.Destination.OrdinaryArrivals == _action.Destination.OrdinaryArrivals &&
                TeleportationCastExecution.FamiliarityFor(context, point.AssetGuid) == _familiarity;
        }
        private void Update()
        {
            // The direct cast settles synchronously on an inactive self-owned
            // host; it owns no confirmation surface to watch.
            if (_direct || _settled) return;
            try
            {
                if (_surface == null || !_surface.Shown || !OwnsCallback()) Cancel(false);
                else
                {
                    DecorateConfirmationSections();
                    if (!_settled && !StillValid()) Cancel(true);
                }
            }
            catch (Exception exception) { Cancel(true); WorldMapPointSpellActionRuntime.Report(exception); }
        }        // Desktop confirmations read like native UI: the text itself is never
        // mutated — restrained hairline rules are placed in the measured gap
        // between the confirmation's factual groups. Console keeps its plain
        // single-string presentation.
        private void DecorateConfirmationSections()
        {
            if (_sectionsDecorated) return;
            if (_surface == null || _surface.Model != null) { _sectionsDecorated = true; return; }
            if (MessageLabelField == null)
            {
                // The native message-label contract differs: the confirmation
                // still works, only its section rules cannot be placed. Surface
                // that instead of silently claiming decoration.
                _sectionsDecorated = true;
                WorldMapPointSpellActionRuntime.Report(new MissingFieldException(typeof(DialogMessageBox).FullName, "m_Messagelabel"));
                return;
            }
            var box = DialogMessageBox.Instance;
            var label = box == null ? null : MessageLabelField.GetValue(box) as TextMeshProUGUI;
            if (label == null) return;
            var sections = TeleportContextPresentation.ConfirmationSections(_action, _familiarity, TeleportationText.Get);
            // The native dialog renders the message through GetSaberBookFormat:
            // the FIRST character is pulled inside font/color/size tags and the
            // rest of the message follows after them. Ownership is therefore
            // detected by a section that is never split (the last one),
            // never by equality with the plain message.
            if (label.text.IndexOf(sections[sections.Count - 1], StringComparison.Ordinal) < 0) { RemoveSectionRules(); return; }
            TMP_TextInfo info = label.textInfo;
            if (info == null || info.characterInfo == null || info.characterInfo.Length == 0) return; // not rendered yet
            try
            {
                int searched = 0;
                for (int index = 1; index < sections.Count; index++)
                {
                    int boundary = SectionBoundary(info, sections[index], label.text, ref searched);
                    if (boundary < 0) continue;
                    _sectionRules.Add(TeleportationUiDivider.CreateRule((RectTransform)label.transform,
                        "KMG_ConfirmSectionRule" + index.ToString(CultureInfo.InvariantCulture),
                        DividerY(info, boundary), label.color));
                }
                _sectionsDecorated = true;
            }
            catch (Exception exception) { _sectionsDecorated = true; RemoveSectionRules(); WorldMapPointSpellActionRuntime.Report(exception); }
        }
        // Locates the first rendered character of a confirmation group, anchored
        // at its exact position in the rendered (markup-wrapped) label text.
        private int SectionBoundary(TMP_TextInfo info, string section, string renderedText, ref int searched)
        {
            int at = renderedText.IndexOf(section, searched, StringComparison.Ordinal);
            if (at < 0) return -1;
            searched = at + 1;
            for (int index = 0; index < info.characterInfo.Length; index++)
            {
                TMP_CharacterInfo character = info.characterInfo[index];
                if (character.index < at || !character.isVisible) continue;
                return index;
            }
            return -1;
        }
        private static float DividerY(TMP_TextInfo info, int boundary)
        {
            for (int index = boundary - 1; index >= 0; index--)
                if (info.characterInfo[index].isVisible)
                    return (info.characterInfo[index].bottomLeft.y + info.characterInfo[boundary].topLeft.y) * 0.5f;
            return info.characterInfo[boundary].topLeft.y + 8f;
        }
        private void RemoveSectionRules()
        {
            foreach (GameObject rule in _sectionRules) if (rule != null) Destroy(rule);
            _sectionRules.Clear();
        }
        private void Closed(DialogMessageBoxBase.BoxButton button)
        {
            if (_settled || !ReferenceEquals(_current, this)) return;
            try
            {
                if (button != DialogMessageBoxBase.BoxButton.Yes || !StillValid()) { Cancel(false); return; }
                Settle();
            }
            finally
            {
                RemoveSectionRules();
                if (ReferenceEquals(_current, this)) _current = null;
                Destroy(this);
            }
        }
        // Shared settlement for confirmed and direct casts: exactly-once
        // transaction commit through revalidation, then evidence recording and
        // the player-facing result (which may be suppressed on success).
        private void Settle()
        {
            _settled = true;
            Transaction.Confirm(Execution);
            Execution.RecordTransaction(_action, Transaction);
            try { PublishResult(); } catch (Exception exception) { WorldMapPointSpellActionRuntime.Report(exception); }
        }
        private void Cancel(bool closeOwnedDialog)
        {
            if (_settled) return;
            _settled = true;
            RemoveSectionRules();
            if (Transaction != null) Transaction.Cancel();
            if (closeOwnedDialog && _surface != null && _surface.Shown && OwnsCallback()) _surface.Close();
            if (ReferenceEquals(_current, this)) _current = null;
            Destroy(this);
        }
        private void OnDisable()
        { if (_opened && !_settled) Cancel(false); }
        private void OnDestroy()
        {
            RemoveSectionRules();
            if (!_settled && Transaction != null) Transaction.Cancel();
            if (ReferenceEquals(_current, this)) _current = null;
        }
        private string ObservedCost()
        {
            TeleportExpenditure spent = TeleportExpenditure.Ambiguous;
            bool chargeOnly = false;
            try
            {
                if (Execution.Resource != null) spent = Execution.Resource.ObserveExpenditure();
                var scroll = Execution.Resource as TeleportationScrollCastResource;
                if (scroll != null && spent == TeleportExpenditure.ExactlyOne) chargeOnly = scroll.ChargeOnlySpent;
            }
            catch { spent = TeleportExpenditure.Ambiguous; }
            return TeleportContextPresentation.FailureCost(_action.Source, spent, chargeOnly, false, TeleportationText.Get);
        }

        private void PublishResult()
        {
            string message;
            if (Transaction.Result != null)
            {
                var result = Transaction.Result;
                if (result.Status == TeleportExecutionStatus.NoLegalAlternate)
                    message = TeleportationText.Get("Result.NoAlternate", "Teleport failed. With nowhere else to land, the party stayed where it was.") + " " + ObservedCost();
                else if (result.Status == TeleportExecutionStatus.DefensiveMishapLimit)
                    message = TeleportationText.Get("Result.MishapLimit", "After repeated mishaps, the party remains where it started.") + " " + ObservedCost();
                else if (TeleportContextPresentation.SuppressSuccessAnnouncement(_action.Source.Spell, result.Status))
                    // Structured diagnostics already recorded the verified arrival;
                    // only the player-facing success banner is suppressed.
                    message = null;
                else
                {
                    var destination = ResourcesLibrary.TryGetBlueprint<BlueprintLocation>(result.DestinationId);
                    string name = destination == null ? string.Empty : (string)destination.Name;
                    message = TeleportContextPresentation.ArrivalMessage(_action.Source.Spell, result.Outcome, name, TeleportationText.Get);
                }
            }
            else if (_action.Source.Kind == TeleportCastSourceKind.Scroll &&
                (Transaction.State == TeleportTransactionState.ActivationRefused ||
                 Transaction.State == TeleportTransactionState.ActivationFailedSpent))
            {
                TeleportExpenditure spent = TeleportExpenditure.Ambiguous; bool chargeOnly = false;
                try
                {
                    if (Execution.Resource != null) spent = Execution.Resource.ObserveExpenditure();
                    if (spent == TeleportExpenditure.ExactlyOne && Execution.Resource is TeleportationScrollCastResource)
                        chargeOnly = ((TeleportationScrollCastResource)Execution.Resource).ChargeOnlySpent;
                }
                catch { spent = TeleportExpenditure.Ambiguous; /* Never guess or lose the failure notification. */ }
                message = TeleportContextPresentation.ScrollActivationFailure(_action.Source.CasterName,
                    _action.Source.Spell, spent, TeleportationText.Get, chargeOnly);
            }
            else if (Transaction.State == TeleportTransactionState.TechnicalFailureCompensated)
                message = TeleportationText.Get("Result.Compensated", "The spell failed.") + " " +
                    TeleportContextPresentation.FailureCost(_action.Source, TeleportExpenditure.None, false, true, TeleportationText.Get);
            else if (Transaction.State == TeleportTransactionState.TechnicalFailureSpent ||
                Transaction.State == TeleportTransactionState.AmbiguousExpenditure)
                message = (_action.Source.Kind == TeleportCastSourceKind.Scroll
                    ? TeleportationText.Get("Result.UncertainScroll", "Teleportation was interrupted. Check your party and inventory before trying again.")
                    : TeleportationText.Get("Result.Uncertain", "Teleportation was interrupted. Check your party and spellbook before trying again.")) +
                    " " + ObservedCost();
            else message = TeleportationText.Get("Result.Unspent", "Cast canceled. Nothing was spent.");
            if (message != null) TeleportationCombatLog.Publish(message, Transaction.State);
        }
    }
}
