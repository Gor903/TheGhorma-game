using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // Every item of the menu that changes the relations, pressed at home on a save that is only a memory.
    public class RelationsMenuTests
    {
        const string Menu = "Hidden/Relations/";
        const string Known = "1|money=cash:95|trust=told:524287,nico:3";
        const int Nico = 1;
        const int Slick = 3;
        const int Doc = 4;
        const int Sam = 5;
        const int Ed = 9;
        static readonly Cell HeavyDoor = new Cell(3, 10);

        // What each item is for; an item without an entry here fails the test.
        static readonly Dictionary<string, Action<GameController>> Effects = new Dictionary<string, Action<GameController>>
        {
            ["Make Nico Angry"] = game => Assert.IsTrue(game.Save.Trust.Angry(Nico)),
            ["Make Ed a Friend"] = game => Assert.AreEqual(game.Save.Economy.relations.cover.trust, game.Save.Trust.Of(Ed)),
            ["Make Doc and Slick Best Friends"] = game => Assert.AreEqual((true, true), (game.Save.HasSkill(Doc), game.Save.HasSkill(Slick))),
            ["Everybody Trusts You (4)"] = game => AssertEverybody(game, 4),
            ["Everybody Is a Best Friend (5)"] = game => AssertEverybody(game, 5),
            ["Big Sam Asks"] = game =>
            {
                Letters letters = game.Home.Sim.Letters;
                Assert.IsTrue(letters.Open(Sam) && game.Save.NeedsProtection);
                Assert.AreEqual(LetterKind.Protection, letters.Offer(Sam).Kind);
            },
            ["A Favor and a Story From Nico"] = game => Assert.IsTrue(game.Save.FavorFrom(Nico).HasValue && game.Save.HasStory(Nico)),
            ["A Way Out in the Next Level"] = game => Assert.AreEqual(1, game.Save.Ties.Ways),
            ["Escape Together"] = game => AssertTogether(game, doorOpen: false),
            ["Escape Together, Door Open"] = game => AssertTogether(game, doorOpen: true),
            ["Start Relations Over"] = game => AssertEverybody(game, game.Save.Economy.relations.startTrust),
        };

        static IEnumerable<string> Items => MenuMethods(false).Keys;

        static Dictionary<string, MethodInfo> MenuMethods(bool validate)
        {
            var found = new Dictionary<string, MethodInfo>();
            foreach (MethodInfo method in typeof(ShopTools).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                foreach (MenuItem item in method.GetCustomAttributes<MenuItem>())
                    if (item.validate == validate && item.menuItem.StartsWith(Menu, StringComparison.Ordinal)) found.Add(item.menuItem.Substring(Menu.Length), method);
            return found;
        }

        static void AssertEverybody(GameController game, int trust)
        {
            for (int room = 1; room < PrisonMap.Rooms; room++) Assert.AreEqual(trust, game.Save.Trust.Of(room), Roster.Name(room));
        }

        static void AssertTogether(GameController game, bool doorOpen)
        {
            Assert.AreEqual((Nico, false), (game.Friend, game.Home.IsOpen));
            Assert.IsNotNull(game.Sim.Friend);
            Assert.AreEqual(!doorOpen, game.Level.Map.IsBlocked(HeavyDoor));
        }

        [TearDown]
        public void Forget()
        {
            ShopTools.TestGame = null;
            ShopServices.Override = null;
            GameController.SeedOverride = null;
        }

        static GameController AtHome()
        {
            ShopServices.Override = () => new ShopServices(new MemoryWardrobeStore { Text = Known }, new EditorPurchaseService());
            return Open();
        }

        static GameController Open()
        {
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            var game = Object.FindAnyObjectByType<GameController>();
            game.UseFixedScreen(1080, 2400);
            game.Boot();
            game.GoHome();
            return game;
        }

        [TestCaseSource(nameof(Items))]
        public void AnItem_DoesWhatItsNameSays_AndIsOnlyThereAtHome(string item)
        {
            Assert.IsTrue(Effects.TryGetValue(item, out Action<GameController> check), "no check for " + item);
            Assert.IsTrue(MenuMethods(true).TryGetValue(item, out MethodInfo ready), "nothing greys out " + item);
            string mine = PlayerPrefs.GetString(ShopServices.EditorSaveKey);
            GameController game = AtHome();
            Assert.AreEqual(false, ready.Invoke(null, null), "the game does not run");
            ShopTools.TestGame = game;
            Assert.AreEqual(true, ready.Invoke(null, null));

            MenuMethods(false)[item].Invoke(null, null);

            check(game);
            for (int room = 1; game.Home.IsOpen && room < PrisonMap.Rooms; room++)
                Assert.AreEqual(game.Save.Trust.Of(room), game.Home.Screen.Marks(room).Lit, "the marks of " + Roster.Name(room));
            Assert.AreEqual(mine, PlayerPrefs.GetString(ShopServices.EditorSaveKey), "the developer's own save");
            if (game.Home.IsOpen) game.StartAttempt(1);
            Assert.AreEqual(false, ready.Invoke(null, null), "in a level");
        }

        [Test]
        public void EveryItem_IsStillInTheMenu() => CollectionAssert.AreEquivalent(Effects.Keys, Items.ToArray());

        [Test]
        public void BigSamAsks_EvenWhenAsManyAsMayAskAlready()
        {
            GameController game = AtHome();
            ShopTools.TestGame = game;
            Letters letters = game.Home.Sim.Letters;
            MenuMethods(false)["Make Nico Angry"].Invoke(null, null);
            for (int room = 1; room < PrisonMap.Rooms; room++)
                if (room != Sam) letters.Ask(room, LetterKind.Job, job: JobCatalogue.Laundry);
            int before = letters.Count;
            Assert.IsFalse(letters.Ask(Sam, LetterKind.Protection), "there is no room for him");

            MenuMethods(false)["Big Sam Asks"].Invoke(null, null);

            Assert.IsTrue(letters.Open(Sam));
            Assert.AreEqual(before, letters.Count, "one other gave way");
        }

        // The save of somebody who played before the prisoners told on him, helped or came along, tried in the order of the menu.
        [Test]
        public void AnOlderSave_CanTryEverything_InOneGo()
        {
            ShopServices.Override = () => new ShopServices(new MemoryWardrobeStore
            {
                Text = "1|money=cash:654|levels=level01.unseen.hearts.fast,level02.unseen.hearts.fast,level03|jobs=day:1,laundry:3|gift=day:1,next:1"
                    + "|trust=done:6,nico:3,rookie:2,doc:2,red:1,sam:3,chef:0,ed:3",
            }, new EditorPurchaseService());
            GameController.SeedOverride = 1;
            GameController game = Open();
            ShopTools.TestGame = game;
            Dictionary<string, MethodInfo> menu = MenuMethods(false);
            void Press(string item) => menu[item].Invoke(null, null);

            CollectionAssert.AreEqual(new[] { "Do they trust you?", "Chef told the guard!" }, Read(game, 60f));

            Press("Big Sam Asks");
            Assert.IsTrue(game.Home.Sim.Letters.Open(Sam) && game.Save.CanPayProtection);
            Assert.IsTrue(game.Save.PayProtection());
            game.Home.Sim.Letters.Remove(Sam);
            game.Home.ShowChange();
            Assert.IsTrue(game.Home.Screen.ShieldShown);

            Press("Make Ed a Friend");
            CollectionAssert.IsSubsetOf(new[] { "Quiet Ed can help you", "Quiet Ed has something for you" }, Read(game, 40f));
            Press("A Favor and a Story From Nico");
            Assert.IsTrue(game.Save.TakeFavor(Nico) && game.Save.HearStory(Nico));
            Press("Escape Together");
            AssertTogether(game, doorOpen: false);
            game.GoHome();
            Press("Everybody Is a Best Friend (5)");
            Assert.AreEqual((1, 20), (game.Save.ExtraHearts, game.Save.PercentOff));
            Press("Escape Together, Door Open");
            AssertTogether(game, doorOpen: true);
            game.GoHome();
            Press("Start Relations Over");
            Assert.AreEqual(634, game.Save.Money, "only Sam was paid");
        }

        // The titles of the notes that come while he stays in his cell and reads each at once.
        static List<string> Read(GameController game, float seconds)
        {
            const float tick = 1f / 30f;
            var titles = new List<string>();
            for (float t = 0f; t < seconds; t += tick)
            {
                game.HomeAdvance(Vec2.Zero, tick);
                if (!game.Home.Screen.NoteOpen) continue;
                titles.Add(game.Home.Screen.NoteTitleText);
                game.Home.Screen.NoteOkButton.onClick.Invoke();
            }
            return titles;
        }
    }
}
