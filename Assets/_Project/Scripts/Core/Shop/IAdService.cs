using System;

namespace Hidden.Core
{
    // Rewarded ads; every call and callback comes on the main thread.
    public interface IAdService
    {
        // False in a build without ads, where nothing that needs one is shown.
        bool Offers { get; }

        event Action ReadinessChanged;

        void Init();

        bool IsReady(AdSpot spot);

        // onClosed comes once, also when the ad could not be shown; onRewarded may come before it, after it or never.
        void Show(AdSpot spot, Action onRewarded, Action onClosed);
    }
}
