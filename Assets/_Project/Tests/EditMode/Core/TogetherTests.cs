using System;
using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using NUnit.Framework;

namespace Hidden.Tests.Core
{
    // The level for two: the friend walks in the player's steps, can be seen himself, and nobody leaves alone.
    public class TogetherTests
    {
        const float Dt = 0.05f;
        const int Ed = 9;
        const int Seeds = 60;
        static readonly StealthConfig Config = new StealthConfig();
        static readonly float Walk = (Config.move.walkFrom + Config.move.runFrom) / 2f;

        public static LevelDef Level() => new LevelDef
        {
            id = "together01",
            fallbackSeed = 7,
            fastSeconds = 60f,
            together = true,
            map = new[]
            {
                "#EE#########",
                "#..........#",
                "#....C...s.#",
                "#..........#",
                "###D####..##",
                "#...##.....#",
                "#.s.##..C..#",
                "#.s.##.....#",
                "#..........#",
                "#.....C....#",
                "####..######",
                "#......C..s#",
                "#..C......s#",
                "#P.........#",
                "############",
            },
            slots = new[]
            {
                Patrol("yard", new[] { 2, 11, 9, 11, 9, 13, 2, 13 }, new[] { 4, 11, 9, 11, 9, 13, 4, 13 }),
                Patrol("room", new[] { 7, 7, 10, 7, 10, 9, 7, 9 }, new[] { 6, 6, 10, 6, 10, 9, 6, 9 }),
                new EnemySlotDef
                {
                    name = "watch", allowed = new[] { "Camera" },
                    mounts = new[] { new MountDef { x = 10.9f, y = 3.5f, facing = 190f }, new MountDef { x = 1.1f, y = 8.5f, facing = -30f } },
                },
            },
        };

        static EnemySlotDef Patrol(string name, params int[][] loops) => new EnemySlotDef
        {
            name = name, allowed = new[] { "Patrol" },
            routes = loops.Select(xy => new RouteDef { corners = Enumerable.Range(0, xy.Length / 2).Select(i => new CellDef { x = xy[2 * i], y = xy[2 * i + 1] }).ToArray() }).ToArray(),
        };

        static GeneratedLevel Empty(string[] map, params EnemySpec[] enemies) => new GeneratedLevel(1, GridMap.Parse(map), enemies, null, 1);

        static readonly string[] Hall = { "#################", "#P.............E#", "#################" };

        static StealthSim InTheHall(params EnemySpec[] enemies) => new StealthSim(Empty(Hall, enemies), Config, true);

        static void Go(StealthSim sim, float push, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) sim.Tick(new Vec2(push, 0f), Dt);
        }

        [Test]
        public void HeWalksBehind_AndStopsWithThePlayer()
        {
            StealthSim sim = InTheHall();
            Go(sim, Walk, 2f);
            Assert.AreEqual(Companion.Gap, sim.PlayerPosition.X - sim.Friend.Position.X, 0.2f);
            Assert.AreEqual(Stance.Walk, sim.Friend.Stance);
            Go(sim, 0f, 1f);
            Assert.AreEqual(Companion.Gap, sim.PlayerPosition.X - sim.Friend.Position.X, 0.06f);
            Assert.AreEqual(Stance.Still, sim.Friend.Stance);
        }

        [Test]
        public void HeTakesThePlayersOwnWay_RoundACorner_AndNeverThroughAWall()
        {
            var sim = new StealthSim(Empty(new[] { "######", "#...E#", "#.####", "#P####", "######" }), Config, true);
            GridMap map = GridMap.Parse(new[] { "######", "#...E#", "#.####", "#P####", "######" });
            for (int i = 0; i < 200 && sim.Outcome == Outcome.Playing; i++)
            {
                sim.Tick(sim.PlayerPosition.Y < 3.45f ? new Vec2(0f, Walk) : new Vec2(Walk, 0f), Dt);
                Assert.IsFalse(map.IsBlocked(Cell.Of(sim.Friend.Position)));
            }
            Assert.AreEqual(Outcome.Won, sim.Outcome);
        }

