using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using KingmakerGunslinger.GunChemist;

namespace KingmakerGunslinger.Firing
{
    // Capture before provoking. A reaction may change the target, hands, selector or command.
    internal sealed class AttackReload
    {
        internal readonly UnitAttack Command;
        internal readonly AttackReloadStep Step;
        private readonly object _supply;
        private readonly bool _unconscious;
        private readonly int _epoch;

        internal AttackReload(UnitAttack command, ItemEntityWeapon item)
        {
            Command = command;
            Step = new AttackReloadStep(command, item, command.Target, command.PlannedAttack.Hand,
                command.GetAttackIndex());
            _unconscious = command.Target != null && command.Target.Descriptor.State.IsUnconscious;
            _supply = AlchemicalCartridgeRuntime.SelectedSupply(command.Executor.Descriptor);
            _epoch = BrokenSequenceSuppressionRuntime.GetDegradationEpoch(command.Executor, item);
        }

        internal bool Valid(UnitEntityData actor, ItemEntityWeapon item)
        {
            var target = Command.Target;
            var next = Command.PlannedAttack;
            return actor != null && next != null && next.Hand != null && ReferenceEquals(next.Weapon, item) &&
                ReferenceEquals(next.Hand.MaybeWeapon, item) &&
                Step.Matches(Command, item, target, next.Hand, Command.GetAttackIndex(),
                    ReferenceEquals(actor, Command.Executor) && Command.IsStarted && !Command.IsFinished &&
                    actor.Descriptor.State.CanAct,
                    target != null && !target.Destroyed && target.IsInGame && !target.Descriptor.State.IsDead &&
                    !FastOrdnanceRules.LostConsciousness(_unconscious, target.Descriptor.State.IsUnconscious) &&
                    actor.CanAttack(target) && Command.IsUnitEnoughClose,
                    FirearmUseEligibility.MayFire(actor) && DualFirearmAttackRuntime.AutoUseReload(actor) &&
                    _epoch == BrokenSequenceSuppressionRuntime.GetDegradationEpoch(actor, item) &&
                    Equals(_supply, AlchemicalCartridgeRuntime.SelectedSupply(actor.Descriptor)));
        }
    }
}
