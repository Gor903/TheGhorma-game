using System;
using System.Collections.Generic;

namespace Hidden.Core
{
    // Who lives in each cell, in the order of PrisonMap's rooms; the first is the player.
    public static class Roster
    {
        // Names in the save and in the economy file, so they never change.
        static readonly string[] Names = { "you", "nico", "tom", "slick", "doc", "sam", "red", "rookie", "chef", "ed" };

        static readonly string[] Keys =
        {
            Strings.Key.PrisonYou, Strings.Key.PrisonNico, Strings.Key.PrisonTom, Strings.Key.PrisonSlick, Strings.Key.PrisonDoc,
            Strings.Key.PrisonSam, Strings.Key.PrisonRed, Strings.Key.PrisonRookie, Strings.Key.PrisonChef, Strings.Key.PrisonEd,
        };

        public static IReadOnlyList<string> Ids => Names;
        public static IReadOnlyList<string> NameKeys => Keys;

        static readonly string[] Stories =
        {
            null, Strings.Key.StoryNico, Strings.Key.StoryTom, Strings.Key.StorySlick, Strings.Key.StoryDoc,
            Strings.Key.StorySam, Strings.Key.StoryRed, Strings.Key.StoryRookie, Strings.Key.StoryChef, Strings.Key.StoryEd,
        };

        // What a prisoner tells a friend.
        public static string Story(int room) => Strings.Get(Stories[room]);

        public static string Name(int room) => Strings.Get(Keys[room]);

        // The prisoner's room; false for the player himself and for a name this build does not know.
        public static bool TryRoom(string id, out int room)
        {
            room = Array.IndexOf(Names, id);
            return room > 0;
        }
    }
}
