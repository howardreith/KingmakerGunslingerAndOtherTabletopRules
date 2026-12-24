using System;
using System.Collections.Generic;
using Harmony12;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI._ConsoleUI.TurnBasedMode;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using KingmakerGunslinger.Blueprints;
using UnityEngine;
using UnityEngine.UI;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// Finds the picture <see cref="SummonTrackerPortraitPolicy"/> allows for
    /// one live summon. It only reads: the unit, its blueprint, the game's
    /// portraits and saved data stay as they are, so a loaded summon is judged
    /// again from the spell its own buff names.
    /// </summary>
    internal static class SummonTrackerPortrait
    {
        private static readonly Dictionary<BlueprintAbility, IReadOnlyList<string>> Spawns =
            new Dictionary<BlueprintAbility, IReadOnlyList<string>>();
        private static bool _reported;

        /// <summary>Null means the game's own picture stands.</summary>
        internal static Sprite For(UnitEntityData unit)
        {
            try
            {
                BlueprintUnit blueprint = unit == null ? null : unit.Blueprint;
                if (blueprint == null || !SummonTrackerPortraitPolicy.IsCandidate(blueprint.AssetGuid)) return null;
                BlueprintRoot root = BlueprintRoot.Instance;
                Buff summoned = unit.Descriptor == null || root == null || root.SystemMechanics == null ? null
                    : unit.Descriptor.Buffs.GetBuff(root.SystemMechanics.SummonedUnitBuff);
                BlueprintAbility source = summoned == null || summoned.Context == null ? null : summoned.Context.SourceAbility;
                if (source == null || unit.UISettings == null) return null;
                IReadOnlyList<string> spawns;
                if (!Spawns.TryGetValue(source, out spawns)) Spawns[source] = spawns = AlternateSummoningGraph.SpawnUnits(source);
                string key = SummonTrackerPortraitPolicy.ArtKeyFor(blueprint.AssetGuid,
                    ExpandedSummoningVisualVariantPatch.IsModuleActive,
                    unit.UISettings.CustomPortraitRaw != null || unit.UISettings.PortraitBlueprintRaw != null,
                    source.name, spawns.Count == 1 && spawns[0] == blueprint.AssetGuid, NativePicture(unit));
                return key == null ? null : ExpandedSummoningPortraitBuilder.TrackerFallback(key);
            }
            catch (Exception error)
            {
                // A missing picture must never interrupt a turn: the game's own stands.
                if (!_reported) Debug.LogException(error);
                _reported = true;
                return null;
            }
        }

        private static SummonNativePicture NativePicture(UnitEntityData unit)
        {
            PortraitData portrait = unit.Portrait;
            Sprite shown = portrait == null ? null : portrait.SmallPortrait;
            if (shown == null) return SummonNativePicture.Missing;
            var mite = ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(SummonTrackerPortraitPolicy.MiteUnit);
            BlueprintPortrait mitePortrait = mite == null ? null : mite.PortraitSafe;
            return mitePortrait != null && ReferenceEquals(mitePortrait.SmallPortrait, shown)
                ? SummonNativePicture.AnotherCreature : SummonNativePicture.Own;
        }
    }

    /// <summary>The tracker asks its view model whether a unit has a picture, and so which frame and width it gets.</summary>
    [HarmonyPatch(typeof(InitiativeTrackerUnitVM), "Portrait", MethodType.Getter)]
    internal static class SummonTrackerFramePatch
    {
        private static void Postfix(InitiativeTrackerUnitVM __instance, ref Sprite __result)
        {
            Sprite fallback = SummonTrackerPortrait.For(__instance.Unit);
            if (fallback != null) __result = fallback;
        }
    }

    /// <summary>
    /// The game writes the picture each time a slot is given a unit, before this
    /// runs, so a reused slot cannot keep an earlier summon's picture.
    /// </summary>
    [HarmonyPatch(typeof(InitiativeTrackerPortraitZone), "SetUnit")]
    internal static class SummonTrackerPicturePatch
    {
        private static void Postfix(UnitEntityData unit, Image ___m_Picture)
        {
            Sprite fallback = SummonTrackerPortrait.For(unit);
            if (fallback != null && ___m_Picture != null) ___m_Picture.sprite = fallback;
        }
    }
}
