using System;
using System.Collections.Generic;
using System.Globalization;

namespace Hidden.Core
{
    // What the home screen explains once; each one's place is its bit in the save, so never reorder them.
    public enum HomeNote { Trust, Snitch, Cover, Hearts, Cheaper, Rivals, Gossip, Favor, Debt, Protection, Story, Stealing, Gift, JobPay, Noise, Name, Envelope, Doors, Together }

    // How much each prisoner trusts the player and how many of their jobs he finished; its part of the save text reads "done:7,nico:3,tom:0".
    public sealed class TrustRecord
    {
        public const int Most = 5;
        const string DoneWord = "done";
        // No prisoner may ever be called this or the word above.
        const string ToldWord = "told";
        const char EntrySeparator = ',';
        const char ValueSeparator = ':';
        // A damaged or hostile save stays small; real prisoners need about 9 characters each.
        const int MaxLength = 1024;
        const int MaxDone = 999999;

        readonly int start;
        // Only those whose trust ever moved; prisoners this build does not know stay, so a newer save is not lost.
        readonly List<string> names = new List<string>();
        readonly List<int> values = new List<int>();

        // Jobs and requests finished for any prisoner; it never falls.
        public int Done { get; private set; }

        // The notes already read, one bit each.
        int told;

        // The player has read what trust is.
        public bool Told => Knows(HomeNote.Trust);

        public bool Knows(HomeNote note) => (told & 1 << (int)note) != 0;

        internal void Tell(HomeNote note) => told |= 1 << (int)note;

        // Trust that moved and back to the start still needs telling, so it counts the names, not the values.
        public bool NeedsTelling => !Told && (Done > 0 || names.Count > 0);

        TrustRecord(int start)
        {
            this.start = start;
        }

        public int Of(int room)
        {
            int at = names.IndexOf(Roster.Ids[room]);
            return at < 0 ? start : values[at];
        }

        // He wants nothing to do with the player and throws him out.
        public bool Angry(int room) => room > 0 && Of(room) == 0;

        internal void Raise(int room) => Set(Roster.Ids[room], Math.Min(Most, Of(room) + 1));

        internal void Lower(int room) => Set(Roster.Ids[room], Math.Max(0, Of(room) - 1));

        internal void Finish(int count = 1) => Done = Math.Min(MaxDone, Done + count);

        void Set(string name, int value)
        {
            int at = names.IndexOf(name);
            if (at >= 0) values[at] = value;
            else
            {
                names.Add(name);
                values.Add(value);
            }
        }

        public string Save()
        {
            var entries = new List<string>();
            if (Done > 0) entries.Add(DoneWord + ValueSeparator + Text(Done));
            if (told > 0) entries.Add(ToldWord + ValueSeparator + Text(told));
            for (int i = 0; i < names.Count; i++) entries.Add(names[i] + ValueSeparator + Text(values[i]));
            return string.Join(EntrySeparator.ToString(), entries);
        }

        static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

        // Never throws; a prisoner listed twice keeps the higher trust, so damage never locks a door.
        public static TrustRecord Load(string text, RelationsDef economy)
        {
            var record = new TrustRecord(economy.startTrust);
            if (string.IsNullOrEmpty(text) || text.Length > MaxLength) return record;
            foreach (string entry in text.Split(EntrySeparator))
            {
                string[] words = entry.Split(ValueSeparator);
                if (words.Length != 2 || !LevelRecord.CanHold(words[0])
                    || !int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out int number)) continue;
                if (words[0] == DoneWord)
                {
                    record.Done = Math.Min(MaxDone, Math.Max(record.Done, number));
                    continue;
                }
                if (words[0] == ToldWord)
                {
                    record.told |= number;
                    continue;
                }
                int at = record.names.IndexOf(words[0]);
                record.Set(words[0], Math.Min(Most, at < 0 ? number : Math.Max(number, record.values[at])));
            }
            return record;
        }
    }
}
