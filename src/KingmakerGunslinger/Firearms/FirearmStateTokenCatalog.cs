using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Ammunition;

namespace KingmakerGunslinger.Firearms
{
    /// <summary>
    /// Strict finite codec for the Sprint 12 capacity-one persistence experiment.
    /// Absence of a token represents the canonical empty/normal state.
    /// </summary>
    internal sealed class FirearmStateTokenCatalog
    {
        internal const string LoadedNormalTokenId = "kmg.state.v1.loaded-normal.lead-ball";
        internal const string BrokenEmptyTokenId = "kmg.state.v1.broken-empty";
        internal const string BrokenLoadedTokenId = "kmg.state.v1.broken-loaded.lead-ball";
        internal const string PaperLoadedNormalTokenId =
            "kmg.state.v1.loaded-normal.paper-cartridge";
        internal const string PaperBrokenLoadedTokenId =
            "kmg.state.v1.broken-loaded.paper-cartridge";
        internal const string WreckedTokenId = "kmg.state.v1.wrecked";
        internal const string FlareLoadedNormalTokenId =
            "kmg.state.v1.loaded-normal.flare-cartridge";
        internal const string FlareBrokenLoadedTokenId =
            "kmg.state.v1.broken-loaded.flare-cartridge";
        internal const string DragonsBreathLoadedNormalTokenId =
            "kmg.state.v1.loaded-normal.dragons-breath-cartridge";
        internal const string DragonsBreathBrokenLoadedTokenId =
            "kmg.state.v1.broken-loaded.dragons-breath-cartridge";

        internal static readonly AmmunitionId DiagnosticLeadBall =
            new AmmunitionId("kmg.debug.lead-ball");

        private readonly Dictionary<string, FirearmStateTokenDefinition> _byToken;
        private readonly Dictionary<FirearmState, FirearmStateTokenDefinition> _byState;
        private readonly FirearmStateTokenDefinition[] _definitions;

        internal FirearmStateTokenCatalog(
            IEnumerable<FirearmStateTokenDefinition> definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException("definitions");
            }

            _byToken = new Dictionary<string, FirearmStateTokenDefinition>(StringComparer.Ordinal);
            _byState = new Dictionary<FirearmState, FirearmStateTokenDefinition>();
            foreach (FirearmStateTokenDefinition definition in definitions)
            {
                if (definition == null)
                {
                    throw new ArgumentException(
                        "A state-token catalog cannot contain a null definition.",
                        "definitions");
                }

                if (definition.State == FirearmState.CreateEmpty())
                {
                    throw new ArgumentException(
                        "The canonical empty/normal state is represented by token absence and must not have a token.",
                        "definitions");
                }

                if (_byToken.ContainsKey(definition.TokenId))
                {
                    throw new ArgumentException(
                        "Duplicate state-token ID '" + definition.TokenId + "'.",
                        "definitions");
                }

                if (_byState.ContainsKey(definition.State))
                {
                    throw new ArgumentException(
                        "Two state-token definitions encode the same firearm state.",
                        "definitions");
                }

                _byToken.Add(definition.TokenId, definition);
                _byState.Add(definition.State, definition);
            }

            if (_byToken.Count == 0)
            {
                throw new ArgumentException(
                    "At least one non-default state-token definition is required.",
                    "definitions");
            }

            _definitions = _byToken.Values
                .OrderBy(definition => definition.TokenId, StringComparer.Ordinal)
                .ToArray();
        }

        internal IReadOnlyList<FirearmStateTokenDefinition> Definitions
        {
            get
            {
                var copy = new FirearmStateTokenDefinition[_definitions.Length];
                Array.Copy(_definitions, copy, _definitions.Length);
                return copy;
            }
        }

        /// <summary>
        /// The most lead-ball rounds a registered (saved) state token can hold.
        /// Production registers CreateCapacityOneDiagnostic, so a firearm with a
        /// larger capacity cannot be represented (see FirearmCapacityContainment).
        /// </summary>
        internal const int DurableLeadBallCapacity = 1;

        internal static FirearmStateTokenCatalog CreateCapacityOneDiagnostic()
        {
            return CreateBasicCapacity(DurableLeadBallCapacity);
        }

