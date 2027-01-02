using System;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Mechanics;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Graveslinger
{
    /// <summary>
    /// Keeps a <see cref="GhostbaneRecord"/> on one exact item: a stack of bullets, or one barrel of a firearm. It is an
    /// enchantment without any effect of its own, so the item's blueprint is never touched and the game saves it with the item.
    /// The maker is saved as a character reference, not as a copy of the character.
    /// </summary>
    internal sealed class GhostbaneMark
    {
        internal static readonly GhostbaneMark Stack = new GhostbaneMark(0);
        private static readonly GhostbaneMark[] Barrels = { new GhostbaneMark(1), new GhostbaneMark(2) };
        // Three numbers of the context, in this order. Nothing ever recalculates them.
        private static readonly AbilityRankType[] Slots = { AbilityRankType.Default, AbilityRankType.DamageDice, AbilityRankType.DamageBonus };
        private static readonly FieldInfo Caster = Field("m_CasterReference");
        private static readonly FieldInfo Owner = Field("m_OwnerDescriptor");
        private static readonly ConstructorInfo Reference = typeof(UnitReference).GetConstructor(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(string) }, null);
        private readonly int _index;

        private GhostbaneMark(int index) { _index = index; }

        internal static GhostbaneMark Barrel(int barrel) { return Barrels[barrel]; }

        private BlueprintWeaponEnchantment Blueprint
        {
            get { return GraveslingerBlueprints.Marks == null ? null : GraveslingerBlueprints.Marks[_index]; }
        }

        internal static void VerifyContract()
        {
            if (Caster == null || Caster.FieldType != typeof(UnitReference) || Owner == null || Reference == null)
                throw new MissingFieldException("The native mechanics context changed.");
        }

        /// <summary>Null when the item has no readable record. Two records on one item can't tell which is right, so that is none.</summary>
        internal GhostbaneRecord Read(ItemEntity item)
        {
            ItemEnchantment[] layers = Layers(item);
            MechanicsContext context = layers.Length == 1 ? layers[0].ParentContext : null;
            return context == null ? null : GhostbaneRecord.TryDecode(((UnitReference)Caster.GetValue(context)).UniqueId,
                Slots.Select(slot => context[slot]).ToArray());
        }

        /// <summary>Replaces whatever record the item had.</summary>
        internal void Write(ItemEntity item, GhostbaneRecord record)
        {
            if (item == null) throw new ArgumentNullException("item");
            if (record == null) throw new ArgumentNullException("record");
            Remove(item);
            // The game's constructor wants a character that is present. The maker may be away, so the reference is set afterwards.
            UnitEntityData present = Game.Instance.Player.MainCharacter.Value;
            var context = new MechanicsContext(present, present == null ? null : present.Descriptor, Blueprint, null, null);
            Caster.SetValue(context, Reference.Invoke(new object[] { record.MakerId }));
            Owner.SetValue(context, null);
            int[] values = record.Encode();
            for (int index = 0; index < Slots.Length; index++) context[Slots[index]] = values[index];
            if (item.AddEnchantment(Blueprint, context, null) == null || !record.Equals(Read(item)))
                throw new InvalidOperationException("The item did not keep the Ghostbane record.");
        }

        internal void Remove(ItemEntity item)
        {
            foreach (ItemEnchantment layer in Layers(item)) item.RemoveEnchantment(layer);
        }

        /// <summary>After any change of a firearm's loads: an empty barrel holds no record. Null means that the firearm is empty.</summary>
        internal static void DropFromEmptyBarrels(ItemEntity item, FirearmState state)
        {
            if (GraveslingerBlueprints.Marks == null || item == null) return;
            for (int barrel = 0; barrel < Barrels.Length; barrel++)
                if (state == null || state.IsBarrelEmpty(barrel)) Barrels[barrel].Remove(item);
        }

        private ItemEnchantment[] Layers(ItemEntity item)
        {
            BlueprintWeaponEnchantment blueprint = Blueprint;
            return item == null || blueprint == null ? new ItemEnchantment[0]
                : item.Enchantments.Where(value => value != null && ReferenceEquals(value.Blueprint, blueprint)).ToArray();
        }

        private static FieldInfo Field(string name)
        {
            return typeof(MechanicsContext).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        }
    }
}
