using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.View.Equipment;
using KingmakerGunslinger.Firearms;
using UnityEngine;

namespace KingmakerGunslinger.Assets
{
    /// <summary>
    /// Keeps the live held model invisible while an exact production firearm
    /// whose explicit profile is Hidden is attached to a stored slot. Kingmaker
    /// reuses that model when BeltModel and SheathModel are null, so clearing
    /// those blueprint fields alone does not hide it. The native ShowItem path
    /// remains responsible for renderer state and makes the model visible again
    /// after IsInHand changes. In the inventory doll room, which forces every
    /// slot visible, only the stored handguns of unselected sets are hidden.
    ///
    /// This never scans avatar renderers and never mutates native bow or
    /// crossbow visual parameters.
    /// </summary>
    [HarmonyPatch]
    internal static class FirearmHiddenHolsterPatch
    {
        private const BindingFlags InstanceMembers = BindingFlags.Instance |
            BindingFlags.Public | BindingFlags.NonPublic;

        private static MethodBase TargetMethod()
        {
            return typeof(UnitViewHandSlotData).GetMethods(InstanceMembers)
                .Single(method => method.Name == "ShowItem" &&
                    method.GetParameters().Length == 1 &&
                    method.GetParameters()[0].ParameterType == typeof(bool));
        }

        private static readonly FieldInfo Renderers = typeof(UnitViewHandSlotData).GetField(
            "m_VisualModelRenderers", BindingFlags.Instance | BindingFlags.NonPublic);

        private static void Prefix(UnitViewHandSlotData __instance,
            ref bool isVisible)
        {
            if (IsStoredHidden(__instance)) isVisible = false;
        }

        /// <summary>
        /// The inventory character's native ShowItem shows every slot whatever it was asked. A stored handgun of a weapon
        /// set that is not selected is hidden again here, through that slot's own renderers. The selected set keeps the
        /// native preview, and the next native ShowItem shows the model again once its set is selected.
        /// </summary>
        private static void Postfix(UnitViewHandSlotData __instance)
        {
            if (__instance == null || __instance.IsActiveSet || !__instance.VisualModel || !IsStoredHidden(__instance)) return;
            var renderers = Renderers == null ? null : Renderers.GetValue(__instance) as List<Renderer>;
            if (renderers == null) return;
            foreach (Renderer renderer in renderers)
                if (renderer) renderer.enabled = false;
        }

        private static bool IsStoredHidden(UnitViewHandSlotData slot)
        {
            if (slot == null || slot.IsInHand) return false;
            object visibleItem = Read(slot, "VisibleItem");
            ResolvedFirearmItem firearm;
            string reason;
            if (!new KingmakerFirearmRuntimeItemResolver().TryResolve(
                visibleItem, out firearm, out reason)) return false;
            return FirearmPresentationProfile.Require(firearm.Definition.Kind).Holster == FirearmHolsterPolicy.Hidden;
        }

        private static object Read(object instance, string name)
        {
            Type type = instance.GetType();
            PropertyInfo property = type.GetProperty(name, InstanceMembers);
            if (property != null) return property.GetValue(instance, null);
            FieldInfo field = type.GetField(name, InstanceMembers);
            return field == null ? null : field.GetValue(instance);
        }
    }
}
