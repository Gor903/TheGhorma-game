using System;
using System.Collections.Generic;
using Hidden.Core;

namespace Hidden.Tests.Core
{
    // An ad service the test drives by hand: the test calls the callbacks when it wants them.
    public sealed class HandAds : IAdService
    {
        public bool Ready = true;
        public int Shows;
        public Action Rewarded;
        public Action Closed;
        public Action OnShow;
        public readonly List<AdSpot> Spots = new List<AdSpot>();

        public bool Offers => true;

        public event Action ReadinessChanged;

        public void Init()
        {
        }

        public bool IsReady(AdSpot spot) => Ready;

        public void Show(AdSpot spot, Action onRewarded, Action onClosed)
        {
            Shows++;
            Spots.Add(spot);
            Rewarded = onRewarded;
            Closed = onClosed;
            OnShow?.Invoke();
        }

        public void Raise() => ReadinessChanged?.Invoke();
    }
}
