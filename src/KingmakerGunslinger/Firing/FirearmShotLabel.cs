using System;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.AbilityTarget;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.View;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Deeds;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Rules;
using TMPro;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerGunslinger.Firing
{
    /// <summary>
    /// A short text beside the mouse pointer while it is over an enemy that the selected character would shoot at: the distance, the
    /// range increment and its penalty, the defense, and Deadeye's price. In real time and in turn-based combat. It only reads.
    /// </summary>
    internal static class FirearmShotLabel
    {
        private static TextMeshProUGUI _label;
        private static string _shown;

        /// <summary>The text beside the pointer now, or null.</summary>
        internal static string Shown { get { return _shown; } }

        /// <summary>The text for this exact shooter and enemy, or null when the order wouldn't open with an early firearm.</summary>
        internal static string Describe(UnitEntityData shooter, UnitEntityData target, AbilityData ability)
        {
            if (shooter == null || target == null || shooter.Body == null || shooter.View == null || target.View == null ||
                target.Descriptor.State.IsDead || !shooter.CanAttack(target)) return null;
            if (ability != null && !DoubleBarreledFirearms.IsFireBoth(ability.Blueprint)) return null;
            ItemEntityWeapon weapon = ability == null ? shooter.GetFirstWeapon() : FireBothRuntime.SelectedWeapon(ability);
            FirearmRangeBand band = weapon == null ? null : FirearmReachRuntime.NextShot(shooter, target, weapon);
            return band == null ? null : DeadeyeText.Preview(band, DeadeyeIntentRuntime.Quote(shooter, target, weapon),
                DeadeyeIntentRuntime.Paid(shooter.Descriptor) != null);
        }

        private static string Read()
        {
            if (!Game.Instance.CurrentMode.Equals(Kingmaker.GameModes.GameModeType.Default) &&
                !Game.Instance.CurrentMode.Equals(Kingmaker.GameModes.GameModeType.Pause) || Game.Instance.IsControllerGamepad) return null;
            GameObject pointed = Game.Instance.ClickEventsController.PointerOn;
            UnitEntityView view = pointed == null ? null : pointed.GetComponent<UnitEntityView>();
            if (view == null) return null;
            UnitEntityData shooter;
            if (CombatController.IsInTurnBasedCombat())
            {
                TurnController turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
                shooter = turn == null ? null : turn.Unit;
            }
            else shooter = Game.Instance.UI.SelectionManager == null || Game.Instance.UI.SelectionManager.SelectedUnits.Count != 1
                ? null : Game.Instance.UI.SelectionManager.SelectedUnits[0];
            if (shooter == null || !shooter.IsDirectlyControllable) return null;
            var targeting = Game.Instance.SelectedAbilityHandler;
            return Describe(shooter, view.EntityData, targeting == null ? null : targeting.Ability);
        }

        [HarmonyPatch(typeof(PCCursor), "Update")]
        private static class FollowPointer
        {
            private static bool _failed;

            private static void Postfix(PCCursor __instance)
            {
                try { Show(__instance, Read()); }
                catch (Exception exception)
                {
                    _shown = null;
                    if (_label != null) _label.gameObject.SetActive(false);
                    ModContext context;
                    // This runs on every frame: one report is enough.
                    if (!_failed && ModContext.TryGet(out context))
                        context.Logger.Failure("firearms", "shot-label.failed", "The text beside the pointer isn't shown. Shots are unchanged.", exception);
                    _failed = true;
                }
            }
        }

        private static void Show(PCCursor cursor, string text)
        {
            _shown = text;
            if (text == null)
            {
                if (_label != null && _label.gameObject.activeSelf) _label.gameObject.SetActive(false);
                return;
            }
            var root = (RectTransform)cursor.transform;
            if (_label == null) _label = Create(cursor, root);
            if (_label.text != text) _label.text = text;
            Vector2 point;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, Input.mousePosition, Game.Instance.UI.UICamera, out point);
            // Below and right of the pointer, and on the other side near the edge of the screen.
            bool left = point.x + 48f + _label.preferredWidth > root.rect.xMax, above = point.y - 48f - _label.preferredHeight < root.rect.yMin;
            _label.rectTransform.pivot = new Vector2(left ? 1f : 0f, above ? 0f : 1f);
            _label.alignment = left ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
            _label.rectTransform.localPosition = new Vector3(point.x + (left ? -24f : 48f), point.y + (above ? 24f : -48f), 0f);
            if (!_label.gameObject.activeSelf) _label.gameObject.SetActive(true);
        }

        private static TextMeshProUGUI Create(PCCursor cursor, RectTransform root)
        {
            // The game's own number beside the pointer, with its font and outline.
            TextMeshProUGUI label = UnityEngine.Object.Instantiate(cursor.Text, root, false);
            label.name = "KMG_ShotLabel";
            label.raycastTarget = false;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.enableAutoSizing = false;
            label.fontSize = 22f;
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            label.rectTransform.sizeDelta = new Vector2(420f, 60f);
            return label;
        }
    }
}
