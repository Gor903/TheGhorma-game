using System;

namespace Hidden.Core
{
    // The friend who escapes with the player.
    [Serializable]
    public class FriendConfig
    {
        // How far behind he walks, along the player's way.
        public float gap = 1f;
        // Close enough to leave together.
        public float togetherDistance = 1.6f;
        // The level check refuses a way out longer than this.
        public float mostSeconds = 35f;
        // The level check refuses a way on which anyone grows this suspicious; a "?" needs four times as much.
        public float mostSuspicion = 0.1f;
    }
}
