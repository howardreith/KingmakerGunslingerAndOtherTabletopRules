using System;
using System.Collections.Generic;

namespace KingmakerGunslinger.Summoning
{
    /// <summary>
    /// The Salamander's trailing coil (Tabletop follow-up Sprint 5, VIS-07).
    ///
    /// <para>The authored coil used to stay fixed in the renderer's frame while
    /// a lateral wave ran over it, so every travelled metre slid the whole coil
    /// sideways over the ground and a turn swung it rigidly around the body.
    /// Here the coil lies along a world-space path instead. The path starts as
    /// the authored rest coil, in plan view, under the waist. As the waist
    /// advances it deposits new path vertices, each with a serpentine lateral
    /// offset that depends only on the distance travelled when the vertex was
    /// laid, along the normal of the heading it was laid with (kept with the
    /// vertex, so a later fold cannot flip it). The eleven tail points sit at
    /// their authored arc lengths along the
    /// offset path. A laid vertex therefore never moves in the world beyond the
    /// waist ramp: the tail slides along its own curve, like a snake, and does
    /// not skate sideways. A turn in place leaves the path, and so the coil,
    /// where it lies.</para>
    ///
    /// <para>Where the path folds back on itself (the waist reverses over its
    /// own trail), points at authored arc lengths along the fold can lie much
    /// closer than their authored spacing, which would pinch the skinned coil.
    /// Each segment's target is therefore at least <see cref="MinimumChordRatio"/>
    /// of its authored length, pushed out along the segment's own direction. On
    /// an ordinary serpentine the chords are within a few percent of the arc,
    /// and even a sharp right-angle corner sampled mid-segment keeps about 0.71
    /// of it, above this floor: it acts only at a fold. As two points pass each
    /// other in a fold that push direction can flip, so the correction is not
    /// applied at once: each point's offset approaches its target by
    /// <see cref="CorrectionRate"/> per <see cref="CorrectionStep"/> of waist
    /// travel (not per update, so the result does not depend on the frame
    /// rate or the unit's speed), and no point snaps.</para>
    ///
    /// <para>A reversal (the waist heading back over its own trail, a turn of
    /// more than about 120 degrees between laid segments) would lay the return
    /// path on top of the outbound one: a hairpin of no width, whose points at
    /// arc lengths straddling the turnaround fall almost on top of each other.
    /// The fold is given width where it forms: the outbound leg near the
    /// turnaround moves sideways, away from the side the new leg leaves on,
    /// into a rounded U (the apex by <see cref="FoldHalfWidth"/>, the old leg by
    /// twice that, tapering to nothing over <see cref="FoldReach"/>), ramping in
    /// over the first <see cref="FoldRamp"/> of return travel and then kept in
    /// the laid vertices. A sharp corner (more than about 90 degrees) is the
    /// same event with the sideways opening scaled by how far past 90 degrees
    /// it turns; a corner the update cadence splits across vertices is found
    /// by comparing headings either side of a short gap
    /// (<see cref="CornerGap"/>).</para>
    ///
    /// <para>The serpentine wave would otherwise cross the two legs of a fold
    /// or corner at some points of the wave, so each laid vertex keeps a wave
    /// weight: the new leg fades its wave in from the turn (as the first leg
    /// does from the start), and the event tapers the old leg's wave out
    /// towards the apex over the same ramp. It depends only on travel and
    /// geometry, so it gives the same shape at any update cadence and any point
    /// of the wave, a waist that stops mid-fold leaves the coil still, and
    /// nothing moves at the instant of the turn. Gradual curves are not
    /// events and are laid exactly as before.</para>
    ///
    /// <para>All lengths scale with the view: the arc lengths come from the
    /// authored rest points times <c>scale</c>, and the spacing, serpentine,
    /// entry and margin scale with it, so an enlarged Salamander lays the same
    /// shape larger. Plan-view (x, z) arithmetic only; heights, floor queries,
    /// bones and the slap belong to the attachment. Plain arithmetic, so the
    /// domain tests compile it. Commands, collision, speed, reach and contact
    /// are untouched.</para>
    /// </summary>
    internal sealed class SalamanderTailTrail
    {
        /// <summary>Minimum travel (at scale 1) before the waist lays a new path vertex.</summary>
        internal const float Spacing = .05f;
        /// <summary>Serpentine lateral half-width of the laid path (at scale 1).</summary>
        internal const float SerpentineAmplitude = .45f;
        /// <summary>Distance travelled per full serpentine wave (at scale 1).</summary>
        internal const float SerpentineWavelength = 2f;
        /// <summary>Travel over which a newly laid path takes on its full serpentine offset (at scale 1).</summary>
        internal const float EntryMeters = .6f;
        /// <summary>Extra laid path kept beyond the tail tip (at scale 1).</summary>
        internal const float Margin = 1f;
        /// <summary>No segment of the placed coil is shorter than this share of its authored length.</summary>
        internal const double MinimumChordRatio = .6;
        /// <summary>Half the width of the U a reversal folds into (at scale 1).</summary>
        internal const double FoldHalfWidth = .15;
        /// <summary>Length of old leg (at scale 1) over which the fold's sideways move tapers to nothing.</summary>
        internal const double FoldReach = 1.5;
        /// <summary>Return travel (at scale 1) over which the fold's sideways move ramps in.</summary>
        internal const double FoldRamp = .2;
        internal const double CornerCosine = .05;
        internal const double CornerLead = .15, CornerGap = .1, CornerSpan = .15, CornerSpacing = .55;
        /// <summary>Cosine of the heading change between laid segments beyond which the waist is reversing.</summary>
        internal const double FoldCosine = -.5;
        /// <summary>Share of the remaining fold correction each point takes per update.</summary>
        internal const double CorrectionRate = .5;
        /// <summary>Waist travel (at scale 1) over which a point takes <see cref="CorrectionRate"/> of its remaining fold correction.</summary>
        internal const double CorrectionStep = .1;
        internal const double MinimumScale = .25, MaximumScale = 4;

