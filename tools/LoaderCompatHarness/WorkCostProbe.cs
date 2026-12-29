using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KmgLoaderCompatHarness
{
    /// <summary>
    /// How often each of the product's own Harmony hooks runs and how long it takes, for one short window. The timing wrapper costs more
    /// than many hooks do, so the counts are exact and the times are only comparable between two builds measured the same way. A hook
    /// that the runtime has inlined into its caller cannot be seen and reads zero. Never installed during a timed frame window.
    /// </summary>
    internal static class HookLedger
    {
        private const string Id = "kmg.loadercompat.hookledger";
        private sealed class Row { internal long Calls, Ticks, Longest; }
        private static readonly Dictionary<MethodBase, Row> Rows = new Dictionary<MethodBase, Row>();
        private static HarmonyInstance harmony;

        internal static JObject Install(Assembly product, string owner)
        {
            harmony = HarmonyInstance.Create(Id);
            var hooks = new HashSet<MethodInfo>();
            int unreadable = 0;
            foreach (MethodBase target in harmony.GetPatchedMethods().ToArray())
            {
                Patches patches;
                try { patches = harmony.GetPatchInfo(target); }
                catch (NullReferenceException) { unreadable++; continue; }
                if (patches == null) continue;
                foreach (Patch patch in patches.Prefixes.Concat(patches.Postfixes))
                    if (patch.owner == owner && patch.patch != null && patch.patch.DeclaringType != null && patch.patch.DeclaringType.Assembly == product) hooks.Add(patch.patch);
            }
            var before = new HarmonyMethod(typeof(HookLedger).GetMethod("Before", BindingFlags.Static | BindingFlags.NonPublic));
            var after = new HarmonyMethod(typeof(HookLedger).GetMethod("After", BindingFlags.Static | BindingFlags.NonPublic));
            int refused = 0;
            foreach (MethodInfo hook in hooks)
            {
                try { harmony.Patch(hook, before, after); Rows[hook] = new Row(); }
                catch (Exception) { refused++; }
            }
            return new JObject { ["hooks"] = hooks.Count, ["watched"] = Rows.Count, ["refused"] = refused, ["unreadableTargets"] = unreadable };
        }

        internal static void Reset() { foreach (Row row in Rows.Values) row.Calls = row.Ticks = row.Longest = 0; }

        internal static JObject Read(int frames)
        {
            var rows = new JArray();
            foreach (KeyValuePair<MethodBase, Row> pair in Rows.Where(pair => pair.Value.Calls != 0).OrderByDescending(pair => pair.Value.Ticks))
                rows.Add(new JObject { ["hook"] = pair.Key.DeclaringType.Name + "." + pair.Key.Name, ["calls"] = pair.Value.Calls,
                    ["callsPerFrame"] = Math.Round((double)pair.Value.Calls / frames, 3), ["usPerCall"] = Math.Round(pair.Value.Ticks * 1e6 / Stopwatch.Frequency / pair.Value.Calls, 3),
                    ["usPerCallWithoutLongest"] = pair.Value.Calls < 2 ? (double?)null : Math.Round((pair.Value.Ticks - pair.Value.Longest) * 1e6 / Stopwatch.Frequency / (pair.Value.Calls - 1), 3),
                    ["usLongest"] = Math.Round(pair.Value.Longest * 1e6 / Stopwatch.Frequency, 1), ["msPerFrame"] = Math.Round(pair.Value.Ticks * 1e3 / Stopwatch.Frequency / frames, 5) });
            return new JObject { ["frames"] = frames, ["callsPerFrame"] = Math.Round((double)Rows.Values.Sum(row => row.Calls) / frames, 2),
                ["msPerFrame"] = Math.Round(Rows.Values.Sum(row => row.Ticks) * 1e3 / Stopwatch.Frequency / frames, 4),
                ["msPerFrameWithoutLongest"] = Math.Round(Rows.Values.Sum(row => row.Ticks - row.Longest) * 1e3 / Stopwatch.Frequency / frames, 4), ["rows"] = rows };
        }

        // Exactly the hooks that Install wrapped: UnpatchAll reads every patched method and stops at one that Install could only skip.
        internal static void Remove()
        {
            if (harmony == null) return;
            var failed = new List<Exception>();
            foreach (MethodBase hook in Rows.Keys.ToArray())
            {
                try { harmony.Unpatch(hook, HarmonyPatchType.All, Id); Rows.Remove(hook); }
                catch (Exception exception) { failed.Add(exception); }
            }
            if (failed.Count != 0) throw new AggregateException("timing wrappers stayed on " + failed.Count + " hooks", failed);
            harmony = null;
        }

        private static void Before(out long __state) { __state = Stopwatch.GetTimestamp(); }
        private static void After(MethodBase __originalMethod, long __state)
        {
            long spent = Stopwatch.GetTimestamp() - __state;
            Row row;
            if (Rows.TryGetValue(__originalMethod, out row)) { row.Calls++; row.Ticks += spent; if (spent > row.Longest) row.Longest = spent; }
        }
    }

    internal sealed partial class DeedLifecycleProbe
    {
        /// <summary>Frame lengths, collections and managed growth of one window, kept in numbers until the window is over.</summary>
        private sealed class FrameWindow
        {
            private readonly double[] milliseconds = new double[60000];
            private readonly bool[] collected = new bool[60000];
            private int count, lastFrame = -1, collections, missed;
            private long memory, grown;
            private bool armed;

            internal int Count { get { return count; } }

            // The first call only sets the marks. A frame's own length is what the engine reports at the next one.
            internal void Sample()
            {
                int frame = Time.frameCount, now = GC.CollectionCount(0);
                if (frame == lastFrame) return;
                long used = GC.GetTotalMemory(false);
                if (armed && count < milliseconds.Length)
                {
                    if (frame != lastFrame + 1) missed++;
                    milliseconds[count] = Time.unscaledDeltaTime * 1000.0;
                    collected[count++] = now != collections;
                    if (now == collections && used > memory) grown += used - memory;
                }
                armed = true;
                lastFrame = frame;
                collections = now;
                memory = used;
            }

            internal JObject Write(string path)
            {
                var text = new StringBuilder("frame,frame_ms,gc_changed\n");
                for (int i = 0; i < count; i++) text.Append(i).Append(',').Append(milliseconds[i].ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(collected[i] ? 1 : 0).Append('\n');
                File.WriteAllText(path, text.ToString());
                double[] sorted = milliseconds.Take(count).OrderBy(value => value).ToArray();
                Func<double, double> rank = share => sorted.Length == 0 ? 0 : Math.Round(sorted[Math.Max(0, (int)Math.Ceiling(share * sorted.Length) - 1)], 3);
                return new JObject { ["file"] = Path.GetFileName(path), ["frames"] = count, ["missed"] = missed, ["seconds"] = Math.Round(sorted.Sum() / 1000, 2), ["medianMs"] = rank(0.5),
                    ["p95Ms"] = rank(0.95), ["p99Ms"] = rank(0.99), ["maxMs"] = rank(1), ["above33"] = sorted.Count(value => value > 33.3), ["above50"] = sorted.Count(value => value > 50),
                    ["collections"] = collected.Take(count).Count(value => value), ["managedBytesPerFrame"] = count == 0 ? 0 : grown / count };
            }
        }

        private delegate object HoldQuery(UnitEntityData unit, out AreaEffectEntityData area);

        /// <summary>
        /// Matched cost of ordinary play, with no Black Tentacles anywhere: standing, walking and a shooting fight as undisturbed frames; the
        /// same walk and fight once more with every product hook counted; and repeated direct calls beside an empty control.
        /// </summary>
        private IEnumerator<object> WorkCost()
        {
            Game game = Game.Instance;
            UnitEntityData main = game.Player.MainCharacter.Value;
            game.IsPaused = true;
            Vector3 from, to;
            if (!ClearLine(45d / FeetPerMeter, true, out from, out to) && !ClearLine(45d / FeetPerMeter, false, out from, out to))
                throw new InvalidOperationException("no straight walkable line of 45 ft was found near the main character");
            Vector3 along = (to - from).normalized, across = Vector3.Cross(Vector3.up, along);
            Vector3[] slots = Enumerable.Range(0, 6).Select(i => across * ((i % 3 - 1) * 1.5f) + along * (i / 3 * 1.5f)).ToArray();
            var party = new List<UnitEntityData>();
            var weapons = new List<ItemEntityWeapon>();
            for (int i = 0; i < slots.Length; i++)
            {
                UnitEntityData unit = Gunslinger("WorkCost" + i, from + slots[i], 5, 18);
                unit.IsBrainActive = false;
                weapons.Add(Equip(unit, Firearm("Musket")));
                party.Add(unit);
            }
            yield return Until("the party", () => party.All(unit => unit.IsInState && unit.View != null), 30);
            tentacles.Own("hook ledger", HookLedger.Remove);

            CameraRig rig = game.UI.GetCameraRig();
            Vector3 cameraBefore = rig.transform.position;
            bool fixedBefore = game.CameraController.FixCamera.Value;
            tentacles.Own("work cost camera", () => { game.CameraController.FixCamera.Value = fixedBefore; rig.ScrollToImmediately(cameraBefore); });
            game.CameraController.FixCamera.Value = true;
            rig.ScrollToImmediately((from + to) / 2);
            int width = Screen.width, height = Screen.height, sync = QualitySettings.vSyncCount, target = Application.targetFrameRate;
            bool full = Screen.fullScreen;
            tentacles.Own("work cost display", () => { Screen.SetResolution(width, height, full); QualitySettings.vSyncCount = sync; Application.targetFrameRate = target; });
            Screen.SetResolution(1280, 720, true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            game.IsPaused = false;
            yield return Until("the settled scene", WaitSeconds(5), 30);
            Record["scene"] = new JObject { ["units"] = game.State.Units.Count(), ["areas"] = game.State.AreaEffects.Count(), ["screen"] = Screen.width + "x" + Screen.height,
                ["quality"] = QualitySettings.GetQualityLevel(), ["fov"] = Math.Round(rig.Camera.fieldOfView, 2), ["meters"] = Math.Round(Vector3.Distance(from, to), 2),
                ["processor"] = SystemInfo.processorType, ["graphics"] = SystemInfo.graphicsDeviceName };

            // Undisturbed frames.
            var frames = new JObject();
            Record["frames"] = frames;
            for (int round = 1; round <= 3; round++)
            {
                var still = new FrameWindow();
                Func<bool> stood = WaitSeconds(8);
                yield return Until("standing " + round, () => { still.Sample(); return stood(); }, 60);
                frames["still" + round] = still.Write(Path.Combine(evidenceDirectory, "frames-still" + round + ".csv"));
                var walk = new FrameWindow();
                foreach (object wait in WorkCostWalk(party, slots, from, to, 2, walk.Sample)) yield return wait;
                frames["walk" + round] = walk.Write(Path.Combine(evidenceDirectory, "frames-walk" + round + ".csv"));
            }

            // A fight that nobody can win or lose: six muskets against one motionless target.
            UnitEntityData foe = SpawnHostile(party[0], to + along * 2f);
            foe.IsBrainActive = false;
            foe.Descriptor.Stats.HitPoints.AddModifier(50000, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.None);
            foe.Descriptor.State.AddCondition(UnitCondition.CantMove);
            yield return Until("the target", () => foe.IsInState, 20);
            // Every order starts with a loaded, sound weapon, so that both builds fire the same way for as long as the window lasts. An order
            // given during the pause between two attacks ends at once, and repeating it every frame would measure this loop.
            Action orders = () =>
            {
                for (int i = 0; i < party.Count; i++)
                    if (party[i].Commands.Empty && party[i].CombatState.Cooldown.StandardAction <= 0) { LoadRound(weapons[i]); party[i].Commands.Run(new UnitAttack(foe)); }
            };
            Func<int> shots = () => observer.Shots.Count;
            foreach (UnitEntityData unit in party) observer.Shooters.Add(unit);
            for (int round = 1; round <= 2; round++)
            {
                var fight = new FrameWindow();
                int firedBefore = shots();
                Func<bool> fought = WaitSeconds(15);
                yield return Until("fight " + round, () => { fight.Sample(); orders(); return fought(); }, 90);
                JObject row = fight.Write(Path.Combine(evidenceDirectory, "frames-fight" + round + ".csv"));
                row["shots"] = shots() - firedBefore;
                frames["fight" + round] = row;
            }
            foreach (UnitEntityData unit in party) unit.Commands.InterruptAll(true);
            Expect(shots() > 0, "nobody fired in the fight");

            // Repeated direct calls. The control is an empty call of the same shape.
            game.IsPaused = true;
            yield return Until("the pause", WaitSeconds(0), 5);
            Type runtime = Product("KingmakerGunslinger.Spells.BlackTentacles.BlackTentaclesRuntime");
            var hold = (HoldQuery)Delegate.CreateDelegate(typeof(HoldQuery), runtime.GetMethod("HoldOn", Any));
            var tick = (Action)Delegate.CreateDelegate(typeof(Action), runtime.GetMethod("Tick", Any));
            var early = (Action)Delegate.CreateDelegate(typeof(Action), runtime.GetMethod("BeforeTimeAdvances", Any));
            UnitEntityData[] all = game.State.Units.ToArray();
            var calls = new JObject();
            Record["calls"] = calls;
            AreaEffectEntityData ignored;
            calls["control"] = Repeated(20000, i => { });
            calls["hold question"] = Repeated(20000, i => hold(all[i % all.Length], out ignored));
            calls["tentacle tick"] = Repeated(20000, i => tick());
            calls["before time advances"] = Repeated(20000, i => early());
            calls["armor class rule"] = Repeated(2000, i => Rulebook.Trigger(new RuleCalculateAC(party[i % party.Count], foe, Kingmaker.RuleSystem.AttackType.Ranged)));
            calls["attack bonus rule"] = Repeated(2000, i => Rulebook.Trigger(new RuleCalculateAttackBonus(party[i % party.Count], foe, weapons[i % party.Count], 0)));
            Record["eventReads"] = EventReads(party[0], foe, weapons[0]);

            // The counted windows come last. A hook that was wrapped once keeps a detour, so nothing after this point may be timed.
            Assembly product = ProductProbes.Entry().Assembly;
            var ledger = new JObject();
            Record["hooks"] = ledger;
            ledger["installed"] = HookLedger.Install(product, ProductProbes.ProductId);
            game.IsPaused = false;
            yield return Until("the hooks to settle", WaitSeconds(1), 20);
            HookLedger.Reset();
            int start = Time.frameCount, counted = shots();
            Func<bool> done = WaitSeconds(12);
            yield return Until("the counted fight", () => { orders(); return done(); }, 90);
            ledger["fight"] = HookLedger.Read(Time.frameCount - start);
            ledger["fight"]["shots"] = shots() - counted;
            foreach (UnitEntityData unit in party) unit.Commands.InterruptAll(true);
            foe.IsInGame = false;
            foreach (UnitEntityData unit in party.Concat(new[] { foe, main })) unit.CombatState.LeaveCombat();
            yield return Until("the end of the fight", () => !party.Any(unit => unit.IsInCombat), 30);
            yield return Until("the hooks to settle again", WaitSeconds(1), 20);
            HookLedger.Reset();
            start = Time.frameCount;
            foreach (object wait in WorkCostWalk(party, slots, from, to, 1, null)) yield return wait;
            ledger["walk"] = HookLedger.Read(Time.frameCount - start);
            HookLedger.Remove();
            Expect(game.State.AreaEffects.Count() == 0 || (int)ProductStatic(TentacleViews, "OpenCount") == 0, "a tentacle field was open during the measurement");
        }

        /// <summary>
        /// The product reads the engine's attack events directly for its rules and by member name for its trace. Both must see the same
        /// weapon, marker count and definition, on the fight's real shots and on a melee attack. A build without the second read is only noted.
        /// </summary>
        private JToken EventReads(UnitEntityData attacker, UnitEntityData foe, ItemEntityWeapon musket)
        {
            Type lookup = Product("KingmakerGunslinger.Diagnostics.FirearmMarkerLookup");
            MethodInfo direct = lookup.GetMethod("ReadFromRuleEvent", Any, null, new[] { typeof(object) }, null), full = lookup.GetMethod("DescribeRuleEvent", Any);
            if (direct == null || full == null) return "this build has one read";
            var sword = new ItemEntityWeapon(PlainWeapon("StandardLongsword", false));
            var events = new List<RulebookEvent> { new RuleAttackWithWeapon(attacker, foe, musket, 0), new RuleAttackWithWeapon(attacker, foe, sword, 0),
                new RuleCalculateAC(attacker, foe, Kingmaker.RuleSystem.AttackType.Melee) };
            foreach (RuleAttackRoll roll in observer.Shots.Select(shot => shot.Key).Take(12))
            {
                events.Add(roll);
                if (roll.RuleAttackWithWeapon != null) events.Add(roll.RuleAttackWithWeapon);
            }
            var rows = new JArray();
            foreach (RulebookEvent evt in events)
            {
                object a = direct.Invoke(null, new object[] { evt }), b = full.Invoke(null, new object[] { evt });
                string[] read = new[] { a, b }.Select(value => Member(value, "HasWeapon") + "/" + Member(value, "MarkerCount") + "/" + (Member(value, "Definition") ?? "none")).ToArray();
                rows.Add(evt.GetType().Name + " " + read[0]);
                Expect(read[0] == read[1], "the direct read of " + evt.GetType().Name + " says " + read[0] + " and the full read " + read[1]);
            }
            return rows;
        }

        private IEnumerable<object> WorkCostWalk(List<UnitEntityData> party, Vector3[] slots, Vector3 from, Vector3 to, int rounds, Action sample)
        {
            for (int leg = 0; leg < rounds * 2; leg++)
            {
                Vector3 goal = leg % 2 == 0 ? to - (to - from).normalized * 1.5f : from;
                UnitMoveTo[] moves = party.Select((unit, i) =>
                {
                    var move = new UnitMoveTo(goal + slots[i], 0.3f);
                    unit.Commands.Run(move);
                    return move;
                }).ToArray();
                yield return Until("a walk", () => { if (sample != null) sample(); return moves.All(move => move.IsFinished); }, 60);
            }
        }

        private static JObject Repeated(int count, Action<int> call)
        {
            for (int i = 0; i < count / 10; i++) call(i);
            var times = new List<double>();
            var bytes = new List<double>();
            for (int round = 0; round < 7; round++)
            {
                int collections = GC.CollectionCount(0);
                long memory = GC.GetTotalMemory(false), start = Stopwatch.GetTimestamp();
                for (int i = 0; i < count; i++) call(i);
                times.Add((Stopwatch.GetTimestamp() - start) * 1e6 / Stopwatch.Frequency / count);
                if (GC.CollectionCount(0) == collections) bytes.Add(Math.Max(0, GC.GetTotalMemory(false) - memory) / (double)count);
            }
            times.Sort();
            bytes.Sort();
            return new JObject { ["calls"] = count, ["rounds"] = 7, ["usMedian"] = Math.Round(times[3], 4), ["usMin"] = Math.Round(times[0], 4), ["usMax"] = Math.Round(times[6], 4),
                ["roundsWithoutCollection"] = bytes.Count, ["bytesMedian"] = bytes.Count == 0 ? (double?)null : Math.Round(bytes[bytes.Count / 2], 1) };
        }
    }
}
