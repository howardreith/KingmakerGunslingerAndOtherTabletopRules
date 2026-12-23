using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Classes;
using KingmakerGunslinger.AidAnotherCompatibility;
using KingmakerGunslinger.Bootstrap;

namespace KingmakerGunslinger.HeirloomWeapons
{
    /// <summary>
    /// Adds the Katana and Elven Branched Spear heirlooms to Favored Class's
    /// Equipment Trait list. EasternWeaponLatePublicationCoordinator calls it
    /// once both optional contracts have been accepted. Each choice follows
    /// its own weapon module and its own transaction, so neither can remove
    /// the other or the Nodachi.
    /// </summary>
    internal static class HeirloomWeaponPublication
    {
        private const string Area = "eastern-weapons-compatibility";
        private static readonly object Gate = new object();
        private static readonly Dictionary<string,
            HelpfulPublicationTransaction> Published = new Dictionary<string,
                HelpfulPublicationTransaction>(StringComparer.Ordinal);

        internal static void TryPublish(ModContext context, string checkpoint,
            FavoredClassTraitContract favored)
        {
            if (context == null || favored == null) return;
            HeirloomWeaponModule.EnsureRegistered(context);
            Publish(context, checkpoint, favored,
                HeirloomWeaponBlueprints.KatanaKey,
                HeirloomWeaponModule.Katana,
                context.FeatureModules.Active.EasternWeapons);
            Publish(context, checkpoint, favored,
                HeirloomWeaponBlueprints.ElvenBranchedSpearKey,
                HeirloomWeaponModule.ElvenBranchedSpear,
                context.FeatureModules.Active.ElvenBranchedSpears);
        }

        /// <summary>How often a choice is listed, by reference or GUID.</summary>
        internal static int Count(FavoredClassTraitContract favored,
            HeirloomWeaponBlueprintSet set)
        {
            if (favored == null || set == null) return 0;
            return (favored.EquipmentTraits.AllFeatures ??
                new BlueprintFeature[0]).Count(value => value != null &&
                    (ReferenceEquals(value, set.Selection) || string.Equals(
                        value.AssetGuid, set.Selection.AssetGuid,
                        StringComparison.Ordinal)));
        }

        private static void Publish(ModContext context, string checkpoint,
            FavoredClassTraitContract favored, string key,
            HeirloomWeaponBlueprintSet set, bool moduleEnabled)
        {
            string record = "checkpoint=" + checkpoint + ";weapon=" + key;
            HelpfulPublicationTransaction transaction = null;
            try
            {
                if (set == null) throw new InvalidOperationException(
                    "Heirloom Weapon (" + key + ") was not registered.");
                bool requested = favored.TraitsEnabled && moduleEnabled;
                if (requested)
                {
                    lock (Gate) Published.TryGetValue(key, out transaction);
                    if (transaction == null)
                        transaction = new HelpfulPublicationTransaction()
                            .Append("favored-equipment-traits-heirloom-" + key,
                                () => favored.EquipmentTraits.AllFeatures,
                                values => favored.EquipmentTraits.AllFeatures =
                                    values,
                                set.Selection, value => value.AssetGuid, false);
                    transaction.Commit();
                }
                int count = Count(favored, set);
                if (count != (requested ? 1 : 0))
                    throw new InvalidOperationException("Heirloom Weapon (" +
                        key + ") is listed " + count + " times.");
                if (requested)
                    lock (Gate) Published[key] = transaction;
                context.Logger.Info(Area, requested ?
                    "heirloom-weapon.published" :
                    "heirloom-weapon.not-published", record +
                    ";traitsEnabled=" + favored.TraitsEnabled + ";module=" +
                    moduleEnabled + ";count=" + count);
            }
            catch (Exception exception)
            {
                lock (Gate) Published.Remove(key);
                if (transaction != null)
                    try { transaction.Rollback(); }
                    catch (Exception rollback)
                    { exception = new AggregateException(exception, rollback); }
                context.Logger.Failure(Area, "heirloom-weapon.blocked", record +
                    ";the other Heirloom Weapon choices are unaffected.",
                    exception);
            }
        }
    }
}
