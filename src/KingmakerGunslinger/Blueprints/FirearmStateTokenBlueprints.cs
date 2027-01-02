using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Ecnchantments;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Firearms;
using UnityEngine;

namespace KingmakerGunslinger.Blueprints
{
    /// <summary>
    /// Registers six component-only, mechanically inert weapon enchantments that encode
    /// every non-default state supported by the Sprint 12 capacity-one persistence spike.
    /// </summary>
    internal static class FirearmStateTokenBlueprints
    {
        internal const string LoadedNormalSymbol = "KMG.Test.LoadedStateToken";
        internal const string BrokenEmptySymbol = "KMG.Test.BrokenEmptyStateToken";
        internal const string BrokenLoadedSymbol = "KMG.Test.BrokenLoadedStateToken";
        internal const string WreckedSymbol = "KMG.Test.WreckedStateToken";
        internal const string PaperLoadedNormalSymbol =
            "KMG.Ammunition.PaperLoadedNormalStateToken";
        internal const string PaperBrokenLoadedSymbol =
            "KMG.Ammunition.PaperBrokenLoadedStateToken";
        internal const string FlareLoadedNormalSymbol =
            "KMG.GunChemist.FlareLoadedNormalStateToken";
        internal const string FlareBrokenLoadedSymbol =
            "KMG.GunChemist.FlareBrokenLoadedStateToken";
        internal const string DragonsBreathLoadedNormalSymbol =
            "KMG.GunChemist.DragonsBreathLoadedNormalStateToken";
        internal const string DragonsBreathBrokenLoadedSymbol =
            "KMG.GunChemist.DragonsBreathBrokenLoadedStateToken";

        /// <summary>Non-default states with a registered token: six original plus the four Gun Chemist cartridge states.</summary>
        internal const int TokenCount = 10;

        private const string ComponentName = "$KMG_FirearmStateToken";

        internal static FirearmStateTokenBlueprintSet Register(
            BlueprintRegistry registry,
            ModLogger logger)
        {
            if (registry == null)
            {
                throw new ArgumentNullException("registry");
            }

            if (logger == null)
            {
                throw new ArgumentNullException("logger");
            }

            FirearmStateTokenCatalog catalog =
                FirearmStateTokenCatalog.CreateCapacityOneDiagnostic();
            var byToken = new Dictionary<string, BlueprintWeaponEnchantment>(StringComparer.Ordinal);

            RegisterOne(
                registry,
                byToken,
                LoadedNormalSymbol,
                "KMG_StateToken_LoadedNormal_LeadBall",
                catalog.RequireDefinition(FirearmStateTokenCatalog.LoadedNormalTokenId));
            RegisterOne(
                registry,
                byToken,
                BrokenEmptySymbol,
                "KMG_StateToken_BrokenEmpty",
                catalog.RequireDefinition(FirearmStateTokenCatalog.BrokenEmptyTokenId));
            RegisterOne(
                registry,
                byToken,
                BrokenLoadedSymbol,
                "KMG_StateToken_BrokenLoaded_LeadBall",
                catalog.RequireDefinition(FirearmStateTokenCatalog.BrokenLoadedTokenId));
            RegisterOne(
                registry,
                byToken,
                WreckedSymbol,
                "KMG_StateToken_Wrecked",
                catalog.RequireDefinition(FirearmStateTokenCatalog.WreckedTokenId));
            RegisterOne(
                registry,
                byToken,
                PaperLoadedNormalSymbol,
                "KMG_StateToken_LoadedNormal_PaperCartridge",
                catalog.RequireDefinition(FirearmStateTokenCatalog.PaperLoadedNormalTokenId));
            RegisterOne(
                registry,
                byToken,
                PaperBrokenLoadedSymbol,
                "KMG_StateToken_BrokenLoaded_PaperCartridge",
                catalog.RequireDefinition(FirearmStateTokenCatalog.PaperBrokenLoadedTokenId));
            // Gun Chemist mission: the craft-only Flare and Dragon's Breath cartridges (always registered, so saves that
            // hold them deserialize whatever the module settings).
            RegisterOne(
                registry,
                byToken,
                FlareLoadedNormalSymbol,
                "KMG_StateToken_LoadedNormal_FlareCartridge",
                catalog.RequireDefinition(FirearmStateTokenCatalog.FlareLoadedNormalTokenId));
            RegisterOne(
                registry,
                byToken,
                FlareBrokenLoadedSymbol,
                "KMG_StateToken_BrokenLoaded_FlareCartridge",
                catalog.RequireDefinition(FirearmStateTokenCatalog.FlareBrokenLoadedTokenId));
            RegisterOne(
                registry,
                byToken,
                DragonsBreathLoadedNormalSymbol,
                "KMG_StateToken_LoadedNormal_DragonsBreathCartridge",
                catalog.RequireDefinition(FirearmStateTokenCatalog.DragonsBreathLoadedNormalTokenId));
            RegisterOne(
                registry,
                byToken,
                DragonsBreathBrokenLoadedSymbol,
                "KMG_StateToken_BrokenLoaded_DragonsBreathCartridge",
                catalog.RequireDefinition(FirearmStateTokenCatalog.DragonsBreathBrokenLoadedTokenId));

            var set = new FirearmStateTokenBlueprintSet(catalog, byToken);
            Validate(set);
            logger.Info(
                "firearms",
                "persistence.tokens-ready",
                string.Format(
                    CultureInfo.InvariantCulture,
                    "Registered {0} no-op item-owned firearm-state token blueprints; absence encodes empty/normal.",
                    set.Count));
            return set;
        }

