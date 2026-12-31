using KingmakerGunslinger.Grit;
using KingmakerGunslinger.Rules;

namespace KingmakerGunslinger.DomainTests
{
    internal static partial class Program
    {
        private static void UpCloseAndDeadlyPlayerText()
        {
            string action = UpCloseAndDeadlyPresentation.Description;
            Assertions.True(action.Contains("single-target shot this turn") && action.Contains("one-handed firearm") &&
                action.Contains("When the shot resolves, spend 1 grit") && action.Contains("1d6 extra precision damage") &&
                action.Contains("half this amount") && action.Contains("never multiplies") &&
                action.Contains("cost cannot be reduced"), "The deed charges on resolution, including grazes.");
            Assertions.True(UpCloseAndDeadlyPresentation.ArmedDescription.Contains("this turn") &&
                UpCloseAndDeadlyPresentation.ArmedDescription.Contains("when it resolves"),
                "The armed tooltip names the current-turn window and delivery on resolution.");
            foreach (int[] row in new[] { new[] { 4, 1 }, new[] { 5, 2 }, new[] { 9, 2 }, new[] { 10, 3 }, new[] { 14, 3 },
                new[] { 15, 4 }, new[] { 19, 4 }, new[] { 20, 5 } })
                Assertions.Equal(row[1], UpCloseAndDeadlyPolicy.DiceAtLevel(row[0]), "Dice at Gunslinger level " + row[0] + ".");
        }

        private static void UpCloseAndDeadlyCombatLogLines()
        {
            string hit = UpCloseAndDeadlyPresentation.DeliveryLine("Valerie", "Kobold Soldier", "Pistol", true, 2, 7, 7, 7, 2, 1);
            Assertions.Equal("Up Close and Deadly: Valerie's Pistol hit Kobold Soldier for +2d6 = 7 precision (grit 2 to 1).", hit,
                "A hit names the deed, actor, firearm, target, precision amount and grit spent.");
            string graze = UpCloseAndDeadlyPresentation.DeliveryLine("Valerie", "Kobold Sentry", "Pistol", false, 1, 5, 2, 2, 1, 0);
            Assertions.Equal("Up Close and Deadly: Valerie's Pistol missed Kobold Sentry: graze 1d6 = 5, half = 2 (grit 1 to 0).",
                graze, "A graze shows the rolled extra damage and its half rounded down (odd roll).");
            string reduced = UpCloseAndDeadlyPresentation.DeliveryLine("V", "T", "Pistol", true, 1, 6, 6, 1, 3, 2);
            Assertions.True(reduced.Contains("(1 after reduction)"), "Damage reduction shows the applied amount.");
            string long1 = UpCloseAndDeadlyPresentation.DeliveryLine(new string('A', 50), new string('B', 50), new string('C', 40),
                false, 5, 30, 15, 15, 10, 9);
            Assertions.True(long1.Length <= 160 && !long1.Contains(new string('C', 40)), "Long names drop the firearm name first.");
            Assertions.Equal("Valerie regains 1 grit: killing blow on Kobold Soldier (grit 1 to 2 of 3).",
                UpCloseAndDeadlyPresentation.AwardLine("Valerie", "Kobold Soldier", true, 1, 2, 3), "The killing-blow award line.");
            foreach (string line in new[] { hit, graze, reduced })
            {
                KingmakerGunslinger.Diagnostics.PlayerCombatLogMessagePolicy.RequireValid(line);
                Assertions.True(line.IndexOf('→') < 0, "The log font has no arrow glyph: " + line);
            }
        }

        private static void DualReloadTargetHonorsChoiceAndAutomaticNeed()
        {
            var P = KingmakerGunslinger.Reloading.DualReloadHand.Primary;
            var S = KingmakerGunslinger.Reloading.DualReloadHand.Secondary;
            var choose = (System.Func<bool, bool, bool, bool, KingmakerGunslinger.Reloading.DualReloadHand>)
                KingmakerGunslinger.Reloading.DualReloadTargetPolicy.Choose;
            Assertions.Equal(S, choose(true, true, false, false), "An explicit order with the toggle on keeps the off-hand pistol.");
            Assertions.Equal(P, choose(false, true, true, false), "Toggle off: the main-hand pistol first.");
            Assertions.Equal(S, choose(false, false, true, false), "Toggle off: the off-hand pistol when only it needs a reload.");
            Assertions.Equal(P, choose(true, true, false, true),
                "A generated reload with the toggle on loads the empty main-hand pistol, not the loaded off-hand one.");
            Assertions.Equal(S, choose(true, true, true, true), "A generated reload keeps the toggle's choice when it needs one.");
            Assertions.Equal(S, choose(false, false, true, true), "A generated reload loads the off-hand pistol when only it needs one.");
            Assertions.Equal(S, choose(true, false, false, true), "Nothing to load: the choice stands (its reason explains why).");
        }

