using System;
using System.Collections.Generic;
using KingmakerGunslinger.Development;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The guard of the mounted movement hook, driven as the engine drives it: a getter that the lookup itself reads again. The
    /// area lookup is the product's own index over a real set.
    /// </summary>
    internal static class GuardedQuestionTests
    {
        private sealed class Area { internal bool Field; }

        private sealed class Engine
        {
            internal readonly HashSet<Area> Areas = new HashSet<Area>();
            internal readonly List<Exception> Reported = new List<Exception>();
            internal int Visits, Lookups, OwnerQuestions;
            internal bool LookupThrows, LookupAsks, OwnerAsks, OwnerThrows, RiderHeld = true;
            private readonly SetSelection<Area> _fields;
            private bool _asking;

            internal Engine()
            {
                _fields = new SetSelection<Area>(area =>
                {
                    Visits++;
                    if (LookupThrows) throw new InvalidOperationException("lookup");
                    if (LookupAsks) Assertions.True(CanMove(), "the inner question keeps the engine's own answer");
                    return area.Field;
                });
            }

            internal bool Asking { get { return _asking; } }

            /// <summary>The engine's getter with the hook behind it.</summary>
            internal bool CanMove(bool native = true)
            {
                bool result = native;
                if (!result || _asking) return result;
                if (GuardedQuestion.Ask(ref _asking, this, AnyField, engine => engine.Owner(), Reported.Add)) result = false;
                return result;
            }

            private bool AnyField() { Lookups++; return _fields.Any(Areas); }

            private bool Owner()
            {
                OwnerQuestions++;
                if (OwnerThrows) throw new InvalidOperationException("owner");
                if (OwnerAsks) Assertions.True(CanMove(), "the mount's own movement is asked inside");
                return RiderHeld;
            }
        }

        internal static void AFailedOrRepeatedLookupStaysInside()
        {
            var engine = new Engine();
            engine.Areas.Add(new Area { Field = true });
            Assertions.False(engine.CanMove(false), "a native refusal stays");
            Assertions.Equal(0, engine.Lookups, "a native refusal asks nothing");

            engine.LookupThrows = true;
            Assertions.True(engine.CanMove(), "a failed lookup keeps the engine's answer");
            Assertions.Equal(1, engine.Reported.Count, "the failure is reported");
            Assertions.False(engine.Asking, "the mark is taken back after a failed lookup");
            engine.LookupThrows = false;
            Assertions.False(engine.CanMove(), "the next question finds the hold");

            // A lookup that asks for movement again, as a replaced view or another mod's getter can.
            engine.Areas.Add(new Area());
            engine.LookupAsks = true;
            int before = engine.Lookups;
            Assertions.False(engine.CanMove(), "the outer question is still answered");
            Assertions.Equal(before + 1, engine.Lookups, "an inner question starts no second lookup");
            engine.LookupAsks = false;

            engine.OwnerAsks = true;
            before = engine.OwnerQuestions;
            Assertions.False(engine.CanMove(), "the pair lookup may read the movement of the mount");
            Assertions.Equal(before + 1, engine.OwnerQuestions, "without starting over");
            engine.OwnerAsks = false;

            engine.OwnerThrows = true;
            Assertions.True(engine.CanMove(), "a failed pair lookup keeps the engine's answer");
            Assertions.Equal(2, engine.Reported.Count, "it is reported as well");
            engine.OwnerThrows = false;
            Assertions.False(engine.CanMove(), "and the next question is answered");
            engine.RiderHeld = false;
            Assertions.True(engine.CanMove(), "a released rider lets the mount go at once");
        }

        internal static void AProvenEmptyAreaCostsNothingFurther()
        {
            var engine = new Engine();
            for (int i = 0; i < 40; i++) engine.Areas.Add(new Area());
            Assertions.True(engine.CanMove(), "no field, no refusal");
            Assertions.Equal(40, engine.Visits, "the first question looks at every area once");
            for (int i = 0; i < 1000; i++) engine.CanMove();
            Assertions.Equal(40, engine.Visits, "unrelated areas are not visited again");
            Assertions.Equal(0, engine.OwnerQuestions, "the pair is never looked up without a field");
            var field = new Area { Field = true };
            engine.Areas.Add(field);
            Assertions.False(engine.CanMove(), "a new field counts at once");
            engine.Areas.Remove(field);
            Assertions.True(engine.CanMove(), "and its end as well");
        }
    }
}
