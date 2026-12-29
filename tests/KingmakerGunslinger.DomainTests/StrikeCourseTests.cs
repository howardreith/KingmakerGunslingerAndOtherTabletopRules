using System;
using KingmakerGunslinger.RuntimeTesting;
using KingmakerGunslinger.Summoning;

namespace KingmakerGunslinger.DomainTests
{
    internal static class StrikeCourseTests
    {
        private const float Limit = EagleAttackLungePolicy.PreImpactLimitSeconds + EagleAttackLungePolicy.ReturnSeconds;

        private static void Near(float expected, float actual, string message)
        { Assertions.True(Math.Abs(expected - actual) < 0.0001f, message + ": " + expected + " expected, " + actual); }

        internal static void TimeAloneEndsAStrike()
        {
            // The caller asks for the weight in every frame, before it looks at the target's body.
            var course = new StrikeCourse<object>(false);
            object first = new object(), second = new object();
            Near(0f, course.Weight(5f, false), "no strike");
            course.Begin(first, 10f);
            Near(0f, course.Weight(10f, false), "the first frame");
            Assertions.True(ReferenceEquals(first, course.Target), "is not the end");
            Near(0.5f, course.Weight(10f + EagleAttackLungePolicy.ApproachSeconds / 2f, false), "half of the approach");
            Near(1f, course.Weight(10.9f, false), "waiting for the hit");
            Assertions.True(ReferenceEquals(first, course.Target), "still aimed");
            course.Weight(10f + Limit + 0.01f, false);
            Assertions.True(course.Target == null, "an interrupted strike is let go although nothing hit");

            course.Begin(first, 20f);
            Assertions.False(course.Impact(first, 20.3f), "the announced strike hits");
            Near(1f, course.Weight(20.35f, false), "the hold");
            Near(0.5f, course.Weight(20.3f + EagleAttackLungePolicy.ImpactHoldSeconds + EagleAttackLungePolicy.ReturnSeconds / 2f, false), "the return");
            Assertions.True(course.Target != null, "until it is over");
            course.Weight(20.63f, false);
            Assertions.True(course.Target == null, "then it lets go");

            Assertions.True(course.Impact(second, 30f), "a hit nobody announced begins its own strike");
            Assertions.True(course.Impact(first, 30f), "a hit on another target as well, also in the same frame");
            Assertions.True(ReferenceEquals(first, course.Target), "the last one counts");
            Near(1f, course.Weight(30f, false), "at full weight");
            course.End();
            Assertions.True(course.Target == null && course.Weight(30.01f, false) == 0f, "switching the pose off ends it");
            Assertions.True(course.Impact(first, 31f), "and nothing of it is left for the next");
        }

        internal static void AnAttachedAttackerKeepsItsPose()
        {
            var course = new StrikeCourse<object>(true);
            object target = new object();
            course.Impact(target, 0f);
            Near(1f, course.Weight(0.05f, false), "the hit");
            for (float now = 0.1f; now < 60f; now += 0.5f) Near(1f, course.Weight(now, true), "attached");
            Near(1f, course.Weight(60f, false), "the moment it lets go");
            Near(0.5f, course.Weight(60f + EagleAttackLungePolicy.ReturnSeconds / 2f, false), "the way back");
            Near(1f, course.Weight(60.15f, true), "attached again");
            Near(1f, course.Weight(70f, false), "a new release starts anew");
            course.Weight(70.3f, false);
            Assertions.True(course.Target == null, "and ends");
            course.Begin(target, 80f);
            Near(0f, course.Weight(80.01f - 0.01f, false), "this pose never showed an approach");
            Assertions.True(course.Target == null, "it waits for the hit instead");
        }

        internal static void TheFirstTwoStingsDecide()
        {
            Assertions.False(new StingContactVerdict().Passed, "nothing measured");
            var verdict = new StingContactVerdict();
            verdict.Measured(0f);
            Assertions.False(verdict.Passed, "one sting is not two");
            verdict.Measured(0.25f);
            Assertions.True(verdict.Passed, "both limits count as contact");
            verdict.NotMeasured("no-target-view");
            verdict.Measured(4f);
            Assertions.True(verdict.Passed, "later stings are recorded, not judged");
            Assertions.Equal("stings=4;bakedGaps=0,0.25,no-target-view,4", verdict.Describe(), "each sting in its order");

            foreach (Action<StingContactVerdict> bad in new Action<StingContactVerdict>[] {
                value => value.NotMeasured("no-target-view"), value => value.Measured(-1f), value => value.Measured(float.PositiveInfinity),
                value => value.Measured(float.NaN), value => value.Measured(0.2501f) })
                for (int place = 0; place < 2; place++)
                {
                    var row = new StingContactVerdict();
                    for (int sting = 0; sting < 6; sting++) if (sting == place) bad(row); else row.Measured(0.1f);
                    Assertions.False(row.Passed, "sting " + (place + 1) + " failed, and four good ones after it change nothing: " + row.Describe());
                }
        }
    }
}