        private static void ReloadIsPayableOnlyWithTheActionsLeft()
        {
            var free = KingmakerGunslinger.Reloading.EffectiveReloadAction.Free;
            var move = KingmakerGunslinger.Reloading.EffectiveReloadAction.Move;
            var standard = KingmakerGunslinger.Reloading.EffectiveReloadAction.Standard;
            var full = KingmakerGunslinger.Reloading.EffectiveReloadAction.FullRound;
            // The actions left: free, move, standard, surprise round.
            var pays = (System.Func<KingmakerGunslinger.Reloading.EffectiveReloadAction, bool, bool, bool, bool, bool>)
                KingmakerGunslinger.Reloading.ReloadTurnBudgetPolicy.Pays;
            Assertions.True(pays(standard, true, true, true, false) && pays(full, true, true, true, false), "A fresh turn pays for any reload.");
            Assertions.False(pays(standard, true, true, false, false), "A spent standard action is not replaced by the move action.");
            Assertions.True(pays(move, true, false, true, false), "The standard action may pay for a move action.");
            Assertions.False(pays(move, true, false, false, false), "Nothing left for a move action.");
            Assertions.True(pays(free, true, false, false, false), "A free reload needs neither.");
            Assertions.False(pays(full, true, false, true, false) || pays(full, true, true, false, false), "A full round needs both actions.");
            Assertions.False(pays(full, true, true, true, true), "A surprise round has no room for a full round.");
            Assertions.False(pays(KingmakerGunslinger.Reloading.EffectiveReloadAction.Unknown, true, true, true, false), "No price, no payment.");
        }

        private static void OneHandedFirearmOffHandOffset()
        {
            string runtime = ThirdPlaytestSource("src/KingmakerGunslinger/Assets/FirearmAssetRuntime.cs");
            string profile = ThirdPlaytestSource("src/KingmakerGunslinger/Assets/FirearmPresentationProfile.cs");
            Assertions.True(profile.Contains("OneHandedOffHandEuler = new Vector3(0f, 0f, 180f)"),
                "One-handed firearms hold the measured half-turn off-hand rotation.");
            Assertions.True(runtime.Contains("if (failure == null && !requiresTwoHandRig)") &&
                runtime.Contains("offsets.m_MainHand = new EquipmentOffsets.Offsets { Position = Vector3.zero, Rotation = Vector3.zero }") &&
                runtime.Contains("Rotation = FirearmPresentationProfile.OneHandedOffHandEuler") &&
                runtime.Contains("offsets.m_SlotOffsets = new EquipmentOffsets.Offsets[0]") &&
                runtime.Contains("offsets.raceOffset = new List<EquipmentOffsets.RaceOffset>()"),
                "One-handed firearm prefabs carry native per-hand offsets with null-safe slot and race tables.");
            string delivery = ThirdPlaytestSource("src/KingmakerGunslinger/Archetypes/UpCloseAndDeadlyDelivery.cs");
            Assertions.True(!delivery.Contains("DisablePrecisionDamage = true") && delivery.Contains("packet.Precision = true"),
                "The deed's own precision packet must not disable precision damage (that drops the packet).");
        }

        private static void KillingBlowSpansTheShot()
        {
            Assertions.True(GritRecoveryPolicy.ShotCrossedToZero(5, 0), "Positive to exactly 0 is a killing blow.");
            Assertions.True(GritRecoveryPolicy.ShotCrossedToZero(3, -4),
                "The deed packet or the weapon damage crossing counts the same (one judgement after both).");
            Assertions.False(GritRecoveryPolicy.ShotCrossedToZero(0, -3), "A creature already at 0 or below awards nothing.");
            Assertions.False(GritRecoveryPolicy.ShotCrossedToZero(-2, -6), "A later packet on a downed creature awards nothing.");
            Assertions.False(GritRecoveryPolicy.ShotCrossedToZero(8, 1), "A survivor awards nothing.");
        }

