using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.FactLogic;
using UnityModManagerNet;

namespace KingmakerGunslinger.TurnUndead
{
    /// <summary>
    /// Narrow optional Call of the Wild integration, applied once after every
    /// LoadDictionary postfix has run. No CotW type is referenced at compile
    /// time and no CotW channel generator is called, so no quick, swift, smite,
    /// line, cone or other channel transformation is created for Turn Undead.
    ///
    ///  * Menu: each source's own positive-harm variant wrapper (the ability
    ///    granted by the source feature whose AbilityVariants contains that
    ///    source's native harm channel) gains that source's never-granted Turn
    ///    Undead child, appended once; the child's Parent is that wrapper. The
    ///    directly granted action of a source whose child was placed is hidden
    ///    for this process so the option appears once. The ordinary paladin's CotW
    ///    extra-channel child, when CotW defines that route, joins the same wrapper
    ///    beside CotW's own extra-channel harm.
    ///  * DC: Improved Channel, Sacred Conduit and Consecrate add their exact
    ///    IncreaseSpecifiedSpellsDC bonus to the Turn Undead identities.
    ///  * Resistance: every CotW-registered channel resistance fact receives
    ///    the identities in its ability-specific save-bonus lists.
    /// Every change is an idempotent append, recorded and exactly reversible.
    /// </summary>
    internal sealed class TurnUndeadCotwPublication
    {
        internal const string ModId = "CallOfTheWild";
        internal const string EngineTypeName = "CallOfTheWild.ChannelEnergyEngine";
        private const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Instances = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        internal static readonly string[] DcBonusFields = { "improved_channel", "sacred_conduit", "consecrate_buff" };

        private readonly List<Action> _undo = new List<Action>();
        private readonly List<string> _evidence = new List<string>();

        internal IReadOnlyList<string> Evidence { get { return _evidence; } }
        internal string Availability { get; private set; }
        internal int MenuChildren { get; private set; }

        internal static TurnUndeadCotwPublication Publish(TurnUndeadBlueprintSet set,
            UnityModManager.ModEntry self)
        {
            if (set == null) throw new ArgumentNullException("set");
            var result = new TurnUndeadCotwPublication();
            UnityModManager.ModEntry[] entries = ReadEntries(self).Where(entry =>
                entry.Info != null && string.Equals(entry.Info.Id, ModId, StringComparison.Ordinal)).ToArray();
            if (entries.Length == 0)
            {
                result.Availability = "absent";
                result.PlaceRegisteredMenus(set);
                return result;
            }
            if (entries.Length != 1)
                throw new InvalidOperationException("Expected at most one live Call of the Wild entry.");
            UnityModManager.ModEntry cotw = entries[0];
            if (!cotw.Loaded || !cotw.Active || !cotw.HasAssembly || cotw.ErrorOnLoading ||
                cotw.Assembly == null)
            {
                result.Availability = "inactive";
                result.PlaceRegisteredMenus(set);
                return result;
            }
            Type engine = cotw.Assembly.GetType(EngineTypeName, false, false);
            if (engine == null)
                throw new InvalidOperationException("Call of the Wild " + (cotw.Info.Version ?? "?") +
                    " has no " + EngineTypeName + "; contract drift.");
            return PublishWithEngine(set, engine, cotw.Info.Version ?? "?");
        }

        /// <summary>
        /// The integration against one channel-engine type's static members. On any
        /// failure every change already made (menu children, direct visibility, lists)
        /// is restored before the exception leaves. Also the seam the harness uses to
        /// exercise the failure boundary with a substitute engine type.
        /// </summary>
        internal static TurnUndeadCotwPublication PublishWithEngine(TurnUndeadBlueprintSet set, Type engine, string version)
        {
            if (set == null) throw new ArgumentNullException("set");
            if (engine == null) throw new ArgumentNullException("engine");
            var result = new TurnUndeadCotwPublication { Availability = "present " + version };
            try
            {
                foreach (TurnUndeadSourceBlueprints source in set.Sources.Where(value => value.HasSpendingContract))
                {
                    var route = set.Routes.FirstOrDefault(candidate => candidate.Direct == source.Direct);
                    result.PlaceMenuChild(source, hideDirect: route == null);
                }
                result.PlaceRegisteredMenus(set);
                foreach (string name in DcBonusFields) result.AppendDcBonus(engine, name, set);
                result.AppendResistances(engine, set);
                result.PublishVersatileChanneler(engine, set);
            }
            catch
            {
                result.Rollback();
                throw;
            }
            return result;
        }

