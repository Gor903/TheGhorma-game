using System;
using System.Collections.Generic;
using Hidden.Core;

namespace Hidden.Tests.Core
{
    // An ad service the test drives by hand: the test calls the callbacks when it wants them.
    public sealed class HandAds : IAdService
    {
        public bool Ready = true;
        public bool Privacy;
        public int PrivacyShows;
        public int Ticks;
        public bool Quiet;
        public int Shows;
        public Action Rewarded;
        public Action Closed;
        public Action OnShow;
        public readonly List<AdSpot> Spots = new List<AdSpot>();

        public bool Offers => true;

        public bool PrivacyRequired => Privacy;

        public event Action ReadinessChanged;

        public void Init()
        {
        }

        public void ShowPrivacy() => PrivacyShows++;

        public void Tick(float seconds, bool quiet)
        {
            Ticks++;
            Quiet = quiet;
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