        private readonly double[] _arc;
        private readonly double _length;
        private readonly double _scale, _spacing, _amplitude, _wavelength, _entry, _margin;
        // Laid vertices, newest first: x, z and the travel at which each was laid,
        // in preallocated arrays (no allocation per laid vertex once warm).
        private double[] _laidX = new double[64], _laidZ = new double[64], _laidTravel = new double[64], _laidShift = new double[64];
        // Each laid vertex's serpentine normal: the left of the heading it was laid with.
        private double[] _laidNormalX = new double[64], _laidNormalZ = new double[64];
        // Each laid vertex's serpentine weight (0..1): a leg fades its wave in
        // from where it began, and a fold tapers the old leg's wave out towards
        // its apex, so the U of a reversal is two plain legs that cannot cross.
        // The fold's tapering starts from _laidWaveBase, the weights at its start.
        private double[] _laidWave = new double[64], _laidWaveBase = new double[64];
        private double _waveStart, _foldWidthScale = 1, _lastFoldTravel = double.NegativeInfinity;
        private int _laidCount;
        // The fold being formed: the travel at the reversal, the apex vertex's
        // lay stamp, and the sideways direction the old leg moves.
        private bool _folding;
        private double _foldTravel, _foldStamp, _foldNormalX, _foldNormalZ;
        private double _rootX, _rootZ;
        // Waist travel at the last fold-correction update.
        private double _correctedAt;
        // Each point's current fold correction and scratch for its target.
        private readonly double[] _correctionX, _correctionZ, _heldX, _heldZ;
        // Reused per-frame buffers (the attachment calls Fill every frame).
        private double[] _baseX = new double[0], _baseZ = new double[0], _lay = new double[0];
        private double[] _pathX = new double[0], _pathZ = new double[0];

        internal SalamanderTailTrail(float[][] rest) : this(rest, 1) { }

