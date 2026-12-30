using System;

namespace Hidden.Core
{
    // Player builds use this until real ads are added, so nothing that needs an ad is shown.
    public sealed class NullAdService : IAdService
    {
        public bool Offers => false;

        public bool PrivacyRequired => false;

        public event Action ReadinessChanged { add { } remove { } }

        public void Init()
        {
        }

        public void ShowPrivacy()
        {
        }

        public void Tick(float seconds, bool quiet)
        {
        }

        public bool IsReady(AdSpot spot) => false;

        public void Show(AdSpot spot, Action onRewarded, Action onClosed) => onClosed();
    }
}
