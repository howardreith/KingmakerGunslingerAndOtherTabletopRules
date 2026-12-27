using System;
using System.IO;
using KingmakerGunslinger.Firing;
using KingmakerGunslinger.GunChemist;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The wiring behind the v0.0.217 follow-up repairs. The resulting menus, provocations, log lines, labels and models are
    /// compared natively; these tests keep each repair attached to the exact firearm, feat or slot it was made for.
    /// </summary>
    internal static class FirearmFollowUpTests
    {
        private static string Source(params string[] parts)
        {
            string path = Path.Combine(Environment.CurrentDirectory, "src", "KingmakerGunslinger");
            foreach (string part in parts) path = Path.Combine(path, part);
            return File.ReadAllText(path).Replace("\r\n", "\n");
        }

        internal static void PointBlankMasterCoversTheChosenFirearmOnly()
        {
            string source = Source("Feats", "FirearmPointBlankMaster.cs");
            Assertions.True(source.Contains("NativeGuid = \"05a3b543b0a0a0346a5061e90f293f0b\"") &&
                source.Contains("!ReferenceEquals(native.Prerequisite, specialization)") &&
                source.Contains("\"31470b17e8446ae4ea0dacd6c5817d86\""),
                "The native feat must keep requiring Weapon Specialization with the same weapon.");
            int at = source.IndexOf("internal sealed class FirearmFiringDoesNotProvoke", StringComparison.Ordinal);
            string effect = source.Substring(at, source.IndexOf("[HarmonyPatch", at, StringComparison.Ordinal) - at);
            Assertions.True(effect.Contains("AttackType.Ranged &&") && effect.Contains("AttackType.RangedTouch") &&
                effect.Contains("selected != actual") && effect.Contains("evt.DoNotProvokeAttacksOfOpportunity = true"),
                "Only a ranged attack roll with the chosen firearm may stop provoking.");
            Assertions.False(Source("Reloading", "FirearmHandlingProvocation.cs").Contains("PointBlank"),
                "Reloading and holstering keep their own provocation.");
            Assertions.True(Source("Main.cs").Contains("Feats.FirearmPointBlankMaster.Install(context);"), "It must be installed.");
        }

        internal static void PointBlankMasterOpensForAFirearmSpecialist()
        {
            string source = Source("Feats", "FirearmPointBlankMaster.cs");
            Assertions.True(source.Contains("source.Select(value => AcceptFirearms(value, specialization))") &&
                source.Contains("!ReferenceEquals(ranged.Feature, specialization) || ranged.SubCategory != WeaponSubCategory.Ranged) return component;") &&
                source.Contains("widened.Group = ranged.Group;"),
                "Only the feat's own ranged Weapon Specialization requirement may be widened, in place.");
            int at = source.IndexOf("internal sealed class PrerequisiteRangedOrFirearmSpecialization", StringComparison.Ordinal);
            string check = source.Substring(at, source.IndexOf("internal sealed class FirearmFiringDoesNotProvoke", at, StringComparison.Ordinal) - at);
            Assertions.True(check.Contains("if (base.Check(selectionState, unit, state)) return true;") &&
                check.Contains("FirearmFeatOwnership.OwnsAny(unit, Feature as BlueprintParametrizedFeature)") &&
                check.IndexOf("IsSelectedInChildren", StringComparison.Ordinal) < check.IndexOf("OwnsAny", StringComparison.Ordinal),
                "The game's own answer comes first, and a nested pick must not count.");
        }

        internal static void PointBlankMasterOffersTheWeaponFocusFirearms()
        {
            string source = Source("Feats", "FirearmPointBlankMaster.cs");
            Assertions.True(source.Contains("NativeFirearmFeatIntegration.Append(focus, null, unit)"),
                "Names, proficiency and the module switch must come from the published Weapon Focus choices.");
            foreach (string file in new[] { "FirearmNativeFactSlotMonogram.cs", "FirearmNativeMonogramPresentation.cs" })
                Assertions.True(Source("Feats", file).Contains("FirearmPointBlankMaster.Is("), "A pick must show the firearm's letter: " + file);
        }

        internal static void RangedStudyGainsOneAlternative()
        {
            string source = Source("Compatibility", "CotwFirearmFocusCompatibility.cs");
            Assertions.True(source.Contains("ranged.Length + included != any.Length || included > 1") &&
                source.Contains("alternative.Group = Prerequisite.GroupType.Any") && source.Contains("if (included == 1) return;"),
                "The firearm alternative must join the provider's own group once.");
            Assertions.True(source.Contains("feature.AssetGuid != guid") && source.Contains("value.Group == Prerequisite.GroupType.All") &&
                source.Contains("excludesArchetype && !needed.OfType<PrerequisiteNoArchetype>().Any()"),
                "The feat's identity and its other requirements are checked before it is changed.");
            Assertions.True(source.Contains("if (provider == null) return state;") &&
                source.Contains("!_context.FeatureModules.Active.Gunslinger ? \"module-off\""),
                "Nothing may be added without an enabled Call of the Wild or with the Gunslinger module off.");
            Assertions.True(Source("Compatibility", "OptionalProvider.cs").Contains("owners[0].Active ? matches[0] : null"),
                "A loaded mod that is switched off is not a provider.");
            Assertions.True(Source("Main.cs").Contains("CotwFirearmFocusCompatibility.Install(context);"), "It must be installed.");
        }

        internal static void SnapShotRefusesBeforeTheOpportunityIsCounted()
        {
            string source = Source("Compatibility", "CotwFirearmSnapShot.cs");
            Assertions.True(source.Contains("if (provider == null) return state;") && source.Contains("? \"module-off\" : Apply()"),
                "Nothing may be installed without an enabled Call of the Wild or with the Gunslinger module off.");
            int threat = source.IndexOf("private static bool BeforeThreat(", StringComparison.Ordinal);
            string query = source.Substring(threat, source.IndexOf("private static void BeforeDisengage(", threat, StringComparison.Ordinal) - threat);
            foreach (string change in new[] { "Commit(", "Execute(", "Provoke", "Interrupt(" })
                Assertions.False(query.Contains(change), "Asking about threat may not act: " + change);
            int opportunity = source.IndexOf("private static bool BeforeOpportunity(", StringComparison.Ordinal);
            string asked = source.Substring(opportunity, source.IndexOf("private static bool HoldsFirearm(", opportunity, StringComparison.Ordinal) - opportunity);
            Assertions.True(source.Contains("FirearmFeatOwnership.Owns(unit.Descriptor, FirearmFeatOwnership.WeaponFocus, kind)") &&
                asked.Contains("bool engaged = simulate || leaving ? __instance.IsEngage(target) : unit.IsEngage(target);") &&
                asked.Contains("Threat threat = !engaged ? null :") &&
                source.Contains("return !HoldsFirearm(command) || Stop(command, \"not-provoked\")"),
                "The firearm's own Weapon Focus, a threatened foe and an allowed opportunity are all required.");
            Assertions.True(asked.Contains("leaving && !simulate ? LeftThreat(unit, target, weapon) : LastThreat(unit, target, weapon)") &&
                source.Contains("threat.At = enemy.Position;") &&
                source.Contains("return threat != null && (enemy.Position - threat.At).sqrMagnitude > 0.000001f ? threat : null;"),
                "A foe that stands still and is only out of sight is not leaving.");
            Assertions.True(source.Contains("if (!unit.IsPlayerFaction ||") && source.Contains("ReloadOccasion.AutoUse"),
                "Only the party reloads from the party's stock, and its automatic reload buys infusions.");
            Assertions.True(Source("Main.cs").Contains("CotwFirearmSnapShot.Install(context);"), "It must be installed.");
        }

        internal static void AReactionReloadsInOrder()
        {
            // loaded, same cartridges, ordinary, lightning, needs holster, holstered, loading provoked, hands changed
            Func<bool, bool, bool, bool, bool, bool, bool, bool, ReactionReloadStep> next = ReactionReloadPolicy.Next;
            Assertions.Equal(ReactionReloadStep.Fire, next(true, true, false, false, false, false, false, false), "a loaded firearm fires");
            Assertions.Equal(ReactionReloadStep.Stop, next(false, true, false, false, false, false, false, false), "no free reload");
            Assertions.Equal(ReactionReloadStep.Provoke, next(false, true, true, false, false, false, false, false), "ordinary loading is answered first");
            Assertions.Equal(ReactionReloadStep.Load, next(false, true, true, false, false, false, true, false), "then it loads");
            Assertions.Equal(ReactionReloadStep.Load, next(false, true, false, true, false, false, false, false), "Lightning Reload is not answered");
            Assertions.Equal(ReactionReloadStep.Holster, next(false, true, true, false, true, false, false, false), "the other pistol goes away first");
            Assertions.Equal(ReactionReloadStep.Provoke, next(false, true, true, false, true, true, false, false), "loading is answered separately");
            Assertions.Equal(ReactionReloadStep.Load, next(false, true, false, true, true, true, false, false), "Lightning Reload after the holster");
            Assertions.Equal(ReactionReloadStep.Stop, next(false, true, true, false, true, true, true, true), "another weapon came into the hand");
            Assertions.Equal(ReactionReloadStep.Stop, next(false, true, true, false, true, false, true, false), "a new holster after loading began");
            Assertions.Equal(ReactionReloadStep.Stop, next(false, true, false, true, false, false, true, false), "an answered ordinary reload is not swapped");
            Assertions.Equal(ReactionReloadStep.Fire, next(true, false, false, false, false, false, false, false), "a round already loaded is fired");
            foreach (bool lightning in new[] { false, true }) foreach (bool holster in new[] { false, true })
                foreach (bool holstered in new[] { false, true }) foreach (bool provoked in new[] { false, true })
                    Assertions.Equal(ReactionReloadStep.Stop, next(false, false, !lightning, lightning, holster, holstered, provoked, false), "other cartridges stop an empty firearm at every step");
        }

        internal static void ExtraDiscoveryIsTheExactFeat()
        {
            string source = Source("GunChemist", "GunChemistBlueprints.cs");
            Assertions.True(source.Contains("ExtraDiscoverySelectionGuid = \"5d506b45f1ed4d739c7703d3ed5e2fdd\"") &&
                source.Contains(".Any(value => ReferenceEquals(value.Feature, native) && value.Group == Prerequisite.GroupType.All)") &&
                source.Contains("!extra.IgnorePrerequisites && !native.IgnorePrerequisites"),
                "Only the feat that requires the ordinary Discovery selection may be extended.");
            Assertions.False(source.Contains("69f7b8b8940244a6be18a9e9d83f5674") || source.Contains("9bc057a352764dec98f5d6c6a4b1270b"),
                "The Vivisectionist and Mindchemist feats must stay untouched.");
            Assertions.True(Source("GunChemist", "GunChemistDiscoveryView.cs").Contains("!set.DiscoverySelections.Contains(__instance)"),
                "The replaced native bombs must be filtered in every extended selection.");
        }

        internal static void HolyHalvingIsShown()
        {
            OrdnanceConversion holy = null;
            foreach (OrdnanceConversion conversion in OrdnanceConversionCatalog.All)
            {
                if (conversion.Damage == OrdnanceDamageKind.Holy) { holy = conversion; continue; }
                foreach (OrdnanceAlignment alignment in Enum.GetValues(typeof(OrdnanceAlignment)))
                    Assertions.False(OrdnanceConversionDamage.Halves(conversion, alignment), conversion.Key + " is never halved");
            }
            Assertions.True(holy != null, "Holy Bomb must be in the catalog.");
            Assertions.True(OrdnanceConversionDamage.Halves(holy, OrdnanceAlignment.Other), "neutral takes half");
            Assertions.False(OrdnanceConversionDamage.Halves(holy, OrdnanceAlignment.Evil), "evil takes all");
            Assertions.False(OrdnanceConversionDamage.Halves(holy, OrdnanceAlignment.Good), "good takes none");
            Assertions.Equal(14, OrdnanceConversionDamage.Direct(holy, 19, 10, OrdnanceAlignment.Other), "the dealt amount is unchanged");
        }

        internal static void TheBonusOnlyExplainsTheAmount()
        {
            string source = Source("GunChemist", "OrdnanceConversionRuntime.cs");
            int start = source.IndexOf("internal static T Explain<T>", StringComparison.Ordinal);
            string explain = source.Substring(start, 420);
            Assertions.True(explain.Contains("packet.PreRolledValue = Math.Max(0, amount);") &&
                explain.Contains("packet.AddBonus(bonus)") && explain.Contains("packet.AlreadyHalved = halved;"),
                "The amount must stay pre-rolled: the engine then prints the bonus and the halving without applying them again.");
            Assertions.False(source.Contains("AddBonusTargetRelated"), "A target-related bonus would be added to a pre-rolled amount.");
            foreach (string file in new[] { "GunChemistRuntime.cs", "OrdnanceBombBonusRuntime.cs" })
                Assertions.False(Source("GunChemist", file).Contains("PreRolledValue ="), file + " must describe its packets the same way.");
        }

        internal static void WeaponFocusPlusLabelsSkipFirearmsOnly()
        {
            string source = Source("Compatibility", "WeaponFocusPlusCompatibility.cs");
            Assertions.True(source.Contains("\"BlueprintItemWeapon_SubtypeName_Getter_Patch\"") &&
                source.Contains("\"UIUtilityItem_GetHandUse_Patch\"") &&
                source.Contains("return !Feats.FirearmCrossbowFeatIsolation.IsFirearm("),
                "Both item labels must ask for the exact firearm marker.");
            Assertions.False(source.Contains("Crossbows"), "The crossbow group itself must not be read, renamed or removed.");
            foreach (string[] file in new[] { new[] { "EasternWeapons", "EasternWeaponCategoryRuntime.cs" },
                new[] { "ElvenBranchedSpear", "ElvenBranchedSpearCategoryRuntime.cs" } })
            {
                string names = Source(file);
                string patch = names.Substring(names.IndexOf("CategoryDisplayNamePatch", StringComparison.Ordinal), 520);
                Assertions.True(patch.Contains("private static bool Prefix(") && !patch.Contains("Postfix("),
                    file[1] + " must supply the name before Weapon Focus Plus adds its group.");
            }
        }

        internal static void StoredHandgunsStayHiddenInTheInventory()
        {
            string source = Source("Assets", "FirearmHiddenHolsterPatch.cs");
            Assertions.True(source.Contains("private static void Postfix(UnitViewHandSlotData __instance)") &&
                source.Contains("__instance.IsActiveSet || !__instance.VisualModel || !IsStoredHidden(__instance)"),
                "The inventory character must hide a stored handgun of an unselected set and keep the selected preview.");
            Assertions.False(source.Contains("GetComponentsInChildren") || source.Contains("localPosition"),
                "Only the slot's own renderers may be hidden; nothing may be moved.");
        }

        internal static void AReloadDrawsNoTargetLine()
        {
            string source = Source("Firing", "ReloadPredictionLinePatch.cs");
            Assertions.True(source.Contains("ReferenceEquals(use.Spell.Blueprint, BlueprintBootstrap.ReloadTestMusketAbility)") &&
                source.Contains("ReferenceEquals(use.TargetUnit, use.Executor)") && source.Contains("if (!IsOwnReload(command) || !ReferenceEquals(__instance.Unit, command.Executor)) return true;"),
                "Only the firearm reload that targets its own user may lose its predicted line.");
        }
    }
}