        internal SalamanderTailTrail(float[][] rest, double scale)
        {
            if (rest == null || rest.Length != SalamanderTailGait.PointCount)
                throw new ArgumentException("Eleven original tail points are required.", "rest");
            foreach (float[] point in rest)
                if (point == null || point.Length != 3 || !Finite(point[0]) || !Finite(point[1]) || !Finite(point[2]))
                    throw new ArgumentException("Original tail points must be finite (x, y, z).", "rest");
            if (!Finite(scale) || scale < MinimumScale || scale > MaximumScale)
                throw new ArgumentOutOfRangeException("scale", "The view scale must lie in [0.25, 4].");
            _scale = scale;
            _spacing = Spacing * scale; _amplitude = SerpentineAmplitude * scale; _wavelength = SerpentineWavelength * scale;
            _entry = EntryMeters * scale; _margin = Margin * scale;
            _arc = new double[rest.Length];
            _correctionX = new double[rest.Length]; _correctionZ = new double[rest.Length];
            _heldX = new double[rest.Length]; _heldZ = new double[rest.Length];
            for (int i = 1; i < rest.Length; i++)
                _arc[i] = _arc[i - 1] + scale * Math.Sqrt(Square(rest[i][0] - rest[i - 1][0]) + Square(rest[i][2] - rest[i - 1][2]));
            _length = _arc[rest.Length - 1];
            if (_length <= 1e-6) throw new ArgumentException("The original tail has no plan-view length.", "rest");
        }

        /// <summary>Plan-view arc length of each original tail point from the waist (scaled).</summary>
        internal double Arc(int index) { return _arc[index]; }
        internal double Length { get { return _length; } }
        internal double Scale { get { return _scale; } }
        /// <summary>Planar distance the waist has travelled since the coil was last laid at rest.</summary>
        internal double Travelled { get; private set; }
        internal bool Seeded { get; private set; }
        internal int LaidVertices { get { return _laidCount; } }

        /// <summary>
        /// Lays the authored coil at rest: <paramref name="restWorld"/> holds the
        /// eleven rest points already placed in the world (x, z), waist first.
        /// </summary>
        internal void Seed(double[][] restWorld)
        {
            if (restWorld == null || restWorld.Length != SalamanderTailGait.PointCount)
                throw new ArgumentException("Eleven placed rest points are required.", "restWorld");
            foreach (double[] point in restWorld)
                if (point == null || point.Length != 2 || !Finite(point[0]) || !Finite(point[1]))
                    throw new ArgumentException("Placed rest points must be finite (x, z).", "restWorld");
            _laidCount = 0;
            _folding = false;
            _waveStart = 0;
            _lastFoldTravel = double.NegativeInfinity;
            // A new lay starts its own counts.
            FoldsFormed = 0; TurnsFormed = 0;
            Array.Clear(_correctionX, 0, _correctionX.Length); Array.Clear(_correctionZ, 0, _correctionZ.Length);
            // Rest vertices were never travelled over: they carry a negative lay
            // distance, which keeps the serpentine offset off the authored coil.
            for (int i = 1; i < restWorld.Length; i++)
            {
                Reserve(_laidCount + 1);
                _laidX[_laidCount] = restWorld[i][0]; _laidZ[_laidCount] = restWorld[i][1]; _laidTravel[_laidCount] = -_arc[i]; _laidShift[_laidCount] = 0;
                // Rest vertices carry no serpentine offset; their normal is the rest coil's own.
                int a = Math.Max(0, i - 1), b = Math.Min(restWorld.Length - 1, i + 1);
                double tx = restWorld[b][0] - restWorld[a][0], tz = restWorld[b][1] - restWorld[a][1], m = Math.Sqrt(tx * tx + tz * tz);
                _laidNormalX[_laidCount] = m < 1e-9 ? 0 : tz / m; _laidNormalZ[_laidCount] = m < 1e-9 ? 0 : -tx / m;
                _laidWave[_laidCount] = 0; _laidWaveBase[_laidCount] = 0;
                _laidCount++;
            }
            _rootX = restWorld[0][0]; _rootZ = restWorld[0][1];
            Travelled = 0;
            _correctedAt = 0;
            Seeded = true;
        }

