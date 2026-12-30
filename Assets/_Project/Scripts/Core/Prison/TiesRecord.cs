using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hidden.Core
{
    // What the player and the prisoners owe each other beyond trust: jobs for favors, told stories, the ways out still to be shown, the friends he escaped with and the day of protection; "owe_ed:1,story_tom:1,ways:2,guard:20800" in the save.
    public sealed class TiesRecord
    {
        const string OwePrefix = "owe_";
        const string StoryPrefix = "story_";
        const string FreePrefix = "free_";
        const string WaysWord = "ways";
        const string GuardWord = "guard";
        const char EntrySeparator = ',';
        const char ValueSeparator = ':';
        // A damaged or hostile save stays small; every tie at once needs about 350 characters.
        const int MaxLength = 1024;

        // Made once, since the home asks about them every frame.
        static readonly string[] OweWords = Words(OwePrefix);
        static readonly string[] StoryWords = Words(StoryPrefix);
        static readonly string[] FreeWords = Words(FreePrefix);

        // In the order they were made; words this build does not know stay, so a newer save is not lost.
        readonly List<string> words = new List<string>();
        readonly List<int> values = new List<int>();

        static string[] Words(string prefix)
        {
            var made = new string[Roster.Ids.Count];
            for (int i = 0; i < made.Length; i++) made[i] = prefix + Roster.Ids[i];
            return made;
        }

        // He gave an item for free and waits for one job for it.
        public bool Owes(int room) => Of(OweWords[room]) > 0;

        // He told his story, which he does once.
        public bool KnowsStory(int room) => Of(StoryWords[room]) > 0;

        // They were out together once, which pays the first time.
        public bool EscapedWith(int room) => Of(FreeWords[room]) > 0;

        // Out with anybody at all, so the rules need no telling.
        public bool EscapedBefore
        {
            get
            {
                for (int room = 1; room < FreeWords.Length; room++)
                    if (EscapedWith(room)) return true;
                return false;
            }
        }

        // Levels whose way out is still to be shown; one is used up by a win.
        public int Ways => Math.Min(Of(WaysWord), PrisonMap.Rooms);

        // The day until whose end nobody tells the guard, zero for one that was not known, or null when nobody was asked.
        internal int? GuardDay
        {
            get
            {
                int at = words.IndexOf(GuardWord);
                return at < 0 ? (int?)null : values[at];
            }
        }

        internal void Owe(int room, bool owes) => Set(OweWords[room], owes ? 1 : 0);

        internal void Tell(int room)
        {
            Set(StoryWords[room], 1);
            Set(WaysWord, Ways + 1);
        }

        internal void Escape(int room) => Set(FreeWords[room], 1);

        internal void UseWay()
        {
            if (Ways > 0) Set(WaysWord, Ways - 1);
        }

        internal void Guard(int? day) => Set(GuardWord, day ?? 0, true);

        internal void EndGuard() => Set(GuardWord, 0);

        int Of(string word)
        {
            int at = words.IndexOf(word);
            return at < 0 ? 0 : values[at];
        }

        void Set(string word, int value, bool keepZero = false)
        {
            int at = words.IndexOf(word);
            if (at >= 0 && value == 0 && !keepZero)
            {
                words.RemoveAt(at);
                values.RemoveAt(at);
            }
            else if (at >= 0) values[at] = value;
            else if (value != 0 || keepZero)
            {
                words.Add(word);
                values.Add(value);
            }
        }

        public string Save()
        {
            var entries = new List<string>();
            for (int i = 0; i < words.Count; i++) entries.Add(words[i] + ValueSeparator + values[i].ToString(CultureInfo.InvariantCulture));
            return string.Join(EntrySeparator.ToString(), entries);
        }

        // Never throws; of a doubled word the last one counts.
        public static TiesRecord Load(string text)
        {
            var record = new TiesRecord();
            if (string.IsNullOrEmpty(text) || text.Length > MaxLength) return record;
            foreach (string entry in text.Split(EntrySeparator))
            {
                string[] parts = entry.Split(ValueSeparator);
                if (parts.Length == 2 && LevelRecord.CanHold(parts[0]) && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                    record.Set(parts[0], number, parts[0] == GuardWord);
            }
            return record;
        }
    }
}
