using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.LevelUp;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    internal sealed partial class TurnUndeadProbe
    {
        private const string TurnSaveLabel = "kmgturnundeadmid";
        private const int TurnPinSlot = 11;

        private IEnumerable<object> FinalSave()
        {
            Game game = Game.Instance;
            Game.Instance.IsPaused = true;
            if (game.Player.IsInCombat || !game.SaveManager.IsSaveAllowed() ||
                Directory.EnumerateFiles(game.SaveManager.SavePath, "*_" + TurnSaveLabel + ".zks").Any())
            {
                problems.Add("the isolated source save is already in combat, cannot save, or already contains the output label");
                yield break;
            }

            UnitEntityData caster = game.Player.MainCharacter.Value;
            SilenceArea();
            Level(caster, Blueprint<BlueprintCharacterClass>(ClericClass), 4);
            var channel = Blueprint<BlueprintFeature>(ChannelPositive);
            if (!caster.Descriptor.HasFact(channel)) caster.Descriptor.AddFact(channel);
            if (!caster.Descriptor.HasFact(Feat)) caster.Descriptor.AddFact(Feat);
            var pool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            caster.Descriptor.Resources.Restore(pool);

            UnitEntityData mindless = SpawnNative(Skeleton, "persistentSkeleton", Spot(-6, -1));
            UnitEntityData intelligent = SpawnNative(ZombieLord, "persistentLord", Spot(-6, 1));
            // Native all-undead channel includes allies. Use allied targets so the game admits an ordinary save.
            mindless.Descriptor.Faction = caster.Faction;
            intelligent.Descriptor.Faction = caster.Faction;
            mindless.Stats.SaveWill.BaseValue = -100;
            intelligent.Stats.SaveWill.BaseValue = -100;
            yield return null;
            var action = ActionData(caster, "Cleric");
            if (action == null || !action.IsAvailableForCast) { problems.Add("the save fixture has no available Turn action"); yield break; }
            var setup = new JObject { ["saveLabel"] = TurnSaveLabel, ["poolBefore"] = caster.Descriptor.Resources.GetResourceAmount(pool) };
            result["seed"] = setup;
            var slots = caster.UISettings;
            if (!(slots.GetSlot(TurnPinSlot, caster) is MechanicActionBarSlotEmpty))
            {
                problems.Add("the reserved hotbar slot is occupied in this disposable fixture");
                yield break;
            }
            if (mode != "final-save-unpinned")
            {
                slots.SetSlot(new MechanicActionBarSlotAbility { Unit = caster, Ability = action }, TurnPinSlot);
                slots.SetDirty();
            }
            turnSource = action.Blueprint.AssetGuid;
            var command = new UnitUseAbility(action, new TargetWrapper(caster));
            int seq = Seq;
            caster.Commands.Run(command);
            foreach (object step in WaitFor(new ProbeCastResult { Command = command })) yield return step;
            foreach (object step in Settle(2.5, 15f, () => true)) yield return step;
            setup["castResult"] = command.Result.ToString();
            setup["mindlessSaves"] = Saves(mindless, seq);
            setup["intelligentSaves"] = Saves(intelligent, seq);
            setup["snapshot"] = TurnSaveSnapshot(caster, mindless, intelligent);
            if (FleeingOn(mindless) == null || FleeingOn(intelligent) == null)
            {
                problems.Add("both native targets must fail and still have Turn at the save boundary");
                yield break;
            }
            // Entry was idle. Clear only combat acquired by this isolated cast, keeping the native buffs and clock.
            if (game.Player.IsInCombat)
            {
                mindless.CombatState.LeaveCombat();
                intelligent.CombatState.LeaveCombat();
                foreach (UnitEntityData member in game.Player.ControllableCharacters.Where(member => member.CombatState.IsInCombat).ToArray())
                    member.CombatState.LeaveCombat();
                game.Player.UpdateIsInCombat();
            }
            setup["partyInCombat"] = game.Player.IsInCombat;
            setup["saveAllowed"] = game.SaveManager.IsSaveAllowed();
            if ((int)setup["poolBefore"] - (int)setup["snapshot"]["pool"] != 1 || (bool)setup["partyInCombat"] || !(bool)setup["saveAllowed"])
            {
                problems.Add("the save boundary is unavailable or Turn did not spend one use");
                yield break;
            }
            foreach (object step in WriteNamedTurnSave(TurnSaveLabel, setup)) yield return step;
        }

        private IEnumerable<object> WriteNamedTurnSave(string label, JObject evidence)
        {
            Game game = Game.Instance;
            evidence["nativeSaveMode"] = game.CurrentMode.ToString();
            evidence["nativeSaveAllowed"] = game.SaveManager.IsSaveAllowed();
            if (!(bool)evidence["nativeSaveAllowed"] || !game.IsPaused ||
                Directory.EnumerateFiles(game.SaveManager.SavePath, "*_" + label + ".zks").Any())
            {
                problems.Add("the native save boundary refused the disposable save " + label);
                yield break;
            }
            bool callback = false;
            foreach (UnitEntityData unit in silenced.Where(unit => !unit.Destroyed)) unit.IsBrainActive = true;
            var save = game.SaveManager.CreateNewSave(label);
            game.SaveGame(save, () => callback = true);
            float until = Time.realtimeSinceStartup + 90f;
            while ((!callback || game.SaveManager.CommitInProgress || LoadingProcess.Instance.IsLoadingInProcess) &&
                Time.realtimeSinceStartup < until) yield return null;
            evidence["saveFinished"] = callback && !game.SaveManager.CommitInProgress && !LoadingProcess.Instance.IsLoadingInProcess;
            evidence["saveFilePresent"] = Directory.EnumerateFiles(game.SaveManager.SavePath, "*_" + label + ".zks").SingleOrDefault() != null;
            if (!(bool)evidence["saveFinished"] || !(bool)evidence["saveFilePresent"])
                problems.Add("the native save did not complete for " + label);
        }

        internal sealed class ColdLoadObservation : IDisposable
        {
            private readonly Trace trace = new Trace(captureAllSaves: true);
            private IDisposable subscription;
            private readonly DateTime armedAt;
            private DateTime? loadCompletedAt;
            private int? savesAtLoadComplete;

            internal ColdLoadObservation()
            {
                subscription = EventBus.Subscribe(trace);
                armedAt = DateTime.UtcNow;
            }

            internal void MarkLoadComplete()
            {
                loadCompletedAt = DateTime.UtcNow;
                savesAtLoadComplete = trace.Events.Count;
            }

            internal JObject Finish(string mindless, string intelligent, string source, string reason, int dc, double expectedTick)
            {
                var saves = new JArray(trace.Events.Where(save => (string)save["unit"] == mindless || (string)save["unit"] == intelligent));
                var initial = new JArray(saves.Where(save => (string)save["sourceAbility"] == source && (string)save["reason"] != reason));
                var mindlessRecoveries = new JArray(saves.Where(save => (string)save["unit"] == mindless && (string)save["reason"] == reason));
                var intelligentRecoveries = new JArray(saves.Where(save => (string)save["unit"] == intelligent && (string)save["reason"] == reason));
                bool recoveryMatches = intelligentRecoveries.Count == 1 &&
                    (int)intelligentRecoveries[0]["dc"] == dc && (string)intelligentRecoveries[0]["sourceAbility"] == source &&
                    Math.Abs((double)intelligentRecoveries[0]["gameSeconds"] - expectedTick) <= 0.5;
                bool covered = subscription != null && !trace.Overflow && loadCompletedAt.HasValue && armedAt < loadCompletedAt.Value;
                return new JObject
                {
                    ["armedUtc"] = armedAt.ToString("o"), ["loadCompleteUtc"] = loadCompletedAt?.ToString("o"),
                    ["endUtc"] = DateTime.UtcNow.ToString("o"), ["covered"] = covered,
                    ["eventsAtLoadComplete"] = savesAtLoadComplete, ["overflow"] = trace.Overflow,
                    ["mindlessId"] = mindless, ["intelligentId"] = intelligent, ["savesOnTargets"] = saves,
                    ["initialTurnSaves"] = initial, ["mindlessRecoveries"] = mindlessRecoveries, ["intelligentRecoveries"] = intelligentRecoveries,
                    ["expectedTickGameSeconds"] = expectedTick,
                    ["passed"] = covered && saves.Count == 1 && initial.Count == 0 && mindlessRecoveries.Count == 0 && recoveryMatches
                };
            }

            internal bool DisposalFailureControl { get; private set; }

            internal void InjectDisposalFailure()
            {
                subscription = new FailFirstDisposal(subscription);
                DisposalFailureControl = true;
            }

            public void Dispose() => TurnUndeadObserverRules.ReleaseHandle(ref subscription);

            private sealed class FailFirstDisposal : IDisposable
            {
                private readonly IDisposable inner;
                private bool thrown;

                internal FailFirstDisposal(IDisposable inner) { this.inner = inner; }

                public void Dispose()
                {
                    if (!thrown)
                    {
                        thrown = true;
                        throw new InvalidOperationException("controlled cold observer disposal failure");
                    }
                    inner.Dispose();
                }
            }
        }

        private IEnumerable<object> FinalReload()
        {
            Game.Instance.IsPaused = true;
            SilenceArea();
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            var loaded = Game.Instance.State.Units.Where(u => !u.Destroyed && FleeingOn(u) != null).ToArray();
            UnitEntityData mindless = loaded.SingleOrDefault(u => u.Blueprint.AssetGuid == Skeleton);
            UnitEntityData intelligent = loaded.SingleOrDefault(u => u.Blueprint.AssetGuid == ZombieLord);
            if (loaded.Length != 2 || mindless == null || intelligent == null)
            {
                problems.Add("fresh load did not yield exactly the two expected affected targets");
                yield break;
            }
            trace.Tracked.Add(mindless);
            trace.Tracked.Add(intelligent);
            var before = TurnSaveSnapshot(caster, mindless, intelligent);
            result["loaded"] = before;
            var expected = ActionData(caster, "Cleric");
            before["turnAction"] = expected?.Blueprint.AssetGuid;
            if (expected == null || !(bool)before["feat"] || (int)before["grants"] != 1)
                problems.Add("fresh load lost the feat or its unique Turn action");
            else if ((string)before["pin"] != expected.Blueprint.AssetGuid)
                problems.Add("fresh load lost the matching Turn hotbar binding");
            if ((bool)before["mindless"]["fleeing"]["mindless"] == false ||
                (bool)before["intelligent"]["fleeing"]["mindless"] == true)
                problems.Add("the persisted target classifications are wrong");
            // Publish invalid saved input before any timeout or abort can interrupt the recovery wait.
            if (problems.Count != 0) yield break;

            turnSource = (string)before["intelligent"]["fleeing"]["sourceAbility"];
            int dc = (int)before["intelligent"]["fleeing"]["dc"];
            double expectedTick = ((TimeSpan)Member(FleeingOn(intelligent), "NextTickTime")).TotalSeconds;
            double started = Now;
            int seq = Seq;
            foreach (object step in Settle(7, 25f, () => Saves(intelligent, seq).Count > 0)) yield return step;
            var observed = Saves(intelligent, seq);
            result["reloadRecovery"] = new JObject
            {
                ["elapsed"] = Math.Round(Now - started, 2), ["intelligent"] = observed, ["mindless"] = Saves(mindless, seq),
                ["after"] = TurnSaveSnapshot(caster, mindless, intelligent)
            };
            JObject interval = coldLoad?.Finish(mindless.UniqueId, intelligent.UniqueId, turnSource, "fact:" + Fleeing.AssetGuid, dc, expectedTick);
            result["coldLoadObservation"] = interval;
            if (coldLoad?.DisposalFailureControl == true) problems.Add("controlled reload probe failure");
            if (interval == null || !(bool)interval["passed"])
                problems.Add("the load-start observer did not confirm zero new initial saves and the first scheduled intelligent recovery");
            if (observed.Count == 0 || observed.Any(s => (int)s["dc"] != dc || (string)s["reason"] != "fact:" + Fleeing.AssetGuid) ||
                Saves(mindless, seq).Count != 0)
                problems.Add("fresh load did not retain the owned intelligent-only recovery save context");
            if ((int)before["pool"] != caster.Descriptor.Resources.GetResourceAmount(Blueprint<BlueprintAbilityResource>(ChannelResource)))
                problems.Add("recovery after load changed the channel pool");
        }

        private JObject TurnSaveSnapshot(UnitEntityData caster, UnitEntityData mindless, UnitEntityData intelligent)
        {
            Buff mindlessEffect = FleeingOn(mindless);
            Buff intelligentEffect = FleeingOn(intelligent);
            return new JObject
            {
                ["feat"] = caster.Descriptor.HasFact(Feat),
                ["grants"] = caster.Descriptor.Abilities.RawFacts.Count(a => a.Blueprint == Direct("Cleric")),
                ["pool"] = caster.Descriptor.Resources.GetResourceAmount(Blueprint<BlueprintAbilityResource>(ChannelResource)),
                ["pin"] = (caster.UISettings.GetSlot(TurnPinSlot, caster) as MechanicActionBarSlotAbility)?.Ability?.Blueprint?.AssetGuid,
                ["pinSlot"] = TurnPinSlot, ["gameSeconds"] = Math.Round(Now, 2), ["casterId"] = caster.UniqueId,
                ["mindless"] = Unit(mindless, caster), ["intelligent"] = Unit(intelligent, caster),
                ["mindlessCaster"] = mindlessEffect?.Context?.MaybeCaster?.UniqueId,
                ["intelligentCaster"] = intelligentEffect?.Context?.MaybeCaster?.UniqueId
            };
        }

        private IEnumerable<object> FinalModuleOffer(bool offered)
        {
            Game.Instance.IsPaused = true;
            UnitEntityData caster = Game.Instance.Player.MainCharacter.Value;
            var selection = Blueprint<Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection>(BasicFeatSelection);
            var channel = Blueprint<BlueprintFeature>(ChannelPositive);
            var pool = Blueprint<BlueprintAbilityResource>(ChannelResource);
            var before = ActionData(caster, "Cleric");
            var savedAction = caster.UISettings.GetSlot(TurnPinSlot, caster) as MechanicActionBarSlotAbility;
            var row = new JObject
            {
                ["featPublished"] = result["featPublished"], ["offerCount"] = selection.AllFeatures.Count(feature => feature == Feat),
                ["hasFeat"] = caster.Descriptor.HasFact(Feat), ["hasSource"] = caster.Descriptor.HasFact(channel),
                ["pool"] = caster.Descriptor.Resources.GetResourceAmount(pool),
                ["grantedAction"] = before?.Blueprint?.AssetGuid, ["usable"] = before != null && before.IsAvailableForCast,
                ["pinnedAction"] = savedAction?.Ability?.Blueprint?.AssetGuid
            };
            result["moduleOffer"] = row;
            if ((int)row["offerCount"] != (offered ? 1 : 0) || (bool)row["featPublished"] != offered ||
                !(bool)row["hasFeat"] || !(bool)row["hasSource"] || before == null ||
                savedAction?.Ability?.Blueprint != before.Blueprint || !(bool)row["usable"])
                problems.Add("fresh module state did not preserve the saved owner and its exact source action");
            if (!offered || before == null) yield break;

            // Run only on the restarted, session-owned save. Do not write these changes back.
            caster.Descriptor.RemoveFact(channel);
            yield return null;
            var after = ActionData(caster, "Cleric");
            row["sourceAfterLoss"] = caster.Descriptor.HasFact(channel);
            row["grantedAfterLoss"] = after != null;
            row["previousActionUsableAfterLoss"] = before.IsAvailableForCast;
            row["currentActionUsableAfterLoss"] = after != null && after.IsAvailableForCast;
            if ((bool)row["sourceAfterLoss"] || (bool)row["previousActionUsableAfterLoss"] || (bool)row["currentActionUsableAfterLoss"])
                problems.Add("losing the source left a usable Turn action, including its already pinned data");
        }

        private IEnumerable<object> FinalRespec()
        {
            Game game = Game.Instance;
            var screen = game.UI.CharacterBuildController;
            var main = game.Player.MainCharacter.Value;
            if (game.Player.IsInCombat || screen == null || screen.IsShow || screen.LevelUpController != null ||
                main.Descriptor.Progression.Race == null)
            {
                problems.Add("the native respec fixture requires an idle main character and build screen");
                yield break;
            }

            game.IsPaused = true;
            var cleric = Blueprint<BlueprintCharacterClass>(ClericClass);
            var fighter = Blueprint<BlueprintCharacterClass>(FighterClass);
            var channel = Blueprint<BlueprintFeature>(ChannelPositive);
            FinalLevel(main, cleric, 2, channel: true);
            if (main.Descriptor.Progression.CharacterLevel % 2 != 0) Level(main, cleric, 1);
            JObject acquisition = FinalLevel(main, cleric, 1, learn: true);
            int previousLevel = main.Descriptor.Progression.CharacterLevel;
            typeof(UnitProgressionData).GetProperty("Experience").SetValue(main.Descriptor.Progression,
                game.BlueprintRoot.Progression.XPTable.GetBonus(previousLevel), null);
            var previousAction = ActionData(main, "Cleric");
            if (previousAction == null || !previousAction.IsAvailableForCast)
            {
                problems.Add("the pre-respec character did not have a usable channel action");
                yield break;
            }
            if (!(main.UISettings.GetSlot(TurnPinSlot, main) is MechanicActionBarSlotEmpty))
            {
                problems.Add("the disposable respec pin slot is already occupied");
                yield break;
            }
            main.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = main, Ability = previousAction }, TurnPinSlot);
            var product = ProductProbes.Entry().Assembly;
            var runner = product.GetType("KingmakerGunslinger.RuntimeTesting.RuntimeTestRunner", true);
            var handlerType = runner.GetNestedType("FcbRespecHandler", Any);
            var handler = Activator.CreateInstance(handlerType, true);
            var levelFixture = product.GetType("KingmakerGunslinger.RuntimeTesting.FavoredClassLevelUpHarness", true);
            var configure = levelFixture.GetMethod("Configure", Any, null,
                new[] { typeof(LevelUpController), typeof(UnitDescriptor), typeof(BlueprintRace), typeof(BlueprintCharacterClass),
                    typeof(string), typeof(BlueprintArchetype) }, null);
            var preparation = new JObject();
            Func<LevelUpController, JObject, bool> drive = (controller, row) =>
            {
                preparation["mode"] = controller.State.Mode.ToString();
                if (controller.State.Mode != LevelUpState.CharBuildMode.Respec || controller.Unit.Unit == main ||
                    controller.Unit.Unit.UniqueId != main.UniqueId)
                    return false;
                configure.Invoke(null, new object[] { controller, controller.Unit, main.Descriptor.Progression.Race,
                    fighter, main.CharacterName, null });
                levelFixture.GetMethod("ChooseFavoredClass", Any).Invoke(null, new object[] { controller, fighter, preparation });
                preparation["toughness"] = SelectProgressionGrant(controller,
                    Blueprint<BlueprintFeature>("d09b20029e9abfe4480b356c92095623"));
                preparation["choices"] = (JObject)levelFixture.GetMethod("FillOthers", Any).Invoke(null,
                    new object[] { controller, new string[0] });
                preparation["complete"] = controller.State.IsComplete();
                preparation["previewTurnAvailable"] = new AbilityData(Direct("Cleric"), controller.Preview).IsAvailableForCast;
                return (bool)preparation["complete"] && !(bool)preparation["previewTurnAvailable"];
            };
            handlerType.GetField("Drive", Any).SetValue(handler, drive);
            int callbacks = 0;
            // Use the existing respec fixture's native backend driver. Only the fixture presenter is
            // detached so its widgets do not reenter the native controller during scripted choices.
            EventBus.Unsubscribe(screen);
            try
            {
                EventBus.Subscribe(handler);
                game.Player.RespecCompanion(main, () => callbacks++);
            }
            finally
            {
                EventBus.Unsubscribe(handler);
                EventBus.Subscribe(screen);
            }
            for (int frame = 0; frame < 60 && callbacks == 0 && (bool)Member(handler, "Committed"); frame++)
                yield return null;
            var current = game.Player.MainCharacter.Value;
            var actualPin = current.UISettings.GetSlot(TurnPinSlot, current) as MechanicActionBarSlotAbility;
            var record = new JObject { ["acquisition"] = acquisition, ["levelBefore"] = previousLevel,
                ["pinnedBefore"] = previousAction.Blueprint.AssetGuid, ["preparation"] = preparation,
                ["nativeDrive"] = (JObject)Member(handler, "Evidence"), ["invoked"] = (bool)Member(handler, "Invoked"),
                ["committed"] = (bool)Member(handler, "Committed"), ["callbacks"] = callbacks,
                ["sameCharacter"] = current.UniqueId == main.UniqueId,
                ["newClassLevel"] = current.Descriptor.Progression.GetClassLevel(fighter),
                ["declinedOldSource"] = !current.Descriptor.HasFact(channel),
                ["staleTurnAvailable"] = new AbilityData(Direct("Cleric"), current.Descriptor).IsAvailableForCast,
                ["pinnedAfter"] = actualPin?.Ability?.Blueprint?.AssetGuid,
                ["savedPinStillUsable"] = actualPin?.Ability?.Blueprint == previousAction.Blueprint && actualPin.Ability.IsAvailableForCast };
            result["respec"] = record;
            if (Member(handler, "Failure") is Exception error)
                problems.Add("The native respec driver failed: " + error);
            if (!(bool)record["invoked"] || !(bool)record["committed"] || callbacks != 1 ||
                !(bool)record["sameCharacter"] || (int)record["newClassLevel"] == 0 ||
                !(bool)record["declinedOldSource"] || (bool)record["staleTurnAvailable"] || (bool)record["savedPinStillUsable"])
                problems.Add("Native respec completion left the old source or a usable Turn action.");
            if (pausedBefore.HasValue)
            {
                game.IsPaused = pausedBefore.Value;
                yield return null;
            }
        }
    }
}
