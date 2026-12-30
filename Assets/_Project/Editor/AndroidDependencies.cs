using System;
using System.Collections.Generic;
using System.Linq;

namespace Hidden.Editor
{
    // A bundle without these libraries still builds and runs, only with no trusted day or no ads, so the gradle template is checked as text.
    public static class AndroidDependencies
    {
        public const string MainTemplatePath = "Assets/Plugins/Android/mainTemplate.gradle";

        public static readonly string[] Required =
        {
            "com.google.android.gms:play-services-time:16.0.1",
            "com.google.android.gms:play-services-ads:25.6.0",
            "com.google.android.ump:user-messaging-platform:4.0.0",
        };

        public static List<string> Missing(string gradle)
        {
            string[] lines = (gradle ?? "").Split('\n').Select(l => l.Trim()).ToArray();
            return Required.Where(r => !lines.Any(l => l.StartsWith("implementation '" + r + "'", StringComparison.Ordinal))).ToList();
        }
    }
}
