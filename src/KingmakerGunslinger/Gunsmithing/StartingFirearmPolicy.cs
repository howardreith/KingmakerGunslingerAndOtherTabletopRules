using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.Gunsmithing
{
    internal enum StartingFirearmProfile
    {
        BaseDefault,
        Pistolero,
        MusketMaster,
        ExplicitMusket,
        ExplicitPistol,
        ExplicitBlunderbuss
    }

    internal static class StartingFirearmPolicy
    {
        /// <summary>An archetype with a fixed firearm comes first, then the character's choice, then the pistol.</summary>
        internal static StartingFirearmProfile Resolve(bool hasMusketMaster,
            bool hasPistolero, FirearmKind? chosen)
        {
            if (hasMusketMaster) return StartingFirearmProfile.MusketMaster;
            if (hasPistolero) return StartingFirearmProfile.Pistolero;
            if (chosen == FirearmKind.Musket) return StartingFirearmProfile.ExplicitMusket;
            if (chosen == FirearmKind.Blunderbuss) return StartingFirearmProfile.ExplicitBlunderbuss;
            if (chosen == FirearmKind.Pistol) return StartingFirearmProfile.ExplicitPistol;
            return StartingFirearmProfile.BaseDefault;
        }

        internal static FirearmKind KindOf(StartingFirearmProfile profile)
        {
            return profile == StartingFirearmProfile.MusketMaster ||
                profile == StartingFirearmProfile.ExplicitMusket ? FirearmKind.Musket :
                profile == StartingFirearmProfile.ExplicitBlunderbuss ? FirearmKind.Blunderbuss :
                FirearmKind.Pistol;
        }

        /// <summary>Adds the selection to the class and to both archetypes that replace it, or to none of them.</summary>
        internal static void Publish<T>(IList<T>[] lists, T selection) where T : class
        {
            if (lists.Any(list => list == null || list.Contains(selection)))
                throw new InvalidOperationException("The starting firearm choice has no complete, unpublished set of level 1 entries.");
            var written = new List<IList<T>>();
            try
            {
                foreach (IList<T> list in lists)
                {
                    list.Add(selection);
                    written.Add(list);
                }
            }
            catch
            {
                foreach (IList<T> list in written) list.Remove(selection);
                throw;
            }
        }
    }
}
