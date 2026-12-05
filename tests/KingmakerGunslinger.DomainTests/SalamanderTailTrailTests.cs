using System;
using System.IO;
using System.Linq;
using KingmakerGunslinger.Summoning;

namespace KingmakerGunslinger.DomainTests
{
    internal static class SalamanderTailTrailTests
    {
        // The shipped original rest shape (generate_human_salamander.py REST),
        // renderer axes; the unit faces +z, so the coil lies behind it.
        private static readonly float[][] Rest =
        {
            new[] { 0f, .29f, 0f }, new[] { -.45f, .27f, -.40f }, new[] { -.78f, .25f, -.95f },
            new[] { -.50f, .23f, -1.52f }, new[] { .15f, .22f, -1.60f }, new[] { .72f, .21f, -1.27f },
            new[] { .82f, .19f, -.66f }, new[] { .46f, .17f, -.30f }, new[] { .20f, .155f, -.67f },
            new[] { .22f, .14f, -1.05f }, new[] { .52f, .13f, -1.12f },
        };

        private static SalamanderTailTrail Laid(double x, double z)
        {
            var trail = new SalamanderTailTrail(Rest);
            trail.Seed(Rest.Select(point => new double[] { point[0] + x, point[2] + z }).ToArray());
            return trail;
        }

        internal static void TheRestCoilIsLaidExactly()
        {
            var trail = Laid(10, -4);
            double[][] points = trail.Points(0, 0);
            for (int i = 0; i < Rest.Length; i++)
                Assertions.True(Math.Abs(points[i][0] - (Rest[i][0] + 10)) < 1e-5 && Math.Abs(points[i][1] - (Rest[i][2] - 4)) < 1e-5,
                    "The laid trail reproduces the authored coil before any travel (point " + i + ").");
            Assertions.Equal(0d, trail.Travelled, "No travel before the waist moves.");
        }

        internal static void ATurnInPlaceLeavesTheCoil()
        {
            var trail = Laid(0, 0);
            double[][] before = trail.Points(0, 0);
            for (int frame = 0; frame < 30; frame++) trail.Advance(0, 0);
            double[][] after = trail.Points(0, 0);
            for (int i = 0; i < before.Length; i++)
                Assertions.True(Math.Abs(before[i][0] - after[i][0]) < 1e-9 && Math.Abs(before[i][1] - after[i][1]) < 1e-9,
                    "A waist that turns without travelling leaves every coil point where it lies.");
        }

        internal static void LaidTailDoesNotSkateSideways()
        {
            // Walk forward 9 m at 3 m/s in 30 Hz frames, then turn 90 degrees and
            // walk on. Every tail point past the waist ramp stays on the path laid
            // in the previous frame: it slides along the tail's own curve and
            // never across it.
            var trail = Laid(0, 0);
            double x = 0, z = 0, step = .1;
            double[][] previousPath = trail.Path();
            double worst = 0, travelInWindow = 0;
            for (int frame = 0; frame < 160; frame++)
            {
                if (frame < 90) z += step; else x += step;
                trail.Advance(x, z);
                double[][] current = trail.Points(0, 0);
                if (trail.Travelled > trail.Length + 1.5)
                {
                    travelInWindow += step;
                    for (int i = 1; i < current.Length; i++)
                        if (trail.Arc(i) >= .35 * trail.Length)
                            worst = Math.Max(worst, DistanceToPath(current[i], previousPath));
                }
                previousPath = trail.Path();
            }
            Assertions.True(travelInWindow > 3, "The window covers several metres of fully laid travel, including the turn.");
            Assertions.True(worst < .005,
                "Laid tail points stay on the previously laid path to within 5 mm per 10 cm step (worst " + worst.ToString("0.####") + " m).");
        }

