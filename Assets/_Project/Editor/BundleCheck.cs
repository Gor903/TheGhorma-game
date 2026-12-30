using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Hidden.Editor
{
    // Reads the finished bundle itself: what libraries merged in is in no file of the project.
    public static class BundleCheck
    {
        const string ManifestEntry = "base/manifest/AndroidManifest.xml";
        const string DexFolder = "base/dex/";
        // The ids are in a text asset, which Unity stores as plain bytes in one of these files.
        const string DataFolder = "base/assets/bin/Data/";
        const string AdSettingsEntry = "base/assets/GoogleMobileAds/GoogleAdsRuntimeSettings.xml";
        const string AppIdName = "com.google.android.gms.ads.APPLICATION_ID";

        static readonly Regex AnyId = new Regex("ca-app-pub-[0-9]{16}[~/][0-9]{10}");

        // Libraries that the game finds by name, so a bundle without one still builds.
        static readonly string[] DexMarkers =
        {
            "Lcom/google/android/gms/ads/MobileAds;",
            "Lcom/google/android/ump/UserMessagingPlatform;",
            "Lcom/google/unity/ads/",
            "Lcom/google/android/gms/time/TrustedTime;",
        };

        public static List<string> Problems(Stream bundle, AdIds ids)
        {
            var problems = new List<string>();
            using (var zip = new ZipArchive(bundle, ZipArchiveMode.Read, true))
            {
                CheckManifest(problems, zip.GetEntry(ManifestEntry), ids);
                CheckData(problems, zip, ids);
                CheckAdSettings(problems, zip.GetEntry(AdSettingsEntry));

                var missing = new HashSet<string>(DexMarkers);
                foreach (ZipArchiveEntry entry in zip.Entries.Where(e => e.FullName.StartsWith(DexFolder, StringComparison.Ordinal)))
                {
                    string text = Latin(Bytes(entry));
                    missing.RemoveWhere(text.Contains);
                }
                problems.AddRange(DexMarkers.Where(missing.Contains).Select(m => $"The bundle's code lacks {m}."));

                foreach (ZipArchiveEntry entry in zip.Entries)
                    if (Latin(Bytes(entry)).Contains(AdIds.TestPublisher)) problems.Add($"Google's test ID is in {entry.FullName}.");
            }
            return problems;
        }

        static void CheckManifest(List<string> problems, ZipArchiveEntry entry, AdIds ids)
        {
            if (entry == null)
            {
                problems.Add($"The bundle has no {ManifestEntry}.");
                return;
            }
            BundleManifest manifest;
            try
            {
                manifest = new BundleManifest(Bytes(entry));
            }
            catch (InvalidDataException e)
            {
                problems.Add(e.Message);
                return;
            }
            if (manifest.Package != ReleaseSettings.ApplicationId) problems.Add($"The bundle's package is '{manifest.Package}'.");
            if (manifest.Debuggable) problems.Add("The bundle is debuggable.");

            string[] permissions = manifest.Permissions;
            foreach (string permission in ReleaseSettings.BundlePermissions.Except(permissions)) problems.Add($"The bundle lacks the permission {permission}.");
            foreach (string permission in permissions.Except(ReleaseSettings.BundlePermissions)) problems.Add($"The bundle asks for {permission}, which nobody approved.");

            string[] apps = manifest.MetaData(AppIdName);
            if (apps.Length != 1 || apps[0] != ids.App) problems.Add($"The bundle's {AppIdName} is not {AdIds.EnvApp}.");
        }

        static void CheckData(List<string> problems, ZipArchive zip, AdIds ids)
        {
            var found = new HashSet<string>();
            foreach (ZipArchiveEntry entry in zip.Entries.Where(e => e.FullName.StartsWith(DataFolder, StringComparison.Ordinal)))
                foreach (Match match in AnyId.Matches(Latin(Bytes(entry)))) found.Add(match.Value);
            if (!found.Remove(ids.Money)) problems.Add($"{AdIds.EnvMoney} is not in the bundle's data.");
            if (!found.Remove(ids.Item)) problems.Add($"{AdIds.EnvItem} is not in the bundle's data.");
            found.Remove(ids.App);
            if (found.Count > 0) problems.Add($"The bundle's data has {found.Count} ad ID(s) that are not this game's.");
        }

        // A forced region or a test device here would change who is asked for consent.
        static void CheckAdSettings(List<string> problems, ZipArchiveEntry entry)
        {
            if (entry == null)
            {
                problems.Add($"The bundle has no {AdSettingsEntry}.");
                return;
            }
            XDocument settings;
            try
            {
                settings = XDocument.Load(new MemoryStream(Bytes(entry)));
            }
            catch (XmlException e)
            {
                problems.Add($"{AdSettingsEntry} cannot be read: {e.Message}");
                return;
            }
            if ((string)settings.Root.Element("DebugGeography") != "0") problems.Add("The bundle forces a consent region.");
            if (settings.Descendants("TestDeviceHashedId").Any()) problems.Add("The bundle names a consent test device.");
        }

        static byte[] Bytes(ZipArchiveEntry entry)
        {
            using (Stream stream = entry.Open())
            using (var all = new MemoryStream())
            {
                stream.CopyTo(all);
                return all.ToArray();
            }
        }

        // One char for each byte, so plain text is found inside binary data.
        static string Latin(byte[] bytes) => Encoding.GetEncoding("ISO-8859-1").GetString(bytes);
    }
}
