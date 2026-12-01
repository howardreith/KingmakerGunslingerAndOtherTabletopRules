using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerGunslinger.RuntimeTesting
{
    /// <summary>
    /// In-game images of any summon for internal review (Phase 1, Sprint 3
    /// onward). The request names creature keys; each is cast, one at a time,
    /// through its registered execution into the loaded working save, held across
    /// frames while the Phase 0 party-camera review renders it idle, moving
    /// and attacking, then dismissed through the same cleanup the synchronous
    /// fixtures use, before the next creature is cast. Nothing is saved: the
    /// exact-working-load sentinel and the request-local cleanup assertion
    /// prove the save file was only ever read.
    ///
    /// The review images are the deliverable; the assertions only say whether
    /// each image is worth looking at (creature in frame, screen lit,
    /// rendering whenever the game reports it visible, dissolve finished).
    /// A creature that renders wrongly but in frame still passes here, and is
    /// caught by the person or the agent who looks at the file.
    /// </summary>
    internal sealed partial class RuntimeTestRunner
    {
        private const int CreatureReviewSpawnSettleUpdates = 2;
        private const int CreatureReviewCleanupSettleUpdates = 5;

        private List<SummonVariantSpec> _creatureReviewQueue;
        private int _creatureReviewIndex;
        private int _creatureReviewPhase;
        private int _creatureReviewSettle;
        private bool _creatureReviewQuantity;
        private UnitMoveTo[] _creatureReviewCrowdMoves;
        private Vector3[] _creatureReviewCrowdOrigins;
        private Vector3[] _creatureReviewCrowdDestinations;
        private float[] _creatureReviewCrowdTravel;
        private float[] _creatureReviewCrowdApproach;
        private float[] _creatureReviewCrowdVelocity;
        private UnitEntityData[] _creatureReviewCrowdAwakeBefore;
        private bool _creatureReviewCrowdWasPaused;
        private int _creatureReviewCrowdFrames;
        private int _creatureReviewCrowdWait;
        private bool _creatureReviewExpiryStarted;
        private bool _creatureReviewExpiryTimed;
        private bool _creatureReviewExpiryWasPaused;
        private bool _creatureReviewExpiryPauseRestored;
        private TimeSpan _creatureReviewExpiryStartTime;
        private TimeSpan _creatureReviewExpiryEndTime;
        private DateTime _creatureReviewExpiryStartUtc;
        private string _creatureReviewExpiryInitial = "<not run>";
        private UnitEntityData[] _creatureReviewUnits = Array.Empty<UnitEntityData>();
        private UnitEntityData _creatureReviewCaster;
        private UnitMoveTo _stirgePreyMove;
        private Vector3 _stirgePreyOriginalPosition;
        private Vector3 _stirgePreyMoveStart;
        private Vector3 _stirgePreyDestination;
        private bool _stirgePreyWasPaused;
        private bool _stirgePreyRelocated;
        private bool _stirgePreyMoveStarted;
        private bool _stirgePreyMoveRunning;
        private bool _stirgePreyMoveAccepted;
        private bool _stirgePreyAgentWantsMove;
        private float _stirgePreyTravel;
        private float _stirgePreyVelocity;
        private float _stirgePreyInitialGap;
        private float _stirgePreyMinGap;
        private int _stirgePreyFrames;
        private int _stirgePreyReachedFrame;
        private string _stirgePreySurvey;
        private UnitEntityData[] _creatureReviewParty;
        private object _creatureReviewGameState;
        private BlueprintScriptableObject[] _creatureReviewBlueprints;
        private readonly List<RuntimeTestAssertion> _creatureReviewAssertions =
            new List<RuntimeTestAssertion>();

        /// <summary>
        /// One variant per creature key: normally its own-tier single. The
        /// guarded Sprint 11 crowd request selects its own-tier-plus-two
        /// 1d4+1 route. Unknown or unrelated keys fail the request.
        /// </summary>
        internal static SummonVariantSpec[] ResolveCreatureReviewVariants(
            string creatures, SummonMultiplicity quantity = SummonMultiplicity.One)
        {
            if (quantity != SummonMultiplicity.One &&
                quantity != SummonMultiplicity.OneD4PlusOne)
                throw new InvalidOperationException(
                    "Unsupported creature-review quantity: " + quantity + ".");
            if (string.IsNullOrWhiteSpace(creatures))
                throw new InvalidOperationException(
                    "The creature review needs at least one creature key.");
            string[] keys = creatures.Split(new[] { ',' },
                    StringSplitOptions.RemoveEmptyEntries)
                .Select(value => value.Trim()).Where(value => value.Length > 0)
                .Distinct(StringComparer.Ordinal).ToArray();
            var result = new List<SummonVariantSpec>();
            foreach (string key in keys)
            {
                if (quantity != SummonMultiplicity.One &&
                    !IsGroundCrowdReviewKey(key))
                    throw new InvalidOperationException(
                        "This creature is not on the crowd review roster: " +
                        key + ".");
                SummonVariantSpec variant = Cleanup2CreatureReviewRoster.ResolveGeneratedVariant(key, quantity);
                // A withheld creature's art has to be inspected under the
                // party camera before its suppression is lifted, which cannot
                // be done through a published parent it does not have. Sprints
                // 11, 12 and 13 each opened this door for exactly their own
                // hidden creatures and closed it again at publication; the
                // Sprint 14 allowance is the same closed list and goes the same
                // way. It is a development-owned route and never a player one:
                // the parent the review casts through stays unpublished, and
                // removing these keys from the suppression set is what actually
                // publishes the creatures.
                bool suppressedSprint13Candidate =
                    IsSprint13CreatureReviewKey(key) &&
                    !SummonVisibilityCatalog.IsPublished(variant);
                bool suppressedSprint14Candidate =
                    IsSprint14InsectReviewKey(key) &&
                    !SummonVisibilityCatalog.IsPublished(variant);
                bool suppressedSprint16Candidate =
                    CrocodilianVisualPolicy.Keys.Contains(key) &&
                    !SummonVisibilityCatalog.IsPublished(variant);
                bool suppressedSprint17Snake =
                    SerpentineVisualPolicy.IsSnake(key) &&
                    !SummonVisibilityCatalog.IsPublished(variant);
                // Every creature rebodied on the donor rig: the Sprint 18
                // apes and the Sprint 19 four-armed pair. A withheld one of
                // these may be reviewed through a parent, because that is
                // what a hidden candidate review is for.
                bool suppressedDonorRigCandidate =
                    PrimateVisualPolicy.Keys.Contains(key, StringComparer.Ordinal) &&
                    !SummonVisibilityCatalog.IsPublished(variant);
                if (!SummonVisibilityCatalog.IsPublished(variant) &&
                    !suppressedSprint13Candidate &&
                    !suppressedSprint14Candidate &&
                    !suppressedSprint16Candidate &&
                    !suppressedSprint17Snake &&
                    !suppressedDonorRigCandidate)
                    throw new InvalidOperationException(
                        "A suppressed creature cannot be reviewed through a parent: " +
                        key + ".");
                result.Add(variant);
            }
            return result.ToArray();
        }

        /// <summary>
        /// Every creature the crowd review accepts. Both the request guard and
        /// the spawner ask this one question, so a sprint added to the roster
        /// below reaches both at once; assembling the same pair of rosters at
        /// two call sites is what previously let them disagree.
        /// </summary>
        private static bool IsGroundCrowdReviewKey(string key)
        {
            return IsSprint11UngulateReviewKey(key) ||
                IsSprint12QuadrupedReviewKey(key) ||
                CrocodilianVisualPolicy.Keys.Contains(key) ||
                SerpentineVisualPolicy.IsSnake(key) || key == "salamander" ||
                // Every creature on the donor rig: the two Sprint 18 apes
                // and the two Sprint 19 four-armed creatures. All four are
                // ground creatures wearing original bodies, which is exactly
                // what a crowd review is for - several of them on one floor
                // at once, where a body that only works alone shows up.
                PrimateVisualPolicy.Keys.Contains(key, StringComparer.Ordinal);
        }

        private static bool IsSprint11UngulateReviewKey(string key)
        {
            return key == "aurochs" || key == "bison" ||
                key == "rhinoceros" || key == "woolly-rhinoceros";
        }

        /// <summary>
        /// The four Sprint 12 compact quadrupeds. They are published now, so
        /// this list no longer waives the publication guard; it only names
        /// them as members of the crowd review roster.
        /// </summary>
        private static bool IsSprint12QuadrupedReviewKey(string key)
        {
            return key == "dire-rat" || key == "dog" || key == "hyena" ||
                key == "goblin-dog";
        }

        /// <summary>
        /// Sprint 13's three creatures. The Wolverine and the Shadow Mastiff
        /// ride the same Worg rig the Goblin Dog does; the Poison Frog rides
        /// the Giant Poisonous Frog. Only the Shadow Mastiff is suppressed;
        /// the other two are published roster members whose visuals are new,
        /// so naming all three here costs nothing and keeps the sprint's
        /// roster in one place.
        /// </summary>
        private static bool IsSprint13CreatureReviewKey(string key)
        {
            return key == "wolverine" || key == "shadow-mastiff" ||
                key == "poisonous-frog";
        }

        /// <summary>
        /// The insect family, all on the Giant Spider rig: Sprint 14's
        /// three, Sprint 15's two and Sprint 20's arachnid. They are
        /// reviewable while they are still withheld because the review
        /// casts through a development-owned private route rather than the
        /// player's menu, which is the only way to look at a creature
        /// before it publishes.
        /// </summary>
        private static bool IsSprint14InsectReviewKey(string key)
        {
            return key == "fire-beetle" || key == "giant-ant-worker" ||
                key == "giant-ant-soldier" || key == "giant-ant-drone" ||
                key == "giant-stag-beetle" ||
                key == Sprint14BonePolicy.ScorpionKey ||
                key == Sprint14BonePolicy.CrabKey;
        }

        private static bool IsOriginalReviewKey(string key)
        {
            // Dog is excluded on purpose: it keeps the native Dog
            // presentation, so it has no project-owned view to inspect.
            return OriginalFlightCleanupPolicy.Handles(key) || key == "giant-wasp" || key == "stirge" ||
                key == "dire-rat" || key == "hyena" || key == "goblin-dog" ||
                IsSprint11UngulateReviewKey(key) ||
                IsSprint14InsectReviewKey(key) ||
                IsSprint13CreatureReviewKey(key) ||
                CrocodilianVisualPolicy.Keys.Contains(key);
        }

        // The Sprint 12 quadrupeds already carry the "KMG_<key>_Original"
        // mesh name the ungulates use, so OriginalReviewVisualName needs no
        // new branch for them - its existing fallback is already correct.
        private static string OriginalReviewVisualName(string key)
        {
            if (key == "eagle") return ExpandedSummoningPteranodonViewPatch.EagleVisualName;
            if (key == "dire-bat") return ExpandedSummoningPteranodonViewPatch.DireBatVisualName;
            if (key == "pteranodon") return ExpandedSummoningPteranodonViewPatch.CustomVisualName;
            return key == "stirge"
                ? ExpandedSummoningPteranodonViewPatch.StirgeVisualName
                : key == "giant-wasp"
                    ? ExpandedSummoningPteranodonViewPatch.GiantWaspVisualName
                    : "KMG_" + key + "_Original";
        }

        private UnitEntityData[] SpawnExpandedSummoningCreatureReviewQuantity(
            SummonVariantSpec variant)
        {
            // The crowd route is still a closed list rather than any creature,
            // but it is no longer ungulate-only: Sprint 12's compact quadrupeds
            // need the same crowded-space review, and the ungulates are
            // published now, so the old "hidden ungulate" wording was stale on
            // both counts.
            if (variant == null ||
                !IsGroundCrowdReviewKey(variant.Creature.Key) ||
                variant.Multiplicity != SummonMultiplicity.OneD4PlusOne)
                throw new InvalidOperationException(
                    "Crowd review accepts only a creature on its roster, on a 1d4+1 route.");
            UnitEntityData caster = _creatureReviewCaster;
            UnitEntityData[] before = ExpandedSummoningKmgUnitsIn(
                caster.HoldingState);
            BlueprintAbility ability = ResolveExpandedSummoningExecution(
                _creatureReviewBlueprints, variant);
            caster.Descriptor.AddFact(ability);
            try
            {
                ExecuteExpandedSummoningRuntimeAbility(caster, ability,
                    variant.ParentTier);
                Game.Instance.EntityCreator.Tick();
            }
            finally
            {
                if (caster.Descriptor.HasFact(ability))
                    caster.Descriptor.RemoveFact(ability);
            }
            UnitEntityData[] appeared = ExpandedSummoningKmgUnitsIn(
                caster.HoldingState).Where(value => !before.Any(prior =>
                    ReferenceEquals(prior, value))).ToArray();
            string expectedName = ExpandedSummoningInternalName(
                ExpandedSummoningIdentityCatalog.UnitSymbol(variant.Creature));
            if (appeared.Length < 2 || appeared.Length > 5 ||
                appeared.Any(value => value.Blueprint == null ||
                    value.Blueprint.name != expectedName ||
                    !ReferenceEquals(value.HoldingState, caster.HoldingState)))
                throw new InvalidOperationException(
                    "Native ungulate quantity cast did not create two to five exact same-kind units in the loaded working area: " +
                    variant.StableKey + ";count=" + appeared.Length + ";names=" +
                    string.Join(",", appeared.Select(value => value.Blueprint == null ?
                        "<null>" : value.Blueprint.name).ToArray()) + ".");
            return appeared;
        }

        private bool StepExpandedSummoningGroundCrowdPath(string key)
        {
            try
            {
                if (_creatureReviewCrowdMoves == null)
                {
                    if (_creatureReviewUnits.Length < 2 ||
                        _creatureReviewUnits.Length > 5 ||
                        _creatureReviewUnits.Any(unit => unit == null ||
                            unit.View == null || unit.View.MovementAgent == null ||
                            !unit.IsInGame || !unit.Descriptor.State.CanMove))
                    {
                        if (_creatureReviewCrowdWait++ < MotionReviewFadeBudget)
                            return false;
                        throw new InvalidOperationException(
                            "The native quantity group was not ready for movement.");
                    }
                    if (_creatureReviewUnits.Any(unit =>
                        unit.Descriptor.Buffs.GetBuff(BlueprintRoot.Instance
                            .SystemMechanics.SummonedUnitAppearBuff) != null))
                    {
                        if (_creatureReviewCrowdWait++ < MotionReviewFadeBudget)
                            return false;
                        throw new InvalidOperationException(
                            "The quantity group's appearance buff did not clear.");
                    }
                    BeginExpandedSummoningGroundCrowdPath();
                    return false;
                }
                float delta = Game.Instance.TimeController.DeltaTime;
                for (int index = 0; index < _creatureReviewUnits.Length; index++)
                {
                    UnitEntityData unit = _creatureReviewUnits[index];
                    if (unit.Destroyed || unit.View == null ||
                        unit.View.MovementAgent == null)
                        throw new InvalidOperationException(
                            "A quantity member disappeared during native movement.");
                    if (delta > 0f)
                    {
                        unit.View.MovementAgent.TickMovement(delta);
                        unit.Position = unit.View.transform.position;
                    }
                    _creatureReviewCrowdVelocity[index] = Mathf.Max(
                        _creatureReviewCrowdVelocity[index],
                        unit.View.MovementAgent.Velocity.magnitude);
                    _creatureReviewCrowdTravel[index] = Mathf.Max(
                        _creatureReviewCrowdTravel[index], Vector2.Distance(
                            new Vector2(_creatureReviewCrowdOrigins[index].x,
                                _creatureReviewCrowdOrigins[index].z),
                            new Vector2(unit.Position.x, unit.Position.z)));
                    float originalGap = Vector2.Distance(new Vector2(
                            _creatureReviewCrowdOrigins[index].x,
                            _creatureReviewCrowdOrigins[index].z),
                        new Vector2(_creatureReviewCrowdDestinations[index].x,
                            _creatureReviewCrowdDestinations[index].z));
                    float currentGap = Vector2.Distance(new Vector2(
                            unit.Position.x, unit.Position.z),
                        new Vector2(_creatureReviewCrowdDestinations[index].x,
                            _creatureReviewCrowdDestinations[index].z));
                    _creatureReviewCrowdApproach[index] = Mathf.Max(
                        _creatureReviewCrowdApproach[index],
                        originalGap - currentGap);
                }
                _creatureReviewCrowdFrames++;
                if (_creatureReviewCrowdFrames < 240 &&
                    !_creatureReviewUnits.Select((unit, index) =>
                        Vector2.Distance(new Vector2(unit.Position.x,
                                unit.Position.z), new Vector2(
                                _creatureReviewCrowdDestinations[index].x,
                                _creatureReviewCrowdDestinations[index].z)))
                        .All(gap => gap <= 1.5f)) return false;
                FinishExpandedSummoningGroundCrowdPath(key, null);
                return true;
            }
            catch (Exception exception)
            {
                FinishExpandedSummoningGroundCrowdPath(key, exception);
                return true;
            }
        }

        private void BeginExpandedSummoningGroundCrowdPath()
        {
            if (AstarPath.active == null || _creatureReviewCaster == null)
                throw new InvalidOperationException(
                    "Crowd review has no native navigation graph or party anchor.");
            Pathfinding.NNInfo anchor = AstarPath.active.GetNearest(
                _creatureReviewCaster.Position);
            if (anchor.node == null || !anchor.node.Walkable)
                throw new InvalidOperationException(
                    "Crowd review has no walkable party floor node.");
            var offsets = new[] {
                new Vector3(9f, 0f, -3f), new Vector3(9f, 0f, -1f),
                new Vector3(9f, 0f, -5f), new Vector3(11f, 0f, -3f),
                new Vector3(7f, 0f, -3f), new Vector3(7f, 0f, -1f),
                new Vector3(7f, 0f, -5f), new Vector3(5f, 0f, -3f),
                new Vector3(5f, 0f, -1f), new Vector3(11f, 0f, -1f),
                new Vector3(11f, 0f, -5f), new Vector3(5f, 0f, -5f)
            };
            UnitEntityData[] party = Game.Instance.Player.Party.Where(value =>
                value != null && value.IsInGame).ToArray();
            var destinations = new List<Vector3>();
            foreach (Vector3 offset in offsets)
            {
                Vector3 requested = anchor.clampedPosition + offset;
                Pathfinding.NNInfo nearest = AstarPath.active.GetNearest(requested);
                if (nearest.node == null || !nearest.node.Walkable ||
                    nearest.node.Area != anchor.node.Area ||
                    nearest.node.GraphIndex != anchor.node.GraphIndex ||
                    Vector3.Distance(requested, nearest.clampedPosition) > 0.5f ||
                    party.Any(member => Vector3.Distance(member.Position,
                        nearest.clampedPosition) < 2.5f) ||
                    destinations.Any(value => Vector3.Distance(value,
                        nearest.clampedPosition) < 2f)) continue;
                destinations.Add(nearest.clampedPosition);
                if (destinations.Count == _creatureReviewUnits.Length) break;
            }
            if (destinations.Count != _creatureReviewUnits.Length)
                throw new InvalidOperationException(
                    "The surveyed connected floor has only " +
                    destinations.Count + " distinct crowd destinations for " +
                    _creatureReviewUnits.Length + " units.");
            _creatureReviewCrowdAwakeBefore = Game.Instance.State.AwakeUnits
                .ToArray();
            _creatureReviewCrowdWasPaused = Game.Instance.IsPaused;
            if (_creatureReviewCrowdWasPaused) Game.Instance.IsPaused = false;
            _creatureReviewCrowdMoves = new UnitMoveTo[_creatureReviewUnits.Length];
            _creatureReviewCrowdOrigins = _creatureReviewUnits.Select(unit =>
                unit.Position).ToArray();
            _creatureReviewCrowdDestinations = destinations.ToArray();
            _creatureReviewCrowdTravel = new float[_creatureReviewUnits.Length];
            _creatureReviewCrowdApproach = new float[_creatureReviewUnits.Length];
            _creatureReviewCrowdVelocity = new float[_creatureReviewUnits.Length];
            _creatureReviewCrowdFrames = 0;
            for (int index = 0; index < _creatureReviewUnits.Length; index++)
            {
                UnitEntityData unit = _creatureReviewUnits[index];
                if (!Game.Instance.State.AwakeUnits.Contains(unit))
                    Game.Instance.State.AwakeUnits.Add(unit);
                var move = new UnitMoveTo(destinations[index], 0.5f);
                move.Init(unit);
                if (!move.CanStart)
                    throw new InvalidOperationException(
                        "Native quantity member " + index +
                        " could not start its distinct move command.");
                unit.Commands.Run(move);
                if (!unit.Commands.Contains(move) ||
                    !ReferenceEquals(move.Executor, unit))
                    throw new InvalidOperationException(
                        "Native quantity member " + index +
                        " did not accept its move command.");
                _creatureReviewCrowdMoves[index] = move;
            }
        }

        private void FinishExpandedSummoningGroundCrowdPath(string key,
            Exception error)
        {
            var observations = new List<string>();
            bool traveled = error == null && _creatureReviewCrowdMoves != null;
            for (int index = 0; index < _creatureReviewUnits.Length; index++)
            {
                UnitEntityData unit = _creatureReviewUnits[index];
                if (unit != null && unit.Commands != null)
                    unit.Commands.InterruptMove();
                float distance = _creatureReviewCrowdTravel == null ? 0f :
                    _creatureReviewCrowdTravel[index];
                float approach = _creatureReviewCrowdApproach == null ? 0f :
                    _creatureReviewCrowdApproach[index];
                float velocity = _creatureReviewCrowdVelocity == null ? 0f :
                    _creatureReviewCrowdVelocity[index];
                float finalGap = _creatureReviewCrowdDestinations == null ||
                    unit == null ? float.PositiveInfinity : Vector2.Distance(
                        new Vector2(unit.Position.x, unit.Position.z),
                        new Vector2(_creatureReviewCrowdDestinations[index].x,
                            _creatureReviewCrowdDestinations[index].z));
                traveled = traveled && distance >= 0.75f &&
                    approach >= 0.75f && velocity > 0.01f &&
                    finalGap <= 1.5f;
                observations.Add(index + ":" + distance.ToString("0.##",
                    CultureInfo.InvariantCulture) + "/" + approach.ToString(
                    "0.##", CultureInfo.InvariantCulture) + "/" +
                    velocity.ToString("0.##", CultureInfo.InvariantCulture) +
                    "/" + finalGap.ToString("0.##", CultureInfo.InvariantCulture));
            }
            bool awakeRestored = true;
            string awakeEvidence = "legacy-owned-removal";
            if (_creatureReviewCrowdAwakeBefore != null)
            {
                bool ownedRestored = true;
                if (SerpentineVisualPolicy.IsSnake(key) || key == "salamander")
                    ownedRestored = RestoreSprint17SnakeCrowdAwake(key, out awakeEvidence);
                else
                    foreach (UnitEntityData unit in _creatureReviewUnits)
                        if (!_creatureReviewCrowdAwakeBefore.Contains(unit))
                            Game.Instance.State.AwakeUnits.Remove(unit);
                awakeRestored = ownedRestored && Game.Instance.State.AwakeUnits.SequenceEqual(
                    _creatureReviewCrowdAwakeBefore);
                Game.Instance.IsPaused = _creatureReviewCrowdWasPaused;
                _creatureReviewCrowdAwakeBefore = null;
            }
            _creatureReviewAssertions.Add(Assertion(
                "expanded-summoning-ground-crowd-path-" + key,
                "each native quantity member accepts a distinct simultaneous move and reaches its connected-floor destination",
                "count=" + _creatureReviewUnits.Length + ";frames=" +
                    _creatureReviewCrowdFrames + ";travel/approach/velocity/gap=" +
                    string.Join("|", observations.ToArray()) +
                    ";awakeRestored=" + awakeRestored +
                    ";awakeEvidence=" + awakeEvidence +
                    (error == null ? "" : ";error=" + error.GetType().Name +
                        ":" + error.Message),
                traveled && awakeRestored,
                "real UnitMoveTo commands on a simultaneous 1d4+1 group; native movement-agent samples and request-local state restoration"));
        }

        private bool StepExpandedSummoningGroundCrowdExpiry(string key)
        {
            try
            {
                if (!_creatureReviewExpiryStarted)
                {
                    BeginExpandedSummoningGroundCrowdExpiry();
                    _creatureReviewExpiryStarted = true;
                    return false;
                }
                Game.Instance.EntityDestroyer.Tick();
                bool allGone = _creatureReviewUnits.All(unit =>
                    unit.Destroyed && unit.View == null &&
                    unit.HoldingState == null);
                TimeSpan gameTime = Game.Instance.Player.GameTime;
                if (!allGone &&
                    gameTime < _creatureReviewExpiryEndTime +
                        TimeSpan.FromSeconds(10) &&
                    DateTime.UtcNow - _creatureReviewExpiryStartUtc <
                        TimeSpan.FromSeconds(180)) return false;
                FinishExpandedSummoningGroundCrowdExpiry(key, null);
                return true;
            }
            catch (Exception exception)
            {
                FinishExpandedSummoningGroundCrowdExpiry(key, exception);
                return true;
            }
        }

        private void BeginExpandedSummoningGroundCrowdExpiry()
        {
            TimeSpan clock = Game.Instance.Player.GameTime;
            BlueprintBuff summoned = BlueprintRoot.Instance.SystemMechanics
                .SummonedUnitBuff;
            Buff[][] markers = _creatureReviewUnits.Select(unit =>
                unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(value =>
                    ReferenceEquals(value.Blueprint, summoned)).ToArray())
                .ToArray();
            if (markers.Any(group => group.Length != 1))
                throw new InvalidOperationException(
                    "Every quantity member needs one exact native summon timer.");
            Buff[] exact = markers.Select(group => group[0]).ToArray();
            _creatureReviewExpiryTimed = exact.All(marker =>
                !marker.IsPermanent &&
                marker.EndTime > clock + TimeSpan.FromSeconds(1));
            _creatureReviewExpiryInitial = "count=" + exact.Length +
                ";timed=" + _creatureReviewExpiryTimed + ";remaining=" +
                string.Join("|", exact.Select(marker =>
                    (marker.EndTime - clock).TotalSeconds.ToString("0.##",
                        CultureInfo.InvariantCulture)).ToArray());
            if (!_creatureReviewExpiryTimed)
                throw new InvalidOperationException(
                    "A quantity member lacks a positive native duration.");
            _creatureReviewExpiryStartTime = clock;
            _creatureReviewExpiryEndTime = exact.Max(marker => marker.EndTime);
            _creatureReviewExpiryStartUtc = DateTime.UtcNow;
            _creatureReviewExpiryWasPaused = Game.Instance.IsPaused;
            if (_creatureReviewExpiryWasPaused) Game.Instance.IsPaused = false;
        }

        private void FinishExpandedSummoningGroundCrowdExpiry(string key,
            Exception error)
        {
            try
            {
                if (_creatureReviewExpiryStartUtc != default(DateTime))
                {
                    Game.Instance.IsPaused = _creatureReviewExpiryWasPaused;
                    _creatureReviewExpiryPauseRestored =
                        Game.Instance.IsPaused == _creatureReviewExpiryWasPaused;
                }
                BlueprintBuff summoned = BlueprintRoot.Instance.SystemMechanics
                    .SummonedUnitBuff;
                int markersLeft = _creatureReviewUnits.Count(unit =>
                    unit.Descriptor != null &&
                    unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(value =>
                        ReferenceEquals(value.Blueprint, summoned)));
                int live = _creatureReviewUnits.Count(unit =>
                    !unit.Destroyed || unit.View != null ||
                    unit.HoldingState != null);
                _creatureReviewAssertions.Add(Assertion(
                    "expanded-summoning-ground-crowd-expiry-" + key,
                    "all timed native summon markers expire and all quantity members leave the loaded area without a save write",
                    _creatureReviewExpiryInitial + ";markersLeft=" +
                        markersLeft + ";live=" + live +
                        ";gameElapsed=" + (Game.Instance.Player.GameTime -
                            _creatureReviewExpiryStartTime).TotalSeconds
                            .ToString("0.##", CultureInfo.InvariantCulture) +
                        ";wallElapsed=" + (DateTime.UtcNow -
                            _creatureReviewExpiryStartUtc).TotalSeconds
                            .ToString("0.##", CultureInfo.InvariantCulture) +
                        ";pauseRestored=" +
                        _creatureReviewExpiryPauseRestored +
                        (error == null ? "" : ";error=" +
                            error.GetType().Name + ":" + error.Message),
                    error == null && _creatureReviewExpiryTimed &&
                        _creatureReviewExpiryPauseRestored &&
                        markersLeft == 0 && live == 0,
                    "unpaused native game updates and entity-destruction queue; no clock jump or save write"));
            }
            finally
            {
                foreach (UnitEntityData unit in _creatureReviewUnits)
                    if (!unit.Destroyed || unit.View != null ||
                        unit.HoldingState != null)
                        CleanupExpandedSummoningUnit(unit);
                Game.Instance.EntityDestroyer.Tick();
            }
        }

        private Vector3 FindExpandedSummoningUngulateArtPoint(
            out string survey)
        {
            return FindExpandedSummoningArtPoint(_creatureReviewCaster, out survey);
        }

        // The anchor belongs to the caller's fixture. Other guarded scenarios
        // must not depend on CreatureReview's private initialization state.
        private static Vector3 FindExpandedSummoningArtPoint(UnitEntityData anchorCaster,
            out string survey)
        {
            if (anchorCaster == null) throw new InvalidOperationException("Art review has no fixture anchor.");
            if (AstarPath.active == null) throw new InvalidOperationException("Art review has no native path graph.");
            if (Kingmaker.Visual.FogOfWar.LineOfSightGeometry.Instance == null)
                throw new InvalidOperationException("Art review has no native sight survey.");
            Pathfinding.NNInfo anchor = AstarPath.active.GetNearest(
                anchorCaster.Position);
            if (anchor.node == null || !anchor.node.Walkable)
                throw new InvalidOperationException(
                    "Ungulate art review has no walkable party anchor.");
            // The save-free caster is separate from the native anchor party.
            // Review33 selected a floor point occupied by that caster because
            // only an EMPTY party included it; every subsequent walking lane
            // correctly refused the occupied origin. Preserve both sets.
            UnitEntityData[] party = Game.Instance.Player.Party.Concat(new[] { anchorCaster })
                .Where(value => value != null && value.IsInGame).Distinct().ToArray();
            Vector3 selected = Vector3.zero;
            int bestClearance = -1, candidates = 0;
            float bestPartyGap = float.MaxValue;
            for (int dx = -15; dx <= 15; dx += 3)
                for (int dz = -15; dz <= 15; dz += 3)
                {
                    Vector3 requested = anchor.clampedPosition +
                        new Vector3(dx, 0f, dz);
                    Pathfinding.NNInfo point = AstarPath.active.GetNearest(
                        requested);
                    if (point.node == null || !point.node.Walkable ||
                        point.node.Area != anchor.node.Area ||
                        point.node.GraphIndex != anchor.node.GraphIndex ||
                        Vector3.Distance(requested, point.clampedPosition) >
                            0.6f) continue;
                    float partyGap = party.Length == 0 ? 0f : party.Min(
                        value => Vector3.Distance(value.Position,
                            point.clampedPosition));
                    if (partyGap < 3.5f) continue;
                    candidates++;
                    int clearance = 0;
                    foreach (Vector3 direction in CompassOffsets)
                    {
                        Vector3 radial = point.clampedPosition +
                            direction * 3f;
                        Pathfinding.NNInfo edge = AstarPath.active.GetNearest(
                            radial);
                        if (edge.node == null || !edge.node.Walkable ||
                            edge.node.Area != anchor.node.Area ||
                            edge.node.GraphIndex != anchor.node.GraphIndex ||
                            Vector3.Distance(radial, edge.clampedPosition) >
                                0.6f || Kingmaker.Visual.FogOfWar
                                .LineOfSightGeometry.Instance.HasObstacle(
                                    point.clampedPosition + Vector3.up * 1.2f,
                                    edge.clampedPosition + Vector3.up * 1.2f,
                                    0)) continue;
                        clearance++;
                    }
                    if (clearance > bestClearance || clearance == bestClearance &&
                        partyGap < bestPartyGap)
                    {
                        selected = point.clampedPosition;
                        bestClearance = clearance;
                        bestPartyGap = partyGap;
                    }
                }
            survey = "candidates=" + candidates + ";clearance=" +
                bestClearance + "/" + CompassOffsets.Length + ";partyGap=" +
                bestPartyGap.ToString("0.##", CultureInfo.InvariantCulture) +
                ";point=" + selected;
            if (bestClearance < 6)
                throw new InvalidOperationException(
                    "No sufficiently open art review floor point: " + survey);
            return selected;
        }

        private void StepExpandedSummoningCreatureReview()
        {
            if (RuntimeTestRequestParser.Sprints30And31DispelUi(_request))
            {
                StepSprints30DispelWorkingUi();
                return;
            }
            if (_creatureReviewQueue == null)
            {
                if (!_context.FeatureModules.Active.ExpandedSummoning)
                    throw new InvalidOperationException(
                        "The creature review requires the Expanded Summoning module to be active.");
                UnitEntityData[] party = Game.Instance.Player.Party.Where(value =>
                    value != null && value.Descriptor != null).ToArray();
                if (party.Length != WorkingSaveSmokeScenario.ExpectedPartyCount)
                    throw new InvalidOperationException(
                        "The loaded working-save party fingerprint changed before the creature review.");
                UnitEntityData caster = party.FirstOrDefault(value =>
                    value.HoldingState != null);
                if (caster == null) throw new InvalidOperationException(
                    "The loaded working save has no party member in an active area state.");
                object gameState = ReadExactMember(Game.Instance, "State");
                int staleLeft = RemoveExpandedSummoningStaleSummons(gameState, party);
                if (staleLeft != 0)
                    throw new InvalidOperationException(
                        "Stale KMG summons could not be removed before the creature review: " +
                        staleLeft + " remain.");
                _creatureReviewParty = party;
                _creatureReviewCaster = caster;
                _creatureReviewGameState = gameState;
                _creatureReviewBlueprints = BlueprintBootstrap.Library
                    .GetAllBlueprints().Where(value => value != null).ToArray();
                _creatureReviewQueue = ResolveCreatureReviewVariants(
                    (string)_request.Parameters["creatures"],
                    _request.Parameters["quantity"] == null ?
                        SummonMultiplicity.One :
                        SummonMultiplicity.OneD4PlusOne).ToList();
                _creatureReviewQuantity = _request.Parameters["quantity"] != null;
                _creatureReviewIndex = 0;
                _creatureReviewPhase = 0;
                WriteLifecycleStage("creature-review-start");
                // Fall through: the first cast happens in the same guarded
                // update as the setup, exactly as the persistence prepare
                // casts its fixture.
            }
            if (_creatureReviewIndex >= _creatureReviewQueue.Count)
            {
                CompleteExpandedSummoningCreatureReview();
                return;
            }
            SummonVariantSpec variant = _creatureReviewQueue[_creatureReviewIndex];
            string key = variant.Creature.Key;
            switch (_creatureReviewPhase)
            {
                case 0:
                    _creatureReviewUnits = _creatureReviewQuantity ?
                        SpawnExpandedSummoningCreatureReviewQuantity(variant) :
                        SpawnExpandedSummoningVariants(
                            _creatureReviewBlueprints, _creatureReviewCaster,
                            new[] { variant }, "Creature review of " + key);
                    _creatureReviewCrowdMoves = null;
                    _creatureReviewCrowdWait = 0;
                    _creatureReviewCrowdFrames = 0;
                    _creatureReviewExpiryStarted = false;
                    _creatureReviewExpiryTimed = false;
                    _creatureReviewExpiryPauseRestored = false;
                    _creatureReviewExpiryStartUtc = default(DateTime);
                    _creatureReviewExpiryInitial = "<not run>";
                    ResetExpandedSummoningMotionReview(
                        ExpandedSummoningIdentityCatalog.UnitSymbol(variant.Creature)
                            .Replace('.', '_').Replace('-', '_'), key + "-review");

                    _creatureReviewSettle = 0;
                    _creatureReviewPhase = 1;
                    WriteLifecycleStage("creature-review-" + key + "-summoned");
                    return;
                case 1:
                    if (_creatureReviewSettle++ < CreatureReviewSpawnSettleUpdates) return;
                    _creatureReviewPhase = _creatureReviewQuantity ? 4 : 2;
                    return;
                case 4:
                    if (!StepExpandedSummoningGroundCrowdPath(key)) return;
                    _creatureReviewPhase = 2;
                    return;
                case 2:
                    if (!StepExpandedSummoningMotionReview(_creatureReviewUnits,
                            "summoned")) return;
                    // Sprint 5: a creature with a registered visual variant
                    // must show it applied on the reviewed view.
                    bool variantRegistered = _creatureReviewUnits.Any(unit =>
                        ExpandedSummoningVisualVariantPatch.RegisteredBlueprintNames
                            .Contains(unit.Blueprint.name));
                    string variantOutcome = string.Join("|", _creatureReviewUnits.Select(
                        unit => ExpandedSummoningVisualVariantPatch.DescribeView(unit.View))
                        .ToArray());
                    bool variantValid = !variantRegistered || _creatureReviewUnits.All(
                        unit => ExpandedSummoningVisualVariantPatch.DescribeView(unit.View)
                            .StartsWith("variant:applied", StringComparison.Ordinal));
                    // Round 8: the attach-time outcome alone proved nothing
                    // about the render (the controller had replaced the
                    // clones); the materials on the view at capture time are
                    // recorded and, for a registered variant, must still be
                    // the project clones.
                    bool retainedAll = true;
                    var materialsNow = new List<string>();
                    foreach (UnitEntityData unit in _creatureReviewUnits)
                    {
                        bool retained;
                        materialsNow.Add(DescribeExpandedSummoningViewMaterials(unit,
                            out retained));
                        retainedAll = retainedAll && retained;
                    }
                    bool retainedValid = !variantRegistered || retainedAll;
                    string waspIsolatedView = key == "giant-wasp"
                        ? CaptureWaspWithoutAuxiliaryRenderer(_creatureReviewUnits[0])
                        : "<not applicable>";
                    _creatureReviewAssertions.Add(Assertion(
                        "expanded-summoning-creature-review-" + key,
                        (SerpentineVisualPolicy.IsSnake(key) ? "idle, moving-a, moving-b and post-move" :
                            "idle, moving-a, moving-b and attack") +
                            " captures in frame, lit, intact, rendering wherever the game reports the unit visible and rendering at least once" +
                            (variantRegistered ? "; registered visual variant applied at attach and retained on the view at capture" : ""),
                        MotionReviewSummary + ";visualVariant=" + variantOutcome +
                            ";materialsAtCapture=" + string.Join("|", materialsNow.ToArray()) +
                            ";waspIsolatedView=" + waspIsolatedView,
                        MotionReviewValid && variantValid && retainedValid,
                        (variant.Family == SummonFamily.Monster ? "Summon Monster " :
                            "Summon Nature's Ally ") + variant.ParentTier +
                        (_creatureReviewQuantity ? " 1d4+1" : " single") +
                        " cast through its registered execution; party-camera renders"));
                    if (IsOriginalReviewKey(key))
                    {
                        string expectedName = OriginalReviewVisualName(key);
                        string attach = ExpandedSummoningPteranodonViewPatch
                            .DescribeView(_creatureReviewUnits[0].View);
                        bool exactMesh = _creatureReviewUnits.All(unit =>
                            unit.View != null && unit.View
                                .GetComponentsInChildren<SkinnedMeshRenderer>(true)
                                .Any(renderer => renderer != null &&
                                    renderer.sharedMesh != null &&
                                    renderer.sharedMesh.name == expectedName));
                        _creatureReviewAssertions.Add(Assertion(
                            "expanded-summoning-original-view-" + key,
                            "validated original mesh attached on the donor renderer",
                            attach + ";mesh=" + expectedName + ";present=" + exactMesh,
                            attach.StartsWith("visual:attached", StringComparison.Ordinal) &&
                                exactMesh,
                            "exact blueprint identity, loader status and live renderer mesh"));
                        if (key == "stirge")
                        {
                            string fileName = "stirge-review-overhead-open-view.png";
                            string capture = WriteExpandedSummoningOverheadStrikeCapture(
                                _creatureReviewUnits[0], _creatureReviewUnits[0],
                                _request.EvidenceDirectory, fileName);
                            _creatureReviewAssertions.Add(Assertion(
                                "expanded-summoning-stirge-overhead-view",
                                "live overhead frame written for independent visual inspection",
                                capture,
                                capture.StartsWith("png=" + fileName + ";",
                                    StringComparison.Ordinal),
                                "request-local camera pose restored; image is supporting art evidence, not mechanical proof"));
                        }
                    }
                    if (SerpentineVisualPolicy.IsSnake(key) || key == "salamander")
                        RecordSprint17SnakeCrowdOriginals(key);
                    if (key == "eagle" || key == "dire-bat" ||
                        key == "giant-wasp" || key == "stirge")
                    {
                        _creatureReviewAssertions.Add(Assertion(
                            "expanded-summoning-flight-travel-" + key,
                            "native move command accepted; at least 0.75 m planar travel and nonzero movement-agent velocity",
                            MotionReviewSummary,
                            MotionReviewTravelValid,
                            "cross-frame native UnitMoveTo and unit-position samples; animation callbacks are insufficient"));
                        _creatureReviewAssertions.Add(Assertion(
                            "expanded-summoning-doorway-travel-" + key,
                            "the native move crosses the surveyed room opening and approaches a connected floor node in the adjacent room",
                            MotionReviewSummary,
                            MotionReviewDoorwayValid,
                            "named native area landmark, same-area endpoints, native UnitMoveTo and cross-frame position samples"));
                    }
                    if (IsSprint12QuadrupedReviewKey(key) || CrocodilianVisualPolicy.Keys.Contains(key) ||
                        SerpentineVisualPolicy.IsSnake(key) || key == "salamander")
                    {
                        _creatureReviewAssertions.Add(Assertion(
                            "expanded-summoning-ground-travel-" + key,
                            "native ground move accepted over surveyed connected floor; at least 0.75 m planar travel and nonzero movement-agent velocity",
                            MotionReviewSummary,
                            MotionReviewTravelValid,
                            "native floor survey in the party's own area and graph, native UnitMoveTo and cross-frame position/velocity samples"));
                    }
                    if (IsSprint11UngulateReviewKey(key) || CrocodilianVisualPolicy.Keys.Contains(key))
                    {
                        _creatureReviewAssertions.Add(Assertion(
                            "expanded-summoning-ungulate-travel-" + key,
                            "native ground move accepted; at least 0.75 m planar travel and nonzero movement-agent velocity",
                            MotionReviewSummary,
                            MotionReviewTravelValid,
                            "surveyed connected floor route, native UnitMoveTo and cross-frame position/velocity samples"));
                        if (!_creatureReviewQuantity)
                        {
                            string survey;
                            Vector3 artPoint =
                                FindExpandedSummoningUngulateArtPoint(out survey);
                            PlaceExpandedSummoningUnit(_creatureReviewUnits[0],
                                artPoint);
                            string fileName = key + "-review-overhead.png";
                            string capture = WriteExpandedSummoningOverheadStrikeCapture(
                                _creatureReviewUnits[0], _creatureReviewUnits[0],
                                _request.EvidenceDirectory, fileName, 13f);
                            _creatureReviewAssertions.Add(Assertion(
                                "expanded-summoning-ungulate-overhead-view-" + key,
                                "live overhead frame written for clear silhouette inspection",
                                survey + ";" + capture,
                                capture.StartsWith("png=" + fileName + ";",
                                    StringComparison.Ordinal),
                                "surveyed open floor after native movement proof; request-local camera pose restored; image supports art review, not mechanical proof"));
                            string[] angles = { "north", "east", "south", "west" };
                            Vector3[] offsets = {
                                new Vector3(0f, 9f, 9f),
                                new Vector3(9f, 9f, 0f),
                                new Vector3(0f, 9f, -9f),
                                new Vector3(-9f, 9f, 0f)
                            };
                            var oblique = new List<string>();
                            bool allWritten = true;
                            for (int angle = 0; angle < angles.Length; angle++)
                            {
                                string obliqueName = key + "-review-oblique-" +
                                    angles[angle] + ".png";
                                string result = WriteExpandedSummoningOverheadStrikeCapture(
                                    _creatureReviewUnits[0], _creatureReviewUnits[0],
                                    _request.EvidenceDirectory, obliqueName,
                                    13f, offsets[angle]);
                                oblique.Add(result);
                                allWritten = allWritten && result.StartsWith(
                                    "png=" + obliqueName + ";",
                                    StringComparison.Ordinal);
                            }
                            _creatureReviewAssertions.Add(Assertion(
                                "expanded-summoning-ungulate-oblique-views-" + key,
                                "four live oblique frames written for body and silhouette inspection",
                                survey + ";" + string.Join("|", oblique.ToArray()),
                                allWritten,
                                "four request-local camera poses restored; images support art review, not mechanical proof"));
                        }
                    }
                    if (key == "stirge" && !_creatureReviewQuantity)
                    {
                        _creatureReviewPhase = 6;
                        return;
                    }
                    if (!_creatureReviewQuantity &&
                        VisualRefinementReviewPolicy.Handles(key))
                    {
                        BeginVisualRefinementReview(_creatureReviewUnits[0], key);
                        _creatureReviewPhase = 7;
                        return;
                    }
                    if (_creatureReviewQuantity)
                    {
                        _creatureReviewSettle = 0;
                        _creatureReviewPhase = 5;
                        return;
                    }
                    foreach (UnitEntityData unit in _creatureReviewUnits)
                        CleanupExpandedSummoningUnit(unit);
                    Game.Instance.EntityDestroyer.Tick();
                    _creatureReviewSettle = 0;
                    _creatureReviewPhase = 3;
                    return;
                case 5:
                    if (!StepExpandedSummoningGroundCrowdExpiry(key)) return;
                    _creatureReviewSettle = 0;
                    _creatureReviewPhase = 3;
                    return;
                case 6:
                    if (!StepExpandedSummoningStirgePreyMovement()) return;
                    // The prey is restored and the Stirge detached; its close
                    // views and tracking sequences come before cleanup.
                    if (VisualRefinementReviewPolicy.FollowsStirgePreyReview(key,
                            _creatureReviewQuantity))
                    {
                        BeginVisualRefinementReview(_creatureReviewUnits[0], key);
                        _creatureReviewPhase = 7;
                        return;
                    }
                    foreach (UnitEntityData unit in _creatureReviewUnits)
                        CleanupExpandedSummoningUnit(unit);
                    Game.Instance.EntityDestroyer.Tick();
                    _creatureReviewSettle = 0;
                    _creatureReviewPhase = 3;
                    return;
                case 7:
                    if (!StepVisualRefinementReview()) return;
                    foreach (UnitEntityData unit in _creatureReviewUnits)
                        CleanupExpandedSummoningUnit(unit);
                    Game.Instance.EntityDestroyer.Tick();
                    _creatureReviewSettle = 0;
                    _creatureReviewPhase = 3;
                    return;
                default:
                    if (_creatureReviewSettle++ < CreatureReviewCleanupSettleUpdates) return;
                    if (OriginalFlightCleanupPolicy.Handles(key))
                    {
                        if (_originalFlightLifecycleSteps == null)
                            _originalFlightLifecycleSteps = RepeatOriginalFlightLifecycle(variant).GetEnumerator();
                        if (_originalFlightLifecycleSteps.MoveNext()) return;
                        _originalFlightLifecycleSteps.Dispose(); _originalFlightLifecycleSteps = null;
                    }
                    int live = _creatureReviewUnits.Count(value => !value.Destroyed ||
                        value.View != null || value.HoldingState != null);
                    _creatureReviewAssertions.Add(Assertion(
                        "expanded-summoning-creature-review-cleanup-" + key, "0",
                        live.ToString(), live == 0,
                        "reviewed summon dismissed and destroyed before the next cast"));
                    if (SerpentineVisualPolicy.IsSnake(key) || key == "salamander")
                        RecordSprint17SnakeCrowdDestruction(key);
                    if (IsOriginalReviewKey(key))
                    {
                        string visualName = OriginalReviewVisualName(key);
                        int ownedMeshes = Resources.FindObjectsOfTypeAll<Mesh>()
                            .Count(value => value != null &&
                                (value.name == visualName || (key == "giant-wasp" &&
                                    value.name == "KMG_GiantWaspStingProbe")));
                        int ownedMaterials = Resources
                            .FindObjectsOfTypeAll<Material>()
                            .Count(value => value != null && value.name != null &&
                                value.name.StartsWith(
                                    visualName,
                                    StringComparison.Ordinal));
                        _creatureReviewAssertions.Add(Assertion(
                            "expanded-summoning-" + key + "-owned-view-resources",
                            "0 private visual/probe meshes and 0 private materials after view destruction",
                            "meshes=" + ownedMeshes + ";materials=" +
                                ownedMaterials,
                            ownedMeshes == 0 && ownedMaterials == 0,
                            "live Unity resource enumeration after the one reviewed view is destroyed; cached source mesh has a distinct name"));
                    }
                    WriteLifecycleStage("creature-review-" + key + "-complete");
                    _creatureReviewUnits = Array.Empty<UnitEntityData>();
                    _creatureReviewIndex++;
                    _creatureReviewPhase = 0;
                    return;
            }
        }

        /// <summary>Move an attached player-controlled prey with a genuine
        /// UnitMoveTo over surveyed connected floor. This cross-frame check
        /// observes the Stirge's LateUpdate follow without calling it itself.</summary>
        private bool StepExpandedSummoningStirgePreyMovement()
        {
            try
            {
                if (_stirgePreyMove == null)
                {
                    BeginExpandedSummoningStirgePreyMovement();
                    return false;
                }
                UnitEntityData prey = _creatureReviewCaster;
                UnitEntityData stirge = _creatureReviewUnits[0];
                if (prey == null || prey.View == null || stirge == null ||
                    stirge.View == null || stirge.Destroyed)
                    throw new InvalidOperationException(
                        "Attached prey or Stirge disappeared during native movement.");
                float delta = Game.Instance.TimeController.DeltaTime;
                if (delta > 0f)
                {
                    prey.View.MovementAgent.TickMovement(delta);
                    prey.Position = prey.View.transform.position;
                }
                _stirgePreyMoveStarted |= _stirgePreyMove.IsStarted;
                _stirgePreyMoveRunning |= _stirgePreyMove.IsRunning;
                _stirgePreyVelocity = Mathf.Max(_stirgePreyVelocity,
                    prey.View.MovementAgent.Velocity.magnitude);
                _stirgePreyAgentWantsMove |=
                    prey.View.MovementAgent.WantsToMove;
                _stirgePreyTravel = Mathf.Max(_stirgePreyTravel,
                    Vector2.Distance(new Vector2(prey.Position.x, prey.Position.z),
                        new Vector2(_stirgePreyMoveStart.x,
                            _stirgePreyMoveStart.z)));
                _stirgePreyFrames++;
                float gap = Vector2.Distance(new Vector2(prey.Position.x,
                        prey.Position.z), new Vector2(_stirgePreyDestination.x,
                        _stirgePreyDestination.z));
                _stirgePreyMinGap = Mathf.Min(_stirgePreyMinGap, gap);
                if (gap <= 0.9f && _stirgePreyReachedFrame == 0)
                    _stirgePreyReachedFrame = _stirgePreyFrames;
                if (_stirgePreyFrames < 240 &&
                    (_stirgePreyReachedFrame == 0 ||
                     _stirgePreyFrames - _stirgePreyReachedFrame < 3))
                    return false;
                FinishExpandedSummoningStirgePreyMovement(null);
                return true;
            }
            catch (Exception exception)
            {
                FinishExpandedSummoningStirgePreyMovement(exception);
                return true;
            }
        }

        private void BeginExpandedSummoningStirgePreyMovement()
        {
            UnitEntityData prey = _creatureReviewCaster;
            UnitEntityData stirge = _creatureReviewUnits[0];
            _stirgePreyOriginalPosition = prey == null ? Vector3.zero :
                prey.Position;
            _stirgePreyWasPaused = Game.Instance.IsPaused;
            if (prey == null || prey.View == null || stirge == null ||
                stirge.View == null || AstarPath.active == null)
                throw new InvalidOperationException(
                    "Stirge prey movement has no live party, view or navigation graph.");
            Vector3 floor = FindExpandedSummoningUngulateArtPoint(
                out _stirgePreySurvey);
            Pathfinding.NNInfo anchor = AstarPath.active.GetNearest(floor);
            bool destinationFound = false;
            foreach (Vector3 direction in CompassOffsets)
            {
                Vector3 requested = floor + direction * 2.5f;
                Pathfinding.NNInfo point = AstarPath.active.GetNearest(requested);
                if (point.node == null || !point.node.Walkable ||
                    point.node.Area != anchor.node.Area ||
                    point.node.GraphIndex != anchor.node.GraphIndex ||
                    Vector3.Distance(requested, point.clampedPosition) > 0.5f)
                    continue;
                _stirgePreyDestination = point.clampedPosition;
                destinationFound = true;
                break;
            }
            if (!destinationFound)
                throw new InvalidOperationException(
                    "No connected short prey movement route: " +
                    _stirgePreySurvey);
            PlaceExpandedSummoningUnit(prey, floor);
            _stirgePreyRelocated = true;
            PlaceExpandedSummoningUnit(stirge, floor + Vector3.right * 0.6f);
            StirgeAttachComponent attach = StirgeAttachComponent.Find(stirge);
            ItemEntityWeapon touch = stirge.Body.PrimaryHand.MaybeWeapon;
            if (attach == null || touch == null ||
                !attach.TryAttach(prey, touch, true) ||
                !ReferenceEquals(StirgeHoldComponent.AttachedTarget(stirge), prey) ||
                !prey.Descriptor.State.CanMove ||
                !prey.Descriptor.State.CanAct)
                throw new InvalidOperationException(
                    "Stirge did not attach to an otherwise free moving prey.");
            _stirgePreyMoveStart = prey.Position;
            if (Game.Instance.IsPaused) Game.Instance.IsPaused = false;
            prey.Commands.InterruptMove();
            UnitMovementAgent agent = prey.View.MovementAgent as UnitMovementAgent;
            if (agent == null)
                throw new InvalidOperationException(
                    "The player prey has no native movement agent.");
            agent.Stop();
            var move = new UnitMoveTo(_stirgePreyDestination, 0.5f);
            move.Init(prey);
            if (!move.CanStart)
                throw new InvalidOperationException(
                    "The attached prey could not start native UnitMoveTo.");
            prey.Commands.Run(move);
            if (!prey.Commands.Contains(move) ||
                !ReferenceEquals(move.Executor, prey))
                throw new InvalidOperationException(
                    "The attached prey did not accept native UnitMoveTo.");
            _stirgePreyMoveAccepted = true;
            _stirgePreyMove = move;
            _stirgePreyTravel = 0f;
            _stirgePreyVelocity = 0f;
            _stirgePreyAgentWantsMove = false;
            _stirgePreyInitialGap = Vector2.Distance(new Vector2(
                    _stirgePreyMoveStart.x, _stirgePreyMoveStart.z),
                new Vector2(_stirgePreyDestination.x,
                    _stirgePreyDestination.z));
            _stirgePreyMinGap = _stirgePreyInitialGap;
            _stirgePreyFrames = 0;
            _stirgePreyReachedFrame = 0;
            _stirgePreyMoveStarted = move.IsStarted;
            _stirgePreyMoveRunning = move.IsRunning;
        }

        private void FinishExpandedSummoningStirgePreyMovement(Exception error)
        {
            UnitEntityData prey = _creatureReviewCaster;
            UnitEntityData stirge = _creatureReviewUnits.Length == 0 ? null :
                _creatureReviewUnits[0];
            string detail = "survey=" + _stirgePreySurvey +
                ";frames=" + _stirgePreyFrames + ";moveAccepted=" +
                _stirgePreyMoveAccepted + ";agentWantsMove=" +
                _stirgePreyAgentWantsMove + ";initialGap=" +
                _stirgePreyInitialGap.ToString("0.##", CultureInfo.InvariantCulture) +
                ";minGap=" + _stirgePreyMinGap.ToString("0.##",
                    CultureInfo.InvariantCulture) + ";commandStarted=" +
                _stirgePreyMoveStarted + ";commandRunning=" +
                _stirgePreyMoveRunning + ";preyTravel=" +
                _stirgePreyTravel.ToString("0.##", CultureInfo.InvariantCulture) +
                ";preyVelocity=" + _stirgePreyVelocity.ToString("0.##",
                    CultureInfo.InvariantCulture);
            bool followed = false, preyFree = false, stirgeTargetable = false;
            bool translocationDetached = false;
            string capture = "<not captured>";
            try
            {
                if (prey != null && stirge != null && !stirge.Destroyed)
                {
                    float distance = Vector2.Distance(new Vector2(
                            prey.Position.x, prey.Position.z), new Vector2(
                            stirge.Position.x, stirge.Position.z));
                    followed = distance >= 0.35f && distance <= 0.9f &&
                        ReferenceEquals(StirgeHoldComponent.AttachedTarget(stirge),
                            prey);
                    preyFree = prey.Descriptor.State.CanMove &&
                        prey.Descriptor.State.CanAct &&
                        !prey.Descriptor.State.HasCondition(UnitCondition.CantMove) &&
                        !prey.Descriptor.State.HasCondition(UnitCondition.CantAct) &&
                        prey.Get<Kingmaker.UnitLogic.Parts.UnitPartGrappleTarget>() == null;
                    stirgeTargetable = stirge.IsInGame &&
                        stirge.View != null && stirge.View.IsInGame &&
                        stirge.View.GetComponentsInChildren<Renderer>(true)
                            .Any(renderer => renderer != null && renderer.enabled);
                    detail += ";followGap=" + distance.ToString("0.##",
                        CultureInfo.InvariantCulture);
                    capture = WriteExpandedSummoningPartyCameraCapture(stirge,
                        _request.EvidenceDirectory,
                        "stirge-attached-moving-prey.png");
                    // This connected point is only 2.5 m away. A genuine
                    // Translocate must release the link even below the
                    // per-frame 8 m discontinuity guard.
                    prey.Commands.InterruptMove();
                    PlaceExpandedSummoningUnit(prey, _stirgePreyMoveStart);
                    translocationDetached =
                        StirgeHoldComponent.AttachedTarget(stirge) == null &&
                        !prey.Descriptor.HasFact(
                            StirgeHoldComponent.RemoveAbility) &&
                        prey.Descriptor.State.CanMove &&
                        prey.Descriptor.State.CanAct;
                }
            }
            catch (Exception captureError)
            {
                capture = "error=" + captureError.GetType().Name +
                    ":" + captureError.Message;
            }
            finally
            {
                if (prey != null && prey.Commands != null)
                    prey.Commands.InterruptMove();
                if (stirge != null && !stirge.Destroyed)
                    StirgeHoldComponent.Detach(stirge);
                if (prey != null && _stirgePreyRelocated)
                    PlaceExpandedSummoningUnit(prey,
                        _stirgePreyOriginalPosition);
                Game.Instance.IsPaused = _stirgePreyWasPaused;
                _stirgePreyRelocated = false;
                _stirgePreyMove = null;
            }
            bool restored = prey != null &&
                Vector3.Distance(prey.Position,
                    _stirgePreyOriginalPosition) < 0.08f &&
                Game.Instance.IsPaused == _stirgePreyWasPaused &&
                (stirge == null || StirgeHoldComponent.AttachedTarget(stirge) == null);
            detail += ";followed=" + followed + ";preyFree=" + preyFree +
                ";stirgeTargetable=" + stirgeTargetable +
                ";shortTranslocationDetached=" + translocationDetached +
                ";capture=" + capture + ";restored=" + restored +
                (error == null ? "" : ";error=" + error.GetType().Name +
                    ":" + error.Message);
            _creatureReviewAssertions.Add(Assertion(
                "expanded-summoning-stirge-attached-prey-movement",
                "attached player prey accepts native UnitMoveTo, travels at least 1 m and keeps normal actions while the distinct Stirge follows at a bounded offset",
                detail,
                error == null && _stirgePreyMoveAccepted &&
                    _stirgePreyAgentWantsMove &&
                    _stirgePreyInitialGap - _stirgePreyMinGap >= 1f &&
                    _stirgePreyMinGap <= 0.9f &&
                    _stirgePreyTravel >= 1f &&
                    _stirgePreyVelocity > 0.01f && followed && preyFree &&
                    stirgeTargetable && translocationDetached && restored &&
                    capture.StartsWith("png=stirge-attached-moving-prey.png;",
                        StringComparison.Ordinal),
                "native player UnitMoveTo, cross-frame movement-agent and separate unit/render samples; request-local relocation and pause restored"));
        }

        private string CaptureWaspWithoutAuxiliaryRenderer(UnitEntityData unit)
        {
            if (unit == null || unit.View == null) return "<no-view>";
            Renderer[] auxiliary = unit.View.GetComponentsInChildren<Renderer>(true)
                .Where(value => value != null &&
                    !(value is SkinnedMeshRenderer) && value.enabled).ToArray();
            try
            {
                foreach (Renderer renderer in auxiliary) renderer.enabled = false;
                return "hidden=" + auxiliary.Length + ";" +
                    WriteExpandedSummoningPartyCameraCapture(unit,
                        _request.EvidenceDirectory,
                        "giant-wasp-review-summoned-attack-no-auxiliary.png");
            }
            finally
            {
                foreach (Renderer renderer in auxiliary) renderer.enabled = true;
            }
        }

        /// <summary>
        /// What the reviewed view's renderers carry at capture time: per
        /// material its name, shader, the declared colour, tint, emission,
        /// texture and dissolve slots, the current tint, the dissolve amount
        /// and whether the view's material controller drives it. The variant
        /// is retained when at least one renderer material is the project
        /// clone (or the controller's instance of it).
        /// </summary>
        private static string DescribeExpandedSummoningViewMaterials(UnitEntityData unit,
            out bool variantRetained)
        {
            variantRetained = false;
            if (unit == null || unit.View == null) return "<no-view>";
            Renderer[] renderers = unit.View.GetComponentsInChildren<Renderer>(true)
                .Where(value => value != null && value.sharedMaterials != null &&
                    value.sharedMaterials.Length != 0).ToArray();
            var controller = unit.View.GetComponentInChildren<
                Kingmaker.Visual.MaterialEffects.StandardMaterialController>(true);
            IList<Material> driven = ExpandedSummoningPteranodonViewPatch
                .ControllerMaterials(controller);
            var parts = new List<string>();
            int materials = 0, variantMaterials = 0;
            foreach (Renderer renderer in renderers)
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null) { parts.Add("<null>"); continue; }
                    materials++;
                    if (material.name.StartsWith(ExpandedSummoningVisualVariantPatch
                            .VariantMaterialName, StringComparison.Ordinal))
                        variantMaterials++;
                    var slots = new List<string>();
                    foreach (string slot in new[] { "_Color", "_TintColor", "_BaseColor",
                        "_MainColor", "_EmissionColor", "_MainTex", "_Dissolve" })
                        if (material.HasProperty(slot)) slots.Add(slot);
                    string tint = material.HasProperty("_TintColor")
                        ? DescribeReviewColour(material.GetColor("_TintColor"))
                        : material.HasProperty("_Color")
                            ? DescribeReviewColour(material.GetColor("_Color")) : "<none>";
                    string dissolve = material.HasProperty("_Dissolve")
                        ? material.GetFloat("_Dissolve").ToString("0.###",
                            CultureInfo.InvariantCulture) : "<none>";
                    parts.Add(material.name.Replace(';', ',').Replace('|', '/') + "{" +
                        (material.shader == null ? "<no-shader>" : material.shader.name
                            .Replace(';', ',').Replace('|', '/')) + ":" +
                        string.Join(",", slots.ToArray()) + ":tint=" + tint +
                        ":dissolve=" + dissolve + ":driven=" +
                        (driven != null && driven.Contains(material)) +
                        ":" + DescribeReviewMaterialProbe(material) + "}");
                }
            variantRetained = variantMaterials != 0;
            var rimAnimations = new List<string>();
            var rimController = ExpandedSummoningRimAnimationPatch.RimControllerOf(controller);
            if (rimController != null && rimController.Animations != null)
                foreach (var animation in rimController.Animations)
                    rimAnimations.Add(animation == null ? "<null>" : "loop=" + animation.LoopAnimation +
                        ",lifetime=" + animation.Lifetime.ToString("0.##", CultureInfo.InvariantCulture) +
                        ",scale=" + animation.IntensityScale.ToString("0.##", CultureInfo.InvariantCulture) +
                        ",colour=" + DescribeReviewColour(animation.CurrentColor) +
                        ",intensity=" + animation.CurrentIntensity.ToString("0.##", CultureInfo.InvariantCulture) +
                        ",finished=" + animation.IsFinished);
            return "renderers=" + renderers.Length + ";materials=" + materials +
                ";variantMaterials=" + variantMaterials + ";controllerMaterials=" +
                (driven == null ? -1 : driven.Count) + ";" +
                string.Join(",", parts.ToArray()) + ";character=" +
                DescribeReviewCharacter(unit.View) + ";rimAnimations[" +
                string.Join("|", rimAnimations.ToArray()) + "];rimPatch=" +
                ExpandedSummoningRimAnimationPatch.Describe(unit.View) + ";summonGlow=" +
                ExpandedSummoningSummonGlowPatch.Describe(unit.View) + ";buffEffects=" +
                ExpandedSummoningSummonGlowPatch.DescribeBuffEffects(unit) + ";tailGait=" +
                DescribeReviewTailGait(unit.View);
        }

        private static string DescribeReviewTailGait(UnitEntityView view)
        {
            SalamanderHumanVisualAttachment attachment = view == null ? null :
                view.GetComponent<SalamanderHumanVisualAttachment>();
            return attachment == null ? "<not applicable>" : attachment.DescribeGait();
        }

        /// <summary>
        /// Round 11: the view's character-system state. A character built at
        /// runtime rebuilds its texture atlases after the view attaches and
        /// assigns them to the renderer's materials, which is where a coat
        /// put on the clone at attach would be overwritten.
        /// </summary>
        private static string DescribeReviewCharacter(UnitEntityView view)
        {
            var character = view.GetComponentInChildren<
                Kingmaker.Visual.CharacterSystem.Character>(true);
            if (character == null) return "<none>";
            Type type = character.GetType();
            System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var atlases = new List<string>();
            var atlasList = type.GetField("m_Atlases", flags) == null ? null :
                type.GetField("m_Atlases", flags).GetValue(character) as System.Collections.IEnumerable;
            if (atlasList != null)
                foreach (object atlas in atlasList)
                {
                    if (atlas == null) { atlases.Add("<null>"); continue; }
                    Type atlasType = atlas.GetType();
                    object channel = atlasType.GetProperty("Channel", flags) == null ? null :
                        atlasType.GetProperty("Channel", flags).GetValue(atlas, null);
                    Texture texture = atlasType.GetProperty("AtlasTexture", flags) == null ? null :
                        atlasType.GetProperty("AtlasTexture", flags).GetValue(atlas, null) as Texture;
                    Material material = atlasType.GetProperty("Material", flags) == null ? null :
                        atlasType.GetProperty("Material", flags).GetValue(atlas, null) as Material;
                    atlases.Add((channel == null ? "?" : channel.ToString()) + "=" +
                        (texture == null ? "<null>" : texture.name.Replace(';', ',')
                            .Replace('|', '/').Replace(':', '.') + "@" + texture.width + "x" +
                            texture.height) + "/" + (material == null ? "<null>" :
                            material.name.Replace(';', ',').Replace('|', '/').Replace(':', '.')));
                }
            var entities = new List<string>();
            var entityList = type.GetField("m_EquipmentEntities", flags) == null ? null :
                type.GetField("m_EquipmentEntities", flags).GetValue(character) as System.Collections.IEnumerable;
            if (entityList != null)
                foreach (object entity in entityList)
                {
                    var ee = entity as Kingmaker.Visual.CharacterSystem.EquipmentEntity;
                    if (ee == null) { entities.Add("<null>"); continue; }
                    entities.Add(ee.name.Replace(';', ',').Replace('|', '/').Replace(':', '.') +
                        "(primaryRamps=" + (ee.PrimaryRamps == null ? -1 : ee.PrimaryRamps.Count) +
                        ",secondaryRamps=" + (ee.SecondaryRamps == null ? -1 : ee.SecondaryRamps.Count) +
                        ",profile=" + (ee.ColorsProfile == null ? "<null>" : ee.ColorsProfile.name
                            .Replace(';', ',').Replace('|', '/').Replace(':', '.')) +
                        ",bodyParts=" + (ee.BodyParts == null ? -1 : ee.BodyParts.Count) + ")");
                }
            var ramps = new List<string>();
            var rampList = type.GetField("m_RampIndices", flags) == null ? null :
                type.GetField("m_RampIndices", flags).GetValue(character) as System.Collections.IEnumerable;
            if (rampList != null)
                foreach (object ramp in rampList) ramps.Add(ramp == null ? "<null>" : ramp.ToString());
            var shared = type.GetField("m_SharedMaterials", flags) == null ? null :
                type.GetField("m_SharedMaterials", flags).GetValue(character) as System.Collections.IEnumerable;
            var sharedNames = new List<string>();
            if (shared != null)
                foreach (object material in shared)
                    sharedNames.Add(material == null ? "<null>" : ((Material)material).name
                        .Replace(';', ',').Replace('|', '/').Replace(':', '.'));
            return "present:baked=" + (character.BakedCharacter != null) + ":dirty=" +
                character.IsDirty + ":atlasesDirty=" + character.IsAtlasesDirty +
                ":atlases[" + string.Join(",", atlases.ToArray()) + "]:entities[" +
                string.Join(",", entities.ToArray()) + "]:rampIndices[" +
                string.Join(",", ramps.ToArray()) + "]:sharedMaterials[" +
                string.Join(",", sharedNames.ToArray()) + "]";
        }

        /// <summary>
        /// Round 11: every texture property the shader declares with the
        /// assigned texture's name and size, the shader keywords, the render
        /// queue, and the float and colour slots the game's own code
        /// references - so a variant can target the slot that paints the rig.
        /// </summary>
        private static string DescribeReviewMaterialProbe(Material material)
        {
            var textures = new List<string>();
            string[] names;
            try { names = material.GetTexturePropertyNames(); }
            catch (Exception) { names = new string[0]; }
            foreach (string name in names)
            {
                Texture texture = material.GetTexture(name);
                textures.Add(name + "=" + (texture == null ? "<null>" :
                    texture.name.Replace(';', ',').Replace('|', '/').Replace(':', '.') +
                    "@" + texture.width + "x" + texture.height));
            }
            var floats = new List<string>();
            foreach (string name in new[] { "_Emission", "_RimPower", "_RimLighting",
                "_Metallic", "_Cutout", "_Alpha", "_AlphaScale", "_DissolveEmission",
                "_Glossiness", "_Smoothness", "_BumpScale", "_OcclusionStrength",
                "_Roughness", "_Specular", "_SpecularIntensity", "_UseNormalMapAtlas",
                "_DissolveWidth", "_DissolveColorScale" })
                if (material.HasProperty(name))
                    floats.Add(name + "=" + material.GetFloat(name).ToString("0.###",
                        CultureInfo.InvariantCulture));
            var colours = new List<string>();
            foreach (string name in new[] { "_RimColor", "_ColorMask", "_ChannelMask",
                "_DissolveColor", "_EmissionColor", "_SpecColor", "_Color", "_TintColor" })
                if (material.HasProperty(name))
                    colours.Add(name + "=" + DescribeReviewColour(material.GetColor(name)));
            return "textures[" + string.Join(",", textures.ToArray()) + "]:floats[" +
                string.Join(",", floats.ToArray()) + "]:colours[" +
                string.Join(",", colours.ToArray()) + "]:keywords[" +
                string.Join(",", material.shaderKeywords ?? new string[0]) + "]:queue=" +
                material.renderQueue;
        }

        private static string DescribeReviewColour(Color value)
        {
            return value.r.ToString("0.##", CultureInfo.InvariantCulture) + "/" +
                value.g.ToString("0.##", CultureInfo.InvariantCulture) + "/" +
                value.b.ToString("0.##", CultureInfo.InvariantCulture) + "/" +
                value.a.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private void CompleteExpandedSummoningCreatureReview()
        {
            WorkingSaveSmokeEvidence evidence = _workingSaveSmoke.Stop();
            int remaining = ExpandedSummoningPersistentUnits(
                _creatureReviewGameState, _creatureReviewParty).Length;
            var assertions = new List<RuntimeTestAssertion>
            {
                Assertion("exact-working-load",
                    "one correlated working descriptor; baseline distinct",
                    "working=" + evidence.WorkingMatchCount + ";baseline=" +
                        evidence.BaselineMatchCount + ";correlated=" +
                        evidence.DescriptorReferenceCorrelated,
                    evidence.WorkingMatchCount == 1 &&
                        evidence.BaselineMatchCount == 1 &&
                        evidence.DescriptorReferenceCorrelated,
                    "object-reference-correlated guarded load path")
            };
            assertions.AddRange(_creatureReviewAssertions);
            assertions.Add(Assertion("expanded-summoning-creature-review-count",
                _creatureReviewQueue.Count.ToString(),
                _creatureReviewAssertions.Count(value =>
                    value.Name.StartsWith("expanded-summoning-creature-review-",
                        StringComparison.Ordinal) && !value.Name.StartsWith(
                        "expanded-summoning-creature-review-cleanup-",
                        StringComparison.Ordinal)).ToString(),
                _creatureReviewAssertions.Count(value =>
                    value.Name.StartsWith("expanded-summoning-creature-review-",
                        StringComparison.Ordinal) && !value.Name.StartsWith(
                        "expanded-summoning-creature-review-cleanup-",
                        StringComparison.Ordinal)) == _creatureReviewQueue.Count,
                "every requested creature was reviewed"));
            assertions.Add(Assertion("request-local-cleanup",
                "no KMG summons remain; no save written",
                "remaining=" + remaining + ";saveRoutines=" +
                    evidence.ExpectedWorkingSaveRoutineCount + ";unexpected=" +
                    evidence.SaveWritingApiObserved,
                remaining == 0 && evidence.ExpectedWorkingSaveRoutineCount == 0 &&
                    !evidence.SaveWritingApiObserved,
                "the working save is read, never written, by the review"));
            assertions.Add(Assertion("loaded-mod-version", _request.ExpectedModVersion,
                _context.ModEntry.Info.Version,
                _context.ModEntry.Info.Version == _request.ExpectedModVersion,
                "Unity Mod Manager ModEntry.Info.Version"));
            RuntimeTestResult result = CreateResult(assertions.All(value =>
                value.Status == RuntimeTestStatuses.Pass) ? RuntimeTestStatuses.Pass :
                RuntimeTestStatuses.Fail, assertions, null);
            result.WorkingSaveSmoke = evidence;
            Complete(result);
        }
    }

    /// <summary>
    /// Visual-refinement evidence for a single reviewed creature, taken after
    /// the ordinary party-camera captures: the donor's pre-swap bind frame,
    /// close views placed relative to the creature's own facing, and short
    /// tracking-camera frame sequences of a native move out and back (two
    /// turns), a native attack and a native hit reaction. Every image is
    /// supporting art evidence, not mechanical proof; the camera pose, render
    /// targets and pause state are restored after each use.
    /// </summary>
    internal sealed partial class RuntimeTestRunner
    {
        private const int RefinementFrameWidth = 640;
        private const int RefinementFrameHeight = 400;
        private const int RefinementStride = VisualRefinementReviewPolicy.Stride;
        private const int RefinementLegFrames = VisualRefinementReviewPolicy.LegFrames;
        private const int RefinementActionFrames = VisualRefinementReviewPolicy.ActionFrames;
        private const int RefinementHitFrames = VisualRefinementReviewPolicy.HitFrames;

        private UnitEntityData _refinementUnit;
        private string _refinementKey;
        private int _refinementPhase;
        private int _refinementFrame;
        private int _refinementWritten;
        private int _refinementLowWritten;
        private readonly HashSet<string> _refinementStills =
            new HashSet<string>(StringComparer.Ordinal);
        private float _refinementRadius;
        private float _refinementDistance;
        private Bounds _refinementBounds;
        private Quaternion _refinementCameraRotation;
        private Vector3 _refinementOrigin;
        private float _refinementTravel;
        private UnitMoveTo _cleanup2RefinementMove;
        private bool _refinementWasPaused;
        private bool _refinementChangedPause;
        private Kingmaker.Visual.Animation.Kingmaker.UnitAnimationActionHandle _refinementAction;
        private readonly List<string> _refinementRecords = new List<string>();

        private void BeginVisualRefinementReview(UnitEntityData unit, string key)
        {
            _cleanup2RefinementMove = null;
            _refinementUnit = unit;
            _refinementKey = key;
            _refinementPhase = 0;
            _refinementFrame = 0;
            _refinementWritten = 0;
            _refinementTravel = 0f;
            _refinementAction = null;
            _refinementChangedPause = false;
            _refinementRecords.Clear();
            _refinementLowWritten = 0;
            _refinementStills.Clear();
            _antStanceFrames = ObserveAntStance(key) ? new JArray() : null;
            _antTarsusVertices = null;
            _antFootVertices = null;
            _antWeightedJointPaths = null;
            _antSkinVertices = null;
            _antSourceVertices = null;
            _antWeights = null;
            _antBindPoses = null;
            _antLocalTuck = null;
        }

        /// <summary>One step per update; true once the review is complete.</summary>
        private bool StepVisualRefinementReview()
        {
            UnitEntityData unit = _refinementUnit;
            string key = _refinementKey;
            try
            {
                if (unit == null || unit.View == null)
                {
                    _refinementRecords.Add("no-view");
                    return FinishVisualRefinementReview();
                }
                switch (_refinementPhase)
                {
                    case 0:
                        RecordRefinementDonorRig(unit, key);
                        try
                        {
                            string survey;
                            Vector3 point = FindExpandedSummoningArtPoint(
                                _creatureReviewCaster, out survey);
                            PlaceExpandedSummoningUnit(unit, point);
                            _refinementRecords.Add("placed:" + survey);
                        }
                        catch (Exception error)
                        {
                            _refinementRecords.Add("placed:kept-position:" +
                                error.GetType().Name);
                        }
                        CameraRig rig = TeleportationCastingCamera();
                        Camera camera = rig == null ? Camera.main : rig.Camera;
                        if (camera == null)
                        {
                            _refinementRecords.Add("no-camera");
                            return FinishVisualRefinementReview();
                        }
                        _refinementCameraRotation = camera.transform.rotation;
                        SkinnedMeshRenderer renderer = RefinementRenderer(unit);
                        _refinementRadius = renderer == null ? 1.5f :
                            Mathf.Max(0.4f, renderer.bounds.extents.magnitude);
                        _refinementDistance = _refinementRadius /
                            Mathf.Tan(Mathf.Deg2Rad * camera.fieldOfView * 0.5f) *
                            1.15f;
                        _refinementWasPaused = Game.Instance.IsPaused;
                        if (_refinementWasPaused)
                        {
                            Game.Instance.IsPaused = false;
                            _refinementChangedPause = true;
                        }
                        _refinementPhase = 1;
                        _refinementFrame = 0;
                        return false;
                    case 1:
                        // Let the placement settle before the still views.
                        if (_refinementFrame++ < 3) return false;
                        WriteRefinementStills(unit, key);
                        SampleAntStance(unit, key, "standing", 0);
                        _refinementOrigin = unit.Position;
                        RunRefinementMove(unit, _refinementOrigin +
                            RefinementTurn(unit, 135f) * 6f);
                        _refinementPhase = 2;
                        _refinementFrame = 0;
                        return false;
                    case 2:
                    case 3:
                        if (_cleanup2RefinementMove != null &&
                            (_refinementFrame == 0 || _refinementFrame == 12 || _refinementFrame == 36 ||
                            _refinementFrame == RefinementLegFrames - 1))
                            Cleanup2RecordRefinementMove(unit, "leg-" + _refinementPhase + "-frame-" + _refinementFrame);
                        _refinementTravel = Mathf.Max(_refinementTravel,
                            Vector3.Distance(_refinementOrigin, unit.Position));
                        SampleAntStance(unit, key, _refinementPhase == 2 ? "move-out" : "move-back", _refinementFrame);
                        if (_refinementFrame % RefinementStride == 0)
                        {
                            WriteRefinementFrame(unit, key, _refinementPhase == 2 ?
                                "move-out" : "move-back", _refinementFrame);
                        }
                        if (++_refinementFrame < RefinementLegFrames) return false;
                        if (_cleanup2RefinementMove != null) Cleanup2RecordRefinementMove(unit, "before-native-interrupt");
                        unit.Commands.InterruptMove();
                        if (_refinementPhase == 2)
                        {
                            RunRefinementMove(unit, _refinementOrigin);
                            _refinementPhase = 3;
                            _refinementFrame = 0;
                            return false;
                        }
                        _refinementAction = StartRefinementAnimation(unit,
                            Kingmaker.Visual.Animation.Kingmaker.UnitAnimationType.MainHandAttack);
                        _refinementPhase = 4;
                        _refinementFrame = 0;
                        return false;
                    case 4:
                        if (_refinementFrame % RefinementStride == 0)
                            WriteRefinementFrame(unit, key, "attack", _refinementFrame);
                        if (++_refinementFrame < RefinementActionFrames) return false;
                        EndRefinementAnimation();
                        Kingmaker.RuleSystem.Rulebook.Trigger(
                            new Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage(
                                _creatureReviewCaster, unit,
                                new Kingmaker.RuleSystem.Rules.Damage.DamageBundle(
                                    new Kingmaker.RuleSystem.Rules.Damage.DirectDamage(
                                        new Kingmaker.RuleSystem.DiceFormula(0,
                                            Kingmaker.RuleSystem.DiceType.D6), 1)))
                            {
                                DisablePrecisionDamage = true,
                                IgnoreDamageReduction = true
                            });
                        _refinementAction = StartRefinementAnimation(unit,
                            Kingmaker.Visual.Animation.Kingmaker.UnitAnimationType.Hit);
                        _refinementPhase = 5;
                        _refinementFrame = 0;
                        return false;
                    case 5:
                        if (_refinementFrame % RefinementStride == 0)
                            WriteRefinementFrame(unit, key, "hit", _refinementFrame);
                        if (++_refinementFrame < RefinementHitFrames) return false;
                        EndRefinementAnimation();
                        return FinishVisualRefinementReview();
                    default:
                        return FinishVisualRefinementReview();
                }
            }
            catch (Exception error)
            {
                _refinementRecords.Add("error:" + error.GetType().Name + ":" +
                    error.Message);
                EndRefinementAnimation();
                return FinishVisualRefinementReview();
            }
        }

        private void RecordRefinementDonorRig(UnitEntityData unit, string key)
        {
            string donor, label;
            if (!VisualRefinementReviewPolicy.TryGetDonor(key, out donor, out label))
            {
                _refinementRecords.Add("donorRig:not-applicable");
                return;
            }
            string outcome;
            try
            {
                outcome = CaptureDonorRig(unit, donor, _request.EvidenceDirectory,
                    label);
            }
            catch (Exception error)
            {
                outcome = "failed:" + error.GetType().Name + ":" + error.Message;
            }
            _refinementRecords.Add("donorRig:" + outcome);
            _creatureReviewAssertions.Add(Assertion(
                "expanded-summoning-refinement-donor-rig-" + key,
                "the donor's pre-swap bind frame recorded for the offline builder",
                outcome, outcome.StartsWith(donor + ":file=", StringComparison.Ordinal),
                "request-local evidence only; geometry-free bone names and bind transforms, never packaged"));
        }

        /// <summary>
        /// The creature's own body renderer: the enabled skinned renderer
        /// carrying the attached original mesh (a suppressed donor accessory,
        /// like the Lizardfolk's, is disabled and skipped).
        /// </summary>
        private static SkinnedMeshRenderer RefinementRenderer(UnitEntityData unit)
        {
            return unit.View.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .FirstOrDefault(value => value != null && value.sharedMesh != null &&
                    value.enabled);
        }

        /// <summary>A ground direction rotated from the creature's facing.</summary>
        private static Vector3 RefinementTurn(UnitEntityData unit, float degrees)
        {
            Vector3 forward = unit.View.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            return Quaternion.Euler(0f, degrees, 0f) * forward.normalized;
        }

        private void RunRefinementMove(UnitEntityData unit, Vector3 destination)
        {
            bool cleanup2 = IsSummonCleanup2Review && _sprint25Fixture != null &&
                _sprint25Fixture.Created.Contains(unit) && ReferenceEquals(_refinementUnit, unit);
            if (cleanup2)
                destination = Cleanup2RefinementDestination(unit, destination, _refinementPhase == 1);
            var move = new UnitMoveTo(destination, 0.5f);
            move.Init(unit);
            unit.Commands.Run(move);
            _refinementRecords.Add("move:to=" + destination.ToString("F2") +
                ";accepted=" + unit.Commands.Contains(move));
            if (cleanup2)
            { _cleanup2RefinementMove = move; Cleanup2RecordRefinementMove(unit, "queued"); }
        }

        private Vector3 Cleanup2RefinementDestination(UnitEntityData unit, Vector3 originalDestination, bool outward)
        {
            if (AstarPath.active == null || unit.View?.AgentASP == null ||
                TurnBased.Controllers.CombatController.IsInTurnBasedCombat())
                throw new InvalidOperationException("Cleanup2 refinement requires its actual native RTWP walking graph/agent.");
            var agent = unit.View.AgentASP;
            var constructTags = agent.GetType().GetMethod("ConstructTags", Cleanup2Fields);
            if (constructTags == null) throw new MissingMethodException("Native walking ConstructTags.");
            int tags = (int)constructTags.Invoke(agent, null);
            var constraint = new Pathfinding.PathNNConstraint { graphMask = 1,
                constrainWalkability = true, walkable = true, constrainArea = false,
                constrainTags = true, tags = tags, constrainDistance = true,
                distanceXZ = false, distanceXZkeepY = false };
            Vector3 origin = unit.Position;
            var anchor = AstarPath.active.GetNearest(origin, constraint);
            if (anchor.node == null || !anchor.node.Walkable || !Cleanup2Finite(anchor.clampedPosition) ||
                new Vector2(anchor.clampedPosition.x-origin.x, anchor.clampedPosition.z-origin.z).magnitude > .15f)
                throw new InvalidOperationException("Native walking origin is not on the owned actor's supported graph.");
            constraint.SetStart(anchor.node); constraint.constrainArea = true;
            var graph = AstarPath.active.graphs[anchor.node.GraphIndex] as Pathfinding.IRaycastableGraph;
            if (graph == null) throw new InvalidOperationException("Native walking graph lacks its verified direct-path linecast.");
            float footprint = unit.Corpulence + .1f;
            if (!Cleanup2Finite(footprint) || footprint <= 0f) throw new InvalidOperationException("Nonfinite native refinement footprint.");
            var obstacles = Game.Instance.State.Units.Where(value => value != null && !ReferenceEquals(value,unit) &&
                !value.Destroyed && value.IsInGame && value.View != null).ToArray();
            var attempts = new JArray();
            Vector3? selected = null;
            // Review24 found no safe six-metre straight lane for Girallon and
            // Stegosaurus: the real caster/other actor blocked the available
            // directions. Shorter real walking lanes still exceed the existing
            // .75m observation requirement; retain every footprint/path check.
            float[] routeLengths={6f,4f,3f};
            // Native movement left the actor off the admitted outward
            // centerline in Review34; its direct return passed .033m too close
            // to another actor. Admit only a shorter supported retrace toward
            // the same origin when that complete return is currently blocked.
            Vector3 returnDirection=originalDestination-anchor.clampedPosition;returnDirection.y=0f;
            float returnDistance=returnDirection.magnitude;
            int candidates = outward ? 24*routeLengths.Length : 3;
            int selectedIndex=-1;
            for (int index=0; index<candidates && selected==null; index++)
            {
                // Fixed world axes, never the facing left by the preceding attack.
                float requestedLength=outward?routeLengths[index/24]:
                    index==0?returnDistance:Mathf.Min(returnDistance,index==1?1f:.75f);
                Vector3 requested = outward ? anchor.clampedPosition +
                    Quaternion.Euler(0f,(index%24)*15f,0f)*Vector3.forward*requestedLength :
                    index==0?originalDestination:anchor.clampedPosition+returnDirection.normalized*requestedLength;
                var endpoint = AstarPath.active.GetNearest(requested,constraint);
                Vector3 delta = endpoint.clampedPosition-anchor.clampedPosition; delta.y=0f;
                string refusal = null;
                if (endpoint.node==null || endpoint.node.Area!=anchor.node.Area || endpoint.node.GraphIndex!=anchor.node.GraphIndex ||
                    !endpoint.node.Walkable || !Cleanup2Finite(endpoint.clampedPosition) ||
                    new Vector2(endpoint.clampedPosition.x-requested.x,endpoint.clampedPosition.z-requested.z).magnitude>.15f)
                    refusal="endpoint-native-graph-or-horizontal-clamp";
                else if (outward && Mathf.Abs(delta.magnitude-requestedLength)>.15f) refusal="requested-native-route-length-unproved";
                else if (delta.sqrMagnitude<.01f) refusal="route-too-short";
                else if (!outward && (Vector3.Dot(delta,returnDirection)<=0f ||
                    new Vector2(endpoint.clampedPosition.x-originalDestination.x,
                        endpoint.clampedPosition.z-originalDestination.z).magnitude>=returnDistance))
                    refusal="return-does-not-progress-toward-origin";
                Vector3 across = Vector3.Cross(delta.normalized,Vector3.up);
                int supports=0;
                for (int side=-1; side<=1 && refusal==null; side++)
                {
                    Pathfinding.NNInfo first = default(Pathfinding.NNInfo), last = default(Pathfinding.NNInfo);
                    for (int step=0; step<=12 && refusal==null; step++)
                    {
                        Vector3 support = Vector3.Lerp(anchor.clampedPosition,endpoint.clampedPosition,step/12f)+across*(side*footprint);
                        var point=AstarPath.active.GetNearest(support,constraint);
                        if (point.node==null || !point.node.Walkable || point.node.Area!=anchor.node.Area ||
                            point.node.GraphIndex!=anchor.node.GraphIndex || !Cleanup2Finite(point.clampedPosition) ||
                            new Vector2(point.clampedPosition.x-support.x,point.clampedPosition.z-support.z).magnitude>.15f ||
                            Mathf.Abs(point.clampedPosition.y-support.y)>.35f)
                        {refusal="native-footprint-support-unproved";break;}
                        if(step==0)first=point;if(step==12)last=point;supports++;
                    }
                    if(refusal!=null)break;
                    Pathfinding.GraphHitInfo hit;var trace=new List<Pathfinding.GraphNode>();
                    if(graph.Linecast(first.clampedPosition,last.clampedPosition,first.node,out hit,trace))
                        refusal="native-navmesh-path-obstructed";
                    else if(Kingmaker.Visual.FogOfWar.LineOfSightGeometry.Instance.HasObstacle(
                        first.clampedPosition+Vector3.up*1.2f,last.clampedPosition+Vector3.up*1.2f,0))
                        refusal="native-geometry-path-obstructed";
                }
                string blockingUnit=null; JObject blockingFootprint=null;
                if(refusal==null)
                foreach(var obstacle in obstacles)
                {
                    Vector3 relative=obstacle.Position-anchor.clampedPosition;relative.y=0f;
                    float fraction=Mathf.Clamp01(Vector3.Dot(relative,delta)/delta.sqrMagnitude);
                    float gap=(relative-delta*fraction).magnitude;
                    if(!Cleanup2Finite(gap) || gap<footprint+obstacle.Corpulence)
                    {refusal="native-actor-footprint-obstruction";blockingUnit=obstacle.UniqueId;
                        blockingFootprint=new JObject { ["position"]=SurveyVector(obstacle.Position),
                            ["nativeCorpulence"]=obstacle.Corpulence,["closestPlanarGap"]=gap,
                            ["requiredPlanarGap"]=footprint+obstacle.Corpulence,
                            ["exactFixtureCaster"]=ReferenceEquals(obstacle,_sprint25Fixture.Caster) };break;}
                }
                attempts.Add(new JObject { ["index"]=index,["requested"]=SurveyVector(requested),
                    ["requestedPlanarMetres"]=requestedLength,
                    ["nativeEndpoint"]=SurveyVector(endpoint.clampedPosition),["planarMetres"]=delta.magnitude,
                    ["supportCount"]=supports,["refusal"]=refusal,["blockingUnit"]=blockingUnit,
                    ["blockingFootprint"]=blockingFootprint });
                if(refusal==null){selected=endpoint.clampedPosition;selectedIndex=index;}
            }
            var receipt=new JObject { ["outward"]=outward,["unit"]=unit.UniqueId,["origin"]=SurveyVector(origin),
                ["nativeOrigin"]=SurveyVector(anchor.clampedPosition),["graphMask"]=constraint.graphMask,["nativeTags"]=tags,
                ["graph"]=anchor.node.GraphIndex,["connectedArea"]=anchor.node.Area,["nativeFootprintWithPadding"]=footprint,
                ["attempts"]=attempts,["selected"]=selected.HasValue?SurveyVector(selected.Value):(JToken)JValue.CreateNull(),
                ["requestedOriginalDestination"]=SurveyVector(originalDestination),
                ["shortenedReturnTowardOrigin"]=!outward && selectedIndex>0,
                ["returnMeaning"]=outward?"outward lane":"Exact origin first, then a supported 1.0m/0.75m retrace toward it; no exact return or arrival is inferred.",
                ["scope"]="Read-only native walking constraint, full straight center/shoulder path and other actor footprints; no relocation, graph/path mutation or travel-threshold change." };
            _refinementRecords.Add("cleanup2-route:"+receipt.ToString(Newtonsoft.Json.Formatting.None));
            if(!selected.HasValue)throw new InvalidOperationException("No full native footprint-clear refinement route from the actor's current position.");
            return selected.Value;
        }

        private void Cleanup2RecordRefinementMove(UnitEntityData unit,string stage)
        {
            var move=_cleanup2RefinementMove;var agent=unit.View?.AgentASP;
            if(move==null || agent==null)return;
            var row=new JObject { ["stage"]=stage,["unit"]=unit.UniqueId,["position"]=SurveyVector(unit.Position),
                ["requested"]=SurveyVector(move.Target),["contains"]=unit.Commands.Contains(move),
                ["isCurrentMove"]=ReferenceEquals(unit.Commands.Move,move),["started"]=move.IsStarted,["acted"]=move.IsActed,
                ["running"]=move.IsRunning,["finished"]=move.IsFinished,["result"]=move.Result.ToString(),
                ["canStart"]=move.CanStart,["enoughClose"]=move.IsUnitEnoughClose,["movementDelay"]=move.MovementDelay,
                ["canMove"]=unit.Descriptor.State.CanMove,["preventMovement"]=unit.Commands.PreventMovement(),
                ["inCombat"]=unit.IsInCombat,["paused"]=Game.Instance.IsPaused,["velocity"]=SurveyVector(agent.Velocity),
                ["nativePath"]=Cleanup2GroundPath(agent.GetType().GetField("m_Path",Cleanup2Fields)?.GetValue(agent) as Pathfinding.Path,unit.Position),
                ["requestedPath"]=Cleanup2GroundPath(agent.GetType().GetField("m_RequestedPath",Cleanup2Fields)?.GetValue(agent) as Pathfinding.Path,unit.Position) };
            _refinementRecords.Add("cleanup2-move:"+row.ToString(Newtonsoft.Json.Formatting.None));
        }

        private Kingmaker.Visual.Animation.Kingmaker.UnitAnimationActionHandle
            StartRefinementAnimation(UnitEntityData unit,
                Kingmaker.Visual.Animation.Kingmaker.UnitAnimationType type)
        {
            Kingmaker.Visual.Animation.Kingmaker.UnitAnimationManager manager =
                unit.View == null ? null : unit.View.AnimationManager;
            RecordRefinementAnimationInventory(unit, manager, type);
            Kingmaker.Visual.Animation.Kingmaker.UnitAnimationActionHandle handle = null;
            if (manager != null && type ==
                Kingmaker.Visual.Animation.Kingmaker.UnitAnimationType.MainHandAttack)
            {
                // This command is never queued or executed. Native planning
                // chooses the actor's real available hand; native animation
                // creation then selects its special/natural attack or weapon
                // style, attack count and variant. MainHandAttack alone is
                // not the native animation type for most animal weapons.
                var planning = new UnitAttack(unit);
                planning.Init(unit);
                List<AttackHandInfo> attacks = planning.CreateSingleAttack();
                AttackHandInfo attack = attacks == null ? null : attacks.FirstOrDefault();
                if (attack != null)
                {
                    Kingmaker.Visual.Animation.Kingmaker.UnitAnimationType actual;
                    Kingmaker.Visual.Animation.Kingmaker.UnitAnimationSpecialAttackType special;
                    int previous;
                    attack.GetAnimationType(out actual, out special, out previous, null);
                    bool actionPresent = actual == Kingmaker.Visual.Animation.Kingmaker.UnitAnimationType.SpecialAttack
                        ? special != Kingmaker.Visual.Animation.Kingmaker.UnitAnimationSpecialAttackType.None &&
                            manager.GetAction(special) != null
                        : actual != Kingmaker.Visual.Animation.Kingmaker.UnitAnimationType.None &&
                            manager.GetAction(actual) != null;
                    _refinementRecords.Add("animation-native-attack:weapon=" + attack.Weapon.Blueprint.AssetGuid +
                        ";hand=" + attack.Hand.GetType().Name + ";type=" + actual + ";special=" + special +
                        ";previous=" + previous + ";actionPresent=" + actionPresent);
                    if (actionPresent)
                    {
                        attack.CreateAnimationHandleForAttack(null);
                        handle = attack.AnimationHandle;
                    }
                }
                else _refinementRecords.Add("animation-native-attack:no-native-single-attack-hand");
            }
            else if (manager != null) handle = manager.CreateHandle(type, false);
            if (handle != null) manager.Execute(handle);
            _refinementRecords.Add("animation:" + type + ";handle=" + (handle != null));
            if (handle != null)
                _refinementRecords.Add("animation-state:" + type + ";started=" + handle.IsStarted +
                    ";finished=" + handle.IsFinished + ";interrupted=" + handle.IsInterrupted +
                    ";activeAnimation=" + (handle.ActiveAnimation != null) +
                    ";action=" + (handle.Action == null ? "<null>" : handle.Action.GetType().FullName));
            return handle;
        }

        private void RecordRefinementAnimationInventory(UnitEntityData unit,
            Kingmaker.Visual.Animation.Kingmaker.UnitAnimationManager manager,
            Kingmaker.Visual.Animation.Kingmaker.UnitAnimationType requested)
        {
            // Diagnostic reads only. Missing Hit must remain a missing handle;
            // another enum/action/clip is never relabelled as a hit reaction.
            try
            {
                if (manager == null)
                {
                    _refinementRecords.Add("animation-inventory:requested=" + requested + ";manager=<null>");
                    return;
                }
                var actions = manager.ActionSet.Take(65).ToArray();
                _refinementRecords.Add("animation-inventory:requested=" + requested +
                    ";manager=" + manager.GetInstanceID() + ";type=" + manager.GetType().FullName +
                    ";animationSet=" + (manager.AnimationSet == null ? "<null>" : manager.AnimationSet.name) +
                    ";viewMatches=" + ReferenceEquals(manager.View, unit.View) +
                    ";isStopping=" + manager.IsStopping + ";hasRequestedAction=" +
                    (manager.GetAction(requested) != null) + ";actions=" + Math.Min(actions.Length, 64) +
                    ";truncated=" + (actions.Length > 64));
                foreach (var action in actions.Take(64))
                {
                    var clips = (action.Clips ?? Enumerable.Empty<AnimationClip>()).Where(value => value != null)
                        .Take(9).ToArray();
                    _refinementRecords.Add("animation-action:requested=" + requested + ";type=" + action.Type +
                        ";class=" + action.GetType().FullName + ";name=" + action.name +
                        ";clips=" + string.Join("|", clips.Take(8).Select(value => value.name + ":" +
                            value.length.ToString("0.###", CultureInfo.InvariantCulture)).ToArray()) +
                        ";clipsTruncated=" + (clips.Length > 8));
                }
            }
            catch (Exception error)
            {
                _refinementRecords.Add("animation-inventory:requested=" + requested + ";error=" +
                    error.GetType().Name + ":" + error.Message);
            }
        }

        private void EndRefinementAnimation()
        {
            if (_refinementAction == null) return;
            _refinementAction.IsActed = true;
            FinishExpandedSummoningAnimation(_refinementAction);
            _refinementAction = null;
        }

        /// <summary>
        /// Still views around the creature's own facing: front, both front
        /// quarters, both sides, both rear quarters, straight behind, a low
        /// rear view under the tail, and straight down.
        /// </summary>
        private void WriteRefinementStills(UnitEntityData unit, string key)
        {
            string[] names = VisualRefinementReviewPolicy.StillViews;
            float[] yaws = { 0f, -40f, -90f, -140f, 180f, 180f, 140f, 90f, 180f };
            float[] pitches = { 22f, 25f, 18f, 25f, 22f, 6f, 25f, 18f, 85f };
            Vector3 centre = RefinementCentre(unit);
            _refinementBounds = RefinementBounds(unit, centre);
            for (int index = 0; index < names.Length; index++)
            {
                Vector3 toward = Quaternion.Euler(0f, yaws[index], 0f) *
                    RefinementTurn(unit, 0f);
                float pitch = pitches[index] * Mathf.Deg2Rad;
                Vector3 eye = centre + (toward * Mathf.Cos(pitch) +
                    Vector3.up * Mathf.Sin(pitch)) * _refinementDistance;
                string file = VisualRefinementReviewPolicy.StillFile(key, names[index]);
                string result = WriteRefinementImage(eye,
                    Quaternion.LookRotation(centre - eye, Vector3.up), file);
                _refinementRecords.Add(result);
                if (result.StartsWith("png=" + file + ";", StringComparison.Ordinal))
                    _refinementStills.Add(file);
            }
        }

        /// <summary>
        /// Near clip at the nearest corner of the creature's bounding box. A
        /// large creature's framing distance puts the orbit camera beyond the
        /// room's walls; the first native run drew most views as the game's
        /// blue occluded-unit silhouette. Geometry nearer than this plane is
        /// not drawn, and the creature lies wholly inside its box, so it is
        /// never clipped. The bounding sphere still left the long rhinoceroses
        /// partly walled in.
        /// </summary>
        private float RefinementNearClip(Vector3 position, Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.forward;
            Vector3 min = _refinementBounds.min, max = _refinementBounds.max;
            float nearest = float.PositiveInfinity;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = new Vector3(
                    (corner & 1) == 0 ? min.x : max.x,
                    (corner & 2) == 0 ? min.y : max.y,
                    (corner & 4) == 0 ? min.z : max.z);
                nearest = Mathf.Min(nearest, Vector3.Dot(point - position, forward));
            }
            return Mathf.Max(0.3f, nearest - 0.15f);
        }

        private Bounds RefinementBounds(UnitEntityData unit, Vector3 centre)
        {
            SkinnedMeshRenderer renderer = RefinementRenderer(unit);
            return renderer != null ? renderer.bounds :
                new Bounds(centre, Vector3.one * _refinementRadius * 2f);
        }

        private Vector3 RefinementCentre(UnitEntityData unit)
        {
            SkinnedMeshRenderer renderer = RefinementRenderer(unit);
            return renderer != null ? renderer.bounds.center :
                unit.View.transform.position + Vector3.up * _refinementRadius * 0.5f;
        }

        /// <summary>A tracking frame at the party camera's own angle, closer.</summary>
        private void WriteRefinementFrame(UnitEntityData unit, string key,
            string sequence, int frame)
        {
            Vector3 centre = RefinementCentre(unit);
            _refinementBounds = RefinementBounds(unit, centre);
            Vector3 eye = centre -
                (_refinementCameraRotation * Vector3.forward) * _refinementDistance;
            string result = WriteRefinementImage(eye, _refinementCameraRotation,
                key + "-refine-" + sequence + "-" +
                frame.ToString("000", CultureInfo.InvariantCulture) + ".png");
            if (result.StartsWith("png=", StringComparison.Ordinal) &&
                !result.StartsWith("png=<none>", StringComparison.Ordinal))
                _refinementWritten++;
            else
                _refinementRecords.Add(result);
            if (!VisualRefinementReviewPolicy.TracksLow(key) ||
                (sequence != "move-out" && sequence != "move-back"))
                return;
            // Level with the body from its left side, a little below it, so
            // the beating wings show both their upper and lower surfaces.
            Vector3 side = RefinementTurn(unit, -90f);
            Vector3 low = centre + side * _refinementDistance +
                Vector3.down * (_refinementDistance * 0.08f);
            string lowResult = WriteRefinementImage(low,
                Quaternion.LookRotation(centre - low, Vector3.up),
                key + "-refine-" + sequence + "-low-" +
                frame.ToString("000", CultureInfo.InvariantCulture) + ".png");
            if (lowResult.StartsWith("png=", StringComparison.Ordinal) &&
                !lowResult.StartsWith("png=<none>", StringComparison.Ordinal))
                _refinementLowWritten++;
            else
                _refinementRecords.Add(lowResult);
        }

        private string WriteRefinementImage(Vector3 position, Quaternion rotation,
            string fileName, RenderTexture completedNativeFrame = null)
        {
            CameraRig rig = TeleportationCastingCamera();
            Camera camera = rig == null ? null : rig.Camera;
            if (camera == null) camera = Camera.main;
            if (camera == null) return "png=<none>;reason=no-camera";
            // Creature-commands holds this exact native camera/target through
            // ordinary Unity Update/LateUpdate/render frames. Read the last
            // completed frame without relocating or manually rendering it:
            // OccludedObjectHighlight.Update06001163 must see the same view.
            // All historical synchronous callers retain their original path.
            if (completedNativeFrame != null)
            {
                if (!IsSummonCleanup2Review || (string)_request?.Parameters?["reviewPhase"] != "creature-commands" ||
                    !camera.enabled || !camera.gameObject.activeInHierarchy || !ReferenceEquals(camera.targetTexture, completedNativeFrame) ||
                    Vector3.Distance(camera.transform.position, position) > .02f || Quaternion.Angle(camera.transform.rotation, rotation) > .01f ||
                    completedNativeFrame.width != 1280 || completedNativeFrame.height != 800 ||
                    System.IO.Path.GetFileName(fileName) != fileName || System.IO.File.Exists(System.IO.Path.Combine(_request.EvidenceDirectory, fileName)))
                    throw new InvalidOperationException("Exact owned completed native creature-camera frame/new PNG required.");
                var activeBefore = RenderTexture.active; Texture2D nativeOutput = null;
                try
                {
                    RenderTexture.active = completedNativeFrame;
                    nativeOutput = new Texture2D(completedNativeFrame.width, completedNativeFrame.height, TextureFormat.RGBA32, false, false);
                    nativeOutput.ReadPixels(new Rect(0, 0, completedNativeFrame.width, completedNativeFrame.height), 0, 0);
                    nativeOutput.Apply(false, false);
                    byte[] bytes = EncodeExpandedSummoningPng(nativeOutput);
                    if (bytes == null || bytes.Length < 4096) return "png=<none>;reason=empty-native-frame;file=" + fileName;
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(_request.EvidenceDirectory, fileName), bytes);
                    return "png=" + fileName + ";bytes=" + bytes.Length;
                }
                finally
                {
                    RenderTexture.active = activeBefore;
                    if (nativeOutput != null) UnityEngine.Object.Destroy(nativeOutput);
                }
            }
            Vector3 priorPosition = camera.transform.position;
            Quaternion priorRotation = camera.transform.rotation;
            float priorNear = camera.nearClipPlane;
            RenderTexture priorTarget = camera.targetTexture;
            RenderTexture priorActive = RenderTexture.active;
            RenderTexture renderTexture = null;
            Texture2D output = null;
            // The party camera's depth of field focuses at its own distance,
            // so a close view rendered through it is blurred (the second
            // native run's small creatures). It is switched off for this one
            // synchronous render only; the profile is shared, so it is always
            // restored.
            UnityEngine.PostProcessing.PostProcessingBehaviour post =
                camera.GetComponent<UnityEngine.PostProcessing.PostProcessingBehaviour>();
            UnityEngine.PostProcessing.DepthOfFieldModel depthOfField =
                post != null && post.profile != null ? post.profile.depthOfField : null;
            bool depthOfFieldBefore = depthOfField != null && depthOfField.enabled;
            try
            {
                camera.transform.position = position;
                camera.transform.rotation = rotation;
                camera.nearClipPlane = Mathf.Max(priorNear,
                    RefinementNearClip(position, rotation));
                if (depthOfField != null) depthOfField.enabled = false;
                renderTexture = new RenderTexture(RefinementFrameWidth,
                    RefinementFrameHeight, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = renderTexture;
                camera.Render();
                RenderTexture.active = renderTexture;
                output = new Texture2D(RefinementFrameWidth, RefinementFrameHeight,
                    TextureFormat.RGBA32, false, false);
                output.ReadPixels(new Rect(0, 0, RefinementFrameWidth,
                    RefinementFrameHeight), 0, 0);
                output.Apply(false, false);
                byte[] png = EncodeExpandedSummoningPng(output);
                if (png == null || png.Length < 4096)
                    return "png=<none>;reason=empty-render;file=" + fileName;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(
                    _request.EvidenceDirectory, fileName), png);
                return "png=" + fileName + ";bytes=" + png.Length;
            }
            catch (Exception error)
            {
                return "png=<none>;reason=" + error.GetType().Name + ";file=" + fileName;
            }
            finally
            {
                camera.targetTexture = priorTarget;
                camera.transform.position = priorPosition;
                camera.transform.rotation = priorRotation;
                camera.nearClipPlane = priorNear;
                if (depthOfField != null) depthOfField.enabled = depthOfFieldBefore;
                RenderTexture.active = priorActive;
                if (renderTexture != null)
                {
                    renderTexture.Release();
                    UnityEngine.Object.Destroy(renderTexture);
                }
                if (output != null) UnityEngine.Object.Destroy(output);
            }
        }

        private bool FinishVisualRefinementReview()
        {
            _cleanup2RefinementMove = null;
            if (_refinementChangedPause)
            {
                Game.Instance.IsPaused = _refinementWasPaused;
                _refinementChangedPause = false;
            }
            string missing;
            bool complete = VisualRefinementReviewPolicy.EvidenceComplete(_refinementKey,
                _refinementStills, _refinementWritten, _refinementLowWritten,
                _refinementTravel, out missing);
            int low = VisualRefinementReviewPolicy.ExpectedLowFrames(_refinementKey);
            _creatureReviewAssertions.Add(Assertion(
                "expanded-summoning-refinement-sequences-" + _refinementKey,
                VisualRefinementReviewPolicy.StillViews.Length + " close stills, " +
                    VisualRefinementReviewPolicy.ExpectedTrackingFrames +
                    " tracking frames across move-out, move-back, attack and hit" +
                    (low > 0 ? ", " + low + " low side frames through the move legs" : "") +
                    ", and at least 0.75 m native travel",
                "stills=" + _refinementStills.Count + ";written=" + _refinementWritten +
                    ";low=" + _refinementLowWritten + ";travel=" +
                    _refinementTravel.ToString("0.##", CultureInfo.InvariantCulture) +
                    ";missing=" + (missing.Length == 0 ? "<none>" : missing) +
                    ";records=" + string.Join("|", _refinementRecords.ToArray()),
                complete,
                "request-local camera pose and pause state restored; image completeness only - images support art review, not mechanical proof"));
            if (ObserveAntStance(_refinementKey))
                _creatureReviewAssertions.Add(Assertion("expanded-summoning-ant-foot-telemetry-" + _refinementKey,
                    "six foot regions and connected weighted mesh paths across their lower-leg joints, reconciled with the renderer bake at rest and on both actual move legs",
                    _refinementKey + "-foot-contact.json", WriteAntStance(_refinementKey),
                    "Telemetry completeness only. Missing renderers and unqualified floor hits cannot establish planted contact."));
            _refinementUnit = null;
            return true;
        }
    }
}
