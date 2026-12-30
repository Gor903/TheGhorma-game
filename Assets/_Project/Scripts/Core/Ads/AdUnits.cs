using System;

namespace Hidden.Core
{
    // The two rewarded units, written into the build and read from its resources.
    [Serializable]
    public sealed class AdUnits
    {
        public const string ResourceName = "AdUnitIds";

        public string money = "";
        public string item = "";

        public string Of(AdSpot spot) => spot == AdSpot.Money ? money : item;

        public bool Complete => !string.IsNullOrEmpty(money) && !string.IsNullOrEmpty(item);
    }
}