        private sealed class LogLineSink : KingmakerGunslinger.Diagnostics.IPlayerCombatLogSink
        {
            internal readonly System.Collections.Generic.List<string> Lines = new System.Collections.Generic.List<string>();
            public void Add(string message) { Lines.Add(message); }
        }

        private static void RefusalLogsAreIndependentByRoute()
        {
            const string attack = "attack-construction", controller = "controller-attack";
            var log = new KingmakerGunslinger.Firing.FirearmRefusalLog();
            long repeats;
            Assertions.True(log.TryLog(attack, 10d, out repeats) && repeats == 0, "First attack refusal.");
            Assertions.False(log.TryLog(attack, 10.5d, out repeats), "Count the repeated attack.");
            Assertions.True(log.TryLog(controller, 11d, out repeats) && repeats == 0,
                "The controller must not inherit the attack route's repeat.");
            Assertions.False(log.TryLog(attack, 11.5d, out repeats), "Switching back must not bypass the interval.");
            Assertions.False(log.TryLog(controller, 12d, out repeats), "Count the controller repeat separately.");
            var other = new KingmakerGunslinger.Firing.FirearmRefusalLog();
            Assertions.True(other.TryLog(attack, 12d, out repeats) && repeats == 0, "Another character logs independently.");
            Assertions.True(log.TryLog(attack, 13d, out repeats) && repeats == 2,
                "At three seconds only the two suppressed attack refusals are reported.");
            Assertions.True(log.TryLog(controller, 14d, out repeats) && repeats == 1,
                "The controller still has its own pending repeat.");
            Assertions.True(log.TryLog(attack, 16d, out repeats) && repeats == 0, "Reported repeats are cleared.");
            Assertions.True(log.TryLog(attack, 1d, out repeats) && repeats == 0, "A backwards clock permits a fresh line.");
        }

        private static void WithheldShotsKeepTheirPositions()
        {
            // Every order of up to six attacks, against the plain list of all answers.
            for (int length = 0; length <= 6; length++)
                for (int pattern = 0; pattern < 1 << length; pattern++)
                {
                    System.Collections.Generic.List<bool> noted = null;
                    var plain = new System.Collections.Generic.List<bool>();
                    for (int index = 0; index < length; index++)
                    {
                        bool withhold = (pattern & 1 << index) != 0;
                        plain.Add(withhold);
                        KingmakerGunslinger.Firing.FirearmUsePolicy.NoteAttack(ref noted, index, withhold);
                    }
                    Assertions.Equal(pattern == 0, noted == null, "A list exists exactly when a shot is withheld.");
                    if (noted != null) Assertions.Equal(
                        string.Join(",", KingmakerGunslinger.Firing.FirearmUsePolicy.KeptUnwithheld(plain)),
                        string.Join(",", KingmakerGunslinger.Firing.FirearmUsePolicy.KeptUnwithheld(noted)), "The same attacks are kept.");
                }
        }