        /// <summary>
        /// Moves the waist to (x, z). Travel accumulates; a vertex is laid once
        /// the waist is one (scaled) spacing from the newest laid vertex.
        /// </summary>
        internal void Advance(double x, double z)
        {
            if (!Seeded) throw new InvalidOperationException("The trail is not laid.");
            if (!Finite(x) || !Finite(z)) throw new ArgumentException("The waist position must be finite.");
            Travelled += Math.Sqrt(Square(x - _rootX) + Square(z - _rootZ));
            _rootX = x; _rootZ = z;
            if (Math.Sqrt(Square(x - _laidX[0]) + Square(z - _laidZ[0])) >= _spacing)
            {
                DetectFold(x, z);
                Reserve(_laidCount + 1);
                Array.Copy(_laidX, 0, _laidX, 1, _laidCount); Array.Copy(_laidZ, 0, _laidZ, 1, _laidCount);
                Array.Copy(_laidTravel, 0, _laidTravel, 1, _laidCount); Array.Copy(_laidShift, 0, _laidShift, 1, _laidCount);
                Array.Copy(_laidNormalX, 0, _laidNormalX, 1, _laidCount); Array.Copy(_laidNormalZ, 0, _laidNormalZ, 1, _laidCount);
                Array.Copy(_laidWave, 0, _laidWave, 1, _laidCount); Array.Copy(_laidWaveBase, 0, _laidWaveBase, 1, _laidCount);
                double hx = x - _laidX[1], hz = z - _laidZ[1], h = Math.Sqrt(hx * hx + hz * hz);
                _laidX[0] = x; _laidZ[0] = z; _laidTravel[0] = Travelled; _laidShift[0] = 0;
                _laidNormalX[0] = hz / h; _laidNormalZ[0] = -hx / h;
                _laidWave[0] = LegWave(); _laidWaveBase[0] = _laidWave[0];
                _laidCount++;
            }
            Trim();
            Fold();
        }

        // A new vertex heading back against the newest laid segment starts a fold
        // whose apex is the newest laid vertex. The old leg moves to the left of
        // its own direction away from the apex.
        private void DetectFold(double x, double z)
        {
            if (_laidCount < 2) return;
            // The new vertex against the newest laid segment (a reversal is exact
            // whatever the cadence).
            // Only travelled path counts: the authored rest coil's own heading is
            // not a leg the waist reversed along.
            if (_laidTravel[1] >= 0 && TryFold(x, z, 0, 1, 0)) return;
            // A corner the cadence split across vertices: the way on from a vertex
            // CornerLead back, against the heading over CornerSpan before a gap of
            // CornerGap behind it (the split corner lies in the gap). One event
            // per corner.
            if (Travelled - _lastFoldTravel < CornerSpacing * _scale) return;
            int apex = Back(0, CornerLead * _scale);
            int gap = apex < 0 ? -1 : Back(apex, CornerGap * _scale);
            int back = gap < 0 ? -1 : Back(gap, CornerSpan * _scale);
            // Only travelled path counts: the rest coil's own curl is not a corner.
            if (back > 0 && _laidTravel[back] >= 0) TryFold(x, z, apex, back, gap);
        }

        // The first laid vertex at least `distance` along the laid path from vertex `from`, or -1.
        private int Back(int from, double distance)
        {
            double sum = 0;
            for (int i = from + 1; i < _laidCount; i++)
            {
                sum += Math.Sqrt(Square(_laidX[i] - _laidX[i - 1]) + Square(_laidZ[i] - _laidZ[i - 1]));
                if (sum >= distance) return i;
            }
            return -1;
        }

        private bool TryFold(double x, double z, int apex, int back, int gap)
        {
            double nx = x - _laidX[apex], nz = z - _laidZ[apex];
            double px = _laidX[gap == 0 ? apex : gap] - _laidX[back], pz = _laidZ[gap == 0 ? apex : gap] - _laidZ[back];
            double n = Math.Sqrt(nx * nx + nz * nz), m = Math.Sqrt(px * px + pz * pz);
            double cosine = n < 1e-9 || m < 1e-9 ? 1 : (nx * px + nz * pz) / (n * m);
            if (cosine > CornerCosine) return false;
            _folding = true;
            _foldTravel = Travelled;
            _lastFoldTravel = Travelled;
            _foldStamp = _laidTravel[apex];
            // Old-leg direction from the apex is -p; its left normal.
            _foldNormalX = pz / m; _foldNormalZ = -px / m;
            // The old leg moves away from the side the new leg leaves on.
            if ((nx * _foldNormalX + nz * _foldNormalZ) / n > 1e-6) { _foldNormalX = -_foldNormalX; _foldNormalZ = -_foldNormalZ; }
            // Only a near-reversal needs the old leg pushed aside; a corner keeps it.
            _foldWidthScale = Smooth(Math.Max(0, Math.Min(1, -cosine)));
            // The new leg starts without a wave from the apex (vertices already
            // laid past a split corner take their faded weights); the old leg's
            // weights are kept as the base its taper is ramped from.
            _waveStart = apex == 0 ? Travelled : _laidTravel[apex];
            for (int i = 0; i < apex; i++) _laidWave[i] = Smooth(Math.Min(1, Math.Max(0, _laidTravel[i] - _waveStart) / _entry));
            Array.Copy(_laidWave, _laidWaveBase, _laidCount);
            // An earlier fold's offsets stay in the vertices as laid geometry; this
            // fold measures its own offsets from zero.
            Array.Clear(_laidShift, 0, _laidCount);
            if (cosine <= FoldCosine) FoldsFormed++;
            TurnsFormed++;
            return true;
        }

