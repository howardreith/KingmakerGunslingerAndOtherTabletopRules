using System;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Ammunition;
using KingmakerGunslinger.Firearms;
using KingmakerGunslinger.Reloading;

namespace KingmakerGunslinger.Graveslinger
{
    /// <summary>
    /// Ghostbane from the barrel to the target. The record is read before the round leaves the barrel, and the shot is remembered as
    /// a Ghostbane shot only when it is live and the shooter made it. Cones never ask, so one bullet is never a field of them.
    /// </summary>
    internal static class GhostbaneRuntime
    {
        private static readonly ConditionalWeakTable<RulebookEvent, GhostbaneRecord> Shots =
            new ConditionalWeakTable<RulebookEvent, GhostbaneRecord>();

        internal static long Now { get { return Game.Instance.Player.GameTime.Ticks; } }

        internal static bool HasDeed(UnitDescriptor unit)
        {
            return unit != null && unit.Unit != null && GraveslingerBlueprints.GhostbaneShot != null && unit.HasFact(GraveslingerBlueprints.GhostbaneShot);
        }

        /// <summary>The record of the round that fires next from this state, live or not.</summary>
        internal static GhostbaneRecord Loaded(ItemEntity weapon, FirearmState state)
        {
            return state == null ? null : Loaded(weapon, state, state.NextBarrel);
        }

        // The mark counts only on the round it was made for.
        private static GhostbaneRecord Loaded(ItemEntity weapon, FirearmState state, int barrel)
        {
            if (GraveslingerBlueprints.Marks == null || weapon == null || state.IsBarrelEmpty(barrel)) return null;
            AmmunitionId round = state.Barrels == null ? state.LoadedAmmunition : state.Barrels[barrel];
            return round == ReloadAmmunitionProfileCatalog.GhostbaneBullet.LoadedAmmunition ? GhostbaneMark.Barrel(barrel).Read(weapon) : null;
        }

        /// <summary>The next round of this weapon, when its wielder would get the effect from it now.</summary>
        internal static GhostbaneRecord LoadedLive(ItemEntityWeapon weapon)
        {
            FirearmItemStateSnapshot firearm;
            string ignored;
            if (weapon == null || weapon.Wielder == null || !FirearmRuntimeState.Service.TryGetExisting(weapon, out firearm, out ignored)) return null;
            GhostbaneRecord record = Loaded(weapon, firearm.Repository.State);
            return IsLive(record, weapon.Wielder.Unit) ? record : null;
        }

        private static bool IsLive(GhostbaneRecord record, UnitEntityData shooter)
        {
            return shooter != null && GhostbaneRules.IsLive(record, shooter.UniqueId, HasDeed(shooter.Descriptor), Now);
        }

        /// <summary>The round of this attack has left the barrel. A Dead Shot's single rolls are noted in the same way.</summary>
        internal static void Fired(RulebookEvent attack, GhostbaneRecord record)
        {
            if (attack == null || !IsLive(record, attack.Initiator)) return;
            Shots.Remove(attack);
            Shots.Add(attack, record);
        }

        /// <summary>Whether this attack is a live Ghostbane shot of its maker.</summary>
        internal static bool IsGhostbane(RulebookEvent attack)
        {
            GhostbaneRecord ignored;
            return attack != null && Shots.TryGetValue(attack, out ignored);
        }

        /// <summary>A shot was taken back before its attack, and the round is in its barrel again.</summary>
        internal static void ReturnToBarrel(ItemEntityWeapon weapon, FirearmState state, GhostbaneRecord record)
        {
            if (record != null) GhostbaneMark.Barrel(state.NextBarrel).Write(weapon, record);
        }

        internal static string DescribeBarrel(ItemEntity weapon, FirearmState state, int barrel)
        {
            return Describe(Loaded(weapon, state, barrel));
        }

        /// <summary>Null when the bullet is an ordinary one by now.</summary>
        internal static string Describe(GhostbaneRecord record)
        {
            if (record == null) return null;
            UnitEntityData maker = Game.Instance.Player.AllCharacters.FirstOrDefault(unit => unit != null && unit.UniqueId == record.MakerId);
            return GhostbaneRules.Describe(record, maker == null ? null : maker.CharacterName, Now);
        }
    }

    /// <summary>
    /// The part of a reload that marks the barrel: only after the bullet and the powder are spent and the round is in. It runs
    /// together with an infusion of the same reload, and both are undone together.
    /// </summary>
    internal sealed class GhostbaneReload : IFirearmReloadAttachment
    {
        private readonly IFirearmReloadAttachment _other;
        private readonly ItemEntityWeapon _weapon;
        private readonly GhostbaneMark _barrel;
        private readonly KingmakerReloadAmmunitionInventory _ammunition;

        private GhostbaneReload(IFirearmReloadAttachment other, ItemEntityWeapon weapon, int barrel, KingmakerReloadAmmunitionInventory ammunition)
        {
            _other = other;
            _weapon = weapon;
            _barrel = GhostbaneMark.Barrel(barrel);
            _ammunition = ammunition;
        }

        /// <summary>The reload's own participant, with the Ghostbane mark when this reload loads such a bullet.</summary>
        internal static IFirearmReloadAttachment Join(IFirearmReloadAttachment other, UnitDescriptor shooter, ItemEntityWeapon weapon,
            FirearmState before, ReloadAmmunitionProfile profile, KingmakerReloadAmmunitionInventory ammunition)
        {
            return profile == null || profile.SourceKind != ReloadAmmunitionSourceKind.GhostbaneBullet || !GhostbaneRuntime.HasDeed(shooter)
                ? other : new GhostbaneReload(other, weapon, before.BarrelToLoad, ammunition);
        }

        public string Validate() { return _other == null ? null : _other.Validate(); }

        public void Commit()
        {
            if (_other != null) _other.Commit();
            _barrel.Write(_weapon, _ammunition.TakenGhostbane);
        }

        public void Rollback()
        {
            try { _barrel.Remove(_weapon); }
            finally { if (_other != null) _other.Rollback(); }
        }
    }
}