        private static void FirearmShotIsRestrictedPerShot()
        {
            var policy = typeof(KingmakerGunslinger.Firing.FirearmUsePolicy);
            Assertions.Equal(KingmakerGunslinger.Firing.FirearmOrderUse.WithholdShots,
                KingmakerGunslinger.Firing.FirearmUsePolicy.EvaluateOrder(true, false, true),
                "A longsword beside a pistol: the order is built and only the shot is withheld.");
            Assertions.Equal(KingmakerGunslinger.Firing.FirearmOrderUse.RefuseOrder,
                KingmakerGunslinger.Firing.FirearmUsePolicy.EvaluateOrder(true, false, false),
                "Nothing but a firearm to attack with: the order is refused whole.");
            Assertions.Equal(KingmakerGunslinger.Firing.FirearmOrderUse.Allow,
                KingmakerGunslinger.Firing.FirearmUsePolicy.EvaluateOrder(true, true, false), "Class grit fires.");
            Assertions.Equal(KingmakerGunslinger.Firing.FirearmOrderUse.Allow,
                KingmakerGunslinger.Firing.FirearmUsePolicy.EvaluateOrder(false, false, true), "No firearm held: not this rule.");
            Assertions.Equal(KingmakerGunslinger.Firing.EmptyFirearmCommandDisposition.Allow,
                KingmakerGunslinger.Firing.EmptyFirearmAttackPolicy.EvaluateUse(true, false, true),
                "Attack construction continues for a sword-and-pistol order.");
            // Main-hand sword at +6/+1 with an off-hand pistol shot between them.
            var kept = KingmakerGunslinger.Firing.FirearmUsePolicy.KeptAttacks(new[] { false, true, false }, false);
            Assertions.True(kept.Count == 2 && kept[0] == 0 && kept[1] == 2, "Each shot is withheld; the sword attacks keep their order.");
            Assertions.Equal(3, KingmakerGunslinger.Firing.FirearmUsePolicy.KeptAttacks(new[] { false, true, false }, true).Count,
                "A character who may fire keeps every attack.");
            Assertions.Equal(0, KingmakerGunslinger.Firing.FirearmUsePolicy.KeptAttacks(new[] { true, true }, false).Count,
                "Nothing but shots leaves nothing (that order is refused at construction).");
            Assertions.True(KingmakerGunslinger.Firing.FirearmUsePolicy.WithholdsTwoWeaponPenalty(true, true, false),
                "The withheld off-hand shot was the only off-hand attack: the sword does not pay the two-weapon penalty.");
            Assertions.True(KingmakerGunslinger.Firing.FirearmUsePolicy.WithholdsTwoWeaponPenalty(true, false, true),
                "The main-hand shots were withheld and only the off-hand sword attacks: one hand, no two-weapon penalty.");
            Assertions.False(KingmakerGunslinger.Firing.FirearmUsePolicy.WithholdsTwoWeaponPenalty(true, true, true),
                "Attacks from both hands remain (a natural-limb shot withheld): the penalty stands.");
            Assertions.False(KingmakerGunslinger.Firing.FirearmUsePolicy.WithholdsTwoWeaponPenalty(false, true, false), "Nothing withheld.");
            var banner = (System.Func<bool, bool, double, double?, bool>)KingmakerGunslinger.Firing.FirearmUsePolicy.ShowsRefusal;
            Assertions.False(banner(false, true, 10, null), "a round refusal is silent even without a throttle");
            Assertions.False(banner(true, false, 10, null), "preview is silent");
            Assertions.True(banner(false, false, 10, null), "unrelated warning remains visible");
            Assertions.False(banner(false, false, 10.1, 10), "unrelated warning remains throttled");
            string patch = ThirdPlaytestSource("src/KingmakerGunslinger/Firing/EmptyFirearmAttackCommandPatch.cs");
            string eligibility = ThirdPlaytestSource("src/KingmakerGunslinger/Firing/FirearmUseEligibility.cs");
            Assertions.True(patch.Contains("FirearmUseEligibility.RefusesOrder(executor, out useReason, out bool roundLimit)") &&
                !patch.Contains("EvaluateUse(deniedUse, !deniedUse)") &&
                eligibility.Contains("FirearmUsePolicy.EvaluateOrder(true, false, OtherAttackSlot(unit) != null) == FirearmOrderUse.RefuseOrder"),
                "Attack construction asks whether the order has an attack that is not a shot before refusing it.");
            string withholding = ThirdPlaytestSource("src/KingmakerGunslinger/Firing/FirearmShotWithholding.cs");
            Assertions.True(withholding.Contains("\"CreateFullAttack\"") && withholding.Contains("\"CreateSingleAttack\"") &&
                withholding.Contains("FirearmUsePolicy.KeptUnwithheld(withheld)") && withholding.Contains("Withhold(__instance, actor, attack.Hand.MaybeWeapon, out itemReason, out limited)") &&
                withholding.Contains("FirearmUseEligibility.WithholdsShotsFrom(actor, item, out reason, out roundLimit)") &&
                withholding.Contains("EmptyFirearmAttackCommandPatch.Alternative(command)"),
                "Shots are withheld where the native command builds its attack list.");
            Assertions.True(policy != null, "policy");

            // Automatic play: the brain's attack action is unavailable for a refused order, and the answer is remembered.
            var reevaluate = (System.Func<bool, bool, double, double, bool>)KingmakerGunslinger.Firing.AutomaticAttackPolicy.MustReevaluate;
            Assertions.True(reevaluate(false, false, 10d, 0d), "The first question is decided.");
            Assertions.False(reevaluate(true, false, 10.2d, 10d), "The same question on the next update uses the remembered answer.");
            Assertions.False(reevaluate(true, false, 10.99d, 10d), "Still remembered just inside the interval.");
            Assertions.True(reevaluate(true, false, 11d, 10d), "Recomputed after the interval.");
            Assertions.True(reevaluate(true, true, 10.01d, 10d),
                "Gaining the grit class feature or changing what is held is seen on the next question.");
            Assertions.True(reevaluate(true, false, 3d, 10d), "A clock that went backwards (a new session) recomputes.");
            Assertions.True(KingmakerGunslinger.Firing.AutomaticAttackPolicy.ReportsChange(false, false, true) &&
                !KingmakerGunslinger.Firing.AutomaticAttackPolicy.ReportsChange(false, false, false) &&
                !KingmakerGunslinger.Firing.AutomaticAttackPolicy.ReportsChange(true, true, true) &&
                KingmakerGunslinger.Firing.AutomaticAttackPolicy.ReportsChange(true, true, false) &&
                KingmakerGunslinger.Firing.AutomaticAttackPolicy.ReportsChange(true, false, true),
                "A change of answer is reported once; an unchanged answer is not reported again.");
            RefusalLogsAreIndependentByRoute();
            string availability = ThirdPlaytestSource("src/KingmakerGunslinger/Firing/AutomaticAttackAvailability.cs");
            Assertions.True(availability.Contains("[HarmonyPatch(typeof(BlueprintAiAction), \"IsAvailable\", new[] { typeof(DecisionContext) })]") &&
                availability.Contains("\"Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAttack\"") &&
                availability.Contains("!AttackAction.IsInstanceOfType(__instance)") &&
                availability.Contains("FirearmUseEligibility.RefusesOrder(unit, out reason, out bool roundLimit)") &&
                availability.Contains("AutomaticAttackPolicy.MustReevaluate(answer.Known, changed, now, answer.Evaluated)") &&
                availability.Contains("answer.ClassGrit != classGrit") && availability.Contains("!ReferenceEquals(answer.Primary, primary)"),
                "The native brain's availability question refuses the attack action, from a remembered answer keyed on class grit and the held items.");
            Assertions.True(eligibility.Contains("clock.Log.TryLog(route, now, out repeats)") && eligibility.Contains("repeatsNotLogged="),
                "Refusal lines go through the per-character, per-route log tested above and carry the count of repeats.");

            // The surviving attack does not depend on the unused pistol (a Wrecked or held-back pistol beside a sword).
            Assertions.False(KingmakerGunslinger.Firing.FirearmUsePolicy.BindsFirearmOrder(false),
                "A character who may not fire: its attack commands are not bound to the held firearm's order or condition.");
            Assertions.True(KingmakerGunslinger.Firing.FirearmUsePolicy.BindsFirearmOrder(true),
                "A character who fires keeps the firearm order protections (accepted order, held-back sequence, Wrecked).");
            string order = ThirdPlaytestSource("src/KingmakerGunslinger/Firing/NativeFirearmAttackOrder.cs");
            const string bind = "FirearmUsePolicy.BindsFirearmOrder(FirearmUseEligibility.MayFire(actor))";
            int binds = 0;
            for (int at = order.IndexOf(bind, System.StringComparison.Ordinal); at >= 0;
                at = order.IndexOf(bind, at + bind.Length, System.StringComparison.Ordinal)) binds++;
            Assertions.Equal(4, binds, "Firearm resolution for an order, both attack constructors and command initialization " +
                "ask the binding rule before attaching firearm tracking.");
            // The controller builds its attack without native attack construction: it refuses a firearm-only order itself.
            int controller = order.IndexOf("internal static UnitCommand CreateControllerAttack", System.StringComparison.Ordinal);
            string controllerBody = order.Substring(controller, order.IndexOf("internal static UnitCommand CreateAutoUse",
                System.StringComparison.Ordinal) - controller);
            Assertions.True(controllerBody.Contains("FirearmUseEligibility.RefusesOrder(actor, out useReason, out bool roundLimit)") &&
                controllerBody.Contains("\"controller-attack\"") && controllerBody.Contains("return null;") &&
                controllerBody.IndexOf("RefusesOrder", System.StringComparison.Ordinal) <
                    controllerBody.IndexOf("return new UnitAttack(target);", System.StringComparison.Ordinal),
                "The controller route refuses a firearm-only order before it creates a command.");
            // Any other way a firearm-only command is built: stopped before its first attack starts.
            Assertions.True(withholding.Contains("Refuse(__instance, actor, firearm, reason, roundLimit, \"full-attack\")") &&
                withholding.Contains("Refuse(__instance, actor, firearm, reason, roundLimit, \"single-attack\")") &&
                withholding.Contains("\"TryStartNextAttack\"") && withholding.Contains("beforeStart.prioritiy = Priority.First"),
                "A command with nothing but withheld shots is refused at its attack list and never starts an attack.");
            Assertions.True(order.Contains("firearm.EffectiveCondition != FirearmCondition.Wrecked") &&
                order.Contains("firearm.EffectiveCondition == FirearmCondition.Wrecked"),
                "Commands that fire keep the Wrecked checks at submission and execution.");
            // Two held pistols do not make the order firearm-only: a natural weapon still attacks.
            int slot = withholding.IndexOf("internal static WeaponSlot OtherAttackSlot", System.StringComparison.Ordinal);
            string slotBody = withholding.Substring(slot, withholding.IndexOf("private static void AfterCreateFullAttack",
                System.StringComparison.Ordinal) - slot);
            Assertions.True(!slotBody.Contains("IsDualEarlyPistols") && slotBody.Contains("unit.Body.AdditionalLimbs"),
                "The other-attack search reaches additional limbs whatever the hands hold.");
            string dual = ThirdPlaytestSource("src/KingmakerGunslinger/Firing/DualFirearmAttackRuntime.cs");
            Assertions.True(dual.Contains("actor.Descriptor == null || !FirearmUseEligibility.MayFire(actor) ||"),
                "The two-pistol planner stands aside for a character who may not fire.");
        }

