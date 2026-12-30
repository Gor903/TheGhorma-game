using System;

namespace Hidden.Core
{
    // The thin side of real ads: calls are made on the main thread, callbacks may come on any thread.
    public interface IAdNetwork
    {
        bool CanRequestAds { get; }
        // A consent form still has to be shown before ads may be asked for.
        bool ConsentRequired { get; }
        bool PrivacyRequired { get; }
        // True when the consent state was refreshed, false when it could not be.
        void UpdateConsent(Action<bool> done);
        // Loading is a step of its own, because it can end long after the moment that suited a form has passed.
        void LoadConsentForm(Action<bool> done);
        // Shows the loaded form; false when it could not be shown.
        void ShowConsentForm(Action<bool> done);
        void ShowPrivacyForm(Action done);
        void Initialize(Action done);
        // Null when no ad came.
        void Load(AdSpot spot, Action<ILoadedAd> done);
    }

    public interface ILoadedAd
    {
        bool CanShow { get; }
        void Show(Action rewarded, Action closed, Action failed);
        void Destroy();
    }
}
