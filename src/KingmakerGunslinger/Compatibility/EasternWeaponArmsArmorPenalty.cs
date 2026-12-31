using System;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Enums;
using Kingmaker.RuleSystem.Rules;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.EasternWeapons;
using UnityModManagerNet;

namespace KingmakerGunslinger.Compatibility
{
    /// <summary>
    /// Arms and Armor's own -4 spares a versatile weapon in two hands only for a wielder with the one Martial Weapon
    /// Proficiency feature. Heirloom Weapon: Katana and other broad martial training cover that grip too, so its component is
    /// passed over for exactly those attacks. Every other attack, and its option to switch the penalty off, stay its own.
    /// Installed on the first update after the blueprints are ready: preparing the component runs its type initializer,
    /// which looks a blueprint up.
    /// </summary>
    internal static class EasternWeaponArmsArmorPenalty
    {
        private const string ComponentName = "ArmsArmor.NonProficiencyAttackPenalty";
        private const string HandlerName = "OnEventAboutToTrigger";
        private static ModContext _context;

        internal static string Status { get; private set; }

        internal static void Install(ModContext context)
        {
            if (context == null) throw new ArgumentNullException("context");
            if (_context != null) return;
            _context = context;
            Status = "pending";
            context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= OnUpdate;
            if (BlueprintBootstrap.IsFailed)
            {
                Status = "skipped";
                return;
            }
            try { Status = Patch(_context.Harmony); }
            catch (Exception exception)
            {
                Status = "failed";
                _context.Logger.Failure("eastern-weapons", "arms-armor-penalty.failed",
                    "Arms and Armor's penalty was left unchanged.", exception);
                return;
            }
            _context.Logger.Info("eastern-weapons", "arms-armor-penalty.state", Status);
        }

        private static string Patch(HarmonyInstance harmony)
        {
            string state;
            Assembly provider = OptionalProvider.Find("ArmsArmor", out state);
            if (provider == null) return state;
            Type component = provider.GetType(ComponentName, false);
            MethodInfo handler = component == null ? null : component.GetMethod(HandlerName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly, null,
                new[] { typeof(RuleCalculateAttackBonusWithoutTarget) }, null);
            if (handler == null || handler.ReturnType != typeof(void)) return "incompatible";
            harmony.Patch(handler, new HarmonyMethod(typeof(EasternWeaponArmsArmorPenalty).GetMethod("Prefix",
                BindingFlags.Static | BindingFlags.NonPublic)), null, null);
            return "installed";
        }

        /// <summary>False passes the component over. IsProficient reads the grip of this attack's own weapon.</summary>
        private static bool Prefix(RuleCalculateAttackBonusWithoutTarget evt)
        {
            return evt == null || evt.Initiator == null || evt.Weapon == null || evt.Weapon.Blueprint == null ||
                evt.Weapon.Blueprint.Type == null || !EasternWeaponCategoryRuntime.IsKatana(evt.Weapon.Blueprint.Type.Category) ||
                !EasternWeaponProficiencyRuntime.IsProficient(evt.Initiator.Descriptor, evt.Weapon);
        }
    }
}