        [Test]
        public void ToldToWait_HeStays_AndTheExitWaitsForHim()
        {
            StealthSim sim = InTheHall();
            Go(sim, Walk, 1f);
            Assert.IsTrue(sim.ToggleFriend());
            Vec2 at = sim.Friend.Position;
            Go(sim, Walk, 8f);
            Assert.AreEqual((at.X, Outcome.Playing, true), (sim.Friend.Position.X, sim.Outcome, sim.FriendMissing));

            sim.ToggleFriend();
            Go(sim, 0f, 8f);
            Assert.AreEqual((Outcome.Won, false), (sim.Outcome, sim.FriendMissing));
        }

        [Test]
        public void AlonePlayers_HaveNoFriend_AndLeaveAsBefore()
        {
            var sim = new StealthSim(Empty(Hall), Config);
            Assert.IsNull(sim.Friend);
            Assert.IsFalse(sim.ToggleFriend());
            Go(sim, Walk, 8f);
            Assert.AreEqual(Outcome.Won, sim.Outcome);
        }

        [TestCase(true, Outcome.Shot)]
        [TestCase(false, Outcome.Playing)]
        public void AGuardWhoSeesTheFriendLeftBehind_ShootsThoughThePlayerIsGone(bool together, Outcome end)
        {
            var guard = new EnemySpec(EnemyKind.Patrol, new FixedPose(2.5f, 1.5f, 0f), Config.officer.View());
            var sim = new StealthSim(Empty(new[] { "#################", "#....P.........E#", "#################" }, guard), Config, together);
            sim.ToggleFriend();
            for (int i = 0; i < 22 && sim.Outcome == Outcome.Playing; i++) sim.Tick(new Vec2(1f, 0f), Dt);
            Assert.AreEqual(end, sim.Outcome);
            Assert.Greater(sim.PlayerPosition.X - 2.5f, Config.officer.range);
        }

        [Test]
        public void EverySeed_LetsBothOut_WithTheDoorShutOrOpen()
        {
            foreach (bool open in new[] { false, true })
            {
                var generator = new LevelGenerator(Level(), Config, null, open);
                int longest = 0;
                for (ulong seed = 1; seed <= Seeds; seed++)
                {
                    Assert.IsTrue(generator.TryGenerate(seed, out GeneratedLevel level), "seed " + seed);
                    longest = Math.Max(longest, level.Attempts);
                }
                TestContext.WriteLine((open ? "open" : "shut") + ": at most " + longest + " attempts");
            }
        }

        [Test]
        public void AHeavyDoor_IsAWall_UntilSomebodyOpensIt()
        {
            var door = new Cell(3, 10);
            Assert.IsTrue(GridMap.Parse(Level().map).IsBlocked(door));
            Assert.IsFalse(GridMap.Parse(Level().map, true).IsBlocked(door));
            var shut = new List<Cell>();
            var open = new List<Cell>();
            GridMap map = GridMap.Parse(Level().map);
            GridPath.Find(map, map.Start, map.Exits[0], shut);
            GridPath.Find(GridMap.Parse(Level().map, true), map.Start, map.Exits[0], open);
            Assert.Less(open.Count, shut.Count);
        }

        [Test]
        public void TheFirstEscapeWithAFriend_PaysOnce()
        {
            var store = new MemoryWardrobeStore { Text = "1|money=cash:0|trust=ed:4,sam:3" };
            var save = new PlayerSave(store, TestEconomy.Def());
            Assert.AreEqual((true, false, false), (save.EscapesWith(Ed), save.EscapesWith(5), save.OpensDoors));
            for (int time = 0; time < 2; time++)
            {
                var run = new Run(Empty(Hall), Config, 3, null, new LevelPay(save, Level(), 3, Ed), true);
                for (int i = 0; i < 400 && !run.Over; i++) run.Tick(new Vec2(Walk, 0f), Dt);
                Assert.IsTrue(run.Over && run.Sim.Outcome == Outcome.Won);
                Assert.AreEqual(time == 0 ? 1 : 0, run.Reward.Lines.Count(l => l.Kind == RewardKind.Together));
            }
            Assert.IsTrue(new PlayerSave(store, TestEconomy.Def()).Ties.EscapedWith(Ed));
        }

        [Test]
        public void Walking_AllocatesNothing()
        {
            StealthSim sim = InTheHall();
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < 400; i++) sim.Tick(new Vec2(i % 100 < 50 ? Walk : -Walk, 0f), Dt);
            }));
        }
    }
}