        private static void CombatLogLinesCarryDisplayNames()
        {
            var sink = new LogLineSink();
            var service = new KingmakerGunslinger.Diagnostics.PlayerCombatLogPublicationService(sink);
            System.Exception failure = null;
            var delivery = UpCloseAndDeadlyPresentation.Delivery("Trace", "Trace", "Pistol", true, 2, 7, 7, 7, 2, 1);
            Assertions.True(service.Publish(delivery, exception => failure = exception) && failure == null,
                "A character and a target named Trace: the delivery line is published. " + failure);
            var award = UpCloseAndDeadlyPresentation.Award("Trace", "Trace", true, 1, 2, 3);
            Assertions.True(service.Publish(award, exception => failure = exception) && failure == null,
                "A character and a target named Trace: the award line is published. " + failure);
            Assertions.Equal(2, sink.Lines.Count, "The sink received both lines.");
            Assertions.Equal("Up Close and Deadly: Trace's Pistol hit Trace for +2d6 = 7 precision (grit 2 to 1).", sink.Lines[0],
                "The delivery line as published.");
            Assertions.Equal("Trace regains 1 grit: killing blow on Trace (grit 1 to 2 of 3).", sink.Lines[1],
                "The award line as published.");
            foreach (string name in new[] { "Runtime Blueprint", "diagnostic;trace=1", "0123456789abcdef0123456789abcdef" })
            {
                Assertions.True(service.Publish(UpCloseAndDeadlyPresentation.Delivery(name, name, name, false, 1, 5, 2, 2, 1, 0),
                    exception => failure = exception) && failure == null, "A display name is not held to the wording rules: " + name);
                Assertions.True(service.Publish(UpCloseAndDeadlyPresentation.Award(name, name, false, 0, 1, 1),
                    exception => failure = exception) && failure == null, "A display name is not held to the wording rules: " + name);
            }
            // The authored wording stays validated: a line whose own wording is internal is still refused.
            Assertions.False(service.Publish(KingmakerGunslinger.Diagnostics.PlayerCombatLogLine.Compose(
                "{0} wrote a diagnostic trace.", "Valerie"), null), "Authored internal terminology is still refused.");
            Assertions.False(service.Publish("Trace regains 1 grit.", null),
                "The plain-text route still validates the whole message (it has no separate names).");

            // Long names: the firearm's name is dropped first, then the longest names are shortened; never over 160.
            string actor = new string('A', 40), target = new string('B', 40), weapon = new string('C', 40);
            var dropped = UpCloseAndDeadlyPresentation.Delivery(actor, target, weapon, false, 5, 30, 15, 15, 10, 9);
            Assertions.True(dropped.Text.Length <= 160 && !dropped.Text.Contains("CCC") && dropped.Text.Contains("'s shot missed") &&
                dropped.Text.Contains(actor) && dropped.Text.Contains(target),
                "Dropping the firearm's name is enough here: both names stay whole. " + dropped.Text);
            string actor2 = new string('A', 90), target2 = new string('B', 120);
            var shortened = UpCloseAndDeadlyPresentation.Delivery(actor2, target2, weapon, false, 5, 30, 15, 15, 10, 9);
            Assertions.True(shortened.Text.Length <= 160 && shortened.Text.Contains("AAAA") && shortened.Text.Contains("BBBB") &&
                shortened.Text.Contains("...") && shortened.Text.EndsWith("(grit 10 to 9)."),
                "Names too long even without the firearm's name are shortened and the line keeps its amounts. " + shortened.Text);
            var longAward = UpCloseAndDeadlyPresentation.Award(actor2, target2, true, 0, 1, 3);
            Assertions.True(longAward.Text.Length <= 160 && longAward.Text.Contains("...") &&
                longAward.Text.EndsWith("(grit 0 to 1 of 3)."), "The award line shortens long names too. " + longAward.Text);
            int before = sink.Lines.Count;
            foreach (var line in new[] { dropped, shortened, longAward })
                Assertions.True(service.Publish(line, exception => failure = exception) && failure == null,
                    "A shortened line is published. " + failure);
            Assertions.Equal(before + 3, sink.Lines.Count, "The sink received the three long-name lines.");
            Assertions.Equal("Up Close and Deadly: Valerie's Pistol hit Kobold Soldier for +2d6 = 7 precision (grit 2 to 1).",
                UpCloseAndDeadlyPresentation.Delivery("Valerie", "Kobold Soldier", "Pistol", true, 2, 7, 7, 7, 2, 1).Text,
                "Ordinary names are unchanged.");
            Assertions.Equal("Line one two", KingmakerGunslinger.Diagnostics.PlayerCombatLogLine.Compose("{0}", "Line\none\ttwo").Text
                .Replace("  ", " "), "A name is one line of text.");
            string deliverySource = ThirdPlaytestSource("src/KingmakerGunslinger/Archetypes/UpCloseAndDeadlyDelivery.cs");
            string recovery = ThirdPlaytestSource("src/KingmakerGunslinger/Grit/FirearmGritRecoveryRuntime.cs");
            Assertions.True(deliverySource.Contains("UpCloseAndDeadlyPresentation.Delivery(owner.CharacterName") &&
                recovery.Contains("UpCloseAndDeadlyPresentation.Award(initiator.CharacterName"),
                "Both production lines are published as wording plus display names.");
        }

