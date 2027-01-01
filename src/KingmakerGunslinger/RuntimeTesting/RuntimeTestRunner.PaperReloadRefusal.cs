using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.Grit;
using KingmakerGunslinger.GunChemist;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.RuntimeTesting
{
    internal sealed partial class RuntimeTestRunner
    {
        /// <summary>
        /// Reads each reload commit made for one attack order: the evaluated plan that reached it (action, hands, ammunition), its
        /// demand, whether that demand was valid, which of its conditions failed, what the commit answered, and the ammunition and
        /// the weapon before and after it. A caught exception leaves no answer, so it cannot be taken for a
        /// refusal although the order ends in the same way. It changes nothing, unless a control asks for a fault.
        /// </summary>
        private sealed class PaperReloadRefusals : IDisposable
        {
            internal const string InjectedFault = "injected by the control";
            private static PaperReloadRefusals active;
            private readonly string id = "KMG.PaperReloadRefusals." + Guid.NewGuid().ToString("N");
            private readonly HarmonyInstance harmony;
            private readonly MethodInfo commit;
            private readonly UnitAttack command;
            internal readonly List<Commit> Commits = new List<Commit>();
            internal bool InjectFault;

            internal sealed class Commit
            {
                internal bool OwnDemand, DemandValid, HandsChanged, Cancelled, Provokes;
                internal bool PlayerFaction, ClassGrit, AlchemicalOrdnance;
                internal string Occasion, Status;
                internal string Action, FirearmHand, LoadingHand, Supply, StockBefore, StockAfter, WeaponBefore, WeaponAfter;
                internal int Rounds;
                internal Func<string> ReadStock, ReadWeapon;
                internal string[] FailedConditions;

                /// <summary>The plan that the fixture is built for: a free reload of the pistol in the main hand, with the empty other hand and a paper cartridge.</summary>
                internal bool PlanOfTheFixture
                {
                    get
                    {
                        return Action == EffectiveReloadAction.Free.ToString() && FirearmHand == Actions.FirearmHand.Primary.ToString() &&
                            LoadingHand == ReloadHandDecision.FreeHand.ToString() &&
                            Supply == ReloadAmmunitionSourceKind.PaperCartridge.ToString() && Rounds == 1;
                    }
                }

                /// <summary>Refused because the order is not running, and for nothing that the hands or a cancelled reload explain.</summary>
                internal bool RefusedAsUnstarted
                {
                    get
                    {
                        return PlanOfTheFixture && StockAfter == StockBefore && WeaponAfter == WeaponBefore && OwnDemand && !DemandValid && !HandsChanged && !Cancelled && !Provokes &&
                            Status == FirearmReloadStatus.HandlingNotPerformed.ToString() && FailedConditions.Contains("order-started");
                    }
                }

                public override string ToString()
                {
                    return "demandOfThisOrder=" + OwnDemand + ",occasion=" + Occasion + ",demandValid=" + DemandValid +
                        ",failedConditions=" + string.Join("+", FailedConditions) + ",playerFaction=" + PlayerFaction + ",classGrit=" + ClassGrit +
                        ",alchemicalOrdnance=" + AlchemicalOrdnance + ",action=" + Action + ",firearmHand=" + FirearmHand + ",loadingHand=" + LoadingHand +
                        ",ammunition=" + Supply + ",rounds=" + Rounds + ",stock=" + StockBefore + " to " + (StockAfter ?? "not read") +
                        ",weapon=" + WeaponBefore + " to " + (WeaponAfter ?? "not read") + ",handsChanged=" + HandsChanged +
                        ",cancelled=" + Cancelled + ",reactionsNeeded=" + Provokes + ",answer=" + (Status ?? "none");
                }
            }

            internal PaperReloadRefusals(UnitAttack command)
            {
                if (active != null) throw new InvalidOperationException("Nested reload refusal observation.");
                this.command = command;
                commit = typeof(ReloadTestMusketRuntime).GetMethods(BindingFlags.Static | BindingFlags.NonPublic)
                    .Single(method => method.Name == "Commit" && method.GetParameters().Length == 7);
                harmony = HarmonyInstance.Create(id);
                active = this;
                try
                {
                    harmony.Patch(commit, new HarmonyMethod(typeof(PaperReloadRefusals).GetMethod("Before", BindingFlags.Static | BindingFlags.NonPublic)),
                        new HarmonyMethod(typeof(PaperReloadRefusals).GetMethod("After", BindingFlags.Static | BindingFlags.NonPublic)));
                }
                catch { Dispose(); throw; }
            }

            private static void Before(UnitDescriptor __0, BlueprintItem __1, BlueprintItem __2, ReloadTestMusketAvailability __3, ReloadHandling __4, AttackReload __5,
                ReloadOccasion __6, out Commit __state)
            {
                __state = null;
                if (active == null) return;
                UnitEntityData actor = __0.Unit;
                ItemEntityWeapon weapon = __3.Weapon;
                Func<string> stock = () =>
                {
                    ReloadAmmunitionInventorySnapshot now = ReloadAmmunitionInventorySnapshot.Capture(new KingmakerReloadAmmunitionInventory(
                        Game.Instance.Player.Inventory, __1, __2, BlueprintBootstrap.BasicAmmunition.PaperCartridge));
                    return "powder " + now.BlackPowderCharges + "/balls " + now.LeadBalls + "/paper " + now.PaperCartridges;
                };
                Func<string> state = () => FirearmRuntimeState.Service.GetOrCreate(weapon).Repository.State.ToString().Replace("; ", "/");
                __state = new Commit
                {
                    // What the evaluation decided; this method only carries it out or refuses it.
                    Action = __3.Plan.Action.ToString(), Rounds = __3.Plan.RoundsLoadable, Supply = __3.Plan.Profile.SourceKind.ToString(),
                    FirearmHand = __3.Hand.ToString(), LoadingHand = __3.HandDecision.ToString(),
                    ReadStock = stock, ReadWeapon = state, StockBefore = stock(), WeaponBefore = state(),
                    PlayerFaction = actor.IsPlayerFaction, ClassGrit = GritOwnership.HasClassGrit(__0), AlchemicalOrdnance = GunChemistRuntime.IsGunChemist(__0),
                    OwnDemand = __5 != null && ReferenceEquals(__5.Command, active.command),
                    Occasion = (__5 == null ? __6 : __5.Step.Occasion).ToString(),
                    DemandValid = __5 != null && __5.Valid(actor, weapon),
                    FailedConditions = Failed(active.command, actor, weapon),
                    HandsChanged = ReloadHandling.Changed(__4 ?? ReloadHandling.From(__3), ReloadTestMusketRuntime.LiveHand(__0, __3),
                        ReloadTestMusketRuntime.OtherHandItem(__0, __3.Hand)),
                    Cancelled = __6 == ReloadOccasion.Cancelled,
                    Provokes = ReloadTestMusketRuntime.ProvokesHandling(__3) && FirearmHandlingProvocation.WouldProvoke(actor)
                };
                active.Commits.Add(__state);
                if (active.InjectFault) throw new InvalidOperationException(InjectedFault);
            }

            private static void After(FirearmReloadResult __result, Commit __state)
            {
                if (__state == null) return;
                __state.StockAfter = __state.ReadStock();
                __state.WeaponAfter = __state.ReadWeapon();
                if (__result != null) __state.Status = __result.Status.ToString();
            }

            // The conditions of AttackReload.Valid, each read on its own.
            private static string[] Failed(UnitAttack command, UnitEntityData actor, ItemEntityWeapon weapon)
            {
                UnitEntityData target = command.Target;
                var conditions = new Dictionary<string, Func<bool>>
                {
                    { "order-started", () => command.IsStarted },
                    { "order-not-finished", () => !command.IsFinished },
                    { "shooter-can-act", () => actor.Descriptor.State.CanAct },
                    { "planned-weapon-in-hand", () => ReferenceEquals(command.PlannedAttack.Weapon, weapon) &&
                        ReferenceEquals(command.PlannedAttack.Hand.MaybeWeapon, weapon) },
                    { "target-in-game-and-alive", () => !target.Destroyed && target.IsInGame && !target.Descriptor.State.IsDead },
                    { "target-hostile", () => actor.CanAttack(target) },
                    { "target-in-reach", () => command.IsUnitEnoughClose },
                    { "shooter-may-fire", () => FirearmUseEligibility.MayFire(actor) },
                    { "auto-use-reload", () => DualFirearmAttackRuntime.AutoUseReload(actor) }
                };
                return conditions.Where(condition => !condition.Value()).Select(condition => condition.Key).ToArray();
            }

            public void Dispose()
            {
                harmony.Unpatch(commit, HarmonyPatchType.All, id);
                if (ReferenceEquals(active, this)) active = null;
            }
        }
    }
}
