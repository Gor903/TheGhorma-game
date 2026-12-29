using System;

namespace Hidden.Core
{
    // The one owner of an ad being watched; it outlives the shop screen, so a reward that comes late still lands.
    public sealed class AdWatcher
    {
        sealed class Watch
        {
            public ItemDef Item;
            public bool Rewarded;
            public bool Closed;
            public bool Given;
            public int Money;
        }

        readonly PlayerSave save;
        readonly IAdService ads;
        Watch current;

        public bool Busy => current != null;

        // Whether an ad can be shown became different.
        public event Action Changed;
        // The item that was just saved and put on.
        public event Action<ItemDef> ItemGiven;
        // Once per paid ad, when it is saved and off the screen: the item, or null and how much money arrived.
        public event Action<ItemDef, int> Finished;

        public AdWatcher(PlayerSave save, IAdService ads)
        {
            this.save = save;
            this.ads = ads;
            ads.ReadinessChanged += RaiseChanged;
            ads.Init();
        }

        public bool IsReady(AdSpot spot) => !Busy && ads.IsReady(spot);

        // A null item asks for money.
        public bool Start(ItemDef item)
        {
            AdSpot spot = item == null ? AdSpot.Money : AdSpot.Item;
            if (!IsReady(spot)) return false;
            var watch = new Watch { Item = item };
            // Set first, because an ad may answer before Show returns.
            current = watch;
            RaiseChanged();
            try
            {
                ads.Show(spot, () => Reward(watch), () => Close(watch));
            }
            catch
            {
                // A service that breaks may never say the ad is over, and no other ad could start.
                Close(watch);
                throw;
            }
            return true;
        }

        void Reward(Watch watch)
        {
            if (watch.Rewarded) return;
            watch.Rewarded = true;
            if (watch.Item == null)
            {
                watch.Money = save.PayAd();
                watch.Given = watch.Money > 0;
            }
            else
            {
                watch.Given = save.GiveAdItem(watch.Item);
                if (watch.Given) ItemGiven?.Invoke(watch.Item);
            }
            Tell(watch);
        }

        void Close(Watch watch)
        {
            if (watch.Closed) return;
            watch.Closed = true;
            if (current == watch) current = null;
            RaiseChanged();
            Tell(watch);
        }

        // Whichever of the two callbacks is last tells it, so nobody misses the words behind the ad.
        void Tell(Watch watch)
        {
            if (watch.Given && watch.Closed) Finished?.Invoke(watch.Item, watch.Money);
        }

        void RaiseChanged() => Changed?.Invoke();
    }
}