        // Moves the old leg near the apex towards its fold offset, by the share of
        // the ramp the return travel has covered; offsets stay in the vertices.
        private void Fold()
        {
            if (!_folding) return;
            int apex = -1;
            for (int i = 0; i < _laidCount; i++) if (_laidTravel[i] == _foldStamp) { apex = i; break; }
            if (apex < 0) { _folding = false; return; }
            double ramp = Smooth(Math.Min(1, (Travelled - _foldTravel) / (FoldRamp * _scale)));
            double width = FoldHalfWidth * _scale * _foldWidthScale, reach = FoldReach * _scale;
            // Distances along the old leg are measured on its undisplaced vertices,
            // so the same ramp always gives the same shape: a waist that stops
            // mid-fold leaves the coil exactly where it is.
            double along = 0;
            for (int i = apex; i < _laidCount; i++)
            {
                if (i > apex)
                    along += Math.Sqrt(Square((_laidX[i] - _foldNormalX * _laidShift[i]) - (_laidX[i - 1] - _foldNormalX * _laidShift[i - 1])) +
                        Square((_laidZ[i] - _foldNormalZ * _laidShift[i]) - (_laidZ[i - 1] - _foldNormalZ * _laidShift[i - 1])));
                if (along > reach) break;
                double target = (i == apex ? width : 2 * width * Smooth(1 - along / reach)) * ramp;
                double delta = target - _laidShift[i];
                _laidX[i] += _foldNormalX * delta; _laidZ[i] += _foldNormalZ * delta;
                _laidShift[i] = target;
                _laidWave[i] = _laidWaveBase[i] * (1 - ramp * (1 - Smooth(Math.Min(1, along / reach))));
            }
            if (ramp >= 1) _folding = false;
        }

        // The wave weight of the current leg at the waist: faded in over the
        // entry distance from where the leg began (the start, or the last fold).
        private double LegWave()
        {
            return Smooth(Math.Min(1, Math.Max(0, Travelled - _waveStart) / _entry));
        }

        /// <summary>Whether a fold or corner is still ramping in.</summary>
        internal bool Folding { get { return _folding; } }

        /// <summary>Fold or corner events (reversals and sharp corners) since the coil was last laid.</summary>
        internal int TurnsFormed { get; private set; }

        /// <summary>Reversals that started a fold since the coil was last laid.</summary>
        internal int FoldsFormed { get; private set; }

        private void Reserve(int count)
        {
            if (count <= _laidX.Length) return;
            int size = Math.Max(count, _laidX.Length * 2);
            Array.Resize(ref _laidX, size); Array.Resize(ref _laidZ, size); Array.Resize(ref _laidTravel, size); Array.Resize(ref _laidShift, size);
            Array.Resize(ref _laidNormalX, size); Array.Resize(ref _laidNormalZ, size);
            Array.Resize(ref _laidWave, size); Array.Resize(ref _laidWaveBase, size);
        }

        private void Trim()
        {
            double sum = Math.Sqrt(Square(_laidX[0] - _rootX) + Square(_laidZ[0] - _rootZ));
            for (int i = 1; i < _laidCount; i++)
            {
                sum += Math.Sqrt(Square(_laidX[i] - _laidX[i - 1]) + Square(_laidZ[i] - _laidZ[i - 1]));
                if (sum > _length + _margin && i + 1 < _laidCount) { _laidCount = i + 1; return; }
            }
        }

