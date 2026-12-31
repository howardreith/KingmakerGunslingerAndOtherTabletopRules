using System.Collections.Generic;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    /// <summary>What a held creature has no second hand for.</summary>
    internal enum HandsRefusal { None, Loading, Weapon }

    /// <summary>What the decision asks of the game. The native adapter implements it; the domain tests script it.</summary>
    internal interface IHeldHandsGame<TAbility>
    {
        /// <summary>Whether the ability's user is held now. Leaves at once where there is no field at all.</summary>
        bool UserHeld(TAbility ability);
        /// <summary>Whether the weapon in the user's hand needs both hands now.</summary>
        bool WeaponNeedsBothHands(TAbility ability);
        /// <summary>The ability's components as they are now, or null.</summary>
        IReadOnlyList<object> Components(TAbility ability);
        bool Loads(object component);
        /// <summary>Whether this component or action itself strikes with the weapon in hand.</summary>
        bool Strikes(object part);
        /// <summary>What lies directly inside: the actions of a list, or the lists of an action or component. Null for nothing.</summary>
        IReadOnlyList<object> Inside(object part);
    }

    /// <summary>
    /// Whether a held creature lacks the second hand for an ability: loading a gun, or a strike with a two-handed weapon. Offering
    /// the ability, saying why not, ending an order and carrying one out all ask here, and nothing is kept between two questions.
    /// Nothing guarantees that an ability stays as it is, since another mod can replace a component or an action within the same
    /// array, so an old answer could end a legal order. Only the ability of a creature that is held now is looked at.
    /// </summary>
    internal static class HeldHands
    {
        private const int Deepest = 6;

        internal static HandsRefusal Refusal<TAbility>(IHeldHandsGame<TAbility> game, TAbility ability) where TAbility : class
        {
            if (ability == null || !game.UserHeld(ability)) return HandsRefusal.None;
            IReadOnlyList<object> components = game.Components(ability);
            if (components == null) return HandsRefusal.None;
            for (int i = 0; i < components.Count; i++) if (game.Loads(components[i])) return HandsRefusal.Loading;
            return game.WeaponNeedsBothHands(ability) && AnyStrikes(game, components, 0) ? HandsRefusal.Weapon : HandsRefusal.None;
        }

        // Actions can lie inside conditions, saving throws and the like.
        private static bool AnyStrikes<TAbility>(IHeldHandsGame<TAbility> game, IReadOnlyList<object> parts, int depth)
        {
            if (parts == null || depth > Deepest) return false;
            for (int i = 0; i < parts.Count; i++)
                if (parts[i] != null && (game.Strikes(parts[i]) || AnyStrikes(game, game.Inside(parts[i]), depth + 1))) return true;
            return false;
        }
    }
}
