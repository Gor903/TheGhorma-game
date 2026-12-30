using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // The friend who escapes with the player: he walks in the player's own steps a little behind, stands when told to, and is seen by the same rules.
    public sealed class Companion
    {
        // How far behind he walks, along the way the player took.
        public const float Gap = 1f;
        // Close enough to go out of the door together.
        public const float TogetherDistance = 1.6f;
        const float PointDistance = 0.1f;
        const float Slack = 0.05f;

        readonly GridMap map;
        readonly StealthConfig config;
        // The player's way still ahead of him, oldest first; those before `next` are behind him.
        readonly List<Vec2> trail = new List<Vec2>(1024);
        int next;

        public Vec2 Position { get; private set; }
        public Stance Stance { get; private set; }
        // Told to stay where he is.
        public bool Waits { get; private set; }
        internal float RangeMultiplier { get; private set; }

        internal Companion(GridMap map, StealthConfig config)
        {
            this.map = map;
            this.config = config;
            Position = map.Start.Center;
            trail.Add(Position);
            Look();
        }

        internal void ToggleWait() => Waits = !Waits;

        internal void Tick(Vec2 player, Stance playerStance, float dt)
        {
            if (Vec2.Distance(trail[trail.Count - 1], player) >= PointDistance) trail.Add(player);
            Stance = Stance.Still;
            float ahead = Ahead(player) - Gap;
            if (!Waits && ahead > Slack)
            {
                // He hurries only when he was left behind; a sneaking player keeps him sneaking.
                bool behind = ahead > Gap;
                Stance = playerStance == Stance.Still || behind && playerStance == Stance.Sneak ? Stance.Walk : playerStance;
                Walk(Math.Min(ahead, MoveModel.SpeedOf(Stance, config.move) * dt), player);
            }
            Look();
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
                    break;
                }
                Position = to;
                distance -= step;
                if (next == trail.Count) break;
                next++;
            }
            if (next < trail.Count) return;
            // Everything is behind him, so the list never grows for good.
            trail.Clear();
            trail.Add(Position);
            next = 1;
        }

        void Look() => RangeMultiplier = MoveModel.RangeMultiplier(Stance, map.IsShadow(Cell.Of(Position)), config.visibility);
    }
}
