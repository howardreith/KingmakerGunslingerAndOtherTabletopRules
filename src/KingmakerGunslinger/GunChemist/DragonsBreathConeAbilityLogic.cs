using System;
using System.Collections.Generic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.Utility;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// The distinct Dragon's Breath directed action: the existing Scatter Shot cone presentation, targeting and action
    /// cost, resolved by <see cref="CartridgeResolutionRuntime.Execute"/> instead of per-target attack rolls. Available only
    /// while the selected blunderbuss holds a Dragon's Breath Cartridge; a cancelled targeting preview consumes nothing.
    /// </summary>
    [Serializable]
    public sealed class DragonsBreathConeAbilityLogic : AbilityDeliverProjectile, IAbilityAvailabilityProvider
    {
        internal static DragonsBreathConeAbilityLogic Create(AbilityDeliverProjectile scatterPresentation)
        {
            if (scatterPresentation == null) throw new ArgumentNullException("scatterPresentation");
            var result = UnityEngine.ScriptableObject.CreateInstance<DragonsBreathConeAbilityLogic>();
            result.name = "$KMG_GunChemist_DragonsBreathConeDelivery";
            result.Projectiles = scatterPresentation.Projectiles;
            result.Type = scatterPresentation.Type;
            result.IsHandOfTheApprentice = scatterPresentation.IsHandOfTheApprentice;
            result.Length = scatterPresentation.Length;
            result.LineWidth = scatterPresentation.LineWidth;
            result.NeedAttackRoll = false;
            result.Weapon = scatterPresentation.Weapon;
            result.ReplaceAttackRollBonusStat = scatterPresentation.ReplaceAttackRollBonusStat;
            result.AttackRollBonusStat = scatterPresentation.AttackRollBonusStat;
            result.UseMaxProjectilesCount = scatterPresentation.UseMaxProjectilesCount;
            result.MaxProjectilesCountRank = scatterPresentation.MaxProjectilesCountRank;
            result.DelayBetweenProjectiles = scatterPresentation.DelayBetweenProjectiles;
            return result;
        }

        [NonSerialized] private string _reason;

        public bool IsAvailableFor(AbilityData ability)
        {
            ExactEquippedFirearmContext firearm;
            _reason = ability == null || ability.Caster == null ? "Cannot use Dragon's Breath now." :
                CartridgeResolutionRuntime.DragonsBreathRefusal(ability.Caster, out firearm);
            return _reason == null;
        }

        public string GetReason() { return _reason ?? "Load a Dragon's Breath Cartridge into a Blunderbuss."; }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            if (context == null || context.MaybeCaster == null || target == null)
                throw new InvalidOperationException("Dragon's Breath requires a caster and a direction point.");
            IEnumerator<AbilityDeliveryTarget> presentation = null;
            try { presentation = base.Deliver(context, target); }
            catch (Exception exception) { LogPresentationFailure(exception); }
            if (presentation != null)
            {
                try
                {
                    while (true)
                    {
                        bool moved;
                        AbilityDeliveryTarget current = null;
                        try
                        {
                            moved = presentation.MoveNext();
                            if (moved) current = presentation.Current;
                        }
                        catch (Exception exception) { LogPresentationFailure(exception); break; }
                        if (!moved) break;
                        yield return current;
                    }
                }
                finally
                {
                    try { presentation.Dispose(); }
                    catch (Exception exception) { LogPresentationFailure(exception); }
                }
            }
            CartridgeResolutionRuntime.Execute(context.MaybeCaster, target.Point);
            yield return new AbilityDeliveryTarget(target);
        }

        private static void LogPresentationFailure(Exception exception)
        {
            ModContext mod;
            if (ModContext.TryGet(out mod))
                mod.Logger.Failure("gun-chemist", "dragons-breath.presentation-failed",
                    "The cone presentation failed; Dragon's Breath mechanics continue.", exception);
        }
    }
}
