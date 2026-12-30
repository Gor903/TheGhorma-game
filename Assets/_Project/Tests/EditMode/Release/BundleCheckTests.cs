using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Hidden.Editor;
using NUnit.Framework;

namespace Hidden.Tests.Release
{
    public class BundleCheckTests
    {
        const string Ours = "ca-app-pub-1111222233334444";
        static readonly AdIds Ids = new AdIds(Ours + "~1234567890", Ours + "/1234567891", Ours + "/1234567892");

        const string Manifest = "base/manifest/AndroidManifest.xml";
        const string Data = "base/assets/bin/Data/0123abcd";
        const string Dex = "base/dex/classes2.dex";
        const string Settings = "base/assets/GoogleMobileAds/GoogleAdsRuntimeSettings.xml";

        string package;
        string appId;
        string debuggable;
        List<string> permissions;
        Dictionary<string, byte[]> files;

        [SetUp]
        public void AGoodBundle()
        {
            package = ReleaseSettings.ApplicationId;
            appId = Ids.App;
            debuggable = null;
            permissions = ReleaseSettings.BundlePermissions.ToList();
            files = new Dictionary<string, byte[]>
            {
                [Data] = Ascii("\0\u0001{\"money\":\"" + Ids.Money + "\",\"item\":\"" + Ids.Item + "\"}\0"),
                [Dex] = Ascii("\0Lcom/google/android/gms/ads/MobileAds;\0Lcom/google/android/ump/UserMessagingPlatform;\0Lcom/google/unity/ads/X;\0Lcom/google/android/gms/time/TrustedTime;\0"),
                [Settings] = Ascii("<RuntimeSettings><DebugGeography>0</DebugGeography><TestDeviceHashedIds /></RuntimeSettings>"),
            };
        }

        static byte[] Ascii(string text) => Encoding.GetEncoding("ISO-8859-1").GetBytes(text);

        // One length-prefixed field of a protobuf message.
        static byte[] Field(int number, params byte[][] parts)
        {
            byte[] body = parts.SelectMany(p => p).ToArray();
            var head = new List<byte> { (byte)(number << 3 | 2) };
            uint size = (uint)body.Length;
            for (; size > 127; size >>= 7) head.Add((byte)(size | 128));
            head.Add((byte)size);
            return head.Concat(body).ToArray();
        }

        // The source position and resource id of the real message are there too, so skipping them is tested.
        static byte[] Attribute(string name, string value) =>
            Field(4, Field(2, Encoding.UTF8.GetBytes(name)), Field(3, Encoding.UTF8.GetBytes(value)), Field(4, new byte[] { 8, 200, 1 }), new byte[] { 40, 131, 128, 132, 8 });

        static byte[] Element(string name, params byte[][] inside) => Field(1, new[] { Field(3, Encoding.UTF8.GetBytes(name)) }.Concat(inside).ToArray());

        byte[] ManifestBytes()
        {
            var inside = new List<byte[]> { Attribute("package", package) };
            inside.AddRange(permissions.Select(p => Field(5, Element("uses-permission", Attribute("name", p)))));
            var application = new List<byte[]>();
            if (debuggable != null) application.Add(Attribute("debuggable", debuggable));
            // A permission that only guards a receiver is not one the game asks for.
            application.Add(Field(5, Element("receiver", Attribute("permission", "android.permission.DUMP"))));
            if (appId != null) application.Add(Field(5, Element("meta-data", Attribute("name", "com.google.android.gms.ads.APPLICATION_ID"), Attribute("value", appId))));
            inside.Add(Field(5, Element("application", application.ToArray())));
            return Element("manifest", inside.ToArray());
        }

        List<string> Problems()
        {
            if (!files.ContainsKey(Manifest)) files[Manifest] = ManifestBytes();
            var bundle = new MemoryStream();
            using (var zip = new ZipArchive(bundle, ZipArchiveMode.Create, true))
                foreach (KeyValuePair<string, byte[]> file in files.Where(f => f.Value != null))
                    using (Stream stream = zip.CreateEntry(file.Key).Open())
                        stream.Write(file.Value, 0, file.Value.Length);
            bundle.Position = 0;
            return BundleCheck.Problems(bundle, Ids);
        }

        void AssertNames(string part)
        {
            List<string> problems = Problems();
            Assert.AreEqual(1, problems.Count, string.Join(" ", problems));
            StringAssert.Contains(part, problems[0]);
        }

        [Test]
        public void AGoodBundle_Passes() => CollectionAssert.IsEmpty(Problems());

        [Test]
        public void AnotherPackage_Fails()
        {
            package = ReleaseSettings.AdTestApplicationId;
            AssertNames("package");
        }

        [Test]
        public void ADebuggableBundle_Fails()
        {
            debuggable = "true";
            AssertNames("debuggable");
        }

        [Test]
        public void AnUnknownPermission_Fails()
        {
            permissions.Add("android.permission.CAMERA");
            AssertNames("CAMERA");
        }

        [Test]
        public void AMissingPermission_Fails()
        {
            permissions.Remove("com.google.android.gms.permission.AD_ID");
            AssertNames("AD_ID");
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(Ours + "~1234567899")]
        public void AMissingOrOtherAppId_Fails(string other)
        {
            appId = other;
            AssertNames("APPLICATION_ID");
        }

        [Test]
        public void AUnitNotInTheData_Fails()
        {
            files[Data] = Ascii(Ids.Money);
            AssertNames(AdIds.EnvItem);
        }

        [Test]
        public void AnotherAdIdInTheData_Fails()
        {
            files[Data + "2"] = Ascii(Ours + "/5555555555");
            AssertNames("not this game's");
        }

        [Test]
        public void GooglesTestId_FailsWhereverItIs()
        {
            files["base/dex/classes.dex"] = Ascii("\0" + AdIds.TestPublisher + "/1");
            AssertNames("classes.dex");
        }

        [Test]
        public void AMissingLibrary_Fails()
        {
            files[Dex] = Ascii(Encoding.ASCII.GetString(files[Dex]).Replace("TrustedTime", "Other"));
            AssertNames("TrustedTime");
        }

        [TestCase("<RuntimeSettings><DebugGeography>1</DebugGeography></RuntimeSettings>", "region")]
        [TestCase("<RuntimeSettings><DebugGeography>0</DebugGeography><TestDeviceHashedIds><TestDeviceHashedId>AB</TestDeviceHashedId></TestDeviceHashedIds></RuntimeSettings>", "test device")]
        [TestCase(null, "GoogleAdsRuntimeSettings")]
        public void AForcedRegionATestDeviceOrNoSettings_Fails(string xml, string part)
        {
            files[Settings] = xml == null ? null : Ascii(xml);
            AssertNames(part);
        }

        [Test]
        public void ABrokenManifest_IsAProblem_NotAnException()
        {
            byte[] whole = ManifestBytes();
            files[Manifest] = whole.Take(whole.Length - 5).ToArray();
            AssertNames("cut short");
        }

        [Test]
        public void BrokenAdSettings_AreAProblem_NotAnException()
        {
            files["base/assets/GoogleMobileAds/GoogleAdsRuntimeSettings.xml"] = Ascii("<settings");
            AssertNames("GoogleAdsRuntimeSettings.xml");
        }

        [Test]
        public void NoManifest_Fails()
        {
            files[Manifest] = null;
            AssertNames(Manifest);
        }
    }
}