        private void PlaceRegisteredMenus(TurnUndeadBlueprintSet set)
        {
            foreach (var route in set.AdditionalRoutes.Where(value => value.Child != null))
            {
                BlueprintAbility wrapper = route.Wrapper;
                AbilityVariants variants = wrapper.GetComponent<AbilityVariants>();
                if (variants?.Variants?.Contains(route.Donor) != true ||
                    route.Child.Parent != null && route.Child.Parent != wrapper)
                {
                    _evidence.Add(route.Key + ":menu=unavailable;direct-visible");
                    TurnUndeadDiagnostics.Warning("provider.menu-unavailable",
                        "Turn Undead uses the direct action for channel " + route.Donor.AssetGuid + ".");
                    continue;
                }
                BlueprintAbility[] before = variants.Variants;
                BlueprintAbility[] after = TurnUndeadListPolicy.AppendMissing(before, new[] { route.Child });
                BlueprintAbility priorParent = route.Child.Parent;
                if (after != null) variants.Variants = after;
                route.Child.Parent = wrapper;
                _undo.Add(() =>
                {
                    if (after != null) variants.Variants = before;
                    route.Child.Parent = priorParent;
                });
                MenuChildren++;
                _evidence.Add(route.Key + ":menu=" + wrapper.AssetGuid);
            }
        }

        private void PublishVersatileChanneler(Type engine, TurnUndeadBlueprintSet set)
        {
            foreach (string name in new[] { "versatile_channeler_positive", "versatile_channeler_positive_warpriest" })
            {
                int checkpoint = _undo.Count;
                int evidenceCheckpoint = _evidence.Count;
                try
                {
                    var feature = engine.GetField(name, Statics)?.GetValue(null) as BlueprintUnitFact;
                    if (feature == null) continue;
                    var components = feature.ComponentsArray.Where(value => value != null &&
                        value.GetType().FullName == "CallOfTheWild.NewMechanics.ContextIncreaseCasterLevelForSelectedSpells").ToArray();
                    if (components.Length == 0)
                        throw new InvalidOperationException("The installed feature has no caster-level modifier.");
                    foreach (var component in components)
                        AppendAbilities(component, "spells", set, matchDonor: true);
                }
                catch (Exception exception)
                {
                    RollbackTo(checkpoint);
                    _evidence.RemoveRange(evidenceCheckpoint, _evidence.Count - evidenceCheckpoint);
                    TurnUndeadDiagnostics.Warning("cotw.versatile-channeler-unavailable", name + ": " + exception.Message);
                }
            }
        }

