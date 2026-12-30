using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // One attempt at a level, driven only by the stick and time so it can be replayed exactly.
    public sealed class StealthSim
    {
        readonly GridMap map;
        readonly StealthConfig config;
        readonly Officer[] officers;
        readonly WallCamera[] cameras;
        // Per guard, whether the one he goes for is the friend.
        readonly bool[] afterFriend;
        readonly List<Flight> flights = new List<Flight>();
        readonly Smoke smoke = new Smoke();
        float bottleHearing;
        float smokeRadius;
        float smokeSeconds;
        float jammedFor;
        float jammedSeconds;

        public Vec2 PlayerPosition { get; private set; }
        public Stance Stance { get; private set; }
        public bool InShadow { get; private set; }
        public bool Hidden { get; private set; }
        public Outcome Outcome { get; private set; }
        // The friend is the one who was caught or shot.
        public bool FriendHit { get; private set; }
        public float Elapsed { get; private set; }
        // The friend who escapes too, or null when the player is alone.
        public Companion Friend { get; }
        // The player is at the exit and his friend is not.
        public bool FriendMissing => Friend != null && Outcome == Outcome.Playing && map.IsExit(Cell.Of(PlayerPosition));
        public IReadOnlyList<Officer> Officers => officers;
        public IReadOnlyList<WallCamera> Cameras => cameras;
        public IReadOnlyList<Flight> Flights => flights;
        public Smoke Smoke => smoke;
        public bool Jammed => jammedSeconds < jammedFor;
        // The share of the jam still to come, from 1 down to 0.
        public float JamLeft => Jammed ? 1f - jammedSeconds / jammedFor : 0f;

        public StealthSim(GeneratedLevel level, StealthConfig config, bool together = false)
        {
            this.config = config;
            map = level.Map;
            PlayerPosition = map.Start.Center;
            if (together) Friend = new Companion(map, config);
            var officerList = new List<Officer>();
            var cameraList = new List<WallCamera>();
            foreach (EnemySpec enemy in level.Enemies)
            {
                if (enemy.Kind == EnemyKind.Patrol) officerList.Add(new Officer(map, enemy.Motion, enemy.View, config, smoke));
                else cameraList.Add(new WallCamera(map, enemy.Motion, enemy.View, config, smoke));
            }
            officers = officerList.ToArray();
            cameras = cameraList.ToArray();
            afterFriend = new bool[officers.Length];
        }

        public void Tick(Vec2 stick, float dt)
        {
            if (Outcome != Outcome.Playing) return;

            float rangeMultiplier = MovePlayer(stick, dt);
            Friend?.Tick(PlayerPosition, Stance, dt);
            // Two leave together or not at all.
            if (map.IsExit(Cell.Of(PlayerPosition)) && (Friend == null || Vec2.Distance(Friend.Position, PlayerPosition) <= config.friend.togetherDistance))
            {
                Outcome = Outcome.Won;
                return;
            }

            Elapsed += dt;
            smoke.Tick(dt);
            // Before the officers, so a guard already turns on the tick he hears it.
            for (int i = 0; i < flights.Count; i++)
                if (flights[i].Tick(dt)) Land(flights[i]);
            for (int i = 0; i < officers.Length; i++)
            {
                bool friend = Friend != null && AimsOrGoesForFriend(i, rangeMultiplier);
                if (friend != afterFriend[i]) officers[i].AimAnew();
                afterFriend[i] = friend;
                officers[i].Tick(friend ? Friend.Position : PlayerPosition, friend ? Friend.RangeMultiplier : rangeMultiplier, dt);
            }
            bool jammed = Jammed;
            if (jammed) jammedSeconds += dt;
            for (int i = 0; i < cameras.Length; i++)
            {
                if (jammed)
                {
                    cameras[i].TickBlind(dt);
                    continue;
                }
                bool friend = Friend != null && GoesForFriend(cameras[i].Notice(PlayerPosition, rangeMultiplier),
                    cameras[i].Notice(Friend.Position, Friend.RangeMultiplier), cameras[i].Pose.Position);
                cameras[i].Tick(friend ? Friend.Position : PlayerPosition, friend ? Friend.RangeMultiplier : rangeMultiplier, dt);
                if (cameras[i].Alarmed) AlertOfficersNear(cameras[i].Pose.Position, friend ? Friend.Position : PlayerPosition);
            }

            for (int i = 0; i < officers.Length; i++)
            {
                bool caught = officers[i].Catches(PlayerPosition);
                if (caught || Friend != null && officers[i].Catches(Friend.Position))
                {
                    Outcome = Outcome.Caught;
                    FriendHit = !caught;
                }
                else if (officers[i].Fired && Outcome == Outcome.Playing)
                {
                    Outcome = Outcome.Shot;
                    FriendHit = afterFriend[i];
                }
            }
        }

        // Tells the friend to stay or to come; false when there is none.
        public bool ToggleFriend()
        {
            if (Friend == null || Outcome != Outcome.Playing) return false;
            Friend.ToggleWait();
            return true;
        }

        // A guard who aims stays with that one while he can, or two who are equally near would keep him from ever firing.
        bool AimsOrGoesForFriend(int guard, float rangeMultiplier)
        {
            Officer officer = officers[guard];
            bool current = afterFriend[guard];
            if (officer.Aiming && officer.InFocus(current ? Friend.Position : PlayerPosition, current ? Friend.RangeMultiplier : rangeMultiplier)) return current;
            return GoesForFriend(officer.Notice(PlayerPosition, rangeMultiplier), officer.Notice(Friend.Position, Friend.RangeMultiplier), officer.Pose.Position);
        }

        // The one seen better; the nearer one when both are seen alike.
        bool GoesForFriend(float player, float friend, Vec2 from) => friend > player || friend > 0f && friend == player && Nearer(from);

        // Whether the friend is the closer of the two to that place.
        bool Nearer(Vec2 to) => Vec2.Distance(Friend.Position, to) < Vec2.Distance(PlayerPosition, to);

        // Sends every guard within the radius to look, walls or not; anything loud can call it.
        public void MakeNoise(Vec2 at, float radius)
        {
            for (int i = 0; i < officers.Length; i++)
                if (Vec2.Distance(at, officers[i].Pose.Position) <= radius) officers[i].Hear(at);
        }

        // Where a throw would land; the aim is a share of the full throw, and longer than 1 counts as 1.
        public Vec2 ThrowLanding(Vec2 aim, float throwCells)
        {
            float length = aim.Length;
            if (length > 1f) aim = aim * (1f / length);
            return Landing.Nearest(map, PlayerPosition + aim * throwCells);
        }

        public bool ThrowBottle(Vec2 aim, BottleDef bottle)
        {
            bottleHearing = bottle.hearCells;
            return Throw(KitItem.Bottle, ThrowLanding(aim, bottle.throwCells), bottle.cellsPerSecond, bottle.minSeconds);
        }

        public bool ThrowSmoke(Vec2 aim, SmokeDef can)
        {
            smokeRadius = can.widthCells / 2f;
            smokeSeconds = can.seconds;
            return Throw(KitItem.Smoke, ThrowLanding(aim, can.throwCells), can.cellsPerSecond, can.minSeconds);
        }

        bool Throw(KitItem item, Vec2 to, float cellsPerSecond, float minSeconds)
        {
            if (Outcome != Outcome.Playing) return false;
            float seconds = Math.Max(minSeconds, Vec2.Distance(PlayerPosition, to) / cellsPerSecond);
            FreeFlight().Start(item, PlayerPosition, to, seconds);
            return true;
        }

        Flight FreeFlight()
        {
            for (int i = 0; i < flights.Count; i++)
                if (!flights[i].Flying) return flights[i];
            flights.Add(new Flight());
            return flights[flights.Count - 1];
        }

        void Land(Flight flight)
        {
            if (flight.Item == KitItem.Smoke) smoke.Add(flight.To, smokeRadius, smokeSeconds);
            else MakeNoise(flight.To, bottleHearing);
        }

        // Pointless with no camera, and a second one would only run out beside the first.
        public bool CanJam => Outcome == Outcome.Playing && cameras.Length > 0 && !Jammed;

        // Every camera goes blind at once; false when there was nothing to switch off.
        public bool Jam(JammerDef jammer)
        {
            if (!CanJam) return false;
            jammedFor = jammer.seconds;
            jammedSeconds = 0f;
            for (int i = 0; i < cameras.Length; i++) cameras[i].TickBlind(0f);
            return true;
        }

        // The nearest guard the electroshock reaches with a clear line, or -1.
        public int ShockTarget(ShockDef shock) => Nearest(shock.rangeCells, stopped: false, fromBehind: false);

        // The guard it froze, or -1 when none was in reach.
        public int Shock(ShockDef shock)
        {
            int target = ShockTarget(shock);
            if (target >= 0) officers[target].Freeze(shock.seconds, PlayerPosition);
            return target;
        }

        // The nearest guard with his back to the player and close enough for the knife, or -1.
        public int KnifeTarget(KnifeDef knife) => Nearest(knife.rangeCells, stopped: false, fromBehind: true);

        // The guard who put his hands up, or -1.
        public int Knife(KnifeDef knife)
        {
            int target = KnifeTarget(knife);
            if (target >= 0) officers[target].Hold(knife.seconds, PlayerPosition);
            return target;
        }

        // A guard who can still do harm goes first; one already frozen or held is only shot when no other is in sight.
        public int GunTarget(GunDef gun)
        {
            int active = Nearest(gun.rangeCells, stopped: false, fromBehind: false);
            return active >= 0 ? active : Nearest(gun.rangeCells, stopped: true, fromBehind: false);
        }

        // The guard it put down, or -1 when no shot was fired.
        public int Shoot(GunDef gun)
        {
            int target = GunTarget(gun);
            if (target < 0) return target;
            officers[target].PutDown(officers[target].Pose);
            MakeNoise(PlayerPosition, gun.hearCells);
            return target;
        }

        // A guard shot in an earlier life of the same run is still lying there in this one.
        internal void KeepDown(StealthSim earlier)
        {
            for (int i = 0; i < officers.Length; i++)
                if (earlier.officers[i].State == OfficerState.Down) officers[i].PutDown(earlier.officers[i].Pose);
        }

        // Among the guards who are stopped, or those who are not, but never one who is down; smoke does not matter to the player's own aim.
        int Nearest(float reach, bool stopped, bool fromBehind)
        {
            int nearest = -1;
            if (Outcome != Outcome.Playing) return nearest;
            for (int i = 0; i < officers.Length; i++)
            {
                Officer officer = officers[i];
                float distance = Vec2.Distance(PlayerPosition, officer.Pose.Position);
                if (officer.State == OfficerState.Down || officer.Stopped != stopped) continue;
                if (distance > reach || nearest >= 0 && distance == reach) continue;
                if (fromBehind && !officer.HasBehind(PlayerPosition)) continue;
                if (!GridRay.HasLine(map, PlayerPosition, officer.Pose.Position)) continue;
                nearest = i;
                reach = distance;
            }
            return nearest;
        }

        // A guard within reach with his back turned, or stopped, when he sees nothing from any side; he never feels it.
        public bool CanRob(int guard, float reach)
        {
            Officer officer = officers[guard];
            Vec2 at = officer.Pose.Position;
            if (Outcome != Outcome.Playing || Vec2.Distance(PlayerPosition, at) > reach) return false;
            return (officer.Stopped || officer.HasBehind(PlayerPosition)) && GridRay.HasLine(map, PlayerPosition, at);
        }

        // Whether any guard or camera shows a "?" or a "!" now.
        public bool Noticed => AnyoneNotices(countNoise: true);

        // The same, but a guard who only went to look at a noise has seen nobody.
        public bool Seen => AnyoneNotices(countNoise: false);

        bool AnyoneNotices(bool countNoise)
        {
            for (int i = 0; i < officers.Length; i++)
            {
                if (officers[i].State == OfficerState.Alert) return true;
                if (officers[i].State == OfficerState.Suspicious && (countNoise || !officers[i].OnlyHeard)) return true;
            }
            for (int i = 0; i < cameras.Length; i++)
                if (cameras[i].Suspicion >= config.suspicion.suspiciousAt) return true;
            return false;
        }

        // The most suspicion anybody has now, for the level check.
        internal float HighestSuspicion
        {
            get
            {
                float most = 0f;
                for (int i = 0; i < officers.Length; i++) most = Math.Max(most, officers[i].Suspicion);
                for (int i = 0; i < cameras.Length; i++) most = Math.Max(most, cameras[i].Suspicion);
                return most;
            }
        }

        // Returns how far enemies can see the player now, as a fraction of their range.
        float MovePlayer(Vec2 stick, float dt)
        {
            float push = stick.Length;
            Stance = MoveModel.StanceOf(push, config.move);
            if (Stance != Stance.Still)
            {
                float distance = MoveModel.SpeedOf(Stance, config.move) * dt;
                PlayerPosition = MoveModel.Slide(map, PlayerPosition, stick * (distance / push), config.move.radius);
            }
            InShadow = map.IsShadow(Cell.Of(PlayerPosition));
            float rangeMultiplier = MoveModel.RangeMultiplier(Stance, InShadow, config.visibility);
            Hidden = rangeMultiplier <= 0f;
            return rangeMultiplier;
        }

        void AlertOfficersNear(Vec2 camera, Vec2 seen)
        {
            for (int i = 0; i < officers.Length; i++)
                if (Vec2.Distance(camera, officers[i].Pose.Position) <= config.camera.alarmRadius)
                    officers[i].RaiseAlert(seen);
        }
    }
}
