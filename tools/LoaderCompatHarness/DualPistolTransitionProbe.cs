using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Newtonsoft.Json.Linq;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// Quick Draw provider transition across fresh processes (R1-F15). The first launch, with no provider installed, gives
    /// the fixture main character the published fallback Quick Draw and saves. A later session, with Call of the Wild and
    /// Proper Flanking 2 installed, loads that save in a fresh process and records what the holder owns: the fallback fact
    /// and its source, the provider's canonical fact, effective Quick Draw, the provider's own Quick Draw prerequisite, and
    /// the module's resolved mode.
    /// </summary>
    internal sealed partial class DeedLifecycleProbe
    {
        private IEnumerator<object> DualPistolTransitionSetup()
        {
            var row = new JObject();
            Record["transitionSetup"] = row;
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var fallback = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw);
            row["providerInstalled"] = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw) != null;
            row["mode"] = Convert.ToString(Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime").GetProperty("Mode", Any)?.GetValue(null, null));
            row["fallbackFound"] = fallback != null;
            if (fallback != null && !main.Descriptor.HasFact(fallback)) main.Descriptor.Progression.Features.AddFeature(fallback);
            yield return GameSeconds(0.3);
            row["mainHoldsFallback"] = fallback != null && main.Descriptor.HasFact(fallback);
            row["effectiveQuickDraw"] = (bool)Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime")
                .GetMethod("HasQuickDraw", Any).Invoke(null, new object[] { main.Descriptor });
            row["mainCharacter"] = main.CharacterName;
        }

        private IEnumerator<object> DualPistolTransitionCheck()
        {
            var row = new JObject();
            Record["transitionCheck"] = row;
            yield return GameSeconds(0.5);
            UnitEntityData main = Game.Instance.Player.MainCharacter.Value;
            var fallback = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(FallbackQuickDraw);
            var provider = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(ProviderQuickDraw);
            Type runtime = Product("KingmakerGunslinger.QuickDraw.QuickDrawRuntime");
            row["mainCharacter"] = main.CharacterName;
            row["providerInstalled"] = provider != null;
            row["mode"] = Convert.ToString(runtime.GetProperty("Mode", Any)?.GetValue(null, null));
            Feature held = fallback == null ? null : main.Descriptor.Progression.Features.Enumerable.FirstOrDefault(f => f.Blueprint == fallback);
            row["holdsFallback"] = held != null;
            row["fallbackSource"] = held == null || held.Source == null ? null : Convert.ToString(held.Source);
            row["holdsProviderFact"] = provider != null && main.Descriptor.HasFact(provider);
            row["quickDrawFacts"] = new JArray(main.Descriptor.Progression.Features.Enumerable
                .Where(f => f.Blueprint == fallback || f.Blueprint == provider).Select(f => f.Blueprint.name + "#rank" + f.Rank));
            row["effectiveQuickDraw"] = (bool)runtime.GetMethod("HasQuickDraw", Any).Invoke(null, new object[] { main.Descriptor });
            var aldori = ResourcesLibrary.GetBlueprints<BlueprintFeature>()
                .FirstOrDefault(f => f != null && f.name == "AldoriSwordLordQuickDrawDuelingMasteryFeature");
            PrerequisiteFeature prerequisite = aldori == null || provider == null ? null : aldori.GetComponents<PrerequisiteFeature>()
                .FirstOrDefault(p => p.Feature == provider);
            row["providerPrerequisiteFound"] = prerequisite != null;
            row["providerPrerequisitePasses"] = prerequisite != null && prerequisite.Check(null, main.Descriptor, null);
            // Removing the fallback (as a respec would) removes the provider equivalence with it.
            if (held != null)
            {
                main.Descriptor.Progression.Features.RemoveFact(held);
                yield return GameSeconds(0.3);
                row["providerFactAfterFallbackRemoved"] = provider != null && main.Descriptor.HasFact(provider);
                row["effectiveAfterFallbackRemoved"] = (bool)runtime.GetMethod("HasQuickDraw", Any).Invoke(null, new object[] { main.Descriptor });
                main.Descriptor.Progression.Features.AddFeature(fallback);
                yield return GameSeconds(0.3);
                row["providerFactAfterReapplication"] = provider != null && main.Descriptor.HasFact(provider);
                row["effectiveAfterReapplication"] = (bool)runtime.GetMethod("HasQuickDraw", Any).Invoke(null, new object[] { main.Descriptor });
            }
        }
    }
}
