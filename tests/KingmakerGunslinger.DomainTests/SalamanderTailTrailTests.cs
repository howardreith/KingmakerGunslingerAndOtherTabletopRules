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
            Assertions.True(trail.LaidVertices < 200, "Laid path beyond the tail tip is trimmed.");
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
                body.Contains("if (_slapping) { _slapping = false; _trail = null; }") &&
                body.Contains("new SalamanderTailTrail(_tailRest)") && body.Contains("_trail.Advance(waist.x, waist.z)"),
                "The trail blends into the slap and is laid at rest again when the slap ends.");
            Assertions.True(body.IndexOf("Game.Instance.IsPaused", StringComparison.Ordinal) >
                body.IndexOf("TailAction.OwnedClipTime", StringComparison.Ordinal),
                "The slap blend follows the clip; the trail itself stands still while paused.");
            Assertions.False(body.Contains("Body.bones") || body.Contains("_view.transform.position =") ||
                body.Contains("AnimationManager") || body.Contains("_player") || body.Contains("Corpulence"),
                "It touches no native bone, unit position, animation manager, slap player or collision.");
        }
    }
}
