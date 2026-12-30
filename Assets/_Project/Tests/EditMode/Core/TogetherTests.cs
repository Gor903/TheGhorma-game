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
            fastSeconds = 40f,
            together = true,
            map = new[]
            {
                "#EE#########",
                "#..........#",
                "#....C..ss.#",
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
                "#.P........#",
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

        static StealthSim InALongHall()
        {
            string wall = new string('#', 40);
            return new StealthSim(Empty(new[] { wall, "#P" + new string('.', 36) + "E#", wall }), Config, true);
        }

        static float Between(StealthSim sim) => Vec2.Distance(sim.PlayerPosition, sim.Friend.Position);

        static void Go(StealthSim sim, float push, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) sim.Tick(new Vec2(push, 0f), Dt);
        }

        [Test]
        public void HeWalksBehind_AndStopsWithThePlayer()
        {
            StealthSim sim = InTheHall();
            Go(sim, Walk, 2f);
            Assert.AreEqual(Config.friend.gap, sim.PlayerPosition.X - sim.Friend.Position.X, 0.2f);
            Assert.AreEqual(Stance.Walk, sim.Friend.Stance);
            Go(sim, 0f, 1f);
            Assert.AreEqual(Config.friend.gap, sim.PlayerPosition.X - sim.Friend.Position.X, 0.06f);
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
        public void HeStartsBesideThePlayer()
        {
            var sim = new StealthSim(Empty(Level().map), Config, true);
            Assert.AreEqual((2.5f, 1.5f), (sim.PlayerPosition.X, sim.PlayerPosition.Y));
            Assert.AreEqual((1.5f, 1.5f), (sim.Friend.Position.X, sim.Friend.Position.Y));
        }

        [Test]
        public void WhenThePlayerTurnsBack_HeDoesNotWalkOn()
        {
            StealthSim sim = InTheHall();
            Go(sim, Walk, 4f);
            float turn = sim.Friend.Position.X;
            float farthest = turn;
            for (float t = 0f; t < 0.4f; t += Dt)
            {
                sim.Tick(new Vec2(-Walk, 0f), Dt);
                farthest = Math.Max(farthest, sim.Friend.Position.X);
            }
            Assert.LessOrEqual(farthest, turn + 0.1f);
        }

        [Test]
        public void CalledAfterPacing_HeTakesTheShortWay()
        {
            StealthSim sim = InTheHall();
            Go(sim, Walk, 2f);
            sim.ToggleFriend();
            for (int time = 0; time < 5; time++)
            {
                Go(sim, -Walk, 1f);
                Go(sim, Walk, 1f);
            }
            sim.ToggleFriend();
            Go(sim, 0f, 1f);
            Assert.AreEqual(Stance.Still, sim.Friend.Stance);
            Assert.Less(Between(sim), Config.friend.gap + 0.1f);
        }

        [Test]
        public void CalledWhileThePlayerWalksOn_HeHurries()
        {
            StealthSim sim = InALongHall();
            Go(sim, Walk, 1f);
            sim.ToggleFriend();
            Go(sim, Walk, 3f);
            sim.ToggleFriend();
            bool ran = false;
            for (float t = 0f; t < 6f; t += Dt)
            {
                sim.Tick(new Vec2(Walk, 0f), Dt);
                ran |= sim.Friend.Stance == Stance.Run;
            }
            Assert.Less(Between(sim), 2f * Config.friend.gap + 0.3f);
            Assert.IsTrue(ran, "he never ran");
        }

        [Test]
        public void ASneakingPlayer_IsNeverFollowedByARunner()
        {
            StealthSim sim = InALongHall();
            Go(sim, Walk, 1f);
            sim.ToggleFriend();
            Go(sim, Walk, 3f);
            sim.ToggleFriend();
            float before = Between(sim);
            for (float t = 0f; t < 6f; t += Dt)
            {
                sim.Tick(new Vec2((Config.move.deadZone + Config.move.walkFrom) / 2f, 0f), Dt);
                Assert.AreNotEqual(Stance.Run, sim.Friend.Stance);
            }
            Assert.Less(Between(sim), before);
        }

        // The other one always stands nearer, but only at the edge of his eye.
        [TestCase(4.7f, false)]
        [TestCase(5.3f, true)]
        public void AGuardGoesForTheOneHeSeesBest(float x, bool friend)
        {
            Vec2 seen = new Vec2(friend ? 4.5f : 5.5f, 1.5f);
            float facing = (seen - new Vec2(x, 2.5f)).AngleDegrees;
            var guard = new EnemySpec(EnemyKind.Patrol, new FixedPose(x, 2.5f, facing), Config.officer.View());
            var sim = new StealthSim(Empty(new[] { "##########", "#........#", "#........#", "#....P..E#", "##########" }, guard), Config, true);
            Assert.AreEqual((4.5f, 5.5f), (sim.Friend.Position.X, sim.PlayerPosition.X));
            Go(sim, 0f, 2f);
            Assert.AreEqual((Outcome.Shot, friend), (sim.Outcome, sim.FriendHit));
            Assert.AreEqual(0f, Angles.Delta(facing, sim.Officers[0].Pose.Facing), 1f);
        }

        static readonly string[] Room = { "##########", "#........#", "#........#", "#........#", "#....P..E#", "##########" };

        // The friend waits at 4.5 and the player stands at 5.5, both in the lowest row.
        static StealthSim Watched(string[] map, float x, float y, float facing)
        {
            var guard = new EnemySpec(EnemyKind.Patrol, new FixedPose(x, y, facing), Config.officer.View());
            var sim = new StealthSim(Empty(map, guard), Config, true);
            sim.ToggleFriend();
            return sim;
        }

        static void UntilHeAims(StealthSim sim, Vec2 stick)
        {
            for (int i = 0; i < 40 && !sim.Officers[0].Aiming; i++) sim.Tick(stick, Dt);
            Assert.IsTrue(sim.Officers[0].Aiming);
        }

        [Test]
        public void WhoStepsInNearer_IsNotShot_ByAnAimAtTheOther()
        {
            StealthSim sim = Watched(Room, 2f, 1.5f, 0f);
            UntilHeAims(sim, Vec2.Zero);
            float from = sim.Elapsed;
            while (sim.PlayerPosition.X > 4f && sim.Outcome == Outcome.Playing) sim.Tick(new Vec2(-1f, 0f), Dt);
            Assert.AreEqual(Outcome.Playing, sim.Outcome, "he is nearer before the shot");
            Go(sim, 0f, 2f);
            Assert.AreEqual((Outcome.Shot, true), (sim.Outcome, sim.FriendHit), "the one he aimed at all along");
            Assert.AreEqual(Config.officer.aimSeconds, sim.Elapsed - from, 2 * Dt);
        }

        [Test]
        public void WhenTheOneHeAimsAtIsGone_TheAimAtTheOtherStartsOver()
        {
            StealthSim sim = Watched(new[] { "##########", "#........#", "#####.####", "#....P..E#", "##########" }, 7.5f, 1.5f, 180f);
            UntilHeAims(sim, Vec2.Zero);
            Go(sim, 0f, Config.officer.aimSeconds / 2f);
            float gone = 0f;
            for (int i = 0; i < 60 && sim.Outcome == Outcome.Playing; i++)
            {
                // Behind the wall's edge at the latest when he is in the gap.
                if (sim.PlayerPosition.Y < 2f) gone = sim.Elapsed;
                sim.Tick(sim.PlayerPosition.Y < 3.4f ? new Vec2(0f, 1f) : Vec2.Zero, Dt);
            }
            Assert.AreEqual((Outcome.Shot, true), (sim.Outcome, sim.FriendHit));
            Assert.GreaterOrEqual(sim.Elapsed - gone, Config.officer.aimSeconds - Dt, "a full aim at the friend");
        }

        // The player rocks across the line on which both are equally near, so another one is nearer on every tick.
        [Test]
        public void BetweenTwoEquallyNear_HeStillFires()
        {
            StealthSim sim = Watched(Room, 5f, 3.5f, -90f);
            float push = Walk;
            for (int i = 0; i < 40 && !sim.Officers[0].Aiming; i++, push = -push) sim.Tick(new Vec2(push, 0f), Dt);
            Vec2 guard = sim.Officers[0].Pose.Position;
            bool friend = Vec2.Distance(sim.Friend.Position, guard) < Vec2.Distance(sim.PlayerPosition, guard);
            float from = sim.Elapsed;
            for (int i = 0; i < 40 && sim.Outcome == Outcome.Playing; i++, push = -push) sim.Tick(new Vec2(push, 0f), Dt);
            Assert.AreEqual((Outcome.Shot, friend), (sim.Outcome, sim.FriendHit));
            Assert.AreEqual(Config.officer.aimSeconds, sim.Elapsed - from, 2 * Dt);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WhoWasCaught_IsKnown(bool friend)
        {
            var guard = new EnemySpec(EnemyKind.Patrol, new FixedPose(friend ? 2.5f : 14.5f, 1.5f, 90f), Config.officer.View());
            StealthSim sim = InTheHall(guard);
            sim.ToggleFriend();
            // Out of everybody's sight until the player is far enough away.
            sim.Officers[0].Freeze(5.5f, new Vec2(8.5f, 1.5f));
            Go(sim, Walk, 5.4f);
            Assert.AreEqual(Outcome.Playing, sim.Outcome);
            Go(sim, 0f, 0.2f);
            sim.Officers[0].RaiseAlert(friend ? sim.Friend.Position : sim.PlayerPosition);
            Go(sim, 0f, 1f);
            Assert.AreEqual((Outcome.Caught, friend), (sim.Outcome, sim.FriendHit));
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
                    Assert.LessOrEqual(level.Solution.Seconds, Config.friend.mostSeconds, "seed " + seed);
                    longest = Math.Max(longest, level.Attempts);
                }
                TestContext.WriteLine((open ? "open" : "shut") + ": at most " + longest + " attempts");
            }
        }

        [Test]
        public void TheWayOut_HoldsAtEveryFrameRate()
        {
            foreach (bool open in new[] { false, true })
            {
                var generator = new LevelGenerator(Level(), Config, null, open);
                for (ulong seed = 1; seed <= 40; seed++)
                {
                    Assert.IsTrue(generator.TryGenerate(seed, out GeneratedLevel level), "seed " + seed);
                    foreach (int rate in new[] { 60, 30, 20 }) Follow(level, 1f / rate, "seed " + seed + (open ? " open" : " shut") + " at " + rate);
                }
            }
        }

        static void Follow(GeneratedLevel level, float dt, string name)
        {
            var sim = new StealthSim(level, Config, true);
            while (sim.Outcome == Outcome.Playing && sim.Elapsed < level.Solution.Seconds + 2f)
            {
                sim.Tick(Toward(sim, level.Solution.Route, dt), dt);
                Assert.Less(Highest(sim), Config.suspicion.suspiciousAt, name);
            }
            Assert.AreEqual(Outcome.Won, sim.Outcome, name);
        }

        static float Highest(StealthSim sim) => sim.Officers.Select(o => o.Suspicion).Concat(sim.Cameras.Select(c => c.Suspicion)).Max();

        // Follows the promised way by real frames.
        static Vec2 Toward(StealthSim sim, IReadOnlyList<Cell> route, float dt)
        {
            float at = (sim.Elapsed + dt) * Config.move.walkSpeed;
            int from = Math.Min((int)at, route.Count - 1);
            int to = Math.Min(from + 1, route.Count - 1);
            Vec2 way = Vec2.Lerp(route[from].Center, route[to].Center, at - (int)at) - sim.PlayerPosition;
            return way.Length < 0.02f ? Vec2.Zero : way * (Walk / way.Length);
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
                for (int i = 0; i < 400; i++)
                {
                    if (i % 90 == 89) sim.ToggleFriend();
                    sim.Tick(new Vec2(i % 100 < 50 ? Walk : -Walk, 0f), Dt);
                }
            }));
        }
    }
}
