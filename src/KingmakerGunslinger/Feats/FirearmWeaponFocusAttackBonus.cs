using System;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.RuleSystem.Rules;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Feats
{
    internal sealed class FirearmWeaponFocusAttackBonus :
        RuleInitiatorLogicComponent<RuleAttackRoll>
    {
        public FirearmKind Kind;

        public override void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (evt == null || evt.Weapon == null || evt.Weapon.Blueprint == null ||
                evt.Weapon.Blueprint.Type == null) return;
            FirearmDefinitionComponent marker = FirearmMarkers.Single(evt.Weapon.Blueprint.Type);
            if (ReferenceEquals(marker, null)) return;
            FirearmDefinition definition;
            try { definition = marker.Definition; }
            catch (Exception) { return; }
            if (definition.Kind == Kind)
                evt.SetAttackBonusPenalty(evt.AttackBonusPenalty - 1);
        }

        public override void OnEventDidTrigger(RuleAttackRoll evt) { }
    }
}
