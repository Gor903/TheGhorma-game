using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The friend who escapes with the player: he walks in the player's own steps a little behind, stands when told to, and is seen by the same rules.
    public sealed class Companion
    {
        const float Slack = 0.05f;
        // Points already behind him that are kept before the list is cut, so it is not moved on every step.
        const int Passed = 64;
        static readonly int[] Dx = { -1, 0, 1, 0 };
        static readonly int[] Dy = { 0, -1, 0, 1 };

        readonly GridMap map;
        readonly StealthConfig config;
        readonly float gap;
        // Within the player's own width two places count as the same.
        readonly float near;
        // The player's way still ahead of him, oldest first; those before `next` are behind him.
        readonly List<Vec2> trail = new List<Vec2>(1024);
        int next;

        public Vec2 Position { get; private set; }
        public Stance Stance { get; private set; }
        // Told to stay where he is.
        public bool Waits { get; private set; }
        public bool Hidden => RangeMultiplier <= 0f;
        internal float RangeMultiplier { get; private set; }

        internal Companion(GridMap map, StealthConfig config)
        {
            this.map = map;
            this.config = config;
            gap = config.friend.gap;
            near = config.move.radius;
            Position = StartOf(map).Center;
            trail.Add(map.Start.Center);
            Look();
        }

        // Beside the player, or on his cell when there is no room.
        internal static Cell StartOf(GridMap map)
        {
            for (int i = 0; i < Dx.Length; i++)
            {
                var beside = new Cell(map.Start.X + Dx[i], map.Start.Y + Dy[i]);
                if (!map.IsBlocked(beside) && !map.IsExit(beside)) return beside;
            }
            return map.Start;
        }

        internal void ToggleWait() => Waits = !Waits;

        internal void Tick(Vec2 player, Stance playerStance, float dt)
        {
            Remember(player);
            Stance = Stance.Still;
            float ahead = Ahead(player) - gap;
            if (!Waits && ahead > Slack)
            {
                // Left behind he hurries, but he never runs after a player who sneaks.
                bool behind = ahead > gap;
                if (playerStance == Stance.Still || playerStance == Stance.Sneak && behind) Stance = Stance.Walk;
                else Stance = behind ? Stance.Run : playerStance;
                Walk(Math.Min(ahead, MoveModel.SpeedOf(Stance, config.move) * dt), player);
            }
            Look();
        }

        // Where the player crosses his own way the loop is dropped, so his friend never walks a detour.
        void Remember(Vec2 player)
        {
            if (Vec2.Distance(Position, player) < near)
            {
                trail.Clear();
                next = 0;
                return;
            }
            if (next >= Passed)
            {
                trail.RemoveRange(0, next);
                next = 0;
            }
            int at = next;
            while (at < trail.Count && Vec2.Distance(trail[at], player) >= near) at++;
            if (at < trail.Count) trail.RemoveRange(at + 1, trail.Count - at - 1);
            else trail.Add(player);
        }

        float Ahead(Vec2 player)
        {
            float length = 0f;
            Vec2 at = Position;
            for (int i = next; i < trail.Count; i++)
            {
                length += Vec2.Distance(at, trail[i]);
                at = trail[i];
            }
            return length + Vec2.Distance(at, player);
        }

        void Walk(float distance, Vec2 player)
        {
            while (distance > 0f)
            {
                Vec2 to = next < trail.Count ? trail[next] : player;
                float step = Vec2.Distance(Position, to);
                if (step > distance)
                {
                    Position += (to - Position) * (distance / step);
                    return;
                }
                Position = to;
                distance -= step;
                if (next == trail.Count) return;
                next++;
            }
        }

        void Look() => RangeMultiplier = MoveModel.RangeMultiplier(Stance, map.IsShadow(Cell.Of(Position)), config.visibility);
    }
}
