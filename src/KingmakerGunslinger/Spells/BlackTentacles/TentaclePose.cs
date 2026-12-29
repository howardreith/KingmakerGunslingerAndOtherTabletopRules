using System;

namespace KingmakerGunslinger.Spells.BlackTentacles
{
    internal struct TentaclePoint
    {
        internal float X, Y, Z;
        internal TentaclePoint(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static TentaclePoint operator +(TentaclePoint a, TentaclePoint b) { return new TentaclePoint(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static TentaclePoint operator -(TentaclePoint a, TentaclePoint b) { return new TentaclePoint(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static TentaclePoint operator *(TentaclePoint a, float f) { return new TentaclePoint(a.X * f, a.Y * f, a.Z * f); }
        internal float Length { get { return (float)Math.Sqrt(X * X + Y * Y + Z * Z); } }
    }

    /// <summary>One limb's fixed character. Distances are metres, angles radians, rates per second.</summary>
    internal struct TentacleShape
    {
        /// <summary>Root position relative to the field's centre.</summary>
        internal float RootX, RootZ;
        internal float Length, Radius, Heading, Lean, Bow, Hook, Rate, Phase, Delay;
    }

    /// <summary>
    /// How much longer a frame took because every searching limb was drawn instead of every other one, over all fields. A slow frame
    /// draws them all, so that the motion stays even. Without this the extra work could itself keep the frames slow.
    /// </summary>
    internal sealed class TentacleFrameLoad
    {
        internal const float TurnsBelow = 0.025f;
        private int _frame = -1;
        private float _spent, _before;

        internal static bool TakeTurns(float delta, float ownWork) { return delta - ownWork < TurnsBelow; }

        internal void Add(int frame, float seconds) { MoveTo(frame); _spent += seconds; }

        /// <summary>The extra work of the frame just before this one, whose length is this frame's delta. Zero if nothing was drawn then.</summary>
        internal float Before(int frame) { MoveTo(frame); return _before; }

        private void MoveTo(int frame)
        {
            if (frame == _frame) return;
            _before = frame == _frame + 1 ? _spent : 0;
            _spent = 0;
            _frame = frame;
        }
    }

    /// <summary>
    /// The original tentacle motion as centre lines: a planted root, a middle that flexes and a tip that follows late and
    /// curls in. Plain arithmetic on cosmetic time. It never reads or draws from the game's dice.
    /// </summary>
    internal static class TentaclePose
    {
        internal const int Rings = 22;
        /// <summary>Every limb starts this far under the floor, so its open end never shows.</summary>
        internal const float Buried = 0.18f;
        /// <summary>How far a limb's tip trails its base when it wraps, as a share of the blend.</summary>
        internal const float TipLag = 0.9f;
        private const float Turn = 6.2831853f;

        // Shares of a limb's length never change, so their curves are worked out once. Search runs for every limb.
        private static readonly float[] LeanShare = Along(0.06f, 0.6f), BowShare = Along(0.08f, 0.4f), HookShare = Along(0.42f, 1f), TurnShare = Along(0.05f, 1f);
        private static readonly float[] MiddleThickness = Table(s => Thickness(1, s), 0.5f);
        /// <summary>Half thickness at each ring of a limb with radius one.</summary>
        internal static readonly float[] RingThickness = Table(s => Thickness(1, s), 0);

        private static float[] Table(Func<float, float> curve, float back)
        {
            var values = new float[Rings];
            for (int i = 0; i < Rings; i++) values[i] = curve(Math.Max(0, (i - back) / (Rings - 1)));
            return values;
        }
        private static float[] Along(float from, float to) { return Table(s => Smooth(from, to, s), 0.5f); }

        /// <summary>
        /// The whole field's limbs from one stable seed: loose clumps of searchers with lanes between them, then small
        /// limbs that mark the edge.
        /// </summary>
        internal static TentacleShape[] Field(int seed, float radius, int searchers, int rim)
        {
            var random = new Random(seed);
            Func<float, float, float> between = (low, high) => low + (high - low) * (float)random.NextDouble();
            var limbs = new TentacleShape[searchers + rim];
            int clumps = Math.Max(1, (int)(searchers * 0.55f));
            float spin = between(0, Turn);
            for (int i = 0; i < limbs.Length; i++)
            {
                bool edge = i >= searchers, leader = i < clumps;
                float x = 0, z = 0, around, distance;
                if (edge)
                {
                    around = spin + Turn * (i - searchers + between(-0.28f, 0.28f)) / rim;
                    distance = radius * between(0.93f, 0.985f);
                }
                else if (leader)
                {
                    // The golden angle with an equal-area radius leaves lanes and no rows.
                    around = spin + i * 2.39996f + between(-0.22f, 0.22f);
                    distance = radius * 0.9f * (float)Math.Sqrt((i + 0.5f) / clumps);
                }
                else
                {
                    TentacleShape beside = limbs[(i - clumps) % clumps];
                    x = beside.RootX; z = beside.RootZ;
                    around = between(0, Turn);
                    distance = between(0.28f, 0.5f);
                }
                x += distance * Cos(around);
                z += distance * Sin(around);
                float length = edge ? between(0.75f, 1.15f) : !leader ? between(0.9f, 1.5f) :
                    i % 3 == 1 ? between(2.2f, 2.8f) : between(1.35f, 2f);
                limbs[i] = new TentacleShape
                {
                    RootX = x, RootZ = z, Length = length, Radius = 0.032f + length * between(0.033f, 0.041f),
                    Heading = between(0, Turn), Lean = between(0.05f, 0.4f), Bow = between(0.35f, 0.85f), Hook = between(2.3f, 3.9f),
                    Rate = between(0.16f, 0.32f) * (length > 2 ? 0.8f : 1f), Phase = between(0, Turn),
                    // The field opens from the middle outwards.
                    Delay = 0.32f * (float)Math.Sqrt(x * x + z * z) / radius + between(0, 0.14f)
                };
            }
            return limbs;
        }

        /// <summary>The searching pose, relative to the limb's root on the floor.</summary>
        internal static void Search(ref TentacleShape shape, float time, TentaclePoint[] line)
        {
            float step = (shape.Length + Buried) / (Rings - 1);
            // Bouts of movement with slower spells between them, out of step with the other limbs.
            float bout = 0.5f + 0.5f * Sin(0.43f * shape.Rate * Turn * time + shape.Phase * 2.3f);
            float reach = 0.2f + 0.34f * bout * bout;
            var at = new TentaclePoint(0, -Buried, 0);
            line[0] = at;
            for (int i = 1; i < Rings; i++)
            {
                float s = (i - 0.5f) / (Rings - 1);
                float wave = Turn * (shape.Rate * time - 0.5f * s) + shape.Phase;
                // Out of the floor upright, bowed back in the middle, then over and round into the hook.
                float tilt = (shape.Lean + reach * Sin(wave)) * LeanShare[i] - shape.Bow * BowShare[i];
                if (HookShare[i] > 0) tilt += (shape.Bow + shape.Hook * (0.8f + 0.2f * Sin(wave * 0.7f - 0.6f))) * HookShare[i];
                float heading = shape.Heading + 1.5f * reach * Sin(wave * 0.61f + shape.Phase) * TurnShare[i], sideways = Sin(tilt) * step;
                at.X += sideways * Cos(heading);
                at.Y += Cos(tilt) * step;
                at.Z += sideways * Sin(heading);
                // A curling tip rests on the floor instead of passing through it.
                float low = shape.Radius * MiddleThickness[i] * 0.8f;
                if (s > 0.3f && at.Y < low) at.Y = low;
                line[i] = at;
            }
        }

        /// <summary>
        /// Wrapped around a body standing at the origin: up from a root beside it, around the legs, to a tip that peels off.
        /// <paramref name="squeeze"/> (0-1) draws the coil in during a maintained hold.
        /// </summary>
        internal static void Wrap(float bodyRadius, float bodyHeight, float start, float direction, float turns,
            float thickness, float squeeze, float time, float phase, TentaclePoint[] line)
        {
            float coil = (bodyRadius + thickness * 0.7f) * (1f - 0.16f * squeeze) * (1f + 0.02f * Sin(1.9f * time + phase));
            for (int i = 0; i < Rings; i++)
            {
                float s = i / (float)(Rings - 1);
                // Straight out of the floor first; only then in towards the body and around it.
                float close = Smooth(0.05f, 0.34f, s), around = 0.16f * Smooth(0.12f, 0.42f, s) + 0.84f * Math.Max(0, (s - 0.22f) / 0.78f);
                float angle = start + direction * Turn * turns * around;
                float distance = Mix(bodyRadius + 0.36f, coil, close) + 0.2f * Smooth(0.88f, 1f, s);
                float height = bodyHeight * (0.15f * Smooth(0, 0.26f, s) + 0.42f * around + 0.07f * Smooth(0.9f, 1f, s) +
                    (0.02f * Sin(2.3f * time - 4f * s + phase) - 0.05f * squeeze) * around) - Buried * (1 - Smooth(0, 0.12f, s));
                line[i] = new TentaclePoint(distance * Cos(angle), height, distance * Sin(angle));
            }
        }

        /// <summary>
        /// How far ring <paramref name="s"/> has moved from searching (0) to wrapped (1). The base closes first and the tip
        /// whips in behind it; on release the tip loosens first.
        /// </summary>
        internal static float WrapShare(float grip, float s) { return Smooth(0, 1, grip * (1 + TipLag) - TipLag * s); }

        /// <summary>Half thickness along the limb: a slightly flared root, a heavy middle and a thin tip.</summary>
        internal static float Thickness(float radius, float s)
        {
            float body = 1f - 0.45f * s - 0.55f * s * s * s;
            return radius * Math.Max(0.1f, body * (1f + 0.32f * (1f - Smooth(0.06f, 0.24f, s))));
        }

        /// <summary>
        /// Keeps a searching limb off a creature it does not hold, so a miss never looks like a grab. Near a body the limb
        /// leans away from it; a root almost underfoot sinks. <paramref name="distance"/> is from root to body centre.
        /// </summary>
        internal static void GiveWay(float distance, float bodyRadius, float length, out float turnAway, out float sink)
        {
            turnAway = 1f - Smooth(bodyRadius + 0.3f, bodyRadius + 0.5f + 0.75f * length, distance);
            sink = 1f - Smooth(bodyRadius + 0.12f, bodyRadius + 0.45f, distance);
        }

        /// <summary>
        /// The room's baked light, as the skin should take it. Some moonlit rooms carry very strong, very blue light data, which
        /// turns near black into bright blue. "keep" is the share of the light's colour to keep, "dim" scales its strength.
        /// Warm, neutral and ordinary light is taken as it is: both are 1.
        /// </summary>
        internal static void RoomLight(float red, float green, float blue, out float keep, out float dim)
        {
            keep = blue <= 0 ? 1 : Math.Max(0, Math.Min(1, (red / blue - 0.5f) / 0.4f));
            float strength = Luminance(red, green, blue);
            dim = strength <= 1.5f ? 1 : 1.5f / strength;
        }

        internal static float Luminance(float red, float green, float blue) { return 0.2126f * red + 0.7152f * green + 0.0722f * blue; }

        internal static float Smooth(float from, float to, float value)
        {
            float t = Math.Max(0, Math.Min(1, (value - from) / (to - from)));
            return t * t * (3 - 2 * t);
        }
        internal static float Mix(float a, float b, float t) { return a + (b - a) * t; }
        internal static TentaclePoint Mix(TentaclePoint a, TentaclePoint b, float t) { return a + (b - a) * t; }
        private static float Sin(float value) { return (float)Math.Sin(value); }
        private static float Cos(float value) { return (float)Math.Cos(value); }
    }
}
