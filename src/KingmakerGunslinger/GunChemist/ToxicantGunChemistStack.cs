using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Compatibility;
using KingmakerGunslinger.FavoredClass;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerGunslinger.GunChemist
{
    /// <summary>
    /// Adds "Toxicant / Gun Chemist" to the combinations Favored Class builds. The host combines the archetypes it finds
    /// while the library loads, before the Gun Chemist exists, so this one pair is added afterwards in the host's own
    /// shape: an empty archetype whose marker names both members. The host's AddArchetype postfix then installs them.
    /// It runs once, after the standalone archetype is ready, in its own registry and journal. A refusal or a failure
    /// here changes nothing else. The host's factory and load methods are never called.
    /// </summary>
    internal static class ToxicantGunChemistStack
    {
        private const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const string HostTypeName = "ZFavoredClass.StackingArchetypes";
        private const string MarkerTypeName = HostTypeName + "+CombineArchetypes";

        private static readonly FieldInfo ParentField = typeof(BlueprintArchetype).GetField("m_ParentClass", AnyInstance);

        private static ModContext _context;
        private static LibraryScriptableObject _library;
        private static GunChemistBlueprintSet _set;
        private static int _waited;
        private static readonly FavoredClassHostWait Wait = new FavoredClassHostWait();

        internal static string Status { get; private set; } = "pending";
        internal static BlueprintArchetype Pair { get; private set; }

        /// <summary>The pair can be chosen by a new character.</summary>
        internal static bool Offered { get; private set; }

        /// <summary>The host's exact types, never matched by name in another assembly.</summary>
        private sealed class Host
        {
            internal Type Marker;
            internal FieldInfo Members;
            internal Dictionary<string, BlueprintArchetype> Lookup;
            internal MethodInfo Accepts;
        }

        private sealed class Refusal : Exception
        {
            internal Refusal(string reason) : base(reason) { }
        }

        /// <summary>Called once, after the standalone registration committed.</summary>
        internal static void Begin(ModContext context, LibraryScriptableObject library, GunChemistBlueprintSet set)
        {
            if (_context != null) return;
            _context = context;
            _library = library;
            _set = set;
            context.ModEntry.OnUpdate += OnUpdate;
        }

        private static void OnUpdate(UnityModManager.ModEntry entry, float delta)
        {
            // The coordinator reads the host on the same updates, so by then a host that starts late has started.
            if (ToxicantStackRules.KeepWaiting(FavoredClassIntegrationCoordinator.FirstUpdateCompleted, _waited))
            {
                _waited++;
                return;
            }
            if (HostMayStillStart()) return;
            _context.ModEntry.OnUpdate -= OnUpdate;
            Status = Register(_context, _library, _set, _context.FeatureModules.Active.Gunslinger);
        }

        /// <summary>
        /// Its own patience, as the coordinator may have stopped for a reason that does not concern the combination. What
        /// cannot be read is left to the registration, which reports it.
        /// </summary>
        private static bool HostMayStillStart()
        {
            try { return Wait.Again(FavoredClassHostAdapter.ResolveStack(_context).Decision); }
            catch (Exception) { return false; }
        }

        private static string Register(ModContext context, LibraryScriptableObject library, GunChemistBlueprintSet set,
            bool moduleEnabled)
        {
            try
            {
                // Its own look at the host: a refused bonus says nothing about the combination, and the reverse.
                FavoredClassStackHost found = FavoredClassHostAdapter.ResolveStack(context);
                if (!found.Decision.IsReady)
                {
                    string reason = "host-" + found.Decision;
                    if (found.Decision.State == FavoredClassHostState.Absent ||
                        found.Decision.State == FavoredClassHostState.Disabled)
                        context.Logger.Info("gun-chemist", "stacking.withheld", reason);
                    else context.Logger.Warning("gun-chemist", "stacking.withheld", reason);
                    return "withheld: " + reason;
                }
                string status = Apply(context, library, set, found.Assembly, moduleEnabled);
                string message = status + ";host=" + found.Decision + ";pair=" + Pair.AssetGuid + ";members=" +
                    ToxicantStackRules.ToxicantGuid + "," + set.Archetype.AssetGuid + ";toxicantRemoves=" +
                    string.Join(",", Entries(library, Archetype(library, ToxicantStackRules.ToxicantGuid).RemoveFeatures)) + ";gunChemistRemoves=" +
                    string.Join(",", Entries(library, set.Archetype.RemoveFeatures)) + ";order=" +
                    string.Join(",", set.AlchemistClass.Archetypes.Select(value => value.name).ToArray());
                if (Offered || !moduleEnabled) context.Logger.Info("gun-chemist", "stacking.ready", message);
                else context.Logger.Warning("gun-chemist", "stacking.withheld", message);
                return status;
            }
            catch (Refusal refusal)
            {
                context.Logger.Warning("gun-chemist", "stacking.withheld", refusal.Message);
                return "withheld: " + refusal.Message;
            }
            catch (Exception exception)
            {
                context.Logger.Failure("gun-chemist", "stacking.failed",
                    "Toxicant / Gun Chemist is not offered. The Gun Chemist and every other archetype are unchanged.", exception);
                return "failed: " + exception.GetType().Name;
            }
        }

        /// <summary>
        /// Registers the pair's identity for saves and, when nothing speaks against it, offers the row. Throws a refusal
        /// when not even the identity can stand.
        /// </summary>
        private static string Apply(ModContext context, LibraryScriptableObject library, GunChemistBlueprintSet set,
            Assembly hostAssembly, bool moduleEnabled)
        {
            BlueprintCharacterClass alchemist = set.AlchemistClass;
            BlueprintArchetype gunChemist = set.Archetype;
            BlueprintArchetype toxicant = Archetype(library, ToxicantStackRules.ToxicantGuid);
            Host host = ReadHost(context, hostAssembly);
            if (ParentField == null) throw new Refusal("parent-field-missing");
            // The earlier registration's objects must still be the ones a save would resolve.
            BlueprintScriptableObject liveClass;
            if (!library.BlueprintsByAssetId.TryGetValue(ToxicantStackRules.AlchemistGuid, out liveClass) ||
                !ReferenceEquals(liveClass, alchemist)) throw new Refusal("alchemist-replaced");
            if (!ReferenceEquals(Archetype(library, ToxicantStackRules.GunChemistGuid), gunChemist))
                throw new Refusal(ToxicantStackRules.GunChemistName + "-replaced");
            if (alchemist.Archetypes == null || alchemist.Archetypes.Any(row => row == null))
                throw new Refusal("alchemist-selector-null-row");
            StackMember first = Describe(library, toxicant, alchemist, host), second = Describe(library, gunChemist, alchemist, host);
            string problem = ToxicantStackRules.IdentityProblem(first, ToxicantStackRules.ToxicantGuid,
                ToxicantStackRules.ToxicantName) ?? ToxicantStackRules.IdentityProblem(second,
                ToxicantStackRules.GunChemistGuid, ToxicantStackRules.GunChemistName);
            if (problem != null) throw new Refusal(problem);
            if (FavoredClassHostContract.MergeIds(toxicant.AssetGuid, gunChemist.AssetGuid) != ToxicantStackRules.PairGuid)
                throw new Refusal("pair-identity");
            int combinations = Array.FindIndex(alchemist.Archetypes, row => row.AssetGuid != ToxicantStackRules.PairGuid &&
                IsHostCombination(library, alchemist, host, row));
            if (combinations < 0) throw new Refusal("no-verified-alchemist-combination");
            BlueprintArchetype[] seen = alchemist.Archetypes.Take(combinations).Where(row => !ReferenceEquals(row, gunChemist)).ToArray();

            first.Grants = ToxicantStackRules.ToxicantGrants();
            second.Grants = new[] { ToxicantStackRules.Removal(1, set.Ordnance.AssetGuid), ToxicantStackRules.Removal(1, set.Gunsmith.AssetGuid),
                ToxicantStackRules.Removal(GunChemistBlueprints.RepeatFireLevel, set.RepeatFire.AssetGuid) }
                .Concat(GunChemistBlueprints.SavantLevels.Select(level => ToxicantStackRules.Removal(level, set.CartridgeSavant.AssetGuid))).ToArray();
            string hidden;
            try
            {
                hidden = !moduleEnabled ? "gunslinger-module-disabled" : ToxicantStackRules.OfferProblem(first, second,
                    Entries(library, alchemist.Progression.LevelEntries)) ??
                    (string.IsNullOrWhiteSpace(toxicant.Name) || string.IsNullOrWhiteSpace(gunChemist.Name) ? "member-name-missing" :
                    !DiscoveriesKnow(library, toxicant) ? ToxicantStackRules.ToxicantName + "-replaced" :
                    !HostAccepts(host, toxicant, gunChemist) ? "host-refused" :
                    !ToxicantStackRules.HostFinished(seen,
                        (left, right) => HostAllows(host, left, right), (left, right) =>
                        alchemist.Archetypes.Any(row => IsHostCombination(library, alchemist, host, row) &&
                            Members(host, row).SequenceEqual(new[] { left, right }))) ? "host-combinations-incomplete" : null);
            }
            catch (Exception exception)
            {
                // These checks also read unrelated archetypes. Trouble there withholds the choice, not a save's identity.
                hidden = "offer-check-" + (exception.InnerException ?? exception).GetType().Name;
            }
            bool offer = hidden == null;
            string conflict;
            StackPlan plan = ToxicantStackRules.Plan(Claims(library, alchemist, host, toxicant, gunChemist), offer, out conflict);
            if (plan == StackPlan.Conflict) throw new Refusal(conflict);
            string status = offer ? "offered" : "hidden: " + hidden;
            if (plan == StackPlan.Reuse)
            {
                Pair = Archetype(library, ToxicantStackRules.PairGuid);
                Offered = offer;
                return status + ";reused";
            }

            BlueprintArchetype[] rows = alchemist.Archetypes;
            var registry = new BlueprintRegistry(library,
                BlueprintManifest.Load(System.IO.Path.GetDirectoryName(context.Assembly.Location)), context.Logger);
            RegistrationJournal.Run(registry.RollbackAll, changes =>
            {
                BlueprintArchetype pair = AddIdentity(registry, alchemist, host, toxicant, gunChemist, changes);
                changes.Assign(Pair, value => Pair = value, pair);
                changes.Assign(Offered, value => Offered = value, offer);
                if (offer)
                {
                    AddLookup(host, pair, changes);
                    AddRow(library, alchemist, host, pair, first.Index, second.Index, changes);
                }
                Verify(library, alchemist, host, toxicant, gunChemist, rows, offer);
            });
            return status;
        }

        // Each write below is one step, so a failure before or after any of them can be exercised separately.

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static BlueprintArchetype AddIdentity(BlueprintRegistry registry, BlueprintCharacterClass alchemist, Host host,
            BlueprintArchetype toxicant, BlueprintArchetype gunChemist, RegistrationJournal changes)
        {
            var text = new List<Action>();
            changes.OnRollback(() => { for (int index = text.Count - 1; index >= 0; index--) text[index](); });
            return registry.Register(ToxicantStackRules.PairSymbol, () =>
            {
                BlueprintArchetype[] members = { toxicant, gunChemist };
                var pair = ScriptableObject.CreateInstance<BlueprintArchetype>();
                pair.name = ToxicantStackRules.PairName;
                pair.LocalizedName = LocalizationService.Create("KMG.GunChemist.Toxicant.Name",
                    toxicant.Name + ToxicantStackRules.NameSeparator + gunChemist.Name, text);
                pair.LocalizedDescription = LocalizationService.Create("KMG.GunChemist.Toxicant.Description",
                    ToxicantStackRules.Description, text);
                GunChemistBlueprints.SetPrivate(pair, "m_ParentClass", alchemist);
                pair.RemoveFeatures = Array.Empty<LevelEntry>();
                // The engine reads the lowest level of these entries, so the host keeps one empty entry too.
                pair.AddFeatures = new[] { new LevelEntry { Level = 1, Features = new List<BlueprintFeatureBase>() } };
                var marker = (BlueprintComponent)ScriptableObject.CreateInstance(host.Marker);
                marker.name = "$" + pair.name + "_CombineArchetypes";
                host.Members.SetValue(marker, members);
                pair.ComponentsArray = Prerequisites(members).Concat(new[] { marker }).ToArray();
                return pair;
            });
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddLookup(Host host, BlueprintArchetype pair, RegistrationJournal changes)
        {
            changes.OnRollback(() =>
            {
                BlueprintArchetype current;
                if (host.Lookup.TryGetValue(pair.name, out current) && ReferenceEquals(current, pair))
                    host.Lookup.Remove(pair.name);
            });
            host.Lookup.Add(pair.name, pair);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AddRow(LibraryScriptableObject library, BlueprintCharacterClass alchemist, Host host, BlueprintArchetype pair, int first, int second,
            RegistrationJournal changes)
        {
            BlueprintArchetype[] before = alchemist.Archetypes;
            // Only the host's own rows decide the place. Anything else keeps its position and has no say.
            int[][] order = before.Select(row => IsHostCombination(library, alchemist, host, row) ?
                Positions(before, Members(host, row)) : null).ToArray();
            var after = before.ToList();
            after.Insert(ToxicantStackRules.InsertAt(order, new[] { first, second }), pair);
            changes.Assign(before, value => alchemist.Archetypes = value, after.ToArray());
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Verify(LibraryScriptableObject library, BlueprintCharacterClass alchemist, Host host,
            BlueprintArchetype toxicant, BlueprintArchetype gunChemist, BlueprintArchetype[] before, bool offer)
        {
            string reason;
            if (ToxicantStackRules.Plan(Claims(library, alchemist, host, toxicant, gunChemist), offer, out reason) != StackPlan.Reuse ||
                !ReferenceEquals(Pair, Archetype(library, ToxicantStackRules.PairGuid)) ||
                !alchemist.Archetypes.Where(row => !ReferenceEquals(row, Pair)).SequenceEqual(before) ||
                offer && !IsHostCombination(library, alchemist, host, Pair))
                throw new InvalidOperationException("The Toxicant / Gun Chemist row is not consistent: " + reason);
        }

        private static Host ReadHost(ModContext context, Assembly assembly)
        {
            Type stacking = assembly.GetType(HostTypeName, false, false);
            Type marker = assembly.GetType(MarkerTypeName, false, false);
            FieldInfo members = marker == null ? null : marker.GetField("archetypes", AnyInstance);
            FieldInfo lookup = stacking == null ? null : stacking.GetField("combined_archetypes", AnyStatic);
            MethodInfo accepts = stacking == null ? null : stacking.GetMethod("canCombineArchetypes", AnyStatic, null,
                new[] { typeof(BlueprintArchetype), typeof(BlueprintArchetype) }, null);
            if (members == null || members.FieldType != typeof(BlueprintArchetype[]) ||
                !typeof(BlueprintComponent).IsAssignableFrom(marker) || !OnlyNames(marker, members) ||
                accepts == null || accepts.ReturnType != typeof(bool))
                throw new Refusal("host-stacking-members");
            var rows = lookup == null ? null : lookup.GetValue(null) as Dictionary<string, BlueprintArchetype>;
            if (rows == null) throw new Refusal("host-lookup-missing");
            string hook = HookProblem(context, assembly);
            if (hook != null) throw new Refusal("host-" + hook);
            return new Host { Marker = marker, Members = members, Lookup = rows, Accepts = accepts };
        }

        /// <summary>The marker names its members and does nothing by itself, so we leave nothing out when we make one.</summary>
        private static bool OnlyNames(Type marker, FieldInfo members)
        {
            const BindingFlags own = AnyInstance | AnyStatic | BindingFlags.DeclaredOnly;
            return marker.GetFields(own).SequenceEqual(new[] { members }) && marker.GetMethods(own).Length == 0;
        }

        /// <summary>Without this postfix the row would be chosen and grant nothing, and twice it would grant twice.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string HookProblem(ModContext context, Assembly host)
        {
            MethodInfo target = typeof(UnitProgressionData).GetMethod("AddArchetype", AnyInstance, null,
                new[] { typeof(BlueprintCharacterClass), typeof(BlueprintArchetype) }, null);
            LiveProvider dependency = OptionalProvider.Observe(ProviderBuild.CallOfTheWild);
            return EffectiveHook.Problem(context.Harmony, target, ProviderContract.Of(host, dependency.Assembly)
                .Reviewed(ProviderContract.StackHook), false, FavoredClassHostContract.HostModId);
        }

        /// <summary>The host's own predicate only reads the two archetypes. Both orders must pass.</summary>
        private static bool HostAccepts(Host host, BlueprintArchetype first, BlueprintArchetype second)
        {
            return HostAllows(host, first, second) && HostAllows(host, second, first);
        }

        private static bool HostAllows(Host host, BlueprintArchetype first, BlueprintArchetype second)
        {
            // The predicate can fill the first row's empty parent through the game's getter. Put it back.
            object parent = ParentField.GetValue(first);
            try { return (bool)host.Accepts.Invoke(null, new object[] { first, second }); }
            finally { ParentField.SetValue(first, parent); }
        }

        /// <summary>
        /// The Toxicant's own discoveries ask for its archetype by object. A copy under the same ID could not take them.
        /// </summary>
        private static bool DiscoveriesKnow(LibraryScriptableObject library, BlueprintArchetype toxicant)
        {
            BlueprintScriptableObject selection;
            library.BlueprintsByAssetId.TryGetValue(ToxicantStackRules.DiscoveryGuid, out selection);
            var discoveries = selection as BlueprintFeatureSelection;
            if (discoveries == null) return false;
            BlueprintArchetype[] asked = discoveries.AllFeatures.Where(value => value != null)
                .SelectMany(value => value.ComponentsArray.OfType<PrerequisiteArchetypeLevel>()).Select(value => value.Archetype)
                .Where(value => value != null && value.AssetGuid == ToxicantStackRules.ToxicantGuid).ToArray();
            return asked.Length != 0 && asked.All(value => ReferenceEquals(value, toxicant));
        }

        /// <summary>
        /// The parent as stored. The game's own getter fills an empty field, and a check must not change anything. An
        /// archetype without one belongs to the only class that lists it, as in that getter.
        /// </summary>
        private static bool BelongsTo(BlueprintCharacterClass alchemist, BlueprintArchetype row)
        {
            var parent = (BlueprintCharacterClass)ParentField.GetValue(row);
            return parent != null ? parent == alchemist : BlueprintRoot.Instance.Progression.CharacterClasses.Where(value =>
                value != null && value.Archetypes != null && value.Archetypes.Contains(row)).SequenceEqual(new[] { alchemist });
        }

        private static BlueprintArchetype Archetype(LibraryScriptableObject library, string guid)
        {
            BlueprintScriptableObject found;
            return library.BlueprintsByAssetId.TryGetValue(guid, out found) ? found as BlueprintArchetype : null;
        }

        /// <summary>The members named by the host's single marker, or null for a row that is not a well-formed combination.</summary>
        private static BlueprintArchetype[] Members(Host host, BlueprintArchetype row)
        {
            BlueprintComponent[] markers = Markers(host, row);
            var members = markers.Length == 1 ? host.Members.GetValue(markers[0]) as BlueprintArchetype[] : null;
            return members == null || members.Length < 2 || members.Any(member => member == null || Markers(host, member).Length != 0) ||
                members.Distinct().Count() != members.Length ? null : members;
        }

        private static BlueprintComponent[] Markers(Host host, BlueprintArchetype row)
        {
            return (row.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Where(component => component != null && component.GetType() == host.Marker).ToArray();
        }

        /// <summary>The row and everything its markers lead to, each once.</summary>
        private static List<BlueprintArchetype> InstalledBy(Host host, BlueprintArchetype row, List<BlueprintArchetype> found)
        {
            if (row == null || found.Contains(row)) return found;
            found.Add(row);
            foreach (BlueprintComponent marker in Markers(host, row))
                foreach (BlueprintArchetype member in host.Members.GetValue(marker) as BlueprintArchetype[] ?? new BlueprintArchetype[0])
                    InstalledBy(host, member, found);
            return found;
        }

        private static int[] Positions(BlueprintArchetype[] rows, BlueprintArchetype[] members)
        {
            int[] found = members == null ? null : members.Select(member => Array.IndexOf(rows, member)).ToArray();
            return found == null || found.Contains(-1) ? null : found;
        }

        /// <summary>A complete combination that the host, the library and the selector all agree on.</summary>
        private static bool IsHostCombination(LibraryScriptableObject library, BlueprintCharacterClass alchemist, Host host,
            BlueprintArchetype row)
        {
            BlueprintArchetype[] members = Members(host, row);
            BlueprintArchetype listed;
            return Positions(alchemist.Archetypes, members) != null && BelongsTo(alchemist, row) &&
                row.name == string.Concat(members.Select(member => member.name).ToArray()) &&
                row.AssetGuid == members.Select(member => member.AssetGuid).Aggregate(FavoredClassHostContract.MergeIds) &&
                ReferenceEquals(Archetype(library, row.AssetGuid), row) &&
                host.Lookup.TryGetValue(row.name, out listed) && ReferenceEquals(listed, row);
        }

        private static StackClaims Claims(LibraryScriptableObject library, BlueprintCharacterClass alchemist, Host host,
            BlueprintArchetype toxicant, BlueprintArchetype gunChemist)
        {
            BlueprintScriptableObject identity;
            BlueprintArchetype lookup;
            library.BlueprintsByAssetId.TryGetValue(ToxicantStackRules.PairGuid, out identity);
            var pair = identity as BlueprintArchetype;
            var claims = new StackClaims {
                IdentityOccupied = !ReferenceEquals(identity, null),
                IdentityEquivalent = pair != null && Equivalent(host, pair, alchemist, toxicant, gunChemist) &&
                    library.GetAllBlueprints().Count(value => ReferenceEquals(value, pair)) == 1,
                LookupOccupied = host.Lookup.TryGetValue(ToxicantStackRules.PairName, out lookup)
            };
            int mapped = pair == null ? 0 : host.Lookup.Values.Count(value => ReferenceEquals(value, pair));
            claims.LookupOccupied |= mapped != 0;
            claims.LookupSame = pair != null && ReferenceEquals(lookup, pair) && mapped == 1;
            claims.TextProblem = pair == null ? null : ToxicantStackRules.TextProblem(
                pair.LocalizedName == null ? null : pair.Name, pair.LocalizedDescription == null ? null : pair.Description,
                toxicant.Name, gunChemist.Name, toxicant.Description, gunChemist.Description);
            claims.OwnRows = pair == null ? 0 : alchemist.Archetypes.Count(row => ReferenceEquals(row, pair));
            // The host installs whatever a marker names, also through another combination, so a malformed or nested row
            // that ends up with both members is a claim too.
            Func<BlueprintScriptableObject, bool> rival = value =>
            {
                if (value == null || ReferenceEquals(value, identity)) return false;
                if (value.AssetGuid == ToxicantStackRules.PairGuid) return true;
                var row = value as BlueprintArchetype;
                return row != null && (row.name == ToxicantStackRules.PairName ||
                    InstalledBy(host, row, new List<BlueprintArchetype>()).Intersect(new[] { toxicant, gunChemist }).Count() == 2);
            };
            claims.RivalRows = alchemist.Archetypes.Count(rival);
            claims.RivalClaims = host.Lookup.Values.Count(rival) + library.BlueprintsByAssetId.Values.Count(rival) +
                library.GetAllBlueprints().Count(rival);
            return claims;
        }

        /// <summary>
        /// Identity only. What the row is called on screen depends on the language and on the host's own wording, so its
        /// text is checked for being there, not for what it says.
        /// </summary>
        private static bool Equivalent(Host host, BlueprintArchetype pair, BlueprintCharacterClass alchemist,
            BlueprintArchetype toxicant, BlueprintArchetype gunChemist)
        {
            BlueprintArchetype[] members = Members(host, pair);
            return pair.name == ToxicantStackRules.PairName && pair.AssetGuid == ToxicantStackRules.PairGuid &&
                BelongsTo(alchemist, pair) && members != null && members.Length == 2 &&
                ReferenceEquals(members[0], toxicant) && ReferenceEquals(members[1], gunChemist) &&
                pair.ComponentsArray.Where(component => component == null || component.GetType() != host.Marker)
                    .SequenceEqual(Prerequisites(members)) && Unsupported(pair, host, true).Length == 0 &&
                pair.RemoveFeatures != null && pair.RemoveFeatures.Length == 0 &&
                pair.AddFeatures != null && pair.AddFeatures.Length == 1 && pair.AddFeatures[0].Level == 1 &&
                pair.AddFeatures[0].Features.Count == 0;
        }

        private static IEnumerable<BlueprintComponent> Prerequisites(IEnumerable<BlueprintArchetype> members)
        {
            return members.SelectMany(member => (member.ComponentsArray ?? Array.Empty<BlueprintComponent>()).OfType<Prerequisite>())
                .Distinct().Cast<BlueprintComponent>();
        }

        private static StackMember Describe(LibraryScriptableObject library, BlueprintArchetype archetype, BlueprintCharacterClass alchemist, Host host)
        {
            if (archetype == null) return null;
            return new StackMember {
                Id = archetype.AssetGuid, Name = archetype.name,
                ParentId = BelongsTo(alchemist, archetype) ? alchemist.AssetGuid : null,
                Standalone = Markers(host, archetype).Length == 0,
                Listed = alchemist.Archetypes.Count(row => ReferenceEquals(row, archetype)),
                Index = Array.IndexOf(alchemist.Archetypes, archetype),
                Unsupported = Unsupported(archetype, host, false), Removals = Entries(library, archetype.RemoveFeatures),
                Additions = Entries(library, archetype.AddFeatures)
            };
        }

        /// <summary>Neither real member uses any of this, so its presence means a trade this pair was not reviewed for.</summary>
        private static string[] Unsupported(BlueprintArchetype archetype, Host host, bool combined)
        {
            var found = new List<string>();
            Action<string, bool> note = (name, present) => { if (present) found.Add(name); };
            note("spellbook", archetype.RemoveSpellbook || archetype.ReplaceSpellbook != null);
            note("skills", archetype.ReplaceClassSkills || archetype.AddSkillPoints != 0);
            note("equipment", archetype.ReplaceStartingEquipment);
            note("attack", archetype.BaseAttackBonus != null);
            note("saves", archetype.FortitudeSave != null || archetype.ReflexSave != null || archetype.WillSave != null);
            note("caster", archetype.ChangeCasterType || archetype.IsArcaneCaster || archetype.IsDivineCaster);
            note("components", (archetype.ComponentsArray ?? Array.Empty<BlueprintComponent>()).Any(component =>
                !(component is Prerequisite) && !(combined && component != null && component.GetType() == host.Marker)));
            return found.ToArray();
        }

        /// <summary>
        /// Every feature as "level:GUID". The engine compares features by object, so one that is not the library's own is
        /// marked and matches nothing.
        /// </summary>
        private static string[] Entries(LibraryScriptableObject library, LevelEntry[] entries)
        {
            return (entries ?? Array.Empty<LevelEntry>()).Where(entry => entry != null && entry.Features != null)
                .SelectMany(entry => entry.Features.Select(feature =>
            {
                BlueprintScriptableObject live;
                return ToxicantStackRules.Removal(entry.Level, feature == null || string.IsNullOrEmpty(feature.AssetGuid) ? "none" :
                    library.BlueprintsByAssetId.TryGetValue(feature.AssetGuid, out live) && ReferenceEquals(live, feature) ?
                    feature.AssetGuid : feature.AssetGuid + "-replaced");
            })).ToArray();
        }
    }
}
