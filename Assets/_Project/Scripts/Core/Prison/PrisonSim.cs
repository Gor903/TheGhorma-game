using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The walk around the prison: cells are always safe, being seen in the corridor costs one request and nothing else.
    public sealed class PrisonSim
    {
        const int Nobody = -1;
        // Two of his ranges away, he can turn round without seeing a player who is just stepping out.
        const float FarRanges = 2f;

        readonly PrisonConfig config;
        readonly StealthConfig stealth;
        readonly List<Cell> path;
        readonly GridPath.Scratch scratch;
        // Null when prisoners only have small jobs to give.
        readonly OfferMaker maker;
        // The prisoner whose job was just left; he waits until the player has stepped away from him.
        int leftRoom = Nobody;
        // The bed's screen was just closed; it opens again only after the player has stepped away.
        bool leftBed;
        // How often each friend made a noise since the player came home from a level.
        readonly int[] covered = new int[PrisonMap.Rooms];
        float untilSnitch;

        public PrisonMap Map { get; }
        public Letters Letters { get; }
        public Officer Guard { get; private set; }
        public Vec2 PlayerPosition { get; private set; }
        public Stance Stance { get; private set; }
        public PrisonState State { get; private set; }
        // Whose request being seen cost, or -1 when nobody was asking or the player carried a thing.
        public int LostRoom { get; private set; } = Nobody;
        // Who is let down by that: the one whose thing he carried, or else whose request it cost; -1 for nobody.
        public int LetDownRoom { get; private set; } = Nobody;
        // Whom he stands at while the state is AtPrisoner, Bringing or Unwelcome.
        public int JobRoom { get; private set; } = Nobody;
        // The angry prisoner who called the guard to the player's cell, while the guard is busy with that, or -1.
        public int SnitchRoom { get; private set; } = Nobody;
        // The friend whose noise the guard is looking into, or -1.
        public int CoverRoom { get; private set; } = Nobody;
        // Told from outside, because the walk knows nothing of money or days.
        public bool GiftWaits { get; set; }
        // Who waits for the thing the player has with him, or -1.
        public int ThingRoom => maker == null ? Nobody : maker.ThingRoom;
        public bool PlayerSafe => Map.RoomAt(PlayerPosition) != PrisonMap.Corridor;

        public PrisonSim(PrisonConfig config, StealthConfig stealth, ulong seed, OfferMaker maker = null)
        {
            this.config = config;
            this.stealth = stealth;
            this.maker = maker;
            Map = new PrisonMap(config);
            Letters = new Letters(config, new Rng(seed), maker);
            path = new List<Cell>(Map.Floor.Width * Map.Floor.Height);
            scratch = new GridPath.Scratch(Map.Floor);
            ReturnHome();
        }

        // The player in his own cell and the guard calm and walking away; the open requests stay, and every friend can cover again.
        public void ReturnHome()
        {
            Array.Clear(covered, 0, covered.Length);
            GoHome();
        }

        void GoHome()
        {
            SnitchRoom = CoverRoom = Nobody;
            untilSnitch = maker == null ? 0f : maker.Relations.snitch.firstSeconds;
            PlayerPosition = Map.Home;
            Stance = Stance.Still;
            State = PrisonState.Walking;
            JobRoom = leftRoom = Nobody;
            leftBed = false;
            Guard = new Officer(Map.Sight, Patrol(), stealth.officer.View(), stealth);
        }

        PatrolSchedule Patrol()
        {
            float leg = Vec2.Distance(Map.PatrolTop, Map.PatrolBottom) / config.patrolSpeed;
            return new PatrolSchedule(new[] { Map.PatrolTop, Map.PatrolBottom }, config.patrolSpeed, config.patrolWaitSeconds,
                stealth.officer.turnSpeed, leg * config.patrolStart);
        }

        public void Tick(Vec2 stick, float dt)
        {
            if (State != PrisonState.Walking) return;
            Move(stick, dt);
            int room = Map.RoomAt(PlayerPosition);
            Watch(room == PrisonMap.Corridor, dt);
            if (State != PrisonState.Walking) return;
            Snitch(room, dt);
            Letters.Tick(dt, room);
            Meet(room);
            ReachBed(room);
        }

        void Move(Vec2 stick, float dt)
        {
            float push = stick.Length;
            Stance = MoveModel.StanceOf(push, stealth.move);
            if (Stance == Stance.Still) return;
            float distance = MoveModel.SpeedOf(Stance, stealth.move) * dt;
            PlayerPosition = MoveModel.Slide(Map.Floor, PlayerPosition, stick * (distance / push), stealth.move.radius);
        }

        // A player in a cell does not exist for the guard, whatever the lines of sight say; even a touch needs the corridor.
        void Watch(bool exposed, float dt)
        {
            Vec2 at = exposed ? Map.ToSight(PlayerPosition) : new Vec2(float.MaxValue, float.MaxValue);
            Guard.Tick(at, exposed ? MoveModel.RangeMultiplier(Stance, false, stealth.visibility) : 0f, dt);
            if (!exposed || Guard.State != OfficerState.Alert) return;
            // One prisoner pays for it: the owner of the thing, or else the nearest who asked.
            LostRoom = ThingRoom != Nobody ? Nobody : Nearest();
            LetDownRoom = ThingRoom != Nobody ? ThingRoom : LostRoom;
            if (LostRoom != Nobody) Letters.Remove(LostRoom);
            // Being seen gives no friend his noise back.
            GoHome();
            State = PrisonState.Seen;
        }

        // Only while the player is in his own cell, so the guard is never called onto him in the corridor; the wait starts over once the guard walks his round again.
        void Snitch(int room, float dt)
        {
            if (!Guard.Called) SnitchRoom = CoverRoom = Nobody;
            if (SnitchRoom != Nobody && (maker.Quiet || !maker.Angry(SnitchRoom))) SnitchRoom = Nobody;
            if (room != 0 || Guard.State != OfficerState.Calm) return;
            int teller = Teller();
            if (teller == Nobody) return;
            untilSnitch -= dt;
            if (untilSnitch > 0f) return;
            if (Math.Abs(Guard.Pose.Position.Y - Map.Front(0).Y) < FarRanges * stealth.officer.range) return;
            SnitchDef snitch = maker.Relations.snitch;
            untilSnitch = snitch.everySeconds;
            if (Guard.Call(Map.Front(0), snitch.holdSeconds)) SnitchRoom = teller;
        }

        // The angry prisoner nearest to the player's cell, or -1.
        int Teller()
        {
            if (maker == null || maker.Quiet) return Nobody;
            for (int room = 1; room < PrisonMap.Rooms; room++)
                if (room != ThingRoom && maker.Angry(room)) return room;
            return Nobody;
        }

        // Whom the player stands beside with nothing else going on, so he may ask for a favor or hear a story; -1 for nobody.
        public int BesideRoom
        {
            get
            {
                int room = State == PrisonState.Walking ? Map.RoomAt(PlayerPosition) : Nobody;
                return room > 0 && Vec2.Distance(PlayerPosition, Map.Prisoner(room)) <= config.reachDistance ? room : Nobody;
            }
        }

        // The friend who would make a noise now, the one furthest from the player; -1 when nobody can.
        public int CoverFrom()
        {
            int best = Nobody;
            if (maker == null || State != PrisonState.Walking || CoverRoom != Nobody || Guard.Stopped || Guard.State == OfficerState.Alert) return best;
            int here = Map.RoomAt(PlayerPosition);
            bool outside = here == PrisonMap.Corridor;
            float y = outside ? PlayerPosition.Y : Map.Front(here).Y;
            float guard = Guard.Pose.Position.Y - y;
            float furthest = 0f;
            int most = maker.Noises;
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                float way = Map.Front(room).Y - y;
                float distance = Math.Abs(way);
                // Too near, past the player or nearer than the guard, and the noise would bring the guard to him.
                if (covered[room] >= most || !maker.Covers(room) || distance < stealth.officer.range || outside && (way * guard < 0f || distance < Math.Abs(guard))) continue;
                if (best != Nobody && distance <= furthest) continue;
                best = room;
                furthest = distance;
            }
            return best;
        }

        // The guard goes to look at that friend's door; false when nobody can help now.
        public bool Cover()
        {
            int room = CoverFrom();
            if (room == Nobody || !Guard.Call(Map.Front(room), maker.Relations.cover.holdSeconds)) return false;
            covered[room]++;
            SnitchRoom = Nobody;
            CoverRoom = room;
            return true;
        }

        // The open request with the shortest walk from the player, or -1.
        int Nearest()
        {
            int best = Nobody;
            int shortest = int.MaxValue;
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                if (!Letters.Open(room) || !GridPath.Find(Map.Floor, Cell.Of(PlayerPosition), Cell.Of(Map.Spot(room)), path, scratch)) continue;
                if (path.Count >= shortest) continue;
                shortest = path.Count;
                best = room;
            }
            return best;
        }

        void Meet(int room)
        {
            bool near = room > 0 && Vec2.Distance(PlayerPosition, Map.Prisoner(room)) <= config.reachDistance;
            if (!near) leftRoom = Nobody;
            else if (room != leftRoom && room != ThingRoom && maker != null && maker.Angry(room))
            {
                Stance = Stance.Still;
                JobRoom = room;
                State = PrisonState.Unwelcome;
            }
            else if (room != leftRoom && (room == ThingRoom || Letters.Open(room)))
            {
                Stance = Stance.Still;
                JobRoom = room;
                State = room == ThingRoom ? PrisonState.Bringing : PrisonState.AtPrisoner;
            }
        }

        void ReachBed(int room)
        {
            bool near = room == 0 && PlayerPosition.X - Map.BedX <= config.bedReach;
            if (!near) leftBed = false;
            else if (GiftWaits && !leftBed)
            {
                Stance = Stance.Still;
                State = PrisonState.AtBed;
            }
        }

        // The gift's screen was closed, whether the gift was taken or not.
        public void LeaveBed()
        {
            if (State != PrisonState.AtBed) return;
            leftBed = true;
            State = PrisonState.Walking;
        }

        // Thrown out, but only as far as the doorway, where the guard still cannot see him.
        public void ThrowOut()
        {
            if (State != PrisonState.Unwelcome) return;
            PlayerPosition = Map.Door(JobRoom);
            JobRoom = Nobody;
            State = PrisonState.Walking;
        }

        // A gift or a job for nothing was accepted, so he may stay.
        public void MakePeace()
        {
            if (State != PrisonState.Unwelcome) return;
            leftRoom = JobRoom;
            JobRoom = Nobody;
            State = PrisonState.Walking;
        }

        // The popup was read.
        public void Continue()
        {
            if (State == PrisonState.Seen) State = PrisonState.Walking;
        }

        // His offer was taken, so nobody else needs to ask for the same.
        public void Accept()
        {
            if (State != PrisonState.AtPrisoner) return;
            Letters.RemoveAll(Letters.Offer(JobRoom).Kind);
            EndJob(true);
        }

        // A finished job or a refusal uses the request up; one left open waits for when the player comes back.
        public void EndJob(bool finished)
        {
            // At an angry prisoner's door a free job decides: done lets the player stay, given up throws him out.
            if (State == PrisonState.Unwelcome)
            {
                if (finished) MakePeace();
                else ThrowOut();
                return;
            }
            if (State != PrisonState.AtPrisoner && State != PrisonState.Bringing) return;
            if (finished) Letters.Remove(JobRoom);
            leftRoom = JobRoom;
            JobRoom = Nobody;
            State = PrisonState.Walking;
        }
    }
}