        /// <summary>
        /// The eleven tail points in plan view (x, z), waist first. The idle
        /// sway is a small lateral wave applied on top, at the given amplitude and
        /// phase, that holds the waist still. Allocates; the attachment uses
        /// <see cref="Fill"/>.
        /// </summary>
        internal double[][] Points(double swayAmplitude, double swayPhase)
        {
            var xs = new double[_arc.Length]; var zs = new double[_arc.Length];
            Fill(swayAmplitude, swayPhase, xs, zs);
            var result = new double[_arc.Length][];
            for (int i = 0; i < result.Length; i++) result[i] = new[] { xs[i], zs[i] };
            return result;
        }

        /// <summary>Points, written into caller-owned arrays of eleven (no allocation once warm).</summary>
        internal void Fill(double swayAmplitude, double swayPhase, double[] xs, double[] zs)
        {
            if (!Seeded) throw new InvalidOperationException("The trail is not laid.");
            if (!Finite(swayAmplitude) || !Finite(swayPhase)) throw new ArgumentException("The sway must be finite.");
            if (xs == null || zs == null || xs.Length != _arc.Length || zs.Length != _arc.Length)
                throw new ArgumentException("Eleven-point output arrays are required.");
            int count = BuildPath();
            int segment = 1; double walked = 0;
            double swayWavelength = SalamanderTailGait.Wavelength * _scale;
            for (int point = 0; point < _arc.Length; point++)
            {
                double target = _arc[point];
                while (segment < count - 1 &&
                       walked + Math.Sqrt(Square(_pathX[segment] - _pathX[segment - 1]) + Square(_pathZ[segment] - _pathZ[segment - 1])) < target)
                {
                    walked += Math.Sqrt(Square(_pathX[segment] - _pathX[segment - 1]) + Square(_pathZ[segment] - _pathZ[segment - 1]));
                    segment++;
                }
                double sx = _pathX[segment] - _pathX[segment - 1], sz = _pathZ[segment] - _pathZ[segment - 1];
                double span = Math.Sqrt(sx * sx + sz * sz);
                double along = span < 1e-9 ? 0 : (target - walked) / span;
                // Past the laid path the tail continues straight along its last segment.
                double px = _pathX[segment - 1] + sx * along, pz = _pathZ[segment - 1] + sz * along;
                if (point > 0 && span >= 1e-9 && swayAmplitude != 0)
                {
                    double sway = swayAmplitude * SalamanderTailGait.Ramp((float)(target / _length)) *
                        Math.Sin(2 * Math.PI * target / swayWavelength - swayPhase);
                    px += sz / span * sway; pz -= sx / span * sway;
                }
                xs[point] = px; zs[point] = pz;
            }
            // The fold target (see HoldChords), approached gradually per point.
            Array.Copy(xs, _heldX, xs.Length); Array.Copy(zs, _heldZ, zs.Length);
            HoldChords(_heldX, _heldZ);
            // The share of the remaining correction taken now depends on how far
            // the waist travelled since the last update, not on how many updates
            // there were; a second Fill at the same travel changes nothing.
            double moved = Math.Max(0, Travelled - _correctedAt);
            _correctedAt = Travelled;
            double rate = 1 - Math.Pow(1 - CorrectionRate, moved / (CorrectionStep * _scale));
            for (int i = 0; i < xs.Length; i++)
            {
                _correctionX[i] += (_heldX[i] - xs[i] - _correctionX[i]) * rate;
                _correctionZ[i] += (_heldZ[i] - zs[i] - _correctionZ[i]) * rate;
                xs[i] += _correctionX[i]; zs[i] += _correctionZ[i];
            }
        }

        // Each segment at least MinimumChordRatio of its authored length,
        // pushed out along its own direction (or the previous one if the two
        // points coincide), waist outwards.
        private void HoldChords(double[] xs, double[] zs)
        {
            double dirX = 0, dirZ = 0;
            for (int i = 1; i < xs.Length; i++)
            {
                double minimum = MinimumChordRatio * (_arc[i] - _arc[i - 1]);
                double dx = xs[i] - xs[i - 1], dz = zs[i] - zs[i - 1];
                double chord = Math.Sqrt(dx * dx + dz * dz);
                if (chord > 1e-9) { dirX = dx / chord; dirZ = dz / chord; }
                if (chord >= minimum) continue;
                if (dirX == 0 && dirZ == 0) { dirX = 1; dirZ = 0; }
                xs[i] = xs[i - 1] + dirX * minimum; zs[i] = zs[i - 1] + dirZ * minimum;
            }
        }

