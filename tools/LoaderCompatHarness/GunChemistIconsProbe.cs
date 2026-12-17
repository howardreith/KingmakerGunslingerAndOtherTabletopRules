using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Gun Chemist effort 7: the mission paintings in the running game. Each of the twenty-two exact consumers carries the
    /// project sprite cached for its key (ProjectAssetIcons.RequireIcon, the same object), a 128 px sprite; and each
    /// installed assets/icons/&lt;key&gt;.png has the canonical export bytes.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private static readonly Dictionary<string, string> GunChemistIconConsumers = new Dictionary<string, string>
        {
            { "8db7f31572da4002b9717ef476b40c1b", "alchemical-ordnance" }, // KMG.GunChemist.AlchemicalOrdnance.Feature
            { "5dc621118c7e4443b69f66e1632a2568", "alchemical-ordnance" }, // KMG.GunChemist.InfuseNextReload.Ability
            { "ee99522cc21f4e62b06a26923899a629", "ordnance-clear" }, // KMG.GunChemist.Gunsmith.Feature
            { "ea7b7e77c54d416aa6d4463cb5952e56", "ordnance-clear" }, // KMG.GunChemist.ClearMisfire.Ability
            { "08307f091feb4a06875cab332e1fb96f", "cartridge-savant" }, // KMG.GunChemist.CartridgeSavant.Feature
            { "8962f353ee4243e2a7e09b8d36b60d4b", "repeat-fire" }, // KMG.GunChemist.RepeatFire.Selection
            { "04becf68f52644ea8ea132204d4b7991", "repeat-fire" }, // KMG.GunChemist.RepeatFire.CombatFeatSelection
            { "7951e9b1b10b455caeb5bcf1e1def40b", "chemical-stability" }, // KMG.GunChemist.ChemicalStability.Feature
            { "fed727e54381418890613f038ad2e31e", "exploding-bullet" }, // KMG.GunChemist.ExplodingBullet.Feature
            { "8883c49f6f70416e8d738c0eeaff86e7", "exploding-bullet" }, // KMG.GunChemist.ExplodingBullet.Ability
            { "0f0b75f2f4774f4c9c0ceaf1f2f59fcf", "fast-ordnance" }, // KMG.GunChemist.FastOrdnance.Feature
            { "dba06ba51f644a30b3f298b685bade28", "fast-ordnance" }, // KMG.GunChemist.InfuseFullAttack.Ability
            { "ad3bd5d24e5844d89181eb660efad9c2", "craft-ammunition" }, // KMG.GunChemist.CraftAmmunition
            { "8d7bb3a3e9444600b636fa58076a219b", "craft-basic-ammunition" }, // KMG.Gunsmithing.CraftBasicAmmunition
            { "936ffac5400b46b3a72fe503e0947288", "craft-paper-cartridges" }, // KMG.Gunsmithing.CraftPaperCartridges
            { "e6c23c180ca84b4aad231691849e7b90", "flare-cartridge" }, // KMG.GunChemist.FlareCartridge
            { "a925d532c00d46d69056d38cce4813d5", "craft-flare-cartridges" }, // KMG.GunChemist.CraftFlareCartridges
            { "3b60fba35ef64d409a9dcccb6cfee963", "flare-cartridge" }, // KMG.GunChemist.UseFlareCartridges
            { "62cbeeae3c1c4d25850be61f08ea1e74", "dragons-breath-cartridge" }, // KMG.GunChemist.DragonsBreathCartridge
            { "4aa939484d6e4300a4ca821780d8a731", "craft-dragons-breath-cartridges" }, // KMG.GunChemist.CraftDragonsBreathCartridges
            { "d1be309f91f74f28beca4375b4fb610c", "dragons-breath-cartridge" }, // KMG.GunChemist.UseDragonsBreathCartridges
            { "555d7c13b79644fb9f953be34b9fc36d", "dragons-breath-cone" }, // KMG.GunChemist.DragonsBreathCone
        };

        private static readonly Dictionary<string, string> GunChemistIconExports = new Dictionary<string, string>
        {
            { "alchemical-ordnance", "74be9c765c8d113c49643f47b3e31e74fbef39b25ca595ad60b5f12f7cfd5613" },
            { "cartridge-savant", "2293fb3628de92d40df22b91cb03b8b3246d5c53645c1ccb55d97d732f1b371e" },
            { "chemical-stability", "03eef1f3a1a3ef40b8d78bf02bf7a697b8dd1ee8832e32cce244ea583920a937" },
            { "craft-ammunition", "0101f9defa869def07ffe9f981c4dfc0e71ef4f28c7e1938beb1befb720a1f60" },
            { "craft-basic-ammunition", "692d04e4398710e7e176ef31c31ec3bd2a3740588380a57473112bbdba3fe87b" },
            { "craft-paper-cartridges", "c10d0cebef7b02aec6e395f264c5a6f1061ce164f055f60d590f25191b10fb62" },
            { "craft-flare-cartridges", "922bd91ce9e6c00675c3bc3b1b7d25af0809af6efb7c13be5f926a640530f10f" },
            { "craft-dragons-breath-cartridges", "c12e11ddcd844f8ed8a0081a2007931673491e70021f0dcd5096e7db1066072a" },
            { "dragons-breath-cartridge", "1ffcfb8077f4162fd2e1dc0e705d171217b3b529a512eb65c190f725f58841de" },
            { "dragons-breath-cone", "aa580368295ca0162db60403e1b4e9cf488188e053c8f808f734402ae5bc08cf" },
            { "exploding-bullet", "80f65b98ac46fcdd04aa967ee7026b67b31f3b994ff5ac675d9b61869af45586" },
            { "fast-ordnance", "a8da492d3d65022a32fcbe64a5a1d2441f5a9ede45c5f028ba962843b50d6bec" },
            { "flare-cartridge", "f764ae9a60a9381729da828f0d707fb5e11771e05962228cc2d674fd5b45ce56" },
            { "ordnance-clear", "6f8b4a8ce8454319f76a33fbefde1f9b18cdbb5ca162e1d97981aa9c5671494a" },
            { "repeat-fire", "676e83d17dff465835de782cd6c0acb260845e23df6f0f90a2854cfb88e41601" },
        };

        private IEnumerator<object> GunChemistIcons()
        {
            Type icons = Product("KingmakerGunslinger.Blueprints.ProjectAssetIcons");
            var consumers = new JArray();
            Record["consumers"] = consumers;
            foreach (KeyValuePair<string, string> pair in GunChemistIconConsumers)
            {
                BlueprintScriptableObject blueprint = ResourcesLibrary.TryGetBlueprint(pair.Key);
                Sprite actual = blueprint is BlueprintUnitFact ? ((BlueprintUnitFact)blueprint).Icon :
                    blueprint is BlueprintItem ? ((BlueprintItem)blueprint).Icon : null;
                var expected = (Sprite)icons.GetMethod("RequireIcon", Any).Invoke(null, new object[] { pair.Value });
                bool same = actual != null && ReferenceEquals(actual, expected);
                consumers.Add(new JObject
                {
                    ["guid"] = pair.Key, ["key"] = pair.Value, ["name"] = blueprint == null ? null : blueprint.name,
                    ["exactSprite"] = same,
                    ["size"] = actual == null ? null : (int)actual.rect.width + "x" + (int)actual.rect.height
                });
                Expect(same, "consumer " + pair.Key + " does not carry the project sprite for " + pair.Value);
                Expect(actual != null && (int)actual.rect.width == 128 && (int)actual.rect.height == 128,
                    "consumer " + pair.Key + " sprite is not 128 px");
            }
            string modDirectory = Path.GetDirectoryName(Product("KingmakerGunslinger.Main").Assembly.Location);
            var installed = new JObject();
            Record["installed"] = installed;
            using (SHA256 sha = SHA256.Create())
            {
                foreach (KeyValuePair<string, string> pair in GunChemistIconExports)
                {
                    string path = Path.Combine(Path.Combine(modDirectory, "assets"), Path.Combine("icons", pair.Key + ".png"));
                    string hash = File.Exists(path)
                        ? BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant()
                        : null;
                    installed[pair.Key] = hash;
                    Expect(hash == pair.Value, "installed " + pair.Key + ".png differs from the canonical export");
                }
            }
            var slinger = SpawnFriendly("CraftIconControl", Near(-2f, 2f));
            var menu = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>("ad3bd5d24e5844d89181eb660efad9c2");
            Record["unrelatedHasWallet"] = slinger.Descriptor.Abilities.GetAbility(menu) != null;
            Expect(!(bool)Record["unrelatedHasWallet"],"unrelated character received crafting menu");
            Level(slinger, Blueprint<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>("class"), null, 1);
            var regular = new JArray();
            Record["gunslingerRecipes"] = regular;
            var recipes = new[] { "8d7bb3a3e9444600b636fa58076a219b", "936ffac5400b46b3a72fe503e0947288",
                "a925d532c00d46d69056d38cce4813d5", "4aa939484d6e4300a4ca821780d8a731" };
            var variants = menu?.ComponentsArray.OfType<AbilityVariants>().SingleOrDefault();
            Expect(menu != null && slinger.Descriptor.Abilities.GetAbility(menu) != null &&
                !menu.Hidden && menu.ComponentsArray.Length == 1 && variants != null &&
                variants.Variants.Select(v => v.AssetGuid).SequenceEqual(recipes), "ordinary Gunslinger crafting menu");
            foreach (string guid in recipes)
            {
                var bp = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(guid);
                var fact = slinger.Descriptor.Abilities.GetAbility(bp);
                Expect(bp.Parent == menu && bp.Hidden && bp.ActionBarAutoFillIgnored, "duplicate craft action " + guid);
                Expect(fact != null && ReferenceEquals(fact.Blueprint.Icon,
                    icons.GetMethod("RequireIcon", Any).Invoke(null, new object[] { GunChemistIconConsumers[guid] })),
                    "ordinary Gunslinger missing exact craft action " + guid);
                regular.Add(guid);
            }
            yield break;
        }
    }
}