        private void PlaceMenuChild(TurnUndeadSourceBlueprints source, bool hideDirect)
        {
            BlueprintAbility[] wrappers = (source.SourceFeature.ComponentsArray ?? new BlueprintComponent[0])
                .OfType<AddFacts>().Where(grant => grant.Facts != null)
                .SelectMany(grant => grant.Facts).OfType<BlueprintAbility>()
                .Where(ability =>
                {
                    AbilityVariants variants = ability.GetComponent<AbilityVariants>();
                    return variants != null && variants.Variants != null &&
                        variants.Variants.Contains(source.NativeHarm);
                })
                .Distinct().ToArray();
            if (wrappers.Length == 0)
            {
                _evidence.Add(source.Contract.Key + ":menu=none;direct-visible");
                return;
            }
            if (wrappers.Length != 1)
                throw new InvalidOperationException("Ambiguous positive-harm wrapper for " +
                    source.Contract.Key + ".");
            BlueprintAbility wrapper = wrappers[0];
            AbilityVariants component = wrapper.GetComponent<AbilityVariants>();
            BlueprintAbility child = source.MenuChild;
            if (child.Parent != null && !ReferenceEquals(child.Parent, wrapper))
                throw new InvalidOperationException("The Turn Undead child of " + source.Contract.Key +
                    " already belongs to another wrapper.");
            BlueprintAbility[] before = component.Variants;
            BlueprintAbility[] after = TurnUndeadListPolicy.AppendMissing(before, new[] { child });
            BlueprintAbility priorParent = child.Parent;
            bool priorHidden = source.Direct.Hidden;
            if (after != null) component.Variants = after;
            child.Parent = wrapper;
            source.Direct.Hidden = hideDirect;
            _undo.Add(() =>
            {
                if (after != null) component.Variants = before;
                child.Parent = priorParent;
                source.Direct.Hidden = priorHidden;
            });
            MenuChildren++;
            _evidence.Add(source.Contract.Key + ":menu=" + wrapper.AssetGuid + ":" + wrapper.name +
                ";variants=" + (before == null ? 0 : before.Length) + "->" + component.Variants.Length +
                (hideDirect ? ";direct-hidden" : ";direct-conditional"));
            if (source.ExtraMenuChild != null)
            {
                int checkpoint = _undo.Count;
                int evidenceCheckpoint = _evidence.Count;
                try { PlaceExtraChild(source, wrapper, component); }
                catch (Exception exception)
                {
                    RollbackTo(checkpoint);
                    _evidence.RemoveRange(evidenceCheckpoint, _evidence.Count - evidenceCheckpoint);
                    TurnUndeadDiagnostics.Warning("cotw.extra-menu-unavailable", exception.Message);
                }
            }
        }

        private void PlaceExtraChild(TurnUndeadSourceBlueprints source, BlueprintAbility wrapper, AbilityVariants component)
        {
            BlueprintAbility child = source.ExtraMenuChild;
            if (component.Variants == null || !component.Variants.Contains(source.ExtraHarm))
                throw new InvalidOperationException("Call of the Wild's " + source.ExtraHarm.name + " is not under " +
                    wrapper.name + "; the paladin extra-channel Turn child has no menu (contract drift).");
            if (child.Parent != null && !ReferenceEquals(child.Parent, wrapper))
                throw new InvalidOperationException("The paladin extra-channel Turn child already belongs to another wrapper.");
            BlueprintAbility[] before = component.Variants;
            BlueprintAbility[] after = TurnUndeadListPolicy.AppendMissing(before, new[] { child });
            BlueprintAbility priorParent = child.Parent;
            if (after != null) component.Variants = after;
            child.Parent = wrapper;
            _undo.Add(() =>
            {
                if (after != null) component.Variants = before;
                child.Parent = priorParent;
            });
            MenuChildren++;
            _evidence.Add(source.Contract.Key + "-extra:menu=" + wrapper.AssetGuid + ":" + wrapper.name +
                ";variants=" + before.Length + "->" + component.Variants.Length);
        }

        private void AppendDcBonus(Type engine, string fieldName, TurnUndeadBlueprintSet set)
        {
            FieldInfo field = engine.GetField(fieldName, Statics);
            bool typeMatches = field != null && typeof(BlueprintUnitFact).IsAssignableFrom(field.FieldType);
            BlueprintUnitFact holder = typeMatches ? field.GetValue(null) as BlueprintUnitFact : null;
            BlueprintComponent[] bonuses = holder == null ? new BlueprintComponent[0] :
                (holder.ComponentsArray ?? new BlueprintComponent[0]).Where(component =>
                    component != null && component.GetType().Name == "IncreaseSpecifiedSpellsDC").ToArray();
            switch (TurnUndeadCotwSeamPolicy.Classify(field != null, typeMatches, holder != null, bonuses.Length))
            {
                case TurnUndeadSeamState.Drift:
                    throw new InvalidOperationException("Call of the Wild DC seam " + fieldName + " drifted (" +
                        (field == null ? "field missing" : !typeMatches ? "field type " + field.FieldType.Name :
                            "no IncreaseSpecifiedSpellsDC on " + holder.name) + "): its DC bonus would not apply to Turn Undead.");
                case TurnUndeadSeamState.OptionalAbsent:
                    _evidence.Add(fieldName + "=absent");
                    return;
            }
            int changed = 0;
            foreach (BlueprintComponent component in bonuses) changed += AppendAbilities(component, "spells", set, matchDonor: true);
            _evidence.Add(fieldName + "=" + holder.AssetGuid + ":+" + changed);
        }

