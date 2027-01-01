using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.CraftMagicItemsCompatibility
{
    internal enum CraftMagicItemsCompatibilityAvailability
    {
        NotInstalled = 0,
        InstalledDisabled = 1,
        Incompatible = 2,
        Active = 3,
        Pending = 4,
        BridgeFaulted = 5,
        ProviderFailed = 6
    }

    internal sealed class CraftMagicItemsCompatibilityStatus
    {
        internal CraftMagicItemsCompatibilityStatus(
            CraftMagicItemsCompatibilityAvailability availability,
            string detail, int itemTypes, int creationBases, int recipes)
        {
            Availability = availability;
            Detail = detail ?? string.Empty;
            ItemTypes = itemTypes;
            CreationBases = creationBases;
            Recipes = recipes;
        }

        internal CraftMagicItemsCompatibilityAvailability Availability
        { get; private set; }
        internal string Detail { get; private set; }
        internal int ItemTypes { get; private set; }
        internal int CreationBases { get; private set; }
        internal int Recipes { get; private set; }

        /// <summary>What is off although the rest works, or null.</summary>
        internal string Limits { get; set; }

        internal string Display
        {
            get
            {
                return Availability == CraftMagicItemsCompatibilityAvailability
                    .Active ? Limits == null ? "active" :
                        "active, but off with this version: " + Limits +
                        " (see log)" :
                    Availability == CraftMagicItemsCompatibilityAvailability
                    .NotInstalled ? "not installed" :
                    Availability == CraftMagicItemsCompatibilityAvailability
                    .InstalledDisabled ? "installed but disabled" :
                    Availability == CraftMagicItemsCompatibilityAvailability
                    .Pending ? "initializing" :
                    Availability == CraftMagicItemsCompatibilityAvailability
                    .BridgeFaulted ? "KMG compatibility UI fault, see log" :
                    Availability == CraftMagicItemsCompatibilityAvailability
                    .ProviderFailed ? "installed but failed to load, see log" :
                    "incompatible, see log";
            }
        }
    }

    internal static class CraftMagicItemsCompatibilityStatusRegistry
    {
        private static readonly object Gate = new object();
        private static string _limits;
        private static CraftMagicItemsCompatibilityStatus _current =
            new CraftMagicItemsCompatibilityStatus(
                CraftMagicItemsCompatibilityAvailability.NotInstalled,
                "CraftMagicItems UMM entry was not detected.", 0, 0, 0);

        internal static CraftMagicItemsCompatibilityStatus Current
        { get { lock (Gate) return _current; } }

        internal static void Update(CraftMagicItemsCompatibilityStatus value)
        {
            if (value == null) throw new ArgumentNullException("value");
            lock (Gate)
            {
                value.Limits = _limits;
                _current = value;
            }
        }

        /// <summary>Known once the crafting mod has been looked at, and true
        /// for every later state of this session.</summary>
        internal static void Limit(IEnumerable<string> operations)
        {
            string limits = string.Join(", ", operations.ToArray());
            lock (Gate)
                _current.Limits = _limits = limits.Length == 0 ? null : limits;
        }
    }
}
