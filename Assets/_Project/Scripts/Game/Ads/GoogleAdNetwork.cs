#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using Hidden.Core;

namespace Hidden.Game
{
    // Google's side of the ads and nothing else: every rule is in RewardedAds, which tests can run.
    public sealed class GoogleAdNetwork : IAdNetwork
    {
        readonly AdUnits units;
        ConsentForm form;

        public GoogleAdNetwork(AdUnits units) => this.units = units;

        public bool CanRequestAds => ConsentInformation.CanRequestAds();

        public bool ConsentRequired => ConsentInformation.ConsentStatus == ConsentStatus.Required;

        public bool PrivacyRequired => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void UpdateConsent(Action<bool> done) => ConsentInformation.Update(new ConsentRequestParameters(), error => done(error == null));

        public void LoadConsentForm(Action<bool> done) => ConsentForm.Load((loaded, error) =>
        {
            form = error == null ? loaded : null;
            done(form != null);
        });

        // A form can be shown once, so it is let go as it opens.
        public void ShowConsentForm(Action<bool> done)
        {
            ConsentForm once = form;
            form = null;
            once.Show(error => done(error == null));
        }

        public void ShowPrivacyForm(Action done) => ConsentForm.ShowPrivacyOptionsForm(_ => done());

        public void Initialize(Action done) => MobileAds.Initialize(_ => done());

        public void Load(AdSpot spot, Action<ILoadedAd> done) =>
            RewardedAd.Load(units.Of(spot), new AdRequest(), (ad, error) => done(ad == null || error != null ? null : new GoogleAd(ad)));

        sealed class GoogleAd : ILoadedAd
        {
            readonly RewardedAd ad;

            public GoogleAd(RewardedAd ad) => this.ad = ad;

            public bool CanShow => ad.CanShowAd();

            public void Show(Action rewarded, Action closed, Action failed)
            {
                ad.OnAdFullScreenContentClosed += closed;
                ad.OnAdFullScreenContentFailed += _ => failed();
                ad.Show(_ => rewarded());
            }

            public void Destroy() => ad.Destroy();
        }
    }
}
#endif