        private static double DistanceToPath(double[] point, double[][] path)
        {
            double best = double.MaxValue;
            for (int i = 1; i < path.Length; i++)
            {
                double ax = path[i - 1][0], az = path[i - 1][1], bx = path[i][0] - ax, bz = path[i][1] - az;
                double length = bx * bx + bz * bz;
                double u = length < 1e-12 ? 0 : Math.Max(0, Math.Min(1, ((point[0] - ax) * bx + (point[1] - az) * bz) / length));
                double dx = point[0] - (ax + bx * u), dz = point[1] - (az + bz * u);
                best = Math.Min(best, Math.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }

        internal static void TheTailNeitherStretchesNorRunsOut()
        {
            var trail = Laid(0, 0);
            double z = 0;
            for (int frame = 0; frame < 120; frame++) { z += .1; trail.Advance(0, z); }
            double[][] points = trail.Points(SalamanderTailGait.IdleAmplitude, 1.3);
            for (int i = 1; i < points.Length; i++)
            {
                double chord = Math.Sqrt(Math.Pow(points[i][0] - points[i - 1][0], 2) + Math.Pow(points[i][1] - points[i - 1][1], 2));
                double arc = trail.Arc(i) - trail.Arc(i - 1);
                Assertions.True(chord <= 1.03 * arc && chord >= .85 * arc,
                    "Tail segment " + i + " keeps its authored plan length (chord " + chord.ToString("0.###") + ", arc " + arc.ToString("0.###") + ").");
            }
            double extent = z - points.Min(point => point[1]);
            Assertions.True(extent < trail.Length - .5 && extent > .5 * trail.Length,
                "The serpentine path keeps the trailing extent shorter than the tail itself (" + extent.ToString("0.##") + " m).");
            // 12 m walked, one vertex per 10 cm step: untrimmed that is about 130.
            // Trimmed, the path keeps the tail length plus the margin plus at
            // most one more segment.
            int bound = (int)Math.Ceiling((trail.Length + SalamanderTailTrail.Margin) / .1) + 2;
            Assertions.True(trail.LaidVertices <= bound,
                "Laid path beyond the tail tip is trimmed (" + trail.LaidVertices + " vertices, bound " + bound + ").");
        }

        // The 9 m out-and-back through the production trail at one cadence:
        // worst segment chord / authored length, largest single-update point
        // move, and that move per 10 cm of waist travel.
        // Walks the legs (signed metres along z) at one step per update and
        // returns { worst segment chord / authored length, largest one-update
        // point move, that move per 10 cm of waist travel, largest one-update
        // move of the rendered tip (point 9 plus the authored last segment
        // along 9->10, as the bones draw it), folds formed }.
        private static double[] Walk(double step, params double[] legs)
        {
            var trail = Laid(0, 0);
            double z = 0, worst = double.MaxValue, jump = 0, tipJump = 0;
            double[][] previous = null; double[] previousTip = null;
            foreach (double leg in legs)
            {
                int updates = (int)Math.Round(Math.Abs(leg) / step);
                for (int update = 0; update < updates; update++)
                {
                    z += Math.Sign(leg) * step;
                    trail.Advance(0, z);
                    double[][] points = trail.Points(0, 0);
                    for (int i = 1; i < points.Length; i++)
                        worst = Math.Min(worst, Math.Sqrt(Math.Pow(points[i][0] - points[i - 1][0], 2) + Math.Pow(points[i][1] - points[i - 1][1], 2)) /
                            (trail.Arc(i) - trail.Arc(i - 1)));
                    double last = trail.Arc(10) - trail.Arc(9), dx = points[10][0] - points[9][0], dz = points[10][1] - points[9][1], span = Math.Sqrt(dx * dx + dz * dz);
                    double[] tip = span < 1e-9 ? points[10] : new[] { points[9][0] + dx / span * last, points[9][1] + dz / span * last };
                    if (previous != null)
                    {
                        for (int i = 0; i < points.Length; i++)
                            jump = Math.Max(jump, Math.Sqrt(Math.Pow(points[i][0] - previous[i][0], 2) + Math.Pow(points[i][1] - previous[i][1], 2)));
                        tipJump = Math.Max(tipJump, Math.Sqrt(Math.Pow(tip[0] - previousTip[0], 2) + Math.Pow(tip[1] - previousTip[1], 2)));
                    }
                    previous = points; previousTip = tip;
                }
            }
            return new[] { worst, jump, jump * .1 / step, tipJump, trail.FoldsFormed };
        }

        private static string Round3(double value) { return value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }

        internal static void TheCoilDoesNotPinchWhenTheWaistRetraces()
        {
            // The straight 9 m out-and-back at 10, 5 and 2.5 cm per update, and,
            // because the serpentine phase at the turnaround changes the fold, the
            // same reversal with its turnaround at eight points of a serpentine
            // wavelength, plus four back-to-back 4 m reversals at each of those
            // points (each new fold forming with older folds still in the tail).
            // Before the wave fade some of these pinched a segment to 0.01 of its
            // length and swung the rendered tip 0.58 m in one update.
            var steps = new[] { .1, .05, .025 };
            var worstByStep = new double[steps.Length];
            for (int s = 0; s < steps.Length; s++)
            {
                double step = steps[s];
                double[] straight = Walk(step, 9, -9);
                Console.WriteLine("salamander-retrace cadence=" + Round3(step) + " worstSegment=" + Round3(straight[0]) + " largestJump=" + Round3(straight[1]) +
                    " jumpPer10cm=" + Round3(straight[2]) + " renderedTipJump=" + Round3(straight[3]));
                Assertions.Equal(1.0, straight[4], "The straight retrace at " + step + " m per update forms one fold.");
                double worst = double.MaxValue, per10 = 0, tip = 0;
                for (int k = 0; k < 8; k++)
                {
                    double single = 9 + k * .25, repeat = 4 + k * .25;
                    foreach (double[] result in new[] { Walk(step, single, -single), Walk(step, repeat, -repeat, repeat, -repeat, repeat) })
                    {
                        worst = Math.Min(worst, result[0]); per10 = Math.Max(per10, result[2]); tip = Math.Max(tip, result[3]);
                    }
                    Assertions.Equal(4.0, Walk(step, repeat, -repeat, repeat, -repeat, repeat)[4], "Four reversals form four folds.");
                }
                worstByStep[s] = worst;
                Console.WriteLine("salamander-retrace-sweep cadence=" + Round3(step) + " worstSegment=" + Round3(worst) + " jumpPer10cm=" + Round3(per10) +
                    " renderedTipJump=" + Round3(tip));
                Assertions.True(worst >= .35, "At " + step + " m per update no reversal phase pinches a segment below 0.35 of its authored length (worst " + Round3(worst) + ").");
                Assertions.True(per10 <= .5, "At " + step + " m per update no tail point moves more than 0.5 m per 10 cm of waist travel (" + Round3(per10) + ").");
                Assertions.True(tip <= .3, "At " + step + " m per update the rendered tip never swings more than 0.3 m in one update (" + Round3(tip) + ").");
            }
            Assertions.True(worstByStep.Max() - worstByStep.Min() <= .1, "The worst compression agrees within 0.1 across 10, 5 and 2.5 cm per update.");
        }

        internal static void AnEnlargedTailLaysTheSameShapeLarger()
        {
            // At view scale 1.5 the same walk, 1.5 times as long, lays the same
            // coil 1.5 times larger: the authored rest points scale, and so do
            // the spacing, serpentine, entry and margin.
            const double scale = 1.5;
            var small = Laid(0, 0);
            var large = new SalamanderTailTrail(Rest, scale);
            large.Seed(Rest.Select(point => new double[] { point[0] * scale, point[2] * scale }).ToArray());
            double[][] seeded = large.Points(0, 0);
            for (int i = 0; i < Rest.Length; i++)
                Assertions.True(Math.Abs(seeded[i][0] - Rest[i][0] * scale) < 1e-5 && Math.Abs(seeded[i][1] - Rest[i][2] * scale) < 1e-5,
                    "The enlarged coil is laid at its scaled authored rest point " + i + ".");
            Assertions.True(Math.Abs(large.Length - scale * small.Length) < 1e-9, "The enlarged tail's arc length scales.");
            double z = 0;
            for (int frame = 0; frame < 120; frame++)
            {
                z += .1;
                small.Advance(0, z); large.Advance(0, z * scale);
            }
            double[][] a = small.Points(SalamanderTailGait.IdleAmplitude, .7), b = large.Points(SalamanderTailGait.IdleAmplitude * scale, .7);
            for (int i = 0; i < a.Length; i++)
                Assertions.True(Math.Abs(b[i][0] - scale * a[i][0]) < 1e-6 && Math.Abs(b[i][1] - scale * a[i][1]) < 1e-6,
                    "After travel, enlarged point " + i + " is the ordinary point scaled.");
            Assertions.Throws<ArgumentOutOfRangeException>(() => new SalamanderTailTrail(Rest, 0), "A positive view scale.");
            Assertions.Throws<ArgumentOutOfRangeException>(() => new SalamanderTailTrail(Rest, double.NaN), "A finite view scale.");
        }

        // A straight lead-in along +z, then 5 m at the given turn (degrees, to
        // either side). Returns { worst segment ratio, largest move per 10 cm,
        // largest rendered-tip move, turn events }.
        private static double[] Corner(double step, double first, double degrees, int side)
        {
            var trail = Laid(0, 0);
            double x = 0, z = 0, worst = double.MaxValue, per10 = 0, tipJump = 0;
            double[][] previous = null; double[] previousTip = null;
            double heading = side * degrees * Math.PI / 180;
            int lead = (int)Math.Round(first / step), after = (int)Math.Round(5 / step);
            for (int update = 0; update < lead + after; update++)
            {
                if (update < lead) z += step; else { x += Math.Sin(heading) * step; z += Math.Cos(heading) * step; }
                trail.Advance(x, z);
                double[][] points = trail.Points(0, 0);
                for (int i = 1; i < points.Length; i++)
                    worst = Math.Min(worst, Math.Sqrt(Math.Pow(points[i][0] - points[i - 1][0], 2) + Math.Pow(points[i][1] - points[i - 1][1], 2)) /
                        (trail.Arc(i) - trail.Arc(i - 1)));
                double last = trail.Arc(10) - trail.Arc(9), dx = points[10][0] - points[9][0], dz = points[10][1] - points[9][1], span = Math.Sqrt(dx * dx + dz * dz);
                double[] tip = span < 1e-9 ? points[10] : new[] { points[9][0] + dx / span * last, points[9][1] + dz / span * last };
                if (previous != null)
                {
                    for (int i = 0; i < points.Length; i++)
                        per10 = Math.Max(per10, Math.Sqrt(Math.Pow(points[i][0] - previous[i][0], 2) + Math.Pow(points[i][1] - previous[i][1], 2)) * .1 / step);
                    tipJump = Math.Max(tipJump, Math.Sqrt(Math.Pow(tip[0] - previousTip[0], 2) + Math.Pow(tip[1] - previousTip[1], 2)));
                }
                previous = points; previousTip = tip;
            }
            return new[] { worst, per10, tipJump, trail.TurnsFormed };
        }

        internal static void SharpCornersNeitherPinchNorSwingTheTip()
        {
            // Commanded turns are corners in the waist's path. Without the corner
            // event, 90-135 degree corners pinched a segment to 0.05-0.09 of its
            // length and swung the rendered tip about 0.5 m in one update.
            foreach (double step in new[] { .1, .05, .025 })
            {
                double worst = double.MaxValue, per10 = 0, tip = 0;
                foreach (double degrees in new[] { 90.0, 110, 120, 135, 150, 165 })
                    foreach (int side in new[] { 1, -1 })
                        foreach (double first in new[] { 6, 6.75, 7.5 })
                        {
                            double[] result = Corner(step, first, degrees, side);
                            worst = Math.Min(worst, result[0]); per10 = Math.Max(per10, result[1]); tip = Math.Max(tip, result[2]);
                            Assertions.Equal(1.0, result[3], "A " + degrees + " degree corner at " + step + " m per update is one turn event.");
                        }
                Console.WriteLine("salamander-corner-sweep cadence=" + Round3(step) + " worstSegment=" + Round3(worst) + " jumpPer10cm=" + Round3(per10) + " renderedTipJump=" + Round3(tip));
                Assertions.True(worst >= .35, "At " + step + " m per update no corner pinches a segment below 0.35 (worst " + Round3(worst) + ").");
                Assertions.True(per10 <= .5, "At " + step + " m per update no point moves more than 0.5 m per 10 cm at a corner (" + Round3(per10) + ").");
                Assertions.True(tip <= .3, "At " + step + " m per update the rendered tip swings at most 0.3 m at a corner (" + Round3(tip) + ").");
            }
            // A gradual curve (a 1.5 m radius quarter turn) is not an event.
            var curve = Laid(0, 0);
            double cx = 0, cz = 0, h = 0;
            for (int update = 0; update < 120; update++)
            {
                if (update >= 60 && update < 84) h += .1 / 1.5;
                cx += Math.Sin(h) * .1; cz += Math.Cos(h) * .1; curve.Advance(cx, cz);
            }
            Assertions.Equal(0, curve.TurnsFormed, "A 1.5 m radius curve forms no turn event.");
        }

        internal static void TheCoilHoldsStillWhenTheWaistStopsMidFold()
        {
            // Out 9 m, back 0.6 m (mid-fold), then the waist stands still: the
            // fold's shape depends only on the return travel, so further updates
            // at the same position move no point.
            var trail = Laid(0, 0);
            double z = 0;
            for (int frame = 0; frame < 90; frame++) { z += .1; trail.Advance(0, z); }
            // 10 cm back: inside the fold's 0.2 m ramp, so the fold is still forming.
            for (int frame = 0; frame < 4; frame++) { z -= .025; trail.Advance(0, z); }
            Assertions.Equal(1, trail.FoldsFormed, "The retrace formed its fold.");
            Assertions.True(trail.Folding, "The waist stops while the fold is still ramping in.");
            double[][] before = trail.Points(0, 0);
            for (int frame = 0; frame < 30; frame++) trail.Advance(0, z);
            double[][] after = trail.Points(0, 0);
            double moved = 0;
            for (int i = 0; i < before.Length; i++)
                moved = Math.Max(moved, Math.Sqrt(Math.Pow(after[i][0] - before[i][0], 2) + Math.Pow(after[i][1] - before[i][1], 2)));
            Assertions.True(moved < 1e-9, "Thirty stationary updates mid-fold move no tail point (moved " + moved + " m).");
        }

        internal static void TheRestCoilIsNotALegToReverse()
        {
            // Leaving the rest coil in any direction is a departure, not a reversal
            // against the coil's own authored heading.
            foreach (double angle in new[] { 0.0, 90, 180, 270 })
            {
                var trail = Laid(0, 0);
                trail.Advance(0, 0);
                double radians = angle * Math.PI / 180, x = 0, z = 0;
                for (int frame = 0; frame < 40; frame++) { x += Math.Sin(radians) * .1; z += Math.Cos(radians) * .1; trail.Advance(x, z); }
                Assertions.Equal(0, trail.TurnsFormed, "Leaving the rest coil at " + angle + " degrees forms no turn event.");
            }
            // A new lay starts its own counts.
            var relaid = Laid(0, 0);
            double rz = 0;
            for (int frame = 0; frame < 90; frame++) { rz += .1; relaid.Advance(0, rz); }
            for (int frame = 0; frame < 20; frame++) { rz -= .1; relaid.Advance(0, rz); }
            Assertions.Equal(1, relaid.FoldsFormed, "The retrace formed one fold.");
            relaid.Seed(Rest.Select(point => new double[] { point[0], point[2] + rz }).ToArray());
            Assertions.True(relaid.FoldsFormed == 0 && relaid.TurnsFormed == 0, "Laying the coil again clears its counts.");
        }

        internal static void PausedRelocationAndStoreysArePlacementsAndHolds()
        {
            Assertions.False(SalamanderTailGait.IsPlacement(.2f, 0f, false), "An ordinary frame's 0.2 m is travel.");
            Assertions.True(SalamanderTailGait.IsPlacement(1.6f, 0f, false), "A jump beyond 1.5 m is a placement.");
            Assertions.True(SalamanderTailGait.IsPlacement(.8f, 0f, true), "A 0.8 m move on the first frame after a pause is a placement (relocated while paused).");
            Assertions.True(SalamanderTailGait.IsPlacement(0f, 3f, true), "A paused move to another storey at the same plan position is a placement.");
            Assertions.False(SalamanderTailGait.IsPlacement(.15f, .02f, true), "One frame of ordinary walking, seen on the first resumed update, is travel.");
            Assertions.False(SalamanderTailGait.IsPlacement(.2f, 3f, false), "Height alone is never a placement while unpaused (slopes, stairs).");
            Assertions.True(SalamanderTailGait.SameStorey(10f, 10.4f, 1f), "A 0.4 m step between neighbours is the same storey.");
            Assertions.False(SalamanderTailGait.SameStorey(10f, 4f, 1f), "Ground 6 m below a bridge deck is another storey.");
            Assertions.True(SalamanderTailGait.SameStorey(10f, 11f, 2f), "The step limit scales with the view.");
            Assertions.False(SalamanderTailGait.SameStorey(10f, float.NaN, 1f), "No floor is not the same storey.");
        }

        internal static void FillMatchesPointsWithoutAllocating()
        {
            var trail = Laid(0, 0);
            double z = 0;
            for (int frame = 0; frame < 60; frame++) { z += .1; trail.Advance(.02 * frame, z); }
            double[][] points = trail.Points(SalamanderTailGait.IdleAmplitude, 2.1);
            var xs = new double[Rest.Length]; var zs = new double[Rest.Length];
            trail.Fill(SalamanderTailGait.IdleAmplitude, 2.1, xs, zs);
            for (int i = 0; i < Rest.Length; i++)
                Assertions.True(xs[i] == points[i][0] && zs[i] == points[i][1], "Fill writes exactly the points (point " + i + ").");
            Assertions.Throws<ArgumentException>(() => trail.Fill(0, 0, new double[3], zs), "Eleven-point outputs only.");
            // Measured, not inferred: thousands of fills allocate nothing (an
            // allocating fill would add hundreds of kilobytes; the counter moves
            // in allocation-context chunks, hence the small allowance).
            AppDomain.MonitoringIsEnabled = true;
            trail.Fill(SalamanderTailGait.IdleAmplitude, 2.1, xs, zs);
            long start = AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;
            for (int call = 0; call < 5000; call++) trail.Fill(SalamanderTailGait.IdleAmplitude, call * .01, xs, zs);
            long allocated = AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize - start;
            Assertions.True(allocated < 16384, "5000 fills allocate nothing measurable (" + allocated + " bytes).");
        }

        internal static void BonesTurnAboutTheVerticalWithoutRolling()
        {
            // Unity convention: a positive turn about +y takes +z toward +x.
            Assertions.True(Math.Abs(SalamanderTailTrail.HeadingTurnDegrees(0, 1, 1, 0) - 90) < 1e-9, "+z to +x is +90 degrees.");
            Assertions.True(Math.Abs(SalamanderTailTrail.HeadingTurnDegrees(0, 1, -1, 0) + 90) < 1e-9, "+z to -x is -90 degrees.");
            Assertions.True(SalamanderTailTrail.HeadingTurnDegrees(0, 1, 0, -1) == 180, "Exactly opposite headings turn a full 180 degrees, never an undefined axis.");
            Assertions.True(Math.Abs(SalamanderTailTrail.HeadingTurnDegrees(1, 1, 2, 2)) < 1e-9, "Parallel headings do not turn.");
            Assertions.True(SalamanderTailTrail.HeadingTurnDegrees(0, 0, 1, 0) == 0 && SalamanderTailTrail.HeadingTurnDegrees(1, 0, 0, 0) == 0,
                "A heading with no plan length (a vertical segment) does not turn.");
            // Rotating by the result really lands on the target heading.
            double turn = SalamanderTailTrail.HeadingTurnDegrees(-.45, -.40, .3, -.7) * Math.PI / 180;
            double x = -.45 * Math.Cos(turn) + -.40 * Math.Sin(turn), z = .45 * Math.Sin(turn) + -.40 * Math.Cos(turn);
            double length = Math.Sqrt(x * x + z * z), target = Math.Sqrt(.3 * .3 + .7 * .7);
            Assertions.True(Math.Abs(x / length - .3 / target) < 1e-9 && Math.Abs(z / length + .7 / target) < 1e-9,
                "The yaw takes the authored heading onto the laid heading.");
            Assertions.Throws<ArgumentException>(() => SalamanderTailTrail.HeadingTurnDegrees(double.NaN, 0, 1, 0), "Finite headings.");
        }

        internal static void MalformedTrailInputsAreRefused()
        {
            Assertions.Throws<ArgumentException>(() => new SalamanderTailTrail(Rest.Take(10).ToArray()), "Eleven rest points.");
            Assertions.Throws<ArgumentException>(() => new SalamanderTailTrail(Rest.Select(point => new[] { 0f, point[1], 0f }).ToArray()),
                "A tail with no plan length.");
            var trail = new SalamanderTailTrail(Rest);
            Assertions.Throws<InvalidOperationException>(() => trail.Advance(0, 0), "Travel before the coil is laid.");
            Assertions.Throws<InvalidOperationException>(() => trail.Points(0, 0), "Points before the coil is laid.");
            Assertions.Throws<ArgumentException>(() => trail.Seed(new[] { new double[] { 0, 0 } }), "Eleven placed rest points.");
            Assertions.Throws<ArgumentException>(() => trail.Seed(Rest.Select(point => new[] { double.NaN, 0d }).ToArray()), "Finite placements.");
            trail = Laid(0, 0);
            Assertions.Throws<ArgumentException>(() => trail.Advance(double.PositiveInfinity, 0), "A finite waist.");
            Assertions.Throws<ArgumentException>(() => trail.Points(double.NaN, 0), "A finite sway.");
        }

        internal static void TheAttachmentLaysTheTrailOutsideTheSlap()
        {
            string source = File.ReadAllText(Path.Combine(Environment.CurrentDirectory,
                "src", "KingmakerGunslinger", "Summoning", "SalamanderHumanVisualAttachment.cs"));
            int start = source.IndexOf("private void LateUpdate()", StringComparison.Ordinal);
            string body = source.Substring(start, source.IndexOf("private void LegacyGait(", start, StringComparison.Ordinal) - start);
            Assertions.True(body.Contains("TailAction.OwnedClipTime") && body.Contains("SlapBlendSeconds") &&
                body.Contains("_slapping = false; _trail = null;") && body.Contains("if (_slapPeakTime >= SalamanderTailAnimationPolicy.ActTime) { SlapsCompleted++; _cycleReachedContact = true; } else SlapsInterrupted++;") &&
                body.Contains("if (_cycleReachedContact) SlapsFullCycles++;") &&
                body.Contains("new SalamanderTailTrail(_tailRest, scale)") && body.Contains("_trail.Advance(waist.x, waist.z)"),
                "The trail blends into the slap and is laid at rest again, at the view's scale, when the slap ends.");
            int keep = body.IndexOf("_outPose[bone] = _tail[bone].localPosition; _outTurn[bone] = _tail[bone].localRotation;", StringComparison.Ordinal);
            Assertions.True(keep > 0 && keep < body.IndexOf("_slapping = false; _trail = null;", StringComparison.Ordinal),
                "The last slap frame shown is kept during the slap itself (the action's Stop resamples the clip's rest frame before LateUpdate sees the end).");
            Assertions.True(body.Contains("_outPose[bone] = _tail[bone].localPosition; _outTurn[bone] = _tail[bone].localRotation;") &&
                body.Contains("Vector3.Lerp(_outPose[bone], _tail[bone].localPosition, w)") && body.Contains("Quaternion.Slerp(_outTurn[bone], _tail[bone].localRotation, w)"),
                "When the slap ends, the pose blends from the clip's last frame into the re-laid coil instead of snapping.");
            Assertions.True(body.Contains("Math.Abs(_trail.Scale - scale) > .01 * _trail.Scale"),
                "A changed view scale (a size change) lays the coil again at the new scale.");
            int paused = body.IndexOf("Game.Instance.IsPaused", StringComparison.Ordinal);
            Assertions.True(paused > 0 && paused < body.IndexOf("_lastPosition = position;", StringComparison.Ordinal) &&
                paused < body.IndexOf("TailAction.OwnedClipTime", StringComparison.Ordinal),
                "A paused frame returns before the last position is kept, so a view moved while paused is seen as placed on resume.");
            Assertions.True(body.Contains("Quaternion.AngleAxis((float)SalamanderTailTrail.HeadingTurnDegrees(") &&
                body.Contains("Quaternion.FromToRotation(yaw * restSegment, laidSegment) * yaw"),
                "Each trail bone turns about the vertical and then pitches, so its cross-section never rolls.");
            int floorAt = source.IndexOf("private bool Floor(int slot", StringComparison.Ordinal);
            string floor = source.Substring(floorAt, source.IndexOf("internal const float FloorRequeryMeters", floorAt, StringComparison.Ordinal) - floorAt);
            Assertions.True(floor.Contains("Physics.RaycastNonAlloc(") && !floor.Contains("RaycastAll") && floor.Contains("_floorY[slot]"),
                "The floor query is the cached, non-allocating ray.");
            Assertions.True(body.Contains("_trail.Fill(") && !body.Contains("_trail.Points(") && !body.Contains("RaycastAll"),
                "Each frame fills preallocated points; the floor uses the cached non-allocating ray.");
            Assertions.False(body.Contains("Body.bones") || body.Contains("_view.transform.position =") ||
                body.Contains("AnimationManager") || body.Contains("_player") || body.Contains("Corpulence"),
                "It touches no native bone, unit position, animation manager, slap player or collision.");
        }
    }
}
