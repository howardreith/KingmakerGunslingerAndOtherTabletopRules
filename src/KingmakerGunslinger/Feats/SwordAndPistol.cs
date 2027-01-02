using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Parts;
using KingmakerGunslinger.Actions;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.Feats
{
    /// <summary>
    /// Sword and Pistol. The game lets every foe that threatens a shooter answer a shot. A covered shot
    /// (<see cref="SwordAndPistolPolicy"/>) is put to those foes one by one instead: the ones that the shooter's melee weapon
    /// threatens at that moment are left out, every other one is offered its ordinary attack of opportunity. Any other
    /// provocation, and any shot that already does not provoke, is the game's own business. Nothing else changes: not the
    /// attacks, their penalties, reloading, or what a hand may hold.
    /// </summary>
    internal static class SwordAndPistol
    {
        internal const string Symbol = "KMG.Feats.SwordAndPistol";
        private const string TwoWeaponFightingGuid = "ac8aaf29054f5b74eb18f2af950e752d";
        internal const string Description =
            "While you fight with two weapons, one a melee weapon and the other a firearm or crossbow, your shots do not provoke " +
            "attacks of opportunity from foes you threaten with the melee weapon. This covers the shots of a full attack made with " +
            "both weapons in hand. Other foes can still react, and reloading provokes as usual.";

        private static ModContext _context;
        // One shot can roll several attacks in the same frame. A foe is asked about it once, as the game itself would.
        private static readonly HashSet<UnitEntityData> Asked = new HashSet<UnitEntityData>();
        private static UnitEntityData _shooter;
        private static int _frame = -1;

        internal static string Status { get; private set; }
        internal static BlueprintFeature Feat { get; private set; }

        internal static void Install(ModContext context)
        {
            if (context == null || _context != null) return;
            _context = context;
            Status = "pending";
            context.ModEntry.OnUpdate += Update;
        }

        // Runs after SnapShotFeat has settled which Snap Shot counts.
        private static void Update(UnityModManagerNet.UnityModManager.ModEntry entry, float delta)
        {
            if (!BlueprintBootstrap.IsInitialized && !BlueprintBootstrap.IsFailed) return;
            _context.ModEntry.OnUpdate -= Update;
            if (BlueprintBootstrap.IsFailed) { Status = "blocked"; return; }
            try
            {
                Status = Initialize(BlueprintBootstrap.Library);
                _context.Logger.Info("sword-and-pistol", "initialize.complete", Status);
            }
            catch (Exception exception)
            {
                Status = "failed: " + exception.GetType().Name;
                _context.Logger.Failure("sword-and-pistol", "initialize.failed", "Sword and Pistol is not offered; other feats continue.", exception);
            }
        }

        private static string Initialize(LibraryScriptableObject library)
        {
            var registry = new BlueprintRegistry(library,
                BlueprintManifestGeneration.Shared.For(library, Path.GetDirectoryName(_context.Assembly.Location)), _context.Logger);
            BlueprintFeature feat;
            try { feat = registry.Register(Symbol, () => SnapShotFeat.Create("KMG_SwordAndPistol_Feat")); }
            catch { registry.RollbackAll(); throw; }
            BlueprintUnitFactAccess.Resolve().Configure(feat, LocalizationService.Create("KMG.Feat.SwordAndPistol.Name", "Sword and Pistol"),
                LocalizationService.Create("KMG.Feat.SwordAndPistol.Description", Description), null);
            OwnedIconAssignments.ApplyLate(registry, Symbol);

            MethodInfo shot = typeof(UnitCombatEngagementController).GetMethod("OnEventDidTrigger",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, new[] { typeof(RuleAttackRoll) }, null);
            if (shot == null) throw new MissingMethodException("The native shot provocation changed.");
            _context.Harmony.Patch(shot, new HarmonyMethod(typeof(SwordAndPistol).GetMethod("BeforeShotProvokes", BindingFlags.Static | BindingFlags.NonPublic)));
            Feat = feat;

            // Without a Snap Shot to require, nobody could earn the feat. Whoever has it already keeps it.
            BlueprintFeature snapShot = SnapShotFeat.Canonical;
            if (snapShot == null) return "registered;no-snap-shot";
            feat.ComponentsArray = new BlueprintComponent[] { SnapShotFeat.Stat(StatType.Dexterity, 13),
                SnapShotFeat.Requires(BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library, SnapShotFeat.PointBlankShotGuid, "native Point-Blank Shot")),
                SnapShotFeat.Requires(BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library, SnapShotFeat.RapidShotGuid, "native Rapid Shot")),
                SnapShotFeat.Requires(snapShot),
                SnapShotFeat.Requires(BlueprintLibraryLookup.RequireExact<BlueprintFeature>(library, TwoWeaponFightingGuid, "native Two-Weapon Fighting")),
                SnapShotFeat.Stat(StatType.BaseAttackBonus, 6) };
            return "ready;offered=" + SnapShotFeat.Offer(library, feat);
        }

        private static SwordAndPistolHand Kind(ItemEntityWeapon weapon)
        {
            if (weapon == null || weapon.Blueprint.IsNatural || weapon.Blueprint.IsUnarmed) return SwordAndPistolHand.Other;
            if (ExactEquippedFirearmResolver.IsMarkedFirearm(weapon)) return SwordAndPistolHand.Shooting;
            if (weapon.Blueprint.IsMelee) return SwordAndPistolHand.MeleeWeapon;
            switch (weapon.Blueprint.Category)
            {
                case WeaponCategory.LightCrossbow:
                case WeaponCategory.HeavyCrossbow:
                case WeaponCategory.HandCrossbow:
                case WeaponCategory.LightRepeatingCrossbow:
                case WeaponCategory.HeavyRepeatingCrossbow: return SwordAndPistolHand.Shooting;
                default: return SwordAndPistolHand.Other;
            }
        }

        /// <summary>The hand with the melee weapon of a covered shot, or null when the shot is not covered.</summary>
        internal static WeaponSlot CoveringHand(RuleAttackRoll shot)
        {
            RuleAttackWithWeapon attack = shot == null ? null : shot.RuleAttackWithWeapon;
            UnitEntityData shooter = attack == null ? null : shot.Initiator;
            if (Feat == null || shooter == null || shooter.Body == null || shot.Weapon == null || !shooter.Descriptor.HasFact(Feat)) return null;
            HandSlot first = shooter.Body.PrimaryHand, second = shooter.Body.SecondaryHand;
            bool main = first != null && ReferenceEquals(first.MaybeWeapon, shot.Weapon);
            HandSlot firing = main ? first : second, other = main ? second : first;
            if (firing == null || other == null || !ReferenceEquals(firing.MaybeWeapon, shot.Weapon)) return null;
            ItemEntityWeapon blade = other.MaybeWeapon;
            return SwordAndPistolPolicy.Covers(true, attack.IsFullAttack, attack.IsAttackOfOpportunity, Kind(shot.Weapon), Kind(blade),
                shot.Weapon.HoldInTwoHands || blade != null && blade.HoldInTwoHands) ? other : null;
        }

        /// <summary>The game's own conditions for a threat, asked about this one hand.</summary>
        internal static bool Threatens(UnitEntityData shooter, WeaponSlot blade, UnitEntityData foe)
        {
            return SwordAndPistolPolicy.Threatens(shooter.Descriptor.State.CanAct, shooter.IsReach(foe, blade),
                UnitPartConcealment.Calculate(shooter, foe, false) == Concealment.Total);
        }

        private static bool BeforeShotProvokes(UnitCombatEngagementController __instance, RuleAttackRoll __0)
        {
            try
            {
                if (__0 == null || __0.DoNotProvokeAttacksOfOpportunity ||
                    __0.AttackType != AttackType.Ranged && __0.AttackType != AttackType.RangedTouch) return true;
                WeaponSlot blade = CoveringHand(__0);
                if (blade == null) return true;
                UnitEntityData shooter = __0.Initiator;
                UnitEntityData[] foes = shooter.CombatState.EngagedBy.ToArray();
                UnitEntityData[] spared = foes.Where(foe => Threatens(shooter, blade, foe)).ToArray();
                if (_frame != UnityEngine.Time.frameCount || !ReferenceEquals(_shooter, shooter))
                {
                    Asked.Clear();
                    _frame = UnityEngine.Time.frameCount;
                    _shooter = shooter;
                }
                foreach (UnitEntityData foe in foes.Except(spared))
                    if (Asked.Add(foe)) __instance.ForceAttackOfOpportunity(foe, shooter);
                _context.Logger.Info("sword-and-pistol", "shot", "unit=" + shooter.CharacterName + ";spared=" + spared.Length + ";asked=" + (foes.Length - spared.Length));
                return false;
            }
            catch (Exception exception)
            {
                _context.Logger.Failure("sword-and-pistol", "shot.failed", "This shot provokes as usual.", exception);
                return true;
            }
        }
    }
}