        internal static void Validate(FirearmStateTokenBlueprintSet set)
        {
            if (set == null)
            {
                throw new ArgumentNullException("set");
            }

            if (set.Count != TokenCount || set.Catalog.Definitions.Count != TokenCount)
            {
                throw new InvalidOperationException(
                    "The firearm token blueprint set must contain exactly ten non-default states.");
            }

            foreach (FirearmStateTokenDefinition definition in set.Catalog.Definitions)
            {
                BlueprintWeaponEnchantment blueprint = set.RequireBlueprint(definition.TokenId);
                FirearmStateTokenComponent[] markers =
                    (blueprint.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                    .OfType<FirearmStateTokenComponent>()
                    .ToArray();
                if (markers.Length != 1 || blueprint.ComponentsArray.Length != 1)
                {
                    throw new InvalidOperationException(
                        "A firearm-state token enchantment must contain exactly one marker and no gameplay components.");
                }

                if (!string.Equals(markers[0].name, ComponentName, StringComparison.Ordinal) ||
                    !definition.Equals(markers[0].Definition))
                {
                    throw new InvalidOperationException(
                        "A firearm-state token enchantment does not match its catalog definition.");
                }
            }
        }

        internal static string DoubleBarreledSymbol(FirearmStateTokenDefinition definition)
        {
            // kmg.state.v2.normal.ball-paper.next-2 -> KMG.Firearms.DoubleBarrelState.NormalBallPaperNext2
            return "KMG.Firearms.DoubleBarrelState." + string.Concat(definition.TokenId.Substring("kmg.state.v2.".Length)
                .Split('.', '-').Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1)).ToArray());
        }

        /// <summary>The released tokens plus the double-barreled ones, registered in the caller's own registry.</summary>
        internal static FirearmStateTokenBlueprintSet RegisterDoubleBarreled(BlueprintRegistry registry, FirearmStateTokenBlueprintSet released)
        {
            if (registry == null) throw new ArgumentNullException("registry");
            if (released == null) throw new ArgumentNullException("released");
            FirearmStateTokenDefinition[] added = FirearmStateTokenCatalog.DoubleBarreled();
            var byToken = released.Catalog.Definitions.ToDictionary(value => value.TokenId, value => released.RequireBlueprint(value.TokenId),
                StringComparer.Ordinal);
            foreach (FirearmStateTokenDefinition definition in added)
                RegisterOne(registry, byToken, DoubleBarreledSymbol(definition),
                    "KMG_StateToken_" + DoubleBarreledSymbol(definition).Substring("KMG.Firearms.".Length).Replace('.', '_'), definition);
            return new FirearmStateTokenBlueprintSet(new FirearmStateTokenCatalog(released.Catalog.Definitions.Concat(added)), byToken);
        }

        private static void RegisterOne(
            BlueprintRegistry registry,
            IDictionary<string, BlueprintWeaponEnchantment> byToken,
            string symbol,
            string internalName,
            FirearmStateTokenDefinition definition)
        {
            BlueprintWeaponEnchantment blueprint =
                registry.Register<BlueprintWeaponEnchantment>(
                    symbol,
                    delegate
                    {
                        BlueprintWeaponEnchantment created =
                            ScriptableObject.CreateInstance<BlueprintWeaponEnchantment>();
                        created.name = internalName;
                        FirearmStateTokenComponent marker =
                            FirearmStateTokenComponent.Create(definition);
                        marker.name = ComponentName;
                        created.ComponentsArray = new BlueprintComponent[] { marker };
                        return created;
                    });
            byToken.Add(definition.TokenId, blueprint);
        }
    }

    /// <summary>
    /// Immutable runtime lookup from strict state-token IDs to the registered no-op
    /// weapon-enchantment blueprints that Kingmaker is expected to serialize on items.
    /// </summary>
    internal sealed class FirearmStateTokenBlueprintSet
    {
        private readonly Dictionary<string, BlueprintWeaponEnchantment> _byToken;

        internal FirearmStateTokenBlueprintSet(
            FirearmStateTokenCatalog catalog,
            IDictionary<string, BlueprintWeaponEnchantment> byToken)
        {
            Catalog = catalog ?? throw new ArgumentNullException("catalog");
            if (byToken == null)
            {
                throw new ArgumentNullException("byToken");
            }

            _byToken = new Dictionary<string, BlueprintWeaponEnchantment>(
                byToken,
                StringComparer.Ordinal);
            if (_byToken.Any(pair => pair.Value == null))
            {
                throw new ArgumentException(
                    "A token blueprint lookup cannot contain null blueprints.",
                    "byToken");
            }
        }

        internal FirearmStateTokenCatalog Catalog { get; private set; }

        internal int Count
        {
            get { return _byToken.Count; }
        }

        internal BlueprintWeaponEnchantment RequireBlueprint(string tokenId)
        {
            BlueprintWeaponEnchantment blueprint;
            if (string.IsNullOrWhiteSpace(tokenId) || !_byToken.TryGetValue(tokenId, out blueprint))
            {
                throw new KeyNotFoundException(
                    "No registered weapon-enchantment blueprint exists for firearm-state token '" +
                    (tokenId ?? "<null>") + "'.");
            }

            return blueprint;
        }

        internal bool TryGetBlueprint(
            string tokenId,
            out BlueprintWeaponEnchantment blueprint)
        {
            blueprint = null;
            return tokenId != null && _byToken.TryGetValue(tokenId, out blueprint);
        }
    }
}