        /// <summary>The laid path in plan view, waist first, each vertex moved by its serpentine offset. Allocates.</summary>
        internal double[][] Path()
        {
            if (!Seeded) throw new InvalidOperationException("The trail is not laid.");
            int count = BuildPath();
            var result = new double[count][];
            for (int i = 0; i < count; i++) result[i] = new[] { _pathX[i], _pathZ[i] };
            return result;
        }

        private int BuildPath()
        {
            int count = _laidCount + 1;
            if (_baseX.Length < count)
            {
                int size = Math.Max(count, _baseX.Length * 2);
                _baseX = new double[size]; _baseZ = new double[size]; _lay = new double[size];
                _pathX = new double[size]; _pathZ = new double[size];
            }
            _baseX[0] = _rootX; _baseZ[0] = _rootZ; _lay[0] = Travelled;
            for (int i = 0; i < _laidCount; i++) { _baseX[i + 1] = _laidX[i]; _baseZ[i + 1] = _laidZ[i]; _lay[i + 1] = _laidTravel[i]; }
            // The waist's normal: its heading from the newest laid vertex (or that vertex's own).
            double wx = _rootX - _laidX[0], wz = _rootZ - _laidZ[0], w = Math.Sqrt(wx * wx + wz * wz);
            double rootNormalX = w < 1e-9 ? _laidNormalX[0] : wz / w, rootNormalZ = w < 1e-9 ? _laidNormalZ[0] : -wx / w;
            double baseArc = 0;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) baseArc += Math.Sqrt(Square(_baseX[i] - _baseX[i - 1]) + Square(_baseZ[i] - _baseZ[i - 1]));
                double nx = i == 0 ? rootNormalX : _laidNormalX[i - 1], nz = i == 0 ? rootNormalZ : _laidNormalZ[i - 1];
                // Lay distance is fixed for a laid vertex, so its offset is too;
                // only the waist ramp changes it near the body.
                double laid = _lay[i];
                // The first metres of travel fade the wave in; rest vertices carry none.
                double entry = i == 0 ? LegWave() : _laidWave[i - 1];
                double offset = _amplitude * entry * SalamanderTailGait.Ramp((float)Math.Min(1, baseArc / _length)) *
                    Math.Sin(2 * Math.PI * laid / _wavelength);
                _pathX[i] = _baseX[i] + nx * offset; _pathZ[i] = _baseZ[i] + nz * offset;
            }
            return count;
        }

        /// <summary>
        /// The signed turn about the vertical, in degrees in (-180, 180], that
        /// takes the plan heading (fromX, fromZ) to (toX, toZ), in Unity's
        /// convention (a positive angle about +y turns +z toward +x). Zero when
        /// either heading has no plan length. The attachment turns each tail
        /// bone by this yaw and then pitches it in the vertical plane, so the
        /// coil's cross-section never rolls, however far the laid path's heading
        /// is from the authored coil's (a minimal-arc rotation between two nearly
        /// opposite segments can tip the cross-section over instead).
        /// </summary>
        internal static double HeadingTurnDegrees(double fromX, double fromZ, double toX, double toZ)
        {
            if (!Finite(fromX) || !Finite(fromZ) || !Finite(toX) || !Finite(toZ)) throw new ArgumentException("Headings must be finite.");
            if (fromX * fromX + fromZ * fromZ < 1e-18 || toX * toX + toZ * toZ < 1e-18) return 0;
            double angle = Math.Atan2(fromZ * toX - fromX * toZ, fromX * toX + fromZ * toZ) * 180 / Math.PI;
            return angle <= -180 ? 180 : angle;
        }

        private static double Smooth(double u)
        {
            u = Math.Max(0, Math.Min(1, u));
            return u * u * (3 - 2 * u);
        }

        private static double Square(double value) { return value * value; }
        private static bool Finite(double value) { return !double.IsNaN(value) && !double.IsInfinity(value); }
    }
}
