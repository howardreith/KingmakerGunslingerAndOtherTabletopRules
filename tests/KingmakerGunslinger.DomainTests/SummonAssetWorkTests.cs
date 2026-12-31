using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using KingmakerGunslinger.Assets;
using KingmakerGunslinger.Summoning;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.DomainTests
{
    /// <summary>
    /// The work saved on summon bodies, textures and rim lights, each measured against the algorithm it replaced.
    /// </summary>
    internal static class SummonAssetWorkTests
    {
        // The decoder as it was: two arrays for every vertex.
        private static SkinInfluences ReadBefore(byte[] blob, ref int offset, int bones)
        {
            var slots = new int[4];
            var values = new float[4];
            float total = 0f;
            for (int slot = 0; slot < 4; slot++)
            {
                slots[slot] = BitConverter.ToInt32(blob, offset);
                offset += 4;
                values[slot] = BitConverter.ToSingle(blob, offset);
                offset += 4;
                total += values[slot];
                if (values[slot] <= 0f) continue;
                if (slots[slot] < 0 || slots[slot] >= bones)
                    throw new InvalidDataException("A vertex weight indexes bone " + slots[slot] + " of " + bones + ".");
            }
            if (Math.Abs(total - 1f) > 0.001f)
                throw new InvalidDataException("A vertex weight sums to " + total + ".");
            return new SkinInfluences
            {
                Index0 = slots[0], Weight0 = values[0], Index1 = slots[1], Weight1 = values[1],
                Index2 = slots[2], Weight2 = values[2], Index3 = slots[3], Weight3 = values[3]
            };
        }

        private static byte[] Bytes(SkinInfluences row)
        {
            return BitConverter.GetBytes(row.Index0).Concat(BitConverter.GetBytes(row.Weight0))
                .Concat(BitConverter.GetBytes(row.Index1)).Concat(BitConverter.GetBytes(row.Weight1))
                .Concat(BitConverter.GetBytes(row.Index2)).Concat(BitConverter.GetBytes(row.Weight2))
                .Concat(BitConverter.GetBytes(row.Index3)).Concat(BitConverter.GetBytes(row.Weight3)).ToArray();
        }

        private static bool Same(SkinInfluences left, SkinInfluences right)
        {
            // Bits, not values: a different zero or NaN would count as a difference.
            return left.Index0 == right.Index0 && Bits(left.Weight0) == Bits(right.Weight0) &&
                left.Index1 == right.Index1 && Bits(left.Weight1) == Bits(right.Weight1) &&
                left.Index2 == right.Index2 && Bits(left.Weight2) == Bits(right.Weight2) &&
                left.Index3 == right.Index3 && Bits(left.Weight3) == Bits(right.Weight3);
        }

        private static int Bits(float value) { return BitConverter.ToInt32(BitConverter.GetBytes(value), 0); }

        internal static void EveryShippedMeshDecodesToTheSameInfluences()
        {
            string[] files = Directory.GetFiles(Path.Combine(Environment.CurrentDirectory, "assets"), "*-mesh.json",
                SearchOption.AllDirectories);
            Assertions.True(files.Length >= 58, "Every shipped summon mesh is read; found " + files.Length + ".");
            AppDomain.MonitoringIsEnabled = true;
            long vertices = 0, before = 0, after = 0;
            float widest = 0f;
            foreach (string file in files)
            {
                JObject document = JObject.Parse(File.ReadAllText(file));
                byte[] blob = Convert.FromBase64String((string)document["data"]);
                int count = (int)document["vertexCount"], bones = ((JArray)document["bones"]).Count;
                int start = blob.Length - count * 32;
                Assertions.Equal(count * 32 + (int)document["triangleCount"] * 12, start, "Payload layout of " + file);
                var old = new SkinInfluences[count];
                var now = new SkinInfluences[count];
                int offset = start;
                long mark = AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;
                for (int index = 0; index < count; index++) old[index] = ReadBefore(blob, ref offset, bones);
                before += AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize - mark;
                Assertions.Equal(blob.Length, offset, "The old decoder consumed " + file);
                offset = start;
                mark = AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize;
                for (int index = 0; index < count; index++) now[index] = SkinInfluenceDecoder.Read(blob, ref offset, bones);
                after += AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize - mark;
                Assertions.Equal(blob.Length, offset, "The decoder consumes exactly the payload of " + file);
                for (int index = 0; index < count; index++)
                {
                    if (!Same(old[index], now[index]))
                        Assertions.True(false, "Vertex " + index + " of " + file + " decodes differently.");
                    widest = Math.Max(widest, Math.Abs(now[index].Weight0 + now[index].Weight1 + now[index].Weight2 +
                        now[index].Weight3 - 1f));
                }
                vertices += count;
            }
            Console.WriteLine("  meshes=" + files.Length + " vertices=" + vertices + " bytes allocated: before=" + before +
                " after=" + after + " widest weight error=" + widest.ToString("R"));
            // No runtime's float width can move a shipped vertex across the 0.001 limit.
            Assertions.True(widest < 0.0001f, "Shipped weights stay far inside the limit: " + widest);
            Assertions.True(before >= vertices * 2 * 32, "The old decoder allocated two arrays for each vertex: " + before);
            Assertions.True(after < 256 * 1024, "The decoder allocates nothing for a vertex: " + after);
        }

        internal static void NoSlotCarriesOverAndDamageIsRefusedAlike()
        {
            var full = new SkinInfluences { Index0 = 3, Weight0 = .4f, Index1 = 2, Weight1 = .3f, Index2 = 1, Weight2 = .2f,
                Index3 = 4, Weight3 = .1f };
            // An unused slot keeps whatever index the file has, also one outside the bones.
            var single = new SkinInfluences { Index0 = 0, Weight0 = 1f, Index2 = -7, Index3 = 99 };
            byte[] pair = Bytes(full).Concat(Bytes(single)).ToArray();
            int offset = 0;
            Assertions.True(Same(full, SkinInfluenceDecoder.Read(pair, ref offset, 5)), "All four slots are read.");
            Assertions.True(Same(single, SkinInfluenceDecoder.Read(pair, ref offset, 5)) && offset == 64,
                "A vertex with one influence keeps nothing of the vertex before.");

            var damaged = new List<byte[]>();
            foreach (int bone in new[] { -1, 5, int.MaxValue, int.MinValue })
            {
                damaged.Add(Bytes(new SkinInfluences { Index0 = bone, Weight0 = 1f }));
                damaged.Add(Bytes(new SkinInfluences { Weight0 = .5f, Index3 = bone, Weight3 = .5f }));
                damaged.Add(Bytes(new SkinInfluences { Weight0 = 1f, Index3 = bone, Weight3 = -0f }));
            }
            foreach (float weight in new[] { 0f, .5f, .9985f, 1.0005f, 1.002f, -1f, float.NaN, float.PositiveInfinity })
                damaged.Add(Bytes(new SkinInfluences { Weight0 = weight }));
            damaged.Add(Bytes(new SkinInfluences { Weight0 = 1.5f, Weight1 = -.5f }));
            for (int length = 0; length < 32; length += 3) damaged.Add(Bytes(full).Take(length).ToArray());
            foreach (byte[] blob in damaged)
            {
                string expected = Outcome(blob, ReadBefore), actual = Outcome(blob, SkinInfluenceDecoder.Read);
                Assertions.Equal(expected, actual, "The same row is accepted or refused in the same words.");
            }
        }

        private delegate SkinInfluences Reader(byte[] blob, ref int offset, int bones);

        private static string Outcome(byte[] blob, Reader read)
        {
            int offset = 0;
            try { return BitConverter.ToString(Bytes(read(blob, ref offset, 5))) + "@" + offset; }
            catch (Exception error) { return error.GetType().FullName + ":" + error.Message; }
        }

        private sealed class Texture
        {
            internal bool Destroyed;
            internal float FreeAt;
            internal float DestroyedAt = -1f;
        }

        internal static void OneSweepAnswersForEveryWaitingTexture()
        {
            foreach (int count in new[] { 1, 6 })
            {
                var queue = new TextureRetirementQueue<Texture>();
                var textures = Enumerable.Range(0, count).Select(index => new Texture { FreeAt = .1f }).ToArray();
                foreach (Texture texture in textures) queue.Add(texture, 0f);
                int before = 0, frames = 0;
                float now = 0f;
                while (queue.Outstanding != 0)
                {
                    before += queue.Outstanding;
                    Tick(queue, now, null);
                    now += .016f;
                    frames++;
                }
                Assertions.Equal(frames, queue.Sweeps, "One material walk for each frame, whatever the number waiting.");
                Assertions.Equal(frames * count, before, "The old janitor walked once for each texture.");
                Assertions.Equal(count, queue.Destroyed, "All were released.");
                Assertions.True(textures.All(value => value.DestroyedAt >= .1f && value.DestroyedAt < .1f + .017f),
                    "Released in the very frame that found them unused.");
            }
            // Held for good: each keeps its own ten seconds, and is let go rather than destroyed.
            var held = new TextureRetirementQueue<Texture>();
            var first = new Texture { FreeAt = float.MaxValue };
            var second = new Texture { FreeAt = float.MaxValue };
            held.Add(first, 0f);
            int ticks = 0;
            float firstLeft = -1f, secondLeft = -1f;
            for (int frame = 0; frame < 1000; frame++, ticks++)
            {
                float now = frame * .016f;
                if (frame == 200) held.Add(second, now);
                Tick(held, now, null);
                if (firstLeft < 0f && held.LeftInUse == 1) firstLeft = now;
                if (secondLeft < 0f && held.LeftInUse == 2) secondLeft = now;
            }
            Assertions.True(!first.Destroyed && !second.Destroyed && held.Destroyed == 0 && held.Outstanding == 0,
                "A texture in use is never destroyed.");
            Assertions.True(firstLeft >= 10f && firstLeft < 10.017f && secondLeft >= 13.2f && secondLeft < 13.217f,
                "Each deadline counts from its own retirement: " + firstLeft + ", " + secondLeft);
            Console.WriteLine("  two textures held to the deadline: sweeps=" + held.Sweeps + ", one per texture and frame would be " +
                ((int)(10f / .016f) * 2));
            Assertions.True(held.Sweeps < 100, "A lasting use is not looked up again every frame: " + held.Sweeps);
        }

        private static void Tick(TextureRetirementQueue<Texture> queue, float now, Action beforeAnswer)
        {
            queue.Tick(now, texture => !texture.Destroyed, (wanted, used) =>
            {
                if (beforeAnswer != null) beforeAnswer();
                foreach (Texture texture in wanted) if (now < texture.FreeAt) used.Add(texture);
            }, texture =>
            {
                Assertions.True(now >= texture.FreeAt, "Never destroyed while in use.");
                texture.Destroyed = true;
                texture.DestroyedAt = now;
            });
        }

        internal static void RetirementSurvivesFailureAndForeignDestruction()
        {
            var queue = new TextureRetirementQueue<Texture>();
            var texture = new Texture();
            queue.Add(null, 0f);
            Assertions.Equal(0, queue.Outstanding, "Nothing waits for nothing.");
            queue.Add(texture, 0f);
            bool threw = false;
            try { Tick(queue, 0f, () => { throw new InvalidOperationException("sweep"); }); }
            catch (InvalidOperationException) { threw = true; }
            Assertions.True(threw && queue.Outstanding == 1 && !texture.Destroyed, "A failed sweep proves nothing and destroys nothing.");
            Tick(queue, .016f, null);
            Assertions.True(texture.Destroyed && queue.Outstanding == 0, "The next one does.");

            var elsewhere = new Texture { FreeAt = float.MaxValue };
            queue.Add(elsewhere, 1f);
            elsewhere.Destroyed = true;
            int sweeps = queue.Sweeps;
            Tick(queue, 1f, null);
            Assertions.True(queue.Outstanding == 0 && queue.Sweeps == sweeps && queue.LeftInUse == 0,
                "A texture destroyed elsewhere is dropped without a sweep.");

            // A pause of the whole program longer than the deadline still ends with a look, not with a guess.
            var late = new Texture { FreeAt = 5f };
            queue.Add(late, 2f);
            Tick(queue, 2f, null);
            Tick(queue, 60f, null);
            Assertions.True(late.Destroyed && queue.Outstanding == 0 && queue.LeftInUse == 0, "Free at the deadline means released.");

            // A slow use is found free within one spacing.
            var slow = new Texture { FreeAt = 103f };
            queue.Add(slow, 100f);
            for (float now = 100f; now < 104f; now += .016f) Tick(queue, now, null);
            Assertions.True(slow.Destroyed && slow.DestroyedAt < 103f + TextureRetirementQueue<Texture>.SpacingSeconds + .017f,
                "Released soon after the last use: " + slow.DestroyedAt);
        }

        private sealed class Rim { internal int Share; internal string Colour; }

        internal static void RimSharesMatchTheCompleteHistory()
        {
            var random = new Random(20261228);
            for (int run = 0; run < 200; run++)
            {
                // One pool of effects, one creature. The old code wrote to all it had ever seen, the new one to what is there.
                Rim[] oldPool = Enumerable.Range(0, 5).Select(index => new Rim()).ToArray();
                Rim[] newPool = Enumerable.Range(0, 5).Select(index => new Rim()).ToArray();
                var seen = new HashSet<Rim>();
                var shares = new RimAnimationShares<Rim>();
                var present = new List<int>();
                for (int frame = 1; frame < 60; frame++)
                {
                    int picked = random.Next(5);
                    if (random.Next(3) == 0) { if (!present.Remove(picked)) present.Add(picked); }
                    bool arrived = false;
                    foreach (int index in present) arrived |= seen.Add(oldPool[index]);
                    if (arrived) foreach (Rim rim in seen) { rim.Share = seen.Count; rim.Colour = "mephit"; }
                    bool write = false;
                    foreach (int index in present) write |= shares.Observe(newPool[index], frame);
                    if (write) foreach (int index in present) { newPool[index].Share = shares.Arrived; newPool[index].Colour = "mephit"; }
                    foreach (int index in present)
                        Assertions.True(newPool[index].Share == oldPool[index].Share && newPool[index].Colour == oldPool[index].Colour,
                            "Every glow on the creature looks as before.");
                }
                Assertions.Equal(seen.Count, shares.Arrived, "The same number of different animations.");
            }

            var glow = new Rim();
            var body = new Rim();
            var mine = new RimAnimationShares<Rim>();
            Assertions.True(mine.Observe(body, 1) && mine.Observe(glow, 1), "Both are new.");
            Assertions.True(!mine.Observe(body, 2) && !mine.Observe(body, 3), "A lasting glow is written once.");
            // The pooled glow serves another creature now, then comes back in that creature's colour.
            Assertions.True(mine.Observe(glow, 9) && mine.Arrived == 2, "A returned glow is written again but not counted again.");
        }

        internal static void RimSharesKeepNoEffectAlive()
        {
            var shares = new RimAnimationShares<Rim>();
            WeakReference gone = ObserveAndForget(shares);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Assertions.True(!gone.IsAlive, "An effect that is gone is not held.");
            Assertions.True(shares.Observe(new Rim(), 2) && shares.Arrived == 2, "It still counts for the brightness.");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference ObserveAndForget(RimAnimationShares<Rim> shares)
        {
            var rim = new Rim();
            shares.Observe(rim, 1);
            return new WeakReference(rim);
        }

        internal static void PooledRimGetsItsOwnLookBack()
        {
            var originals = new RimAnimationOriginals<Rim, string>();
            var rim = new Rim { Colour = "grey" };
            Assertions.True(!originals.Any && originals.Take(rim) == null, "Nothing was written, so nothing is handed back.");
            // Two mephits in a row write their colours. Only the first look is the effect's own.
            originals.Keep(rim, value => value.Colour); rim.Colour = "fire";
            originals.Keep(rim, value => value.Colour); rim.Colour = "ice";
            Assertions.True(originals.Any && originals.Take(new Rim()) == null, "Another effect is not concerned.");
            Assertions.Equal("grey", originals.Take(rim), "The effect's own look comes back.");
            Assertions.True(originals.Take(rim) == null, "It is handed back once, not on every frame.");
            rim.Colour = "grey";
            originals.Keep(rim, value => value.Colour); rim.Colour = "fire";
            Assertions.Equal("grey", originals.Take(rim), "A later mephit starts the same course again.");

            WeakReference gone = KeepAndForget(originals);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Assertions.True(!gone.IsAlive, "An effect that is gone is not held.");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference KeepAndForget(RimAnimationOriginals<Rim, string> originals)
        {
            var rim = new Rim { Colour = "grey" };
            originals.Keep(rim, value => value.Colour);
            return new WeakReference(rim);
        }

        internal static void GiantTexelsAreTheSameColours()
        {
            var random = new Random(7);
            foreach (string key in new[] { "stone-giant", "fire-giant", "cloud-giant", "storm-giant" })
            {
                var map = new GiantPaletteTexelMap(key);
                var texels = new List<int> { 0, 0xFFFFFF, 0, 0x010000, 0x000100, 0x000001 };
                // Few colours in long runs, as in a painted body, then noise that fills and overwrites every slot.
                int[] paint = Enumerable.Range(0, 3000).Select(index => random.Next(1 << 24)).ToArray();
                for (int index = 0; index < 200000; index++) texels.Add(paint[(index / 4 + random.Next(4)) % paint.Length]);
                int painted = texels.Count, transforms = -1;
                for (int index = 0; index < 100000; index++) texels.Add(random.Next(1 << 24));
                for (int index = 0; index < texels.Count; index++)
                {
                    if (index == painted) transforms = map.Transforms;
                    byte red = (byte)(texels[index] >> 16), green = (byte)(texels[index] >> 8), blue = (byte)texels[index];
                    GiantPalettePixel direct = GiantSummonPalettePolicy.Transform(key,
                        new GiantPalettePixel(red / 255f, green / 255f, blue / 255f, .5f));
                    int expected = (Byte(direct.Red) << 16) | (Byte(direct.Green) << 8) | Byte(direct.Blue);
                    if (map.Map(red, green, blue) != expected)
                        Assertions.True(false, key + " recolours " + texels[index].ToString("X6") + " differently.");
                }
                Assertions.True(transforms < 20000, "A painted texture is mostly repeats: " + transforms + " of " + painted);
            }
            bool refused = false;
            try { new GiantPaletteTexelMap("hill-giant").Map(1, 2, 3); }
            catch (InvalidOperationException) { refused = true; }
            Assertions.True(refused, "An unreviewed family is still refused.");
        }

        // As the runtime did it: Mathf.RoundToInt, then Mathf.Clamp.
        private static int Byte(float channel)
        {
            int value = (int)Math.Round((double)(float)(channel * 255f));
            return value < 0 ? 0 : value > 255 ? 255 : value;
        }
    }
}
