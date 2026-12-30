using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    // The way out a friend showed, as steps on the level's floor.
    public class WayViewTests : InputTestFixture
    {
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const int MaxTicks = 6000;
        const int Frames = 60;
        const int ItemLevel = 3;
        const float Eps = 1e-3f;
        const string OneWay = "1|money=cash:0,bottle:1,jammer:1|ties=ways:1";

        static readonly KitViewConfig Look = new KitViewConfig();

        GameController controller;
        ActorLayer actors;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Touchscreen>();
        }

        public override void TearDown()
        {
            ShopServices.Override = null;
            base.TearDown();
        }

        void Boot(string saved, int level = 0)
        {
            var store = new MemoryWardrobeStore { Text = saved };
            ShopServices.Override = () => new ShopServices(store, new EditorPurchaseService());
            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            actors = Object.FindAnyObjectByType<ActorLayer>();
            controller.UseFixedScreen(1080, 2400);
            controller.Boot();
            controller.Choose(level);
            controller.StartAttempt(Seed);
            controller.Frame(Tick);
        }

        static Transform[] PrintsIn(Transform parent)
        {
            var prints = new List<Transform>();
            for (Transform print = parent.Find("Way0"); print != null; print = parent.Find("Way" + prints.Count)) prints.Add(print);
            return prints.ToArray();
        }

        Transform[] Prints() => PrintsIn(actors.transform);

        static Vec2 At(Transform print) => new Vec2(print.localPosition.x, print.localPosition.y);

        // Every cell he stands in but the last, once; a wait has a print for each foot.
        static int Expected(IReadOnlyList<Cell> route)
        {
            int prints = 0;
            for (int i = 0; i + 1 < route.Count; i++)
                if (i == 0 || route[i] != route[i - 1]) prints += route[i] == route[i + 1] ? 2 : 1;
            return prints;
        }

        // From one place to the next, the first and last cells are walked through once.
        static Transform[] Draw(Transform host, params Cell[] route)
        {
            var disc = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderArt.DiscPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.SpriteMaterialPath);
            int drawn = WayView.Draw(host, disc, material, Look, route);
            Transform[] prints = PrintsIn(host);
            Assert.AreEqual(drawn, prints.Length);
            return prints;
        }

        [Test]
        public void ThePrints_AlternateAlongTheWay_AndPointAlongIt()
        {
            var host = new GameObject("WayTest");
            try
            {
                Transform[] prints = Draw(host.transform, new Cell(1, 1), new Cell(2, 1), new Cell(3, 1), new Cell(3, 2), new Cell(3, 3));
                Assert.AreEqual(4, prints.Length, "none on the last cell, which is outside");
                Assert.AreEqual((1.5f, 2.5f), (prints[0].localPosition.x, prints[1].localPosition.x));
                Assert.AreEqual(Look.wayAside, Mathf.Abs(prints[0].localPosition.y - 1.5f), Eps);
                Assert.AreEqual(3f, prints[0].localPosition.y + prints[1].localPosition.y, Eps, "the other foot");
                Assert.AreEqual(7f, prints[2].localPosition.x + prints[3].localPosition.x, Eps);
                Assert.AreEqual(0f, Vector3.Angle(Vector3.right, prints[0].right), 0.1f);
                Assert.AreEqual(0f, Vector3.Angle(Vector3.up, prints[2].right), 0.1f, "it turns where he turns");
                foreach (SpriteRenderer part in prints[0].GetComponentsInChildren<SpriteRenderer>()) Assert.AreEqual(Look.way, part.color);
                Bounds all = prints[0].GetComponentsInChildren<SpriteRenderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                Assert.AreEqual(Look.wayLength, all.size.x, 0.02f);
                Assert.AreEqual(Look.wayWidth, all.size.y, 0.02f);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void AWait_IsOnePair()
        {
            var host = new GameObject("WayTest");
            try
            {
                Transform[] prints = Draw(host.transform, new Cell(1, 1), new Cell(2, 1), new Cell(2, 1), new Cell(2, 1), new Cell(2, 2), new Cell(2, 3));
                Assert.AreEqual(4, prints.Length);
                Assert.AreEqual((1.5f, 1.5f), (prints[1].localPosition.y, prints[2].localPosition.y));
                Assert.AreEqual(2f * Look.wayAside, Mathf.Abs(prints[1].localPosition.x - prints[2].localPosition.x), Eps);
                Assert.AreEqual(5f, prints[1].localPosition.x + prints[2].localPosition.x, Eps, "one on each side of the middle");
                Assert.AreEqual(0f, Vector3.Angle(Vector3.up, prints[1].right), 0.1f, "he looks where he goes next");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [TestCase(0)]
        [TestCase(ItemLevel)]
        public void AWay_IsDrawn_AndKeptAfterALostLife(int level)
        {
            Boot(OneWay, level);
            Transform[] prints = Prints();
            IReadOnlyList<Cell> route = controller.Level.Solution.Route;
            Assert.Greater(prints.Length, 5);
            Assert.AreEqual(Expected(route), prints.Length);
            foreach (Transform print in prints) Assert.IsTrue(route.Contains(Cell.Of(At(print))), print.name + " is off the way");

            int order = prints[0].GetComponentInChildren<SpriteRenderer>().sortingOrder;
            Assert.Greater(order, actors.transform.Find("OfficerCone0").GetComponent<MeshRenderer>().sortingOrder, "over the zones");
            Assert.Less(order, actors.transform.Find("Player/Ring").GetComponent<SpriteRenderer>().sortingOrder, "under everybody");

            StealthSim lifeOne = controller.Sim;
            lifeOne.Officers[0].RaiseAlert(lifeOne.PlayerPosition);
            for (int i = 0; i < MaxTicks && controller.Sim == lifeOne; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.AreNotSame(lifeOne, controller.Sim);
            Assert.AreEqual(prints.Length, Prints().Length);
        }

        [Test]
        public void WithoutAWay_NothingIsDrawn()
        {
            Boot("1|money=cash:0");
            Assert.IsEmpty(Prints());
        }

        [Test]
        public void AWin_UsesTheWay()
        {
            Boot(OneWay);
            Assert.IsTrue(ScriptedWalk.WalkTo(controller, controller.Level.Map.Exits[0], MaxTicks, Tick));
            Assert.AreEqual(Outcome.Won, controller.Sim.Outcome);
            Assert.AreEqual(0, controller.Save.Ties.Ways);
            controller.StartAttempt(Seed);
            Assert.IsEmpty(Prints());
        }

        [Test]
        public void ALoss_KeepsIt()
        {
            Boot(OneWay);
            controller.StartAttempt(Seed, 1);
            controller.Sim.Officers[0].RaiseAlert(controller.Sim.PlayerPosition);
            for (int i = 0; i < MaxTicks && !controller.Run.Over; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.IsTrue(controller.Run.Over);
            Assert.AreEqual(1, controller.Save.Ties.Ways);
            controller.StartAttempt(Seed);
            Assert.IsNotEmpty(Prints());
        }

        [Test]
        public void TheLevelSaysWhatTheStepsAre_AfterTheThing()
        {
            string way = Strings.Get(Strings.Key.HintWay);
            Boot("1|money=cash:0|levels=level01|ties=ways:1");
            Assert.AreEqual(way, controller.KitHud.HintText);

            Boot("1|money=cash:0|levels=level01|ties=ways:1|help=who:nico,what:radio,where:level01,pay:40,found:0");
            Assert.AreEqual(Strings.Get(Strings.Key.HintThing, Roster.Name(1), ThingCatalogue.Name("radio")), controller.KitHud.HintText);
            int ticks = Mathf.CeilToInt(Look.hintSeconds / Tick) + 2;
            for (int i = 0; i < ticks; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.AreEqual(way, controller.KitHud.HintText);
        }

        // The way was found with the items, so without them it leads to a guard or a camera.
        [Test]
        public void WhereItemsAreNeeded_TheStepsSaySo_AndWhatEachDoes_AlsoAfterAWin()
        {
            const string won = "1|money=cash:0,bottle:1,jammer:1|levels=level01,level02,level03,level04";
            Boot(won + "|ties=ways:1", ItemLevel);
            int ticks = Mathf.CeilToInt(Look.hintSeconds / Tick) + 2;
            var said = new List<string>();
            for (int line = 0; line < 3; line++)
            {
                said.Add(controller.KitHud.HintText);
                for (int i = 0; i < ticks; i++) controller.Advance(Vec2.Zero, Tick);
            }
            Assert.AreEqual(Strings.Get(Strings.Key.HintWayItems), said[0]);
            CollectionAssert.AreEquivalent(new[] { Strings.Get(Strings.Key.HintNeedBottle), Strings.Get(Strings.Key.HintNeedJammer) }, said.Skip(1));

            Boot(won, ItemLevel);
            Assert.AreEqual("", controller.KitHud.HintText, "a won level without steps says nothing");
        }

        [Test]
        public void AFrameWithAWay_DoesNotAllocate()
        {
            Boot(OneWay);
            for (int i = 0; i < Frames; i++) controller.Advance(Vec2.Zero, Tick);
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++) controller.Advance(Vec2.Zero, Tick);
            }));
            Assert.IsNotEmpty(Prints());
        }
    }
}
