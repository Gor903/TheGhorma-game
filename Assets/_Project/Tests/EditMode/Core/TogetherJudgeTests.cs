using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using Hidden.Core;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // Measures how fair the level for two is; run by hand after its map or its numbers change, since the guards against a broken one are in TogetherTests.
    public class TogetherJudgeTests
    {
        const int Seeds = 200;
        const int CarefulSeeds = 100;
        const int TicksPerStep = 20;
        const int MostFirstWaits = 4;
        const int ImpatientFrom = 120;
        const int MostSteps = 330;
        const int LuckSeed = 5;
        const float Arrived = 0.02f;
        static readonly int[] Rates = { 60, 30, 20 };
        static readonly float[] Hesitations = { 0.05f, 0.15f };
        static readonly StealthConfig Config = new StealthConfig();
        static readonly float Walk = (Config.move.walkFrom + Config.move.runFrom) / 2f;

        struct Try
        {
            public bool Won;
            public bool FriendHit;
            public float Seconds;
            public float Seen;
        }

        [Explicit("a measurement of some minutes")]
        [TestCase(false)]
        [TestCase(true)]
        public void Judge(bool open)
        {
            string table = Table(open, out int failed);
            TestContext.WriteLine(table);
            Assert.AreEqual(0, failed);
        }

        // The numbers as text, apart from the test so that they can be had without a test runner.
        public static string Table(bool open, out int failed)
        {
            var generator = new LevelGenerator(TogetherTests.Level(), Config, null, open);
            var levels = new List<GeneratedLevel>();
            var milliseconds = new List<float>();
            failed = 0;
            for (ulong seed = 1; seed <= Seeds; seed++)
            {
                long started = Stopwatch.GetTimestamp();
                bool made = generator.TryGenerate(seed, out GeneratedLevel level);
                milliseconds.Add((float)((Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency));
                if (made) levels.Add(level);
                else failed++;
            }

            var text = new StringBuilder();
            text.AppendLine("door " + (open ? "open" : "shut") + ", " + Seeds + " seeds");
            text.AppendLine("  failed seeds: " + failed);
            text.AppendLine("  attempts: " + Spread(levels.Select(l => (float)l.Attempts)));
            text.AppendLine("  way out, seconds: " + Spread(levels.Select(l => l.Solution.Seconds)));
            text.AppendLine("  making it, ms: " + Spread(milliseconds));
            foreach (int rate in Rates)
            {
                int won = 0, noticed = 0;
                foreach (GeneratedLevel level in levels)
                {
                    if (Follow(level, 1f / rate, out bool seen)) won++;
                    if (seen) noticed++;
                }
                text.AppendLine("  the way at " + rate + " fps: " + won + "/" + levels.Count + " out, " + noticed + " noticed");
            }
            foreach (float hesitation in Hesitations)
                foreach (bool together in new[] { false, true })
                    text.AppendLine("  careful, " + Number(hesitation * 100f) + "% hesitation, " + (together ? "with a friend" : "alone") + ": " + Careful(levels, hesitation, together));
            return text.ToString();
        }

        static bool Follow(GeneratedLevel level, float dt, out bool noticed)
        {
            var sim = new StealthSim(level, Config, true);
            noticed = false;
            while (sim.Outcome == Outcome.Playing && sim.Elapsed < level.Solution.Seconds + 2f)
            {
                sim.Tick(ScriptedWalk.Toward(sim, level.Solution.Route, Config.move, dt), dt);
                noticed |= sim.Noticed;
            }
            return sim.Outcome == Outcome.Won;
        }

        static string Careful(List<GeneratedLevel> levels, float hesitation, bool together)
        {
            var luck = new Random(LuckSeed);
            var tries = levels.Take(CarefulSeeds).Select(level => Escape(level, luck, hesitation, together)).ToList();
            List<Try> won = tries.Where(t => t.Won).ToList();
            List<Try> lost = tries.Where(t => !t.Won).ToList();
            string text = won.Count + "/" + tries.Count + " out on one life, in seconds " + Spread(won.Select(t => t.Seconds)) + ", seconds seen " + Spread(tries.Select(t => t.Seen));
            return together ? text + ", lost by the friend " + lost.Count(t => t.FriendHit) + " of " + lost.Count : text;
        }

        // Looks again at every step and takes the unseen way from where he is, but sometimes stands still instead; he never tells his friend to wait.
        static Try Escape(GeneratedLevel level, Random luck, float hesitation, bool together)
        {
            var sim = new StealthSim(level, Config, together);
            var solver = new RouteSolver(level.Map, Config);
            var path = new List<Cell>();
            float dt = solver.StepSeconds / TicksPerStep;
            float seen = 0f;
            int waits = luck.Next(1, MostFirstWaits + 1);
            for (int step = 0; step < MostSteps && sim.Outcome == Outcome.Playing; step++)
            {
                Cell at = Cell.Of(sim.PlayerPosition);
                Cell goal = at;
                bool alarmed = sim.Officers.Any(o => o.State == OfficerState.Alert);
                if (step >= waits && luck.NextDouble() >= hesitation)
                {
                    if (step >= ImpatientFrom || alarmed)
                    {
                        if (GridPath.Find(level.Map, at, level.Map.Exits[0], path) && path.Count > 1) goal = path[1];
                    }
                    else
                    {
                        SolveResult way = solver.Search(level.Enemies, at, step, 0, 0);
                        if (way.Solvable) goal = way.Route[1];
                    }
                }
                for (int tick = 0; tick < TicksPerStep && sim.Outcome == Outcome.Playing; tick++)
                {
                    Vec2 toGoal = goal.Center - sim.PlayerPosition;
                    sim.Tick(toGoal.Length < Arrived ? Vec2.Zero : toGoal * (Walk / toGoal.Length), dt);
                    if (sim.Seen) seen += dt;
                }
            }
            return new Try { Won = sim.Outcome == Outcome.Won, FriendHit = sim.FriendHit, Seconds = sim.Elapsed, Seen = seen };
        }

        static string Spread(IEnumerable<float> values)
        {
            float[] sorted = values.OrderBy(v => v).ToArray();
            if (sorted.Length == 0) return "none";
            return Number(At(sorted, 0.5f)) + " / " + Number(At(sorted, 0.95f)) + " / " + Number(sorted[sorted.Length - 1]);
        }

        static float At(float[] sorted, float share) => sorted[Math.Min(sorted.Length - 1, (int)(share * sorted.Length))];

        static string Number(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
