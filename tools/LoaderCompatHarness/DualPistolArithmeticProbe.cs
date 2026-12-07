using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// High-BAB attack arithmetic and reload costs (R1-F16), on labeled synthetic high-level fixtures: a level-1 Gunslinger
    /// given +10 base attack bonus (BAB 11) and the two-weapon chain directly, two loaded pistols with legal free reloads
    /// (paper cartridges, Rapid Reload, Gun Twirling, Quick Draw, auto-use). Records the native plan, each roll's hand and
    /// bonus, for TWF, Improved TWF, Greater TWF, plus Rapid Shot and plus haste. Then the four ordinary reload costs for a
    /// single pistol (loose / paper, with and without Rapid Reload) from the native command the reload runs as.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private const string NativeHasteBuff = "03464790f40c3c24aa684b57155f3280";

        private static BlueprintFeature FeatureNamed(params string[] names)
        {
            return ResourcesLibrary.GetBlueprints<BlueprintFeature>().FirstOrDefault(f => f != null && names.Contains(f.name));
        }

        private IEnumerator<object> DualPistolArithmetic()
        {
            Game.Instance.IsPaused = true;
            FindProjectileLane(out Vector3 from, out Vector3 to);
            var rows = new JObject();
            Record["arithmetic"] = rows;
            var silenced = SilenceOthers();
            BlueprintFeature itwf = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ImprovedTwoWeaponFightingFeat);
            BlueprintFeature gtwf = FeatureNamed("TwoWeaponFightingGreater", "GreaterTwoWeaponFighting");
            BlueprintFeature rapidShot = FeatureNamed("RapidShotFeature", "RapidShot");
            rows["blueprints"] = new JObject { ["improvedTwoWeaponFighting"] = itwf == null ? null : itwf.name,
                ["greaterTwoWeaponFighting"] = gtwf == null ? null : gtwf.name, ["rapidShot"] = rapidShot == null ? null : rapidShot.name };
            var configs = new[]
            {
                new { Name = "bab11-twf", Itwf = false, Gtwf = false, Rapid = false, Haste = false },
                new { Name = "bab11-itwf", Itwf = true, Gtwf = false, Rapid = false, Haste = false },
                new { Name = "bab11-gtwf", Itwf = true, Gtwf = true, Rapid = false, Haste = false },
                new { Name = "bab11-gtwf-rapid-shot", Itwf = true, Gtwf = true, Rapid = true, Haste = false },
                new { Name = "bab11-gtwf-rapid-shot-haste", Itwf = true, Gtwf = true, Rapid = true, Haste = true }
            };
            try
            {
                foreach (var config in configs)
                {
                    var row = new JObject();
                    rows[config.Name] = row;
                    Game.Instance.IsPaused = true;
                    UnitEntityData actor = DualWitness("ArithmeticWitness", from, to, out UnitEntityData target,
                        out ItemEntityWeapon primary, out ItemEntityWeapon secondary);
                    var ammunition = new AmmunitionScope();
                    try
                    {
                        actor.Descriptor.Stats.BaseAttackBonus.AddModifier(10, (GameLogicComponent)null, ModifierDescriptor.None);
                        row["fixture"] = "synthetic: level-1 Gunslinger, +10 base attack bonus (BAB 11), feats added directly";
                        HandlingFeats(actor);
                        AddFeat(actor, RapidReloadPistolChoice);
                        AddFeat(actor, TwoWeaponFightingFeat);
                        if (config.Itwf && itwf != null) actor.Descriptor.Progression.Features.AddFeature(itwf);
                        if (config.Gtwf && gtwf != null) actor.Descriptor.Progression.Features.AddFeature(gtwf);
                        if (config.Rapid && rapidShot != null)
                        {
                            actor.Descriptor.Progression.Features.AddFeature(rapidShot);
                            foreach (ActivatableAbility toggle in actor.Descriptor.ActivatableAbilities.RawFacts.OfType<ActivatableAbility>()
                                .Where(a => a.Blueprint.name.IndexOf("RapidShot", StringComparison.OrdinalIgnoreCase) >= 0))
                                toggle.IsOn = true;
                        }
                        if (config.Haste)
                        {
                            var haste = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(NativeHasteBuff);
                            row["hasteApplied"] = haste != null && actor.Descriptor.AddBuff(haste, actor, TimeSpan.FromMinutes(1)) != null;
                        }
                        PaperMode(actor, true);
                        AutoUseReload(actor);
                        ammunition.Exactly(0, 0, 20);
                        SetRounds(primary, true);
                        SetRounds(secondary, true);
                        yield return GameSeconds(0.4);
                        row["bab"] = actor.Descriptor.Stats.BaseAttackBonus.ModifiedValue;
                        row["ammunitionBefore"] = ammunition.Counts();
                        foreach (object w in ObservedFullAttack(actor, target, row, null)) yield return w;
                        row["ammunitionAfter"] = ammunition.Counts();
                    }
                    finally
                    {
                        ammunition.Dispose();
                    }
                    ReleaseWitness(actor, target);
                }

                foreach (bool paper in new[] { false, true })
                    foreach (bool rapid in new[] { false, true })
                    {
                        string key = "reload-" + (paper ? "paper" : "loose") + (rapid ? "-rapid-reload" : "");
                        var row = new JObject();
                        rows[key] = row;
                        Game.Instance.IsPaused = true;
                        UnitEntityData actor = Gunslinger("ReloadCostWitness", from, 1, 20);
                        actor.IsBrainActive = false;
                        ItemEntityWeapon pistol = Equip(actor, Firearm("Pistol"));
                        var ammunition = new AmmunitionScope();
                        try
                        {
                            if (rapid) AddFeat(actor, RapidReloadPistolChoice);
                            PaperMode(actor, paper);
                            ammunition.Exactly(4, 4, 4);
                            SetRounds(pistol, false);
                            yield return GameSeconds(0.3);
                            row["evaluation"] = EvaluateReload(actor);
                            var reload = (BlueprintAbility)ProductStatic(Bootstrap, "ReloadTestMusketAbility");
                            actor.CombatState.Cooldown.StandardAction = 0f;
                            actor.CombatState.Cooldown.MoveAction = 0f;
                            UnitUseAbility use = Use(actor, reload, actor, row);
                            row["nativeCommandType"] = use.Type.ToString();
                            row["nativeFullRound"] = use.IsFullRoundAbility();
                            double started = Now();
                            yield return Until(key, () => (use.IsFinished && use.ExecutionProcess != null && use.ExecutionProcess.IsEnded) || Now() > started + 12, 30);
                            row["result"] = Used(use);
                            row["pistolAfter"] = Loaded(pistol);
                            row["ammunitionAfter"] = ammunition.Counts();
                        }
                        finally
                        {
                            ammunition.Dispose();
                        }
                        observer.Units.Remove(actor);
                        RemoveWitness(actor);
                        spawned.Remove(actor);
                    }
            }
            finally
            {
                Restore(silenced);
            }
        }
    }
}