        private void AppendResistances(Type engine, TurnUndeadBlueprintSet set)
        {
            FieldInfo field = engine.GetField("channel_resistances", Statics);
            bool typeMatches = field != null && typeof(IEnumerable<BlueprintUnitFact>).IsAssignableFrom(field.FieldType);
            IEnumerable<BlueprintUnitFact> facts = typeMatches ? field.GetValue(null) as IEnumerable<BlueprintUnitFact> : null;
            if (TurnUndeadCotwSeamPolicy.Classify(field != null, typeMatches, facts != null, 1) == TurnUndeadSeamState.Drift)
                throw new InvalidOperationException("Call of the Wild seam channel_resistances drifted (" +
                    (field == null ? "field missing" : "field type " + field.FieldType.Name) +
                    "): CotW channel resistance would not apply to Turn Undead.");
            if (facts == null) { _evidence.Add("channel_resistances=absent"); return; }
            foreach (BlueprintUnitFact fact in facts.Where(value => value != null))
            {
                BlueprintComponent[] lists = (fact.ComponentsArray ?? new BlueprintComponent[0]).Where(component =>
                    component is SavingThrowBonusAgainstSpecificSpells ||
                    component != null && component.GetType().Name == "ContextSavingThrowBonusAgainstSpecificSpells").ToArray();
                if (TurnUndeadCotwSeamPolicy.Classify(true, true, true, lists.Length) == TurnUndeadSeamState.Drift)
                    throw new InvalidOperationException("Call of the Wild channel resistance " + fact.name + " (" +
                        fact.AssetGuid + ") has no ability-specific save-bonus list: its resistance would not apply to Turn Undead.");
                int changed = 0;
                foreach (BlueprintComponent component in lists) changed += AppendAbilities(component, "Spells", set);
                _evidence.Add("resistance=" + fact.AssetGuid + ":+" + changed);
            }
        }

        private int AppendAbilities(object component, string fieldName, TurnUndeadBlueprintSet set, bool matchDonor = false)
        {
            FieldInfo field = component.GetType().GetField(fieldName, Instances);
            if (field == null || field.FieldType != typeof(BlueprintAbility[]))
                throw new InvalidOperationException("Call of the Wild component " + component.GetType().FullName +
                    " lacks its BlueprintAbility[] " + fieldName + " list (contract drift).");
            var before = (BlueprintAbility[])field.GetValue(component);
            IEnumerable<BlueprintAbility> matches = set.AllAbilities;
            if (matchDonor && set.Routes.Length != 0)
                matches = set.Routes.Where(route => before != null && before.Contains(route.Donor))
                    .SelectMany(route => new[] { route.Direct, route.Child }).Where(ability => ability != null);
            BlueprintAbility[] after = TurnUndeadListPolicy.AppendMissing(before, matches.ToArray());
            if (after == null) return 0;
            field.SetValue(component, after);
            _undo.Add(() => field.SetValue(component, before));
            return after.Length - (before == null ? 0 : before.Length);
        }

        internal void Rollback()
        {
            RollbackTo(0);
        }

        private void RollbackTo(int checkpoint)
        {
            for (int index = _undo.Count - 1; index >= checkpoint; index--) _undo[index]();
            _undo.RemoveRange(checkpoint, _undo.Count - checkpoint);
        }

        internal static IEnumerable<UnityModManager.ModEntry> ReadEntries(UnityModManager.ModEntry self)
        {
            Type manager = self == null ? null : self.GetType().DeclaringType;
            FieldInfo field = manager == null ? null : manager.GetField("modEntries", Statics);
            IEnumerable values = field == null ? null : field.GetValue(null) as IEnumerable;
            if (values == null)
                throw new InvalidOperationException("The live UMM modEntries collection was unavailable.");
            return values.Cast<object>().Select(value => value as UnityModManager.ModEntry)
                .Where(value => value != null).ToArray();
        }
    }
}
