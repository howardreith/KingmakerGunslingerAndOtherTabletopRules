using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Globalmap;
using Kingmaker.Globalmap.State;
using Kingmaker.Kingdom;
using Kingmaker.UI.GlobalMap;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using KingmakerGunslinger.Blueprints;
using KingmakerGunslinger.Bootstrap;
using KingmakerGunslinger.Spells.Teleportation;

namespace KingmakerGunslinger.RuntimeTesting
{
    internal sealed partial class RuntimeTestRunner
    {
        private const string DivineRecallClericClassId = "67819271767a9dd4fbfd4ae700befea0";
        private const string DivineRecallDruidClassId = "610d836f3a3a9ed42a4349b62f002e96";

        // The two divine lists carry Word of Recall at different levels: Cleric 6
        // and Druid 8. Each class gets a new prepared book, apart from the books of the
        // earlier steps. It must know the spell from its class list; this step never
        // teaches it.
        private void RunTeleportationDivineRecalls(GlobalMapLocation origin, GlobalMapLocation oleg, GlobalMapLocation capital,
            List<TeleportResourceFixtureOwner> fixtures, RegionState capitalRegion, MethodInfo setClaimed,
            List<RuntimeTestAssertion> assertions, List<object> captures, string path)
        {
            if (_request.Scenario != RuntimeTestScenarioCatalog.DisposableTeleportationCasting || !_request.ExitAfterCompletion ||
                _workingSaveSmoke.WriteObserved || !WorldMapPointSpellActionPatches.Installed)
                throw new InvalidOperationException("Actual divine Recall casting requires the guarded disposable casting scenario.");
            var recall = BlueprintBootstrap.Teleportation.WordOfRecall;
            var panel = TeleportationFixturePanel();
            var rules = GlobalMapRules.Instance;
            var map = GlobalMapRules.State;
            foreach (var divine in new[] {
                new { Name = "cleric", ClassId = DivineRecallClericClassId, Level = 6 },
                new { Name = "druid", ClassId = DivineRecallDruidClassId, Level = 8 }
            })
            {
                var blueprint = BlueprintLibraryLookup.RequireExact<BlueprintCharacterClass>(BlueprintBootstrap.Library,
                    divine.ClassId, "native " + divine.Name + " divine Recall fixture").Spellbook;
                Spellbook book = fixtures[1].AddBook(blueprint);
                bool knownFromClassList = book.GetKnownSpells(divine.Level).Any(value => ReferenceEquals(value.Blueprint, recall));
                if (!knownFromClassList || !book.Memorize(new AbilityData(recall, book), null))
                    throw new InvalidOperationException("The " + divine.Name + " book does not offer Recall at level " + divine.Level +
                        ": known=" + knownFromClassList + ".");
                book.Rest();
                string casterId = book.Owner.Unit.UniqueId;
                var books = fixtures.SelectMany(value => value.Books).ToArray();
                Func<int> ready = () => book.GetMemorizedSpellSlots(divine.Level).Count(value => value.Available &&
                    value.Spell != null && ReferenceEquals(value.Spell.Blueprint, recall));
                Func<string> others = () => string.Join("|", books.Where(value => !ReferenceEquals(value, book))
                    .Select(TeleportResourceFingerprint));
                int[] knownLevels = Enumerable.Range(0, 10).Where(level => (book.GetKnownSpells(level) ??
                    Enumerable.Empty<AbilityData>()).Any(value => ReferenceEquals(value.Blueprint, recall))).ToArray();
                assertions.Add(Assertion("teleportation-divine-recall-" + divine.Name + "-level",
                    "the class list alone teaches Word of Recall at spell level " + divine.Level + " and the book prepares it there",
                    "knownLevels=" + string.Join(",", knownLevels) + ";listLevel=" + blueprint.SpellList.GetLevel(recall) + ";prepared=" + ready(),
                    knownFromClassList && knownLevels.SequenceEqual(new[] { divine.Level }) &&
                    blueprint.SpellList.GetLevel(recall) == divine.Level && ready() >= 1, path));
                Action restoreOrigin = () => {
                    panel.Hide(); rules.SetCurrentPosition(new MapPosition(origin.Blueprint)); rules.UpdatePawnPosition();
                    foreach (var value in books) value.Rest();
                };
                Func<TeleportDestinationRows, int> row = rows => rows == null ? -1 : Array.FindIndex(rows.Actions.ToArray(), value =>
                    value.Source.Spell == TeleportSpellKind.WordOfRecall && value.Source.Kind == TeleportCastSourceKind.Prepared &&
                    value.Source.CasterId == casterId && value.Source.BookId == blueprint.AssetGuid);

                // Refusal: the return point changes after the row was offered. The
                // press must spend nothing and leave the party where it is.
                setClaimed.Invoke(capitalRegion, new object[] { false });
                restoreOrigin();
                SelectTeleportationCastingPoint(panel, capital);
                int wrongPoint = row(panel.GetComponentInChildren<TeleportDestinationRows>(true));
                SelectTeleportationCastingPoint(panel, oleg);
                var offered = panel.GetComponentInChildren<TeleportDestinationRows>(true);
                int index = row(offered);
                if (index < 0) throw new InvalidOperationException("No " + divine.Name + " Recall row at the pre-capital return point.");
                int spellLevel = offered.Actions[index].Source.SpellLevel;
                string before = TeleportResourceFingerprint(book), otherBefore = others();
                int readyBefore = ready();
                setClaimed.Invoke(capitalRegion, new object[] { true });
                TeleportContextConfirmationPresenter.ResetDirectCastDiagnostics();
                offered.Buttons[index].onClick.Invoke();
                bool noCast = TeleportContextConfirmationPresenter.LastDirectCast == null && !TeleportContextConfirmationPresenter.Pending;
                captures.Add(new { step = "divine-recall-" + divine.Name + "-refusal", wrongPointRow = wrongPoint, spellLevel, noCast,
                    readyBefore, readyAfter = ready(), party = map.PartyLocation == null ? null : map.PartyLocation.AssetGuid });
                assertions.Add(Assertion("teleportation-divine-recall-" + divine.Name + "-refusal",
                    "no Recall row away from the return point; a return point that changed after the offer casts nothing and spends nothing",
                    "wrongPointRow=" + wrongPoint + ";noCast=" + noCast + ";ready=" + readyBefore + "->" + ready(),
                    wrongPoint < 0 && noCast && readyBefore >= 1 && ready() == readyBefore &&
                    before == TeleportResourceFingerprint(book) && otherBefore == others() &&
                    map.PartyLocation == origin.Blueprint, path));

                foreach (bool established in new[] { false, true })
                {
                    var point = established ? capital : oleg;
                    string name = divine.Name + (established ? "-capital" : "-precapital");
                    setClaimed.Invoke(capitalRegion, new object[] { established });
                    restoreOrigin();
                    SelectTeleportationCastingPoint(panel, point);
                    var rows = panel.GetComponentInChildren<TeleportDestinationRows>(true);
                    index = row(rows);
                    if (index < 0) throw new InvalidOperationException("No " + name + " Recall row at its return point.");
                    spellLevel = rows.Actions[index].Source.SpellLevel;
                    otherBefore = others(); readyBefore = ready();
                    TeleportContextConfirmationPresenter.ResetDirectCastDiagnostics();
                    var pressed = rows.Buttons[index].onClick;
                    pressed.Invoke();
                    pressed.Invoke(); // A second press in the same frame must not spend again.
                    var outcome = TeleportContextConfirmationPresenter.LastDirectCast;
                    if (outcome == null) throw new InvalidOperationException("The " + name + " Recall row did not cast.");
                    var result = outcome.Transaction.Result;
                    captures.Add(new { step = "divine-recall-" + name, spellLevel, transaction = outcome.Transaction.State.ToString(),
                        diagnostic = outcome.Transaction.Diagnostic, result = outcome.Execution.LastEvidence,
                        resource = outcome.Execution.Resource == null ? null : outcome.Execution.Resource.Evidence(),
                        readyBefore, readyAfter = ready() });
                    assertions.Add(Assertion("teleportation-divine-recall-" + name,
                        "the prepared level " + divine.Level + " spell takes the party to its return point and spends exactly one of its own slots",
                        "transaction=" + outcome.Transaction.State + ";level=" + spellLevel + ";ready=" + readyBefore + "->" + ready() +
                            ";point=" + (result == null ? "none" : result.DestinationId),
                        outcome.Transaction.State == TeleportTransactionState.Completed && result != null &&
                        result.Status == TeleportExecutionStatus.Arrived && result.DestinationId == point.Blueprint.AssetGuid &&
                        map.PartyLocation == point.Blueprint && spellLevel == divine.Level &&
                        outcome.Execution.Resource.ObserveExpenditure() == TeleportExpenditure.ExactlyOne &&
                        ready() == readyBefore - 1 && otherBefore == others(), path));
                }
                setClaimed.Invoke(capitalRegion, new object[] { false });
                restoreOrigin();
            }
        }
    }
}
