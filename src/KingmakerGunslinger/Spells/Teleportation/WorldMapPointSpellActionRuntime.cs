using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Globalmap;
using Kingmaker.Localization;
using Kingmaker.UI.Constructor;
using Kingmaker.UI.GlobalMap;
using KingmakerGunslinger.Bootstrap;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace KingmakerGunslinger.Spells.Teleportation
{
    internal static class WorldMapPointSpellActionRuntime
    {
        private static readonly Dictionary<GlobalMapMessageBox, TeleportDestinationRows> Owned = new Dictionary<GlobalMapMessageBox, TeleportDestinationRows>();
        private static readonly Dictionary<GlobalMapMessageBox, TextMeshProUGUI> RelabeledSettlement = new Dictionary<GlobalMapMessageBox, TextMeshProUGUI>();
        private static readonly Dictionary<TextMeshProUGUI, string> SettlementLabelBefore = new Dictionary<TextMeshProUGUI, string>();
        private static readonly Dictionary<GlobalMapMessageBox, SettlementControlLayout> WidenedSettlement = new Dictionary<GlobalMapMessageBox, SettlementControlLayout>();
        private static readonly HashSet<string> Reported = new HashSet<string>(StringComparer.Ordinal);
        internal static void Append(GlobalMapMessageBox panel)
        {
            try
            {
                Clear(panel);
                if (panel == null || !panel.gameObject.activeInHierarchy || Game.Instance.IsControllerGamepad) return;
                // Measure the original buttons first. The settlement action
                // keeps its name even if the optional spell rows cannot fit.
                try { AppendSpellRows(panel); }
                catch (Exception exception) { RemoveSpellRows(panel); Report(exception); }
                RelabelSettlementControl(panel);
            }
            catch (Exception exception) { Clear(panel); Report(exception); }
        }
        private static void AppendSpellRows(GlobalMapMessageBox panel)
        {
            var context = TeleportationWorldMapAdapter.Capture(TeleportContextConfirmationPresenter.Pending);
            var location = (GlobalMapLocation)WorldMapPointSpellActionPatches.LocationField.GetValue(panel);
            var offered = TeleportationWorldMapAdapter.Compose(context, location == null ? null : location.Blueprint);
            // An unavailable confirmation presenter removes only confirmed
            // spells. An unrelated modal removes all spell actions.
            if (!TeleportContextConfirmationPresenter.CanBegin(offered)) return;
            var actions = offered.Where(TeleportContextConfirmationPresenter.CanExecute).ToArray();
            if (actions.Length == 0) return;
            TeleportationTravelers.Read(context.Player); // prove canonical associated units before offering a cast
            var dialog = (CanvasGroup)WorldMapPointSpellActionPatches.DialogField.GetValue(panel);
            var label = (TextMeshProUGUI)WorldMapPointSpellActionPatches.AcceptTextField.GetValue(panel);
            Button donor = label == null ? null : label.GetComponentInParent<Button>();
            if (dialog == null || donor == null || dialog.GetComponent<LayoutGroup>() == null)
                throw new InvalidOperationException("Native destination layout/button donor is unavailable.");
            var rows = TeleportDestinationRows.Create(panel, dialog, donor, actions);
            Owned.Add(panel, rows);
        }
        internal static void Clear(GlobalMapMessageBox panel)
        {
            if (ReferenceEquals(panel, null)) return;
            RemoveSpellRows(panel);
            RestoreSettlementControl(panel);
        }
        internal static void RemoveSpellRows(GlobalMapMessageBox panel)
        {
            TeleportDestinationRows rows;
            if (!Owned.TryGetValue(panel, out rows)) return;
            Owned.Remove(panel);
            if (rows != null) rows.Remove();
        }
        // The label belongs to this opening of the native dialog. Restore it
        // on dismissal or reselection, even when there were never any rows.
        private static void RelabelSettlementControl(GlobalMapMessageBox panel)
        {
            try
            {
                // The settlement teleport button is located through the panel's own
                // hierarchy by its exact serialized OnTeleportPressed callback; the
                // control's own active state is the native eligibility gate.
                var button = panel.GetComponentsInChildren<Button>(false).FirstOrDefault(value =>
                {
                    int count = value.onClick.GetPersistentEventCount();
                    for (int index = 0; index < count; index++)
                        if (string.Equals(value.onClick.GetPersistentMethodName(index), "OnTeleportPressed", StringComparison.Ordinal)) return true;
                    return false;
                });
                var label = button == null ? null : button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label == null || RelabeledSettlement.ContainsKey(panel)) return;
                var dialog = (CanvasGroup)WorldMapPointSpellActionPatches.DialogField.GetValue(panel);
                if (dialog == null) return;
                // With no rows, Create has not settled the native layout for us.
                TeleportDestinationRows rows;
                if (!Owned.TryGetValue(panel, out rows))
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)dialog.transform);
                RelabeledSettlement.Add(panel, label);
                SettlementLabelBefore[label] = label.text;
                // The pristine settled geometry — captured before the longer text
                // can disturb any content-driven label rect — carries the native
                // padding the widened control must preserve.
                float buttonScale = Math.Max(button.transform.lossyScale.x, 0.0001f);
                float nativeButtonWidth = ((RectTransform)button.transform).rect.width;
                float nativeLabelWidth = WorldWidth((RectTransform)label.transform) / buttonScale;
                label.text = TeleportContextPresentation.SettlementTeleportLabel(TeleportationText.Get);
                WidenSettlementControl(panel, dialog, rows, button, label, nativeButtonWidth, nativeLabelWidth);
            }
            catch (Exception exception) { Report(exception); }
        }
        // The relabel hands the native serialized button a longer wording than
        // its serialized width was ever sized for. The very same control is
        // widened per instance — label preferred width plus its own native
        // padding, capped by the region the other settled native actions
        // occupy — and every touched layout value is recorded so removal
        // restores the exact native geometry. The target is always measured
        // from the pristine width Clear restored first, so repeated
        // open/close cycles cannot accumulate growth; a failing containment
        // verification reverts the widening and keeps only the accepted
        // relabel, never the native callback or artwork.
        private static void WidenSettlementControl(GlobalMapMessageBox panel, CanvasGroup dialog, TeleportDestinationRows rows,
            Button button, TextMeshProUGUI label, float nativeButtonWidth, float nativeLabelWidth)
        {
            if (WidenedSettlement.ContainsKey(panel)) return;
            var rect = (RectTransform)button.transform;
            float buttonScale = Math.Max(button.transform.lossyScale.x, 0.0001f);
            float labelScale = Math.Max(label.transform.lossyScale.x, 0.0001f) / buttonScale;
            // The other native actions (Enter or Travel, plus Cancel) are
            // the established parchment content region the widened control must
            // stay inside; the appended rows are excluded like the control
            // itself.
            var region = NativeActionExtent(dialog, rows == null ? null : rows.transform, value => value is Button && !ReferenceEquals(value, button));
            float preferred = LayoutUtility.GetPreferredWidth(label.rectTransform) * labelScale;
            // Without a proven region or label no safe width choice exists; the
            // native width stays and only the accepted relabel remains.
            if (region.Width <= 0f || preferred <= 0f || nativeButtonWidth <= 0f) return;
            float target = TeleportContextLayoutPolicy.SettlementButtonWidth(preferred, nativeButtonWidth, nativeLabelWidth, region.Width / buttonScale);
            var record = new SettlementControlLayout { Button = rect, Width = nativeButtonWidth };
            var element = button.GetComponent<LayoutElement>();
            if (element == null)
            {
                element = button.gameObject.AddComponent<LayoutElement>();
                record.Added = true;
            }
            else
            {
                record.MinWidth = element.minWidth; record.PreferredWidth = element.preferredWidth; record.FlexibleWidth = element.flexibleWidth;
            }
            record.Element = element;
            // Both width authorities move together: the LayoutElement governs
            // when a parent layout controls the width; the settled rect size
            // governs when it does not. Whichever applies, the recorded values
            // restore the native choice.
            element.minWidth = target; element.preferredWidth = target; element.flexibleWidth = 0f;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, target);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)dialog.transform);
            // Containment is proven on the settled render geometry: the widened
            // control must sit inside the native action region and actually
            // cover its label with the native padding. Unproven geometry
            // reverts to the untouched native width, never a partial overlap.
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            float minX = Math.Min(corners[0].x, corners[2].x), maxX = Math.Max(corners[0].x, corners[2].x);
            float padding = Math.Max(0f, nativeButtonWidth - nativeLabelWidth);
            if (TeleportContextLayoutPolicy.RowInsideNativeExtent(minX, maxX, region.MinX, region.MaxX) &&
                rect.rect.width + 0.5f >= LayoutUtility.GetPreferredWidth(label.rectTransform) * labelScale + padding)
                WidenedSettlement.Add(panel, record);
            else
            {
                RestoreSettlementLayout(panel, record);
                ModContext context;
                if (ModContext.TryGet(out context)) context.Logger.Info("teleportation", "destination.settlement-width-reverted",
                    "Native width kept: widened control would not settle inside the native action region with its label.");
            }
        }
        private static void RestoreSettlementControl(GlobalMapMessageBox panel)
        {
            TextMeshProUGUI label;
            if (!RelabeledSettlement.TryGetValue(panel, out label)) return;
            RelabeledSettlement.Remove(panel);
            string before;
            if (label != null && SettlementLabelBefore.TryGetValue(label, out before))
            {
                SettlementLabelBefore.Remove(label);
                label.text = before;
            }
            SettlementControlLayout layout;
            if (WidenedSettlement.TryGetValue(panel, out layout)) RestoreSettlementLayout(panel, layout);
        }
        private static void RestoreSettlementLayout(GlobalMapMessageBox panel, SettlementControlLayout record)
        {
            WidenedSettlement.Remove(panel);
            if (record == null || record.Button == null) return;
            if (record.Element != null)
            {
                if (record.Added) UnityEngine.Object.Destroy(record.Element);
                else
                {
                    record.Element.minWidth = record.MinWidth;
                    record.Element.preferredWidth = record.PreferredWidth;
                    record.Element.flexibleWidth = record.FlexibleWidth;
                }
            }
            record.Button.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, record.Width);
            var dialog = (CanvasGroup)WorldMapPointSpellActionPatches.DialogField.GetValue(panel);
            if (dialog != null) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)dialog.transform);
        }
        private static float WorldWidth(RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Math.Max(corners[0].x, corners[2].x) - Math.Min(corners[0].x, corners[2].x);
        }
        internal static void Forget(GlobalMapMessageBox panel, TeleportDestinationRows rows)
        {
            TeleportDestinationRows owned;
            if (!ReferenceEquals(panel, null) && Owned.TryGetValue(panel, out owned) && ReferenceEquals(owned, rows)) Owned.Remove(panel);
        }
        // The horizontal region occupied by the dialog's currently active native
        // action buttons (e.g. Travel and Cancel side by side): the visible
        // parchment content region. World corners of an inactive control read as
        // zero, so the donor alone is never trusted; the full button region —
        // not a single button — is the usable width rows may fill.
        internal static NativeActionExtentInfo NativeActionExtent(CanvasGroup dialog, Transform appended)
        { return NativeActionExtent(dialog, appended, value => value is Button); }
        internal static NativeActionExtentInfo NativeActionExtent(CanvasGroup dialog, Transform appended, Func<Component, bool> isNativeAction)
        {
            Vector3[] corners = new Vector3[4];
            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            foreach (Component selectable in dialog.GetComponentsInChildren<Component>(true))
            {
                if (selectable == null || !isNativeAction(selectable) || !selectable.gameObject.activeInHierarchy ||
                    (appended != null && (selectable.transform.IsChildOf(appended) || appended.IsChildOf(selectable.transform)))) continue;
                var rect = selectable.transform as RectTransform;
                if (rect == null) continue;
                rect.GetWorldCorners(corners);
                minX = Math.Min(minX, Math.Min(corners[0].x, corners[2].x));
                maxX = Math.Max(maxX, Math.Max(corners[0].x, corners[2].x));
            }
            if (float.IsInfinity(minX) || maxX - minX <= 0f) return NativeActionExtentInfo.Unproven;
            return new NativeActionExtentInfo { Width = maxX - minX, MinX = minX, MaxX = maxX };
        }
        internal struct NativeActionExtentInfo
        {
            internal float Width;
            internal float MinX;
            internal float MaxX;
            internal static NativeActionExtentInfo Unproven
            { get { return new NativeActionExtentInfo { Width = -1f, MinX = float.NegativeInfinity, MaxX = float.PositiveInfinity }; } }
        }
        // The exact native layout values the settlement-control widening touched,
        // restored with the original label when the mod augmentation withdraws.
        private sealed class SettlementControlLayout
        {
            internal RectTransform Button;
            internal float Width;
            internal LayoutElement Element;
            internal bool Added;
            internal float MinWidth;
            internal float PreferredWidth;
            internal float FlexibleWidth;
        }
        internal static void Report(Exception exception)
        {
            if (!Reported.Add(exception.GetType().FullName + ":" + exception.Message)) return;
            ModContext context;
            if (ModContext.TryGet(out context)) context.Logger.Failure("teleportation", "destination.adapter-failed",
                "Magical rows omitted; native actions preserved.", exception);
        }
    }

    // Exists only as an appended child of a native destination panel with usable
    // spell actions. It owns no campaign state and never invokes ordinary travel.
    internal sealed class TeleportDestinationRows : MonoBehaviour
    {
        private GlobalMapMessageBox _panel;
        private GlobalMapLocation _location;
        private readonly List<Row> _rows = new List<Row>();
        private readonly List<GameObject> _separators = new List<GameObject>();
        private string _separatorSignature;
        private Color _tone = Color.black;
        private RectTransform _content;
        private VerticalLayoutGroup _group;
        private LayoutElement _viewportLayout;
        private float _rowHeight;
        private float _maximumHeight;
        private bool _ready;
        internal ITeleportationRolls QualificationRolls { private get; set; }
        private float RowExtent { get { return _rowHeight * 2; } }
        private static float NativeLineHeight;
        internal IReadOnlyList<WorldMapPointSpellAction> Actions { get { return _rows.Select(value => value.Action).ToArray(); } }
        internal IReadOnlyList<Button> Buttons { get { return _rows.Select(value => value.Button).ToArray(); } }
        /// <summary>GS-AUD-0035: the same controls as <see cref="Buttons"/>
        /// where they are native ButtonPF, which is what carries
        /// DisableWarningMessage. Observation only.</summary>
        internal IReadOnlyList<ButtonPF> Natives { get { return _rows.Select(value => value.Native).ToArray(); } }

        internal static TeleportDestinationRows Create(GlobalMapMessageBox panel, CanvasGroup dialog, Button donor,
            IReadOnlyList<WorldMapPointSpellAction> actions)
        {
            var container = new GameObject("KMG_DestinationSpellActions", typeof(RectTransform));
            container.SetActive(false);
            try
            {
                container.transform.SetParent(dialog.transform, false);
                var self = container.AddComponent<TeleportDestinationRows>();
                self._panel = panel;
                self._location = (GlobalMapLocation)WorldMapPointSpellActionPatches.LocationField.GetValue(panel);
                // Settle the native layout before any measurement: the appended
                // container is still inactive, so this rebuild reflects the
                // native controls only.
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)dialog.transform);
                // The donor's live rect can be stretched by the dialog layout once
                // taller rows exist; measure the native line height once, from the
                // pristine first append, and reuse it for every later container.
                if (NativeLineHeight <= 0)
                {
                    float measured = Math.Max(LayoutUtility.GetPreferredHeight((RectTransform)donor.transform), ((RectTransform)donor.transform).rect.height);
                    if (measured <= 0) throw new InvalidOperationException("Native action height is unproven.");
                    NativeLineHeight = measured;
                }
                self._rowHeight = NativeLineHeight;
                if (self._rowHeight <= 0) throw new InvalidOperationException("Native action height is unproven.");
                self._viewportLayout = container.AddComponent<LayoutElement>();
                // The settled native action buttons are the visible parchment
                // content region; the dialog canvas group can be wider than the
                // parchment art. The donor itself can be inactive at world-map
                // points (its world corners read as zero), so the extent comes
                // from the dialog's active native buttons; the donor's own rect
                // is the fallback when no native action is currently shown.
                var nativeExtent = WorldMapPointSpellActionRuntime.NativeActionExtent(dialog, container.transform);
                float scale = Math.Max(container.transform.lossyScale.x, 0.0001f);
                // The active native buttons' region, inset so rows sit visibly
                // inside it and small center drift cannot overhang the region.
                // Fallback when no native action is currently shown: the donor's
                // own laid-out rect (inactive controls still retain it).
                float settledWidth = nativeExtent.Width > 0f ? (nativeExtent.Width - 8f) / scale :
                    ((RectTransform)donor.transform).rect.width * (Math.Max(donor.transform.lossyScale.x, 0.0001f) / scale);
                float width = TeleportContextLayoutPolicy.ActionRowsWidth(
                    settledWidth,
                    ((RectTransform)dialog.transform).rect.width - dialog.GetComponent<LayoutGroup>().padding.horizontal);
                ((RectTransform)container.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                self._viewportLayout.minWidth = width;
                self._viewportLayout.preferredWidth = width;
                self._viewportLayout.flexibleWidth = 0;
                container.AddComponent<RectMask2D>();
                var scroll = container.AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = self._rowHeight * 2;
                scroll.viewport = (RectTransform)container.transform;
                var content = new GameObject("NativeSpellRows", typeof(RectTransform));
                content.transform.SetParent(container.transform, false);
                self._content = (RectTransform)content.transform;
                self._content.anchorMin = new Vector2(0, 1);
                self._content.anchorMax = new Vector2(1, 1);
                self._content.pivot = new Vector2(0.5f, 1);
                self._content.sizeDelta = Vector2.zero;
                var layout = content.AddComponent<VerticalLayoutGroup>();
                layout.childControlWidth = true; layout.childControlHeight = true;
                layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
                var fitter = content.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                scroll.content = self._content;
                var canvas = dialog.GetComponentInParent<Canvas>();
                float canvasHeight = canvas == null ? 0 : ((RectTransform)canvas.transform).rect.height;
                // Clear detached the previous source container. Recalculate the
                // native-only body before reading its cached preferred height;
                // otherwise repeated selection can include the previous rows' height.
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)dialog.transform);
                float nativeHeight = LayoutUtility.GetPreferredHeight((RectTransform)dialog.transform);
                float anchorY = Game.GetCamera().WorldToViewportPoint(self._location.LocationTooltipPoint.position).y;
                self._maximumHeight = TeleportContextLayoutPolicy.MaximumRowsHeight(canvasHeight, anchorY, nativeHeight, self._rowHeight * 2);
                var donorLabel = donor.GetComponentInChildren<TextMeshProUGUI>(true);
                self._tone = donorLabel == null ? Color.black : donorLabel.color;
                foreach (var action in actions) self.Add(donor, action);
                self.RefreshGroupSeparators();
                self.Resize();
                self._ready = true;
                container.SetActive(true);
                LayoutRebuilder.ForceRebuildLayoutImmediate(self._content);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)dialog.transform);
                // Visual containment is proven on the settled render geometry,
                // never assumed from the pre-layout width choice above.
                Vector3[] rowCorners = new Vector3[4];
                foreach (Row row in self._rows)
                {
                    ((RectTransform)row.Button.transform).GetWorldCorners(rowCorners);
                    if (!TeleportContextLayoutPolicy.RowInsideNativeExtent(
                        Math.Min(rowCorners[0].x, rowCorners[2].x), Math.Max(rowCorners[0].x, rowCorners[2].x),
                        nativeExtent.MinX, nativeExtent.MaxX))
                        throw new InvalidOperationException("Appended spell rows exceed the settled native action extent.");
                }
                return self;
            }
            catch { container.SetActive(false); container.transform.SetParent(null, false); Destroy(container); throw; }
        }
        private void Add(Button donor, WorldMapPointSpellAction action)
        {
            GameObject clone = Instantiate(donor.gameObject, _content, false);
            clone.name = "KMG_DestinationSpell_" + action.Source.Key;
            // LocalizedUIText.Awake would restore the donor's serialized "Accept"
            // text on activation. Remove only this component from our inactive clone.
            foreach (var localization in clone.GetComponentsInChildren<LocalizedUIText>(true)) DestroyImmediate(localization);
            Button button = clone.GetComponent<Button>();
            // Replacing the event removes serialized native Accept/Hide callbacks,
            // including persistent listeners that RemoveAllListeners cannot remove.
            button.onClick = new Button.ButtonClickedEvent();
            ButtonPF native = button as ButtonPF;
            if (native != null) {
                native.OnRightClick = new Button.ButtonClickedEvent();
                native.OnEnter = new UnityEvent(); native.OnExit = new UnityEvent(); native.DisableWarningMessage = string.Empty;
            }
            button.interactable = true;
            var label = clone.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null) throw new InvalidOperationException("Native button clone has no label.");
            label.richText = false;
            label.enableWordWrapping = false;
            label.enableAutoSizing = true;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = label.fontSize * 0.65f;
            // One focusable control, two lines: the full spell name above the
            // caster/cost detail, keeping each line inside the native content
            // width on compact panels.
            label.text = TeleportContextPresentation.CompactRow(action, TeleportationText.Get);
            var element = clone.GetComponent<LayoutElement>() ?? clone.AddComponent<LayoutElement>();
            element.ignoreLayout = false;
            element.minWidth = 0; element.preferredWidth = -1; element.flexibleWidth = 1;
            element.minHeight = RowExtent; element.preferredHeight = RowExtent; element.flexibleHeight = 0;
            var row = new Row { Action = action, Button = button, Label = label,
                Native = native };
            ApplyReaderAvailability(row);
            button.onClick.AddListener(() => Choose(row));
            _rows.Add(row);
            clone.SetActive(true);
        }

        /// <summary>
        /// GS-AUD-0035. A scroll group whose best reader cannot be bound has no
        /// executable action, so the row must not present itself as one. It
        /// stays VISIBLE - hiding it would conceal a scroll the player owns -
        /// but is made non-interactable and carries its reason.
        ///
        /// This uses the native convention rather than inventing one:
        /// ButtonPF.OnPointerClick raises IWarningNotificationUIHandler with
        /// DisableWarningMessage when the control is not interactable and that
        /// message is set, and Selectable's own disabled colours grey the row.
        /// So the player sees a greyed row and, on clicking it, the native
        /// warning explaining why.
        ///
        /// Nothing is spent on this path, and the execution-time revalidation in
        /// TeleportationCastExecution.RevalidateAndCapture is unchanged: this
        /// only stops the offer, it does not replace the recheck.
        ///
        /// Re-evaluated every refresh, so a row becomes interactable again as
        /// soon as a best reader can be bound - for example after a party
        /// effect changes - without rebuilding the list.
        /// </summary>
        private static void ApplyReaderAvailability(Row row)
        {
            if (row == null || row.Button == null) return;
            bool executable = row.Action != null && row.Action.ReaderResolved;
            if (row.Button.interactable != executable) row.Button.interactable = executable;
            if (row.Native == null) return;
            string warning = TeleportContextPresentation.ScrollReaderWarning(executable, TeleportationText.Get);
            if (!string.Equals(row.Native.DisableWarningMessage, warning,
                    StringComparison.Ordinal))
                row.Native.DisableWarningMessage = warning;
        }
        private void Choose(Row row)
        {
            try
            {
                if (!_ready || !gameObject.activeInHierarchy || !_rows.Contains(row) || TeleportContextConfirmationPresenter.Pending) return;
                // GS-AUD-0035: a disabled row is already non-interactable, so
                // this is the race guard for a refresh that lands between the
                // pointer event and this handler. It spends nothing.
                if (row.Action == null || !row.Action.ReaderResolved) return;
                // Another dialog can open in the frame of the click. Then only the rows go, as they do at the next
                // update, and the destination window stays.
                if (TeleportationConfirmationSurface.UnrelatedModalShown()) { WorldMapPointSpellActionRuntime.RemoveSpellRows(_panel); return; }
                var context = TeleportationWorldMapAdapter.Capture(false);
                var current = TeleportationWorldMapAdapter.Compose(context, _location.Blueprint).SingleOrDefault(value => value.Key == row.Action.Key);
                if (current == null) { _ready = false; TeleportContextConfirmationPresenter.Unavailable(row.Action, context); WorldMapPointSpellActionRuntime.RemoveSpellRows(_panel); return; }
                // Begin would refuse, and by then the window would be closed.
                if (!current.ReaderResolved || !TeleportContextConfirmationPresenter.CanExecute(current)) return;
                // Hide the destination presenter before executing; its global
                // Accept handler can no longer start normal travel. Greater
                // Teleport and Recall settle directly; ordinary Teleport confirms first.
                _ready = false; // Consume this original action event before any synchronous settlement.
                _panel.Hide();
                TeleportContextConfirmationPresenter.Begin(current, context, QualificationRolls);
            }
            catch (Exception exception) { WorldMapPointSpellActionRuntime.Report(exception); }
        }
        private void Update()
        {
            if (!_ready) return;
            try
            {
                // An unrelated modal covering the popup invalidates the offered
                // actions: remove the rows rather than leave stale controls
                // beneath (or clickable through) another dialog.
                if (TeleportationConfirmationSurface.UnrelatedModalShown())
                { WorldMapPointSpellActionRuntime.RemoveSpellRows(_panel); return; }
                var context = TeleportationWorldMapAdapter.Capture(TeleportContextConfirmationPresenter.Pending);
                var current = TeleportationWorldMapAdapter.Compose(context, _location == null ? null : _location.Blueprint).ToDictionary(value => value.Key, StringComparer.Ordinal);
                foreach (Row row in _rows.ToArray())
                {
                    WorldMapPointSpellAction fresh;
                    if (!current.TryGetValue(row.Action.Key, out fresh)) {
                        _rows.Remove(row); row.Button.gameObject.SetActive(false);
                        row.Button.transform.SetParent(null, false); Destroy(row.Button.gameObject);
                    } else { row.Action = fresh; row.Label.text = TeleportContextPresentation.CompactRow(fresh, TeleportationText.Get); ApplyReaderAvailability(row); }
                }
                if (_rows.Count == 0) WorldMapPointSpellActionRuntime.RemoveSpellRows(_panel);
                else { RefreshGroupSeparators(); Resize(); }
            }
            catch (Exception exception) { WorldMapPointSpellActionRuntime.RemoveSpellRows(_panel); WorldMapPointSpellActionRuntime.Report(exception); }
        }
        // Modest separation where road travel/settlement teleport (the native
        // controls) and magical spell/scroll actions coexist: a hairline marks
        // each change of action family inside the list. Separators are owned by
        // this container and removed with it; the native controls are untouched.
        private void RefreshGroupSeparators()
        {
            var signature = string.Join(",", _rows.Select(value => ((int)value.Action.Source.Kind).ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray());
            if (string.Equals(signature, _separatorSignature, StringComparison.Ordinal)) return;
            _separatorSignature = signature;
            foreach (GameObject separator in _separators) if (separator != null) Destroy(separator);
            _separators.Clear();
            for (int index = 1; index < _rows.Count; index++)
            {
                if (_rows[index].Action.Source.Kind == _rows[index - 1].Action.Source.Kind) continue;
                GameObject separator = TeleportationUiDivider.CreateRowSeparator(_content, "KMG_DestinationGroupRule", _tone);
                separator.transform.SetSiblingIndex(_rows[index].Button.transform.GetSiblingIndex());
                _separators.Add(separator);
            }
        }
        private void Resize()
        {
            // The complete laid-out content: every row extent AND every group
            // separator, plus the group's spacing and padding — sized
            // deterministically from the values this container itself set,
            // never from child layout state that is unproven while inactive.
            if (_group == null) _group = _content.GetComponent<VerticalLayoutGroup>();
            var group = _group;
            float content = _rows.Count * RowExtent + _separators.Count * TeleportationUiDivider.SeparatorHeight;
            if (group != null) content += group.spacing * Math.Max(0, _rows.Count + _separators.Count - 1) + group.padding.vertical;
            _viewportLayout.preferredHeight = TeleportContextLayoutPolicy.ViewportHeight(content, _maximumHeight);
        }
        internal float MaximumHeight { get { return _maximumHeight; } }
        internal void Remove()
        {
            _ready = false;
            gameObject.SetActive(false);
            transform.SetParent(null, false);
            Destroy(gameObject);
        }
        private void OnDestroy() { WorldMapPointSpellActionRuntime.Forget(_panel, this); }
        private sealed class Row
        {
            internal WorldMapPointSpellAction Action;
            internal Button Button;
            internal TextMeshProUGUI Label;
            /// <summary>The same control as <see cref="Button"/> when it is a
            /// native ButtonPF, which is what carries DisableWarningMessage.</summary>
            internal ButtonPF Native;
        }
    }
}
