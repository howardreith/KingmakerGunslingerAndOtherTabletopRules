using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerGunslinger.Development;

namespace KingmakerGunslinger.DomainTests
{
    internal static class TimedAnswersTests
    {
        // An ability as far as this matters: a component array, and an action list inside one of the components.
        private sealed class Part { internal List<string> Actions = new List<string>(); }
        private sealed class Ability { internal Part[] Parts; }

        internal static void AnEditInPlaceIsSeen()
        {
            int walks = 0;
            var answers = new TimedAnswers<Ability, bool>(ability => ability.Parts, ability => { walks++; return ability.Parts.Any(part => part.Actions.Contains("strike")); }, 60);
            var first = new Ability { Parts = new[] { new Part() } };
            for (int frame = 100; frame < 160; frame++) Assertions.False(answers.Kept(first, frame), "no strike");
            Assertions.Equal(1, walks, "one walk in sixty frames");

            // Inside the same array and the same component: nothing outside changes.
            first.Parts[0].Actions.Add("strike");
            Assertions.False(answers.Kept(first, 159), "what is only shown may be a moment old");
            Assertions.True(answers.Fresh(first, 159), "what acts on it is not");
            Assertions.True(answers.Kept(first, 160), "and shows it from then on");
            first.Parts[0] = new Part();
            Assertions.True(answers.Kept(first, 218), "a component replaced within the array");
            Assertions.False(answers.Kept(first, 219), "is seen when the answer is due");

            first.Parts = new[] { new Part { Actions = { "strike" } } };
            Assertions.True(answers.Kept(first, 219), "a new array is seen at once");
            int before = walks;
            Assertions.True(answers.Kept(first, 3), "a frame counter that starts again");
            Assertions.Equal(before + 1, walks, "keeps nothing for good");
            answers.Forget();
            answers.Kept(first, 4);
            Assertions.Equal(before + 2, walks, "and nothing after a new publication");

            var failing = new TimedAnswers<Ability, bool>(ability => ability.Parts, ability => { throw new InvalidOperationException("probe"); }, 60);
            for (int time = 0; time < 2; time++)
            {
                bool failed = false;
                try { failing.Kept(first, 5); }
                catch (InvalidOperationException) { failed = true; }
                Assertions.True(failed, "a failed walk leaves no answer");
            }
        }
    }
}
