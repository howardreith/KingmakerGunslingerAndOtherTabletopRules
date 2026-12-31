using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerGunslinger.ElementalRaces
{
    internal static class CharacterTraitCanonicalAdmission
    {
        // A complete immutable identity snapshot is inspected before any
        // Unity object is allocated or any host selection is changed.
        internal static T[] Resolve<T>(Func<CharacterTraitNode,T> lookup,
            Func<CharacterTraitNode,T,bool> validate, Func<IList<T>> library=null) where T : class
        {
            if(lookup==null || validate==null) throw new ArgumentNullException("canonicalAdmission");
            var nodes=ElementalCharacterTraitCatalog.Nodes();
            var existing=nodes.Select(lookup).ToArray();
            if(existing.All(v=>v==null)) return null;
            if(existing.Any(v=>v==null)) throw new InvalidOperationException("Partial stable character-trait graph.");
            // The library is walked once for all the nodes, and only when the
            // first node has passed its own checks.
            int[] references=null;
            for(int i=0;i<nodes.Length;i++)
                if(!validate(nodes[i],existing[i]) || library!=null &&
                    (references ?? (references=CountReferences(library(),existing)))[i]!=1)
                    throw new InvalidOperationException("Foreign or malformed canonical identity: "+nodes[i].Symbol);
            return existing;
        }

        // How often each wanted object occurs, in one walk.
        internal static int[] CountReferences<T>(IList<T> library, T[] wanted) where T : class
        {
            if(library==null || wanted==null) throw new ArgumentNullException("library");
            var counts=new int[wanted.Length];
            for(int i=0;i<library.Count;i++)
            {
                T value=library[i];
                if(value==null) continue;
                for(int j=0;j<wanted.Length;j++) if(ReferenceEquals(value,wanted[j])) counts[j]++;
            }
            return counts;
        }
    }
}
