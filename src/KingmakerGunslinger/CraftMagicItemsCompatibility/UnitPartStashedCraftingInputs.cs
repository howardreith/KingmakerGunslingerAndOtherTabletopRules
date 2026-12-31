using System.Collections.Generic;
using System.Linq;
using Kingmaker.UnitLogic;
using Newtonsoft.Json;

namespace KingmakerGunslinger.CraftMagicItemsCompatibility
{
    // Persisted native unit-part contract. Never rename this type or its JSON members.
    // It belongs to one save: whatever is not written down again for the next save is dropped.
    public sealed class UnitPartStashedCraftingInputs : UnitPart
    {
        [JsonProperty] private List<StashedProjectInput> m_Inputs =
            new List<StashedProjectInput>();
        private bool _current;

        internal void Record(List<StashedProjectInput> inputs)
        {
            m_Inputs = inputs;
            _current = true;
        }

        /// <summary>The record of the loaded save. It counts once.</summary>
        internal StashedProjectInput[] Take()
        {
            StashedProjectInput[] inputs = m_Inputs == null ?
                new StashedProjectInput[0] :
                m_Inputs.Where(value => value != null).ToArray();
            m_Inputs = new List<StashedProjectInput>();
            return inputs;
        }

        public override void PreSave()
        {
            if (!_current) m_Inputs = new List<StashedProjectInput>();
            _current = false;
            base.PreSave();
        }
    }

    public sealed class StashedProjectInput
    {
        /// <summary>The project's place in its crafter's list.</summary>
        [JsonProperty] public int Project { get; internal set; }
        /// <summary>The firearm's place in the shared stash.</summary>
        [JsonProperty] public int Place { get; internal set; }
        [JsonProperty] public int StashCount { get; internal set; }
        [JsonProperty] public string Blueprint { get; internal set; }
    }
}
