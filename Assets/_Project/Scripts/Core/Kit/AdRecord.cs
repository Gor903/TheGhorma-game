using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hidden.Core
{
    // How many ads paid money on the last known day; its part of the save text reads "day:20813,watched:3".
    public sealed class AdRecord
    {
        const string DayWord = "day";
        const string WatchedWord = "watched";
        const char EntrySeparator = ',';
        const char CountSeparator = ':';
        // A damaged or hostile save stays small.
        const int MaxLength = 256;
        const int MaxCount = 9999;
        const int NoDay = -1;

        int day = NoDay;
        int watched;

        // An unknown day, or one before the saved day, forgets nothing.
        public int Watched(int? today) => IsNewDay(today) ? 0 : watched;

        public void Add(int? today)
        {
            if (IsNewDay(today))
            {
                watched = 0;
                day = today.Value;
            }
            watched = Math.Min(watched + 1, MaxCount);
        }

        bool IsNewDay(int? today) => today.HasValue && today.Value > day;

        public string Save()
        {
            var entries = new List<string>();
            if (day != NoDay) entries.Add(DayWord + CountSeparator + Text(day));
            if (watched > 0) entries.Add(WatchedWord + CountSeparator + Text(watched));
            return string.Join(EntrySeparator.ToString(), entries);
        }

        static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

        // Never throws; a word listed twice keeps the higher number, so damage never earns more.
        public static AdRecord Load(string text)
        {
            var record = new AdRecord();
            if (text == null) return record;
            if (text.Length > MaxLength) text = text.Substring(0, MaxLength);
            foreach (string entry in text.Split(EntrySeparator))
            {
                string[] words = entry.Split(CountSeparator);
                if (words.Length != 2 || !int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out int number)) continue;
                if (words[0] == DayWord) record.day = Math.Max(record.day, number);
                else if (words[0] == WatchedWord) record.watched = Math.Min(Math.Max(record.watched, number), MaxCount);
            }
            return record;
        }
    }
}
