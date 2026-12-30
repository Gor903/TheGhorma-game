using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Consent, then start, then one ad kept loaded per spot; all rules of real ads, with the network behind an interface.
    public sealed class RewardedAds : IAdService
    {
        // Google drops an ad after an hour, so it is replaced a little earlier.
        public const double FreshSeconds = 55 * 60;
        // How long a closed ad is kept for a reward that comes after the close.
        public const float LateRewardSeconds = 60f;
        // Running game time, which stands while an ad covers the game; longer than any ad.
        public const float LostCloseSeconds = 180f;
        const float LongestTick = 1f;

        sealed class Slot
        {
            public AdSpot Spot;
            public ILoadedAd Ad;
            public double LoadedAt;
            public bool Loading;
            public readonly AdRetry Retry = new AdRetry();
        }

        sealed class Showing
        {
            public ILoadedAd Ad;
            public Action OnRewarded;
            public Action OnClosed;
            public bool Rewarded;
            public bool Closed;
            public bool Destroyed;
            public float Seconds;
        }

        readonly IAdNetwork network;
        readonly Func<double> clock;
        readonly Func<bool> online;
        readonly Action<Exception> report;
        readonly MainThreadQueue queue = new MainThreadQueue();
        readonly AdRetry consentRetry = new AdRetry();
        readonly Slot[] slots;
        readonly List<Showing> ended = new List<Showing>();
        Showing showing;
        bool initCalled;
        bool startAsked;
        bool started;
        bool formLoading;
        bool formReady;
        bool formOpen;
        // Grows when the privacy choice may have changed, so ads asked for before it are thrown away.
        int choice;

        public bool Offers => true;
        public bool PrivacyRequired => initCalled && network.PrivacyRequired;

        public event Action ReadinessChanged;

        // The clock is in seconds and must also count while the phone sleeps.
        public RewardedAds(IAdNetwork network, Func<double> clock, Func<bool> online, Action<Exception> report)
        {
            this.network = network;
            this.clock = clock;
            this.online = online;
            this.report = report;
            slots = new[] { new Slot { Spot = AdSpot.Money }, new Slot { Spot = AdSpot.Item } };
        }

        public void Init()
        {
            if (initCalled) return;
            initCalled = true;
            UpdateConsent();
            // Consent from an earlier launch already allows ads, so they need not wait for the answer.
            StartIfAllowed();
        }

        void UpdateConsent() => Guard(() => network.UpdateConsent(ok => queue.Post(() => ConsentUpdated(ok))), () => ConsentUpdated(false));

        void ConsentUpdated(bool ok)
        {
            StartIfAllowed();
            if (ok && network.ConsentRequired) LoadForm();
            // With no internet at a first launch there is no answer yet, and without one no ad may load.
            if (!ok && !startAsked) consentRetry.TrySchedule(online());
            RaiseChanged();
        }

        void StartIfAllowed()
        {
            if (startAsked || !network.CanRequestAds) return;
            startAsked = true;
            Guard(() => network.Initialize(() => queue.Post(Started)), StartFailed);
        }

        void StartFailed()
        {
            startAsked = false;
            consentRetry.TrySchedule(online());
        }

        void Started()
        {
            if (started) return;
            started = true;
            LoadAll();
        }

        void LoadAll()
        {
            foreach (Slot slot in slots) Load(slot);
        }

        void Load(Slot slot)
        {
            if (!started || slot.Loading || slot.Ad != null || !network.CanRequestAds) return;
            slot.Loading = true;
            int asked = choice;
            Guard(() => network.Load(slot.Spot, ad => queue.Post(() => Loaded(slot, ad, asked))), () => Loaded(slot, null, asked));
        }

        void Loaded(Slot slot, ILoadedAd ad, int asked)
        {
            slot.Loading = false;
            if (asked != choice)
            {
                Destroy(ad);
                Load(slot);
                return;
            }
            if (ad == null || !ad.CanShow)
            {
                Destroy(ad);
                slot.Retry.TrySchedule(online());
                return;
            }
            slot.Retry.NoteLoaded();
            slot.Ad = ad;
            slot.LoadedAt = clock();
            RaiseChanged();
        }

        // A clock set back also counts as old, because the ad's age is then unknown.
        bool Fresh(Slot slot)
        {
            double age = clock() - slot.LoadedAt;
            return age >= 0 && age < FreshSeconds;
        }

        public bool IsReady(AdSpot spot)
        {
            Slot slot = SlotOf(spot);
            return showing == null && !formOpen && slot.Ad != null && Fresh(slot) && slot.Ad.CanShow;
        }

        Slot SlotOf(AdSpot spot) => slots[spot == AdSpot.Money ? 0 : 1];

        public void Show(AdSpot spot, Action onRewarded, Action onClosed)
        {
            if (!IsReady(spot))
            {
                onClosed();
                return;
            }
            Slot slot = SlotOf(spot);
            var show = new Showing { Ad = slot.Ad, OnRewarded = onRewarded, OnClosed = onClosed };
            slot.Ad = null;
            showing = show;
            Guard(() => show.Ad.Show(
                    () => queue.Post(() => Reward(show)),
                    () => queue.Post(() => Close(show)),
                    () => queue.Post(() => Close(show))),
                () => Close(show));
        }

        // Kept apart from closing: the network may report the two in either order.
        void Reward(Showing show)
        {
            if (show.Rewarded) return;
            show.Rewarded = true;
            Guard(show.OnRewarded);
            if (show.Closed) Release(show);
        }

        void Close(Showing show)
        {
            if (show.Closed) return;
            show.Closed = true;
            show.Seconds = 0f;
            if (showing == show) showing = null;
            if (show.Rewarded) Release(show);
            else ended.Add(show);
            Guard(show.OnClosed);
            LoadAll();
            RaiseChanged();
        }

        // Only the ad is let go; a reward that comes even later is still paid.
        void Release(Showing show)
        {
            ended.Remove(show);
            if (show.Destroyed) return;
            show.Destroyed = true;
            Destroy(show.Ad);
        }

        // Every frame; quiet means nothing would be disturbed by a form over the game.
        public void Tick(float seconds, bool quiet)
        {
            queue.Run(report);
            if (!initCalled) return;
            seconds = Math.Min(seconds, LongestTick);
            bool connected = online();
            if (consentRetry.Tick(seconds, connected)) UpdateConsent();
            foreach (Slot slot in slots)
            {
                if (slot.Ad != null && !(Fresh(slot) && slot.Ad.CanShow)) Drop(slot);
                if (slot.Retry.Tick(seconds, connected)) Load(slot);
            }
            for (int i = ended.Count - 1; i >= 0; i--)
                if ((ended[i].Seconds += seconds) >= LateRewardSeconds) Release(ended[i]);
            if (showing != null && (showing.Seconds += seconds) >= LostCloseSeconds) Close(showing);
            if (quiet && formReady && !formOpen && showing == null) AskConsent();
        }

        void Drop(Slot slot)
        {
            ILoadedAd old = slot.Ad;
            slot.Ad = null;
            Destroy(old);
            Load(slot);
            RaiseChanged();
        }

        void LoadForm()
        {
            if (formLoading || formReady || formOpen) return;
            formLoading = true;
            Guard(() => network.LoadConsentForm(ok => queue.Post(() => FormLoaded(ok))), () => FormLoaded(false));
        }

        void FormLoaded(bool ok)
        {
            if (!formLoading) return;
            formLoading = false;
            formReady = ok;
            if (!ok) consentRetry.TrySchedule(online());
        }

        void AskConsent()
        {
            formReady = false;
            // The player may have answered on the privacy form while this one waited.
            if (network.ConsentRequired) OpenForm(network.ShowConsentForm, ConsentAnswered);
        }

        void ConsentAnswered(bool ok)
        {
            StartIfAllowed();
            if (!ok) consentRetry.TrySchedule(online());
        }

        public void ShowPrivacy()
        {
            if (formOpen || showing != null || !PrivacyRequired) return;
            OpenForm(done => network.ShowPrivacyForm(() => done(true)), _ => ChoiceChanged());
        }

        void OpenForm(Action<Action<bool>> open, Action<bool> after)
        {
            formOpen = true;
            bool over = false;
            void Over(bool ok)
            {
                if (over) return;
                over = true;
                formOpen = false;
                after(ok);
                RaiseChanged();
            }
            Guard(() => open(ok => queue.Post(() => Over(ok))), () => Over(false));
        }

        // Ads asked for under the old choice are not shown.
        void ChoiceChanged()
        {
            choice++;
            StartIfAllowed();
            foreach (Slot slot in slots)
            {
                Destroy(slot.Ad);
                slot.Ad = null;
            }
            LoadAll();
        }

        void Destroy(ILoadedAd ad)
        {
            if (ad != null) Guard(ad.Destroy);
        }

        void RaiseChanged() => Guard(() => ReadinessChanged?.Invoke());

        void Guard(Action action, Action broken = null)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                report(e);
                broken?.Invoke();
            }
        }
    }
}
