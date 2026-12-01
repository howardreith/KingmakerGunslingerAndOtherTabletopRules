using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    internal static class BuffSaveHydration
    {
        internal static string Check(string phase, IEnumerable<string> ids, IEnumerable<string> icons,
            Dictionary<string, string> invariants, JArray rows)
        {
            bool seed = phase == "seed";
            if (!seed && phase != "reload") return "unknown buff hydration phase";
            string[] guids = ids.ToArray();
            string[] expectedIcons = icons.ToArray();
            if (guids.Length == 0 || guids.Length != expectedIcons.Length || guids.Distinct().Count() != guids.Length)
                return "buff hydration requires a unique nonempty list of blueprints and one icon key per blueprint";
            var unit = Game.Instance.Player.MainCharacter.Value;
            if (unit == null) return "buff hydration needs a disposable loaded save";
            if (invariants == null || !invariants.TryGetValue("shareBuff", out string shareBuff) ||
                !guids.Contains(shareBuff) || !invariants.TryGetValue("shareItem", out string shareItem))
                return "buff hydration needs the exact item and recipient for the shared sprite";
            var item = ResourcesLibrary.TryGetBlueprint(shareItem) as BlueprintItemWeapon;
            if (item == null || item.Icon == null) return "the shared source item's final sprite is absent";
            Game.Instance.IsPaused = true;
            var buffs = unit.Descriptor.Buffs;
            var failures = new List<string>();
            for (int i = 0; i < guids.Length; i++)
            {
                string guid = guids[i];
                var blueprint = ResourcesLibrary.TryGetBlueprint(guid) as BlueprintBuff;
                if (blueprint == null)
                {
                    failures.Add(guid + " does not resolve");
                    continue;
                }
                int before = buffs.Enumerable.Count(buff => buff.Blueprint.AssetGuid == guid);
                var added = seed && before == 0 ? buffs.AddBuff(blueprint, unit, TimeSpan.FromMinutes(10)) : null;
                var found = buffs.Enumerable.Where(buff => buff.Blueprint.AssetGuid == guid).ToArray();
                bool exact = found.Length == 1 && ReferenceEquals(found[0].Blueprint, blueprint) && found[0].Active;
                string icon = blueprint.Icon == null ? null : blueprint.Icon.name;
                var row = new JObject
                {
                    ["guid"] = guid, ["blueprint"] = blueprint.name, ["icon"] = icon,
                    ["before"] = before, ["after"] = found.Length, ["exactActive"] = exact,
                    ["hiddenInUi"] = blueprint.IsHiddenInUI
                };
                bool sameSprite = ReferenceEquals(blueprint.Icon, item.Icon);
                if (guid == shareBuff)
                {
                    row["sourceItemGuid"] = item.AssetGuid;
                    row["sourceItemIcon"] = item.Icon.name;
                    row["sameSpriteReference"] = sameSprite;
                    if (!sameSprite) failures.Add(blueprint.name + " does not share its source item's final sprite");
                }
                rows.Add(row);
                string expected = guid == shareBuff && expectedIcons[i] == "@item" ? item.Icon.name : expectedIcons[i];
                if (!exact || (seed && (before != 0 || added == null)) || blueprint.IsHiddenInUI || icon != expected)
                    failures.Add(blueprint.name + " did not retain one active visible fact with icon " + expected);
            }
            return failures.Count == 0 ? null : string.Join("; ", failures);
        }
    }
}