        internal static FirearmStateTokenCatalog CreateBasicCapacity(int capacity)
        {
            if (capacity < FirearmDefinition.MinimumCapacity ||
                capacity > FirearmDefinition.MaximumCapacity)
                throw new ArgumentOutOfRangeException("capacity");

            var definitions = new List<FirearmStateTokenDefinition>();
            definitions.Add(new FirearmStateTokenDefinition(BrokenEmptyTokenId,
                State(0, null, FirearmCondition.Broken)));
            definitions.Add(new FirearmStateTokenDefinition(WreckedTokenId,
                State(0, null, FirearmCondition.Wrecked)));
            definitions.Add(new FirearmStateTokenDefinition(PaperLoadedNormalTokenId,
                State(1, ReloadAmmunitionProfileCatalog.PaperCartridge.LoadedAmmunition,
                    FirearmCondition.Normal)));
            definitions.Add(new FirearmStateTokenDefinition(PaperBrokenLoadedTokenId,
                State(1, ReloadAmmunitionProfileCatalog.PaperCartridge.LoadedAmmunition,
                    FirearmCondition.Broken)));
            // Gun Chemist mission: the two craft-only alchemical cartridges keep their own loaded identity on the exact
            // item, for a Normal and a Broken (misfired but still loaded) firearm.
            definitions.Add(new FirearmStateTokenDefinition(FlareLoadedNormalTokenId,
                State(1, ReloadAmmunitionProfileCatalog.FlareCartridge.LoadedAmmunition,
                    FirearmCondition.Normal)));
            definitions.Add(new FirearmStateTokenDefinition(FlareBrokenLoadedTokenId,
                State(1, ReloadAmmunitionProfileCatalog.FlareCartridge.LoadedAmmunition,
                    FirearmCondition.Broken)));
            definitions.Add(new FirearmStateTokenDefinition(DragonsBreathLoadedNormalTokenId,
                State(1, ReloadAmmunitionProfileCatalog.DragonsBreathCartridge.LoadedAmmunition,
                    FirearmCondition.Normal)));
            definitions.Add(new FirearmStateTokenDefinition(DragonsBreathBrokenLoadedTokenId,
                State(1, ReloadAmmunitionProfileCatalog.DragonsBreathCartridge.LoadedAmmunition,
                    FirearmCondition.Broken)));
            for (int rounds = 1; rounds <= capacity; rounds++)
            {
                string normalToken = rounds == 1
                    ? LoadedNormalTokenId
                    : "kmg.state.v1.loaded-normal.rounds-" + rounds + ".lead-ball";
                string brokenToken = rounds == 1
                    ? BrokenLoadedTokenId
                    : "kmg.state.v1.broken-loaded.rounds-" + rounds + ".lead-ball";
                definitions.Add(new FirearmStateTokenDefinition(normalToken,
                    State(rounds, DiagnosticLeadBall, FirearmCondition.Normal)));
                definitions.Add(new FirearmStateTokenDefinition(brokenToken,
                    State(rounds, DiagnosticLeadBall, FirearmCondition.Broken)));
            }
            return new FirearmStateTokenCatalog(definitions);
        }

        /// <summary>
        /// Every state of a double-barreled firearm that the released tokens cannot hold: each barrel empty or loaded, which
        /// of two rounds fires next, Normal or Broken. An empty firearm uses the released forms (no token, Broken, Wrecked).
        /// Dragon's Breath is a blunderbuss load and has none. A later ammunition adds its own tokens and changes none of these.
        /// </summary>
        internal static FirearmStateTokenDefinition[] DoubleBarreled()
        {
            var loads = new[] {
                new KeyValuePair<string, AmmunitionId>("empty", null),
                new KeyValuePair<string, AmmunitionId>("ball", DiagnosticLeadBall),
                new KeyValuePair<string, AmmunitionId>("paper", ReloadAmmunitionProfileCatalog.PaperCartridge.LoadedAmmunition),
                new KeyValuePair<string, AmmunitionId>("flare", ReloadAmmunitionProfileCatalog.FlareCartridge.LoadedAmmunition) };
            var result = new List<FirearmStateTokenDefinition>();
            foreach (FirearmCondition condition in new[] { FirearmCondition.Normal, FirearmCondition.Broken })
                foreach (var first in loads)
                    foreach (var second in loads)
                        for (int next = 0; next < FirearmBarrels.Count; next++)
                        {
                            if ((next == 0 ? first : second).Value == null) continue;
                            result.Add(new FirearmStateTokenDefinition("kmg.state.v2." +
                                (condition == FirearmCondition.Normal ? "normal" : "broken") + "." + first.Key + "-" + second.Key +
                                ".next-" + (next + 1).ToString(CultureInfo.InvariantCulture),
                                FirearmState.WithBarrels(new FirearmBarrels(first.Value, second.Value, next), condition)));
                        }
            return result.ToArray();
        }

        private static FirearmState State(
            int rounds,
            AmmunitionId ammunition,
            FirearmCondition condition)
        {
            return new FirearmState(FirearmState.CurrentSchemaVersion,
                rounds, ammunition, condition);
        }

        internal FirearmState Decode(IEnumerable<string> tokenIds)
        {
            if (tokenIds == null)
            {
                throw new ArgumentNullException("tokenIds");
            }

            string[] materialized = tokenIds.ToArray();
            if (materialized.Any(string.IsNullOrWhiteSpace))
            {
                throw new InvalidDataException(
                    "A persisted firearm-state token ID was null or empty.");
            }

            if (materialized.Length == 0)
            {
                return FirearmState.CreateEmpty();
            }

            if (materialized.Length != 1)
            {
                throw new InvalidDataException(
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "Exactly zero or one firearm-state token is valid; observed {0}.",
                        materialized.Length));
            }

            FirearmStateTokenDefinition definition;
            if (!_byToken.TryGetValue(materialized[0], out definition))
            {
                throw new NotSupportedException(
                    "The persisted firearm-state token '" + materialized[0] + "' is unknown to this build.");
            }

            return definition.State;
        }

        internal string Encode(FirearmState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException("state");
            }

            if (state == FirearmState.CreateEmpty())
            {
                return null;
            }

            FirearmStateTokenDefinition definition;
            if (!_byState.TryGetValue(state, out definition))
            {
                throw new NotSupportedException(
                    "The firearm state is not representable by the Sprint 12 finite token catalog: " + state);
            }

            return definition.TokenId;
        }

        internal FirearmStateTokenDefinition RequireDefinition(string tokenId)
        {
            FirearmStateTokenDefinition definition;
            if (string.IsNullOrWhiteSpace(tokenId) || !_byToken.TryGetValue(tokenId, out definition))
            {
                throw new KeyNotFoundException(
                    "No firearm-state token definition exists for '" + (tokenId ?? "<null>") + "'.");
            }

            return definition;
        }

        internal bool ContainsToken(string tokenId)
        {
            return tokenId != null && _byToken.ContainsKey(tokenId);
        }
    }
}