        private static void OffHandPistolUsesExtendedHandClips()
        {
            var uses = (System.Func<bool, bool, bool, bool>)KingmakerGunslinger.Assets.PistolAttackStylePolicy.UsesExtendedHandStyle;
            Assertions.True(uses(true, false, true), "A pistol in the off hand alone (or beside a sword) aims its own attack.");
            Assertions.False(uses(true, false, false), "Its stance keeps the established style.");
            Assertions.True(uses(true, true, false) && uses(false, true, false) && uses(true, true, true) && uses(false, true, true),
                "Two held pistols: both, stance and attack.");
            Assertions.False(uses(false, false, true) || uses(false, false, false),
                "A pistol in the main hand with no pistol in the off hand keeps its style.");
            string patch = ThirdPlaytestSource("src/KingmakerGunslinger/Assets/DualPistolAnimationStylePatch.cs");
            Assertions.True(patch.Contains("PistolAttackStylePolicy.UsesExtendedHandStyle(offHand, IsEarlyPistol(offHand ? primary : secondary), false)") &&
                patch.Contains("DualStyle = WeaponAnimationStyle.Fencing") &&
                patch.Contains("\"CreateAnimationHandleForAttack\"") &&
                patch.Contains("handle.AttackWeaponStyle = DualPistolAnimationStylePatch.DualStyle"),
                "The weapon style follows the policy for the stance; the off-hand attack handle takes the aiming clip.");
        }
    }
}
