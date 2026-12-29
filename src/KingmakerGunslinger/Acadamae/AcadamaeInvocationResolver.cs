using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Acadamae
{
    /// <summary>
    /// What the resolver asks of the engine. The members in the second group follow the ability's whole conversion chain, or can
    /// through another mod's patch, so they are asked only once the chain is known to end.
    /// </summary>
    internal interface IAcadamaeEngine<TAbility, TBook, TSlot>
    {
        TAbility ConvertedFrom(TAbility ability);
        TBook Spellbook(TAbility ability);
        bool IsSpontaneous(TBook book);
        bool HasBlueprint(TAbility ability);
        bool SameBlueprint(TAbility left, TAbility right);
        bool Summons(TAbility ability);
        TSlot BoundSlot(TAbility ability);
        void Bind(TAbility ability, TSlot slot);
        /// <summary>The spell in a slot that can still be cast, or null.</summary>
        TAbility ReadySpell(TSlot slot);
        IEnumerable<TSlot> MemorizedSlots(TBook book, int level);

        int SpellLevel(TAbility ability);
        bool RequiresFullRound(TAbility ability);
    }

    /// <summary>The spell that an ability finally stands for, and the prepared slot that pays for it.</summary>
    internal sealed class AcadamaeInvocation<TAbility, TBook, TSlot>
    {
        internal readonly List<TAbility> Chain = new List<TAbility>(2);
        internal AcadamaeChainState ChainState;
        internal TAbility Canonical;
        internal TBook Spellbook;
        internal TSlot Slot;
        internal int SpellLevel = -1;
        internal bool IsPrepared;
        internal bool IsSummoning;
        internal string SlotResolution = "none";

        /// <summary>
        /// False when the chain was not followed to its end: it is a cycle, or longer than the bound, where a cycle may still
        /// come. Such an ability has no level, no slot and no accelerated cast, and nothing that follows its chain may be asked.
        /// </summary>
        internal bool IsResolved { get { return ChainState == AcadamaeChainState.Complete && !ReferenceEquals(Canonical, null); } }
    }

    internal sealed class AcadamaeInvocationResolver<TAbility, TBook, TSlot>
        where TAbility : class where TBook : class where TSlot : class
    {
        private readonly IAcadamaeEngine<TAbility, TBook, TSlot> _engine;
        private readonly Func<TAbility, TAbility> _source;

        internal AcadamaeInvocationResolver(IAcadamaeEngine<TAbility, TBook, TSlot> engine)
        {
            _engine = engine ?? throw new ArgumentNullException("engine");
            _source = engine.ConvertedFrom;
        }

        internal AcadamaeInvocation<TAbility, TBook, TSlot> Resolve(TAbility ability)
        {
            var result = new AcadamaeInvocation<TAbility, TBook, TSlot>();
            if (ReferenceEquals(ability, null)) return result;
            List<TAbility> chain = result.Chain;
            result.ChainState = AcadamaeConversionChain.Collect(ability, _source, chain);
            // The first links say nothing about the spell at the end of a chain that was not followed to it.
            if (result.ChainState != AcadamaeChainState.Complete) return result;
            foreach (TAbility link in chain)
            {
                if (result.Spellbook == null) result.Spellbook = _engine.Spellbook(link);
                if (!_engine.HasBlueprint(link)) continue;
                result.Canonical = link;
                result.IsSummoning = result.IsSummoning || _engine.Summons(link);
            }
            if (ReferenceEquals(result.Canonical, null)) result.Canonical = ability;
            result.SpellLevel = _engine.SpellLevel(result.Canonical);
            if (result.Spellbook == null || _engine.IsSpontaneous(result.Spellbook)) return result;

            foreach (TAbility source in chain)
            {
                TSlot candidate = _engine.BoundSlot(source);
                if (!Pays(candidate, result.Spellbook, chain)) continue;
                result.Slot = candidate;
                result.SlotResolution = "converted-chain-param";
                break;
            }
            if (result.Slot == null) FindMemorized(result, chain);
            if (result.Slot != null)
            {
                result.Canonical = _engine.ReadySpell(result.Slot);
                result.SpellLevel = _engine.SpellLevel(result.Canonical);
                result.IsPrepared = true;
            }
            return result;
        }

        private void FindMemorized(AcadamaeInvocation<TAbility, TBook, TSlot> result, List<TAbility> chain)
        {
            int askedLevels = 0;
            foreach (TAbility link in chain)
            {
                int level = _engine.SpellLevel(link);
                if (level < 0 || level > 10 || (askedLevels & (1 << level)) != 0) continue;
                askedLevels |= 1 << level;
                foreach (TSlot candidate in _engine.MemorizedSlots(result.Spellbook, level))
                {
                    if (!Pays(candidate, result.Spellbook, chain)) continue;
                    result.Slot = candidate;
                    result.SlotResolution = "memorized-blueprint-identity";
                    return;
                }
            }
        }

        // The slot's present spell decides, so one that has been prepared anew with another spell no longer pays for this one.
        private bool Pays(TSlot slot, TBook book, List<TAbility> chain)
        {
            TAbility spell = slot == null ? null : _engine.ReadySpell(slot);
            if (ReferenceEquals(spell, null) || !_engine.HasBlueprint(spell)) return false;
            bool same = false, link = false;
            foreach (TAbility current in chain)
            {
                link = link || ReferenceEquals(current, spell);
                same = same || _engine.HasBlueprint(current) && _engine.SameBlueprint(current, spell);
            }
            // Another object of the same spell has a chain of its own. Its level is asked for next, so that chain has to end as well.
            return same && (link || AcadamaeConversionChain.Collect(spell, _source, new List<TAbility>(2)) == AcadamaeChainState.Complete) &&
                ReferenceEquals(_engine.Spellbook(spell), book);
        }

        /// <summary>
        /// For an ordered cast: binds the slot that pays for it when the mode is on and nothing is bound yet, and then asks whether
        /// the cast takes a full round. An ability whose chain does not end gets neither a slot nor a question.
        /// </summary>
        internal AcadamaeInvocation<TAbility, TBook, TSlot> ResolveForCast(TAbility ability, bool modeActive, out bool fullRound)
        {
            fullRound = false;
            AcadamaeInvocation<TAbility, TBook, TSlot> invocation = Resolve(ability);
            if (!invocation.IsResolved) return invocation;
            // The slot is bound for every prepared spell in this mode, not only for a summon.
            if (modeActive && _engine.BoundSlot(ability) == null && invocation.IsPrepared)
            {
                _engine.Bind(ability, invocation.Slot);
                invocation = Resolve(ability);
            }
            fullRound = _engine.RequiresFullRound(ability);
            return invocation;
        }
    }
}
