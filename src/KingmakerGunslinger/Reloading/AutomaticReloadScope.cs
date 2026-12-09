using System;
using UnityEngine;

namespace KingmakerGunslinger.Reloading
{
    /// <summary>
    /// Marks, for the current frame on this thread, that a Reload Firearm command or its availability is being produced by
    /// the game itself (the desktop auto-use click, GetAvailableAutoUseAbility, the automatic attack brain) rather than by an
    /// explicit order (DualReloadTargetPolicy). The mark is bounded to the frame it was entered in, so a native exception
    /// between a prefix and its postfix can never leave later explicit orders marked.
    /// </summary>
    internal static class AutomaticReloadScope
    {
        [ThreadStatic] private static int _depth;
        [ThreadStatic] private static int _frame;

        internal static bool Active
        {
            get { return _depth > 0 && _frame == Frame(); }
        }

        internal static void Enter()
        {
            int frame = Frame();
            if (_frame != frame) _depth = 0;
            _frame = frame;
            _depth++;
        }

        internal static void Exit()
        {
            if (_depth > 0) _depth--;
        }

        private static int Frame()
        {
            try { return Time.frameCount; }
            catch (Exception) { return 0; }
        }
    }

    [Harmony12.HarmonyPatch(typeof(Kingmaker.EntitySystem.Entities.UnitEntityData), "GetAvailableAutoUseAbility")]
    internal static class AutomaticReloadAvailabilityPatch
    {
        private static void Prefix() { AutomaticReloadScope.Enter(); }
        private static void Postfix() { AutomaticReloadScope.Exit(); }
    }

    [Harmony12.HarmonyPatch]
    internal static class AutomaticReloadBrainPatch
    {
        private static System.Reflection.MethodBase TargetMethod()
        {
            return typeof(Kingmaker.UnitLogic.Commands.Base.UnitCommand).Assembly
                .GetType("Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAttack", true)
                .GetMethod("CreateCommand", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance);
        }

        private static void Prefix() { AutomaticReloadScope.Enter(); }
        private static void Postfix() { AutomaticReloadScope.Exit(); }
    }
}
