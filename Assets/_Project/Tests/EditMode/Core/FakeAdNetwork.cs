using System;
using System.Collections.Generic;
using Hidden.Core;

namespace Hidden.Tests.Core
{
    // The network a test drives by hand; nothing answers until the test says so.
    public sealed class FakeAdNetwork : IAdNetwork
    {
        public bool CanRequestAds { get; set; }
        public bool ConsentRequired { get; set; }
        public bool PrivacyRequired { get; set; }

        public int Updates, FormLoads, Forms, PrivacyForms, Starts;
        public Action<bool> Updated, FormLoaded, FormDone;
        public Action PrivacyDone, Started;
        public Exception Breaks;
        public readonly List<Request> Requests = new List<Request>();

        public sealed class Request
        {
            public AdSpot Spot;
            public Action<ILoadedAd> Done;
        }

        public void UpdateConsent(Action<bool> done)
        {
            Updates++;
            Updated = done;
        }

        public void LoadConsentForm(Action<bool> done)
        {
            FormLoads++;
            FormLoaded = done;
        }

        public void ShowConsentForm(Action<bool> done)
        {
            Forms++;
            FormDone = done;
            if (Breaks != null) throw Breaks;
        }

        public void ShowPrivacyForm(Action done)
        {
            PrivacyForms++;
            PrivacyDone = done;
        }

        public void Initialize(Action done)
        {
            Starts++;
            Started = done;
        }

        public void Load(AdSpot spot, Action<ILoadedAd> done) => Requests.Add(new Request { Spot = spot, Done = done });
    }

    public sealed class FakeAd : ILoadedAd
    {
        public bool CanShow { get; set; } = true;
        public int Shows, Destroys;
        public Action Rewarded, Closed, Failed;
        public Exception Breaks;

        public void Show(Action rewarded, Action closed, Action failed)
        {
            Shows++;
            Rewarded = rewarded;
            Closed = closed;
            Failed = failed;
            if (Breaks != null) throw Breaks;
        }

        public void Destroy() => Destroys++;
    }
}
