using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Newtonsoft.Json;

namespace KingmakerGunslinger.GunChemist
{
    // The engine persists the two activatables. Only an explicit choice on the new
    // version opts this character into interpreting them as ongoing preferences.
    public sealed class UnitPartOrdnancePreference : UnitPart
    {
        [JsonProperty] internal bool Persistent;
        // Basic shares the first purchase window across hands and modes.
        // Existing saves have no outstanding purchase deadline.
        [JsonProperty] internal long PurchaseUntilTicks;
    }

    public sealed class OrdnanceTurnStart : OwnedGameLogicComponent<UnitDescriptor>,
        Kingmaker.PubSubSystem.ITurnBasedModeHandler, Kingmaker.PubSubSystem.IUnitBuffHandler
    {
        public void HandleBuffDidAdded(Kingmaker.UnitLogic.Buffs.Buff buff) { }

        public void HandleBuffDidRemoved(Kingmaker.UnitLogic.Buffs.Buff buff)
        {
            if (buff != null && ReferenceEquals(buff.Owner, Owner) &&
                ReferenceEquals(buff.Blueprint, GunChemistRuntime.Blueprints?.RoundMarker))
                Firing.EmptyFirearmAttackCommandPatch.AllowanceRestored(buff);
        }

        public void HandleTurnStarted(Kingmaker.EntitySystem.Entities.UnitEntityData unit)
        {
            if (unit == null || Owner == null || !ReferenceEquals(unit.Descriptor, Owner) ||
                !TurnBased.Controllers.CombatController.IsInTurnBasedCombat()) return;
            var part = Owner.Get<UnitPartOrdnancePreference>();
            if (part != null) part.PurchaseUntilTicks = 0;
            var set = GunChemistRuntime.Blueprints;
            if (set == null) return;
            foreach (var buff in Owner.Buffs.RawFacts.OfType<Kingmaker.UnitLogic.Buffs.Buff>()
                .Where(b => ReferenceEquals(b.Blueprint, set.RoundMarker)).ToArray())
                Owner.Buffs.RemoveFact(buff);
        }

        public void HandleSurpriseRoundStarted() { }
        public void HandleRoundStarted(int round) { }
        public void HandleUnitControlChanged(Kingmaker.EntitySystem.Entities.UnitEntityData unit) { }
        public void HandleUnitNotSurprised(Kingmaker.EntitySystem.Entities.UnitEntityData unit,
            Kingmaker.RuleSystem.Rules.RuleSkillCheck perceptionCheck) { }
    }

    [HarmonyPatch(typeof(UnitDescriptor), "PostLoad")]
    internal static class OrdnancePreferenceLoad
    {
        private static void Prefix(UnitDescriptor __instance, out bool __state)
        {
            var part = __instance.Get<UnitPartOrdnancePreference>();
            __state = part != null && part.Persistent;
        }

        private static void Postfix(UnitDescriptor __instance, bool __state)
        {
            if (__instance != null && GunChemistRuntime.IsGunChemist(__instance))
                OrdnancePoolSettlement.Refresh(__instance, !__state);
        }
    }

    [HarmonyPatch]
    internal static class OrdnancePoolSettlement
    {
        [ThreadStatic] private static UnitDescriptor _pending;

        internal static void Debit(UnitDescriptor owner, int amount)
        {
            var previous = _pending;
            _pending = owner;
            try { owner.Resources.Spend(GunChemistRuntime.Blueprints.Resource, amount); }
            finally { _pending = previous; }
        }

        internal static void Refresh(UnitDescriptor owner, bool legacy = false)
        {
            if (owner == null || ReferenceEquals(owner, _pending) || !GunChemistRuntime.IsGunChemist(owner)) return;
            var maximum = OrdnanceRules.DailyUses(GunChemistRuntime.AlchemistLevel(owner),
                GunChemistRuntime.IntelligenceModifier(owner));
            int excess = GunChemistRuntime.UsesRemaining(owner) - maximum;
            if (excess > 0) Debit(owner, excess);
            GunChemistRuntime.ReconcileModes(owner, legacy);
        }

        private static IEnumerable<MethodBase> TargetMethods()
        {
            return typeof(UnitAbilityResourceCollection).GetMethods(BindingFlags.Instance |
                BindingFlags.Public | BindingFlags.DeclaredOnly).Where(method =>
                (method.Name == "Spend" || method.Name == "Restore") &&
                method.ReturnType == typeof(void) && method.GetParameters().Length >= 1 &&
                method.GetParameters()[0].ParameterType == typeof(BlueprintScriptableObject));
        }

        private static void Postfix(BlueprintScriptableObject blueprint, UnitDescriptor ___m_Owner)
        {
            var set = GunChemistRuntime.Blueprints;
            if (set != null && ReferenceEquals(blueprint, set.Resource)) Refresh(___m_Owner);
        }
    }

    [HarmonyPatch(typeof(MechanicActionBarSlotAbility), "GetResource")]
    internal static class ClearMisfireCount
    {
        private static void Postfix(MechanicActionBarSlotAbility __instance, ref int __result)
        {
            var ability = __instance.Ability;
            if (ability != null && GunChemistRuntime.IsClearMisfire(ability.Blueprint))
                __result = GunChemistRuntime.UsesRemaining(ability.Caster);
        }
    }
}
