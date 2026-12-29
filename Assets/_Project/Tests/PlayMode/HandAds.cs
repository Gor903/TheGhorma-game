using System;
using Hidden.Core;

namespace Hidden.Tests.PlayMode
{
    // An ad service the test drives by hand: the test calls the callbacks when it wants them.
    public sealed class HandAds : IAdService
    {
        public bool Ready = true;
        public int Shows;
        public Action Rewarded;
        public Action Closed;

        public bool Offers => true;

        public event Action ReadinessChanged;

        public void Init()
        {
        }

        public bool IsReady(AdSpot spot) => Ready;

        public void Show(AdSpot spot, Action onRewarded, Action onClosed)
        {
            Shows++;
            Rewarded = onRewarded;
            Closed = onClosed;
        }

        public void Raise() => ReadinessChanged?.Invoke();
    }

    public sealed class FixedDay : IDaySource
    {
        public int? Today { get; set; } = 5;
    }
}
