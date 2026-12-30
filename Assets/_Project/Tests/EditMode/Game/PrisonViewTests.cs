using System.Linq;
using Hidden.Core;
using Hidden.Editor;
using Hidden.Game;
using Hidden.Tests.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hidden.Tests.Game
{
    public class PrisonViewTests
    {
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const float WaitTick = 0.1f;
        const float Eps = 1e-3f;
        const float EdgeEps = 0.05f;
        const int MostWaitTicks = 400;
        const int Frames = 120;
        const int MostTrust = 5;
        const int MostStandTicks = 4000;
        const float StandTick = 0.05f;

        HiddenConfig config;
        GameObject host;
        PrisonView view;
        PrisonSim sim;

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, "No asset at " + path + "; run tools/bootstrap.sh setup.");
            return asset;
        }

        static void Wire(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [SetUp]
        public void Build()
        {
            config = Load<HiddenConfig>(ConfigBuilder.ConfigPath);
            host = new GameObject("PrisonViewTest");
            view = host.AddComponent<PrisonView>();
            Wire(view, "config", config);
            Wire(view, "art", Load<FigureArtSet>(FigureArtBuilder.SetPath));
            Wire(view, "prisonArt", Load<PrisonArtSet>(FigureArtBuilder.PrisonSetPath));
            Wire(view, "square", Load<Sprite>(PlaceholderArt.SquarePath));
            Wire(view, "disc", Load<Sprite>(PlaceholderArt.DiscPath));
            Wire(view, "spriteMaterial", Load<Material>(SceneBuilder.SpriteMaterialPath));
            Wire(view, "coneMaterial", Load<Material>(SceneBuilder.ConeMaterialPath));
            sim = new PrisonSim(config.prison, config.stealth, Seed);
            view.Bind(sim);
        }

        [TearDown]
        public void Clear() => Object.DestroyImmediate(host);

        void WaitForALetter()
        {
            for (int i = 0; i < MostWaitTicks && sim.Letters.Count == 0; i++) sim.Tick(Vec2.Zero, WaitTick);
            Assert.Greater(sim.Letters.Count, 0, "no letter came");
        }

        [Test]
        public void ALetter_ShowsOnlyWhileOpen()
        {
            for (int room = 0; room < PrisonMap.Rooms; room++) Assert.IsFalse(view.LetterShown(room), "room " + room + " before any letter");

            WaitForALetter();
            view.Refresh(sim, Tick);
            int open = -1;
            for (int room = 0; room < PrisonMap.Rooms; room++)
            {
                Assert.AreEqual(sim.Letters.Open(room), view.LetterShown(room), "room " + room);
                if (sim.Letters.Open(room)) open = room;
            }

            sim.Letters.Remove(open);
            view.Refresh(sim, Tick);
            Assert.IsFalse(view.LetterShown(open));
        }

        [Test]
        public void TheZones_StopAtTheBars()
        {
            view.Refresh(sim, Tick);
            ConeView[] zones = host.GetComponentsInChildren<ConeView>().Where(z => z.GetComponent<MeshRenderer>().enabled).ToArray();
            Assert.IsNotEmpty(zones, "the guard shows no zone");

            float middle = sim.Map.CorridorX;
            float half = config.prison.corridorHalfWidth;
            float widest = 0f;
            foreach (ConeView zone in zones)
            {
                foreach (Vector3 vertex in zone.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    float x = zone.transform.TransformPoint(vertex).x;
                    Assert.That(x, Is.InRange(middle - half - Eps, middle + half + Eps), zone.name);
                    widest = Mathf.Max(widest, Mathf.Abs(x - middle));
                }
            }
            Assert.AreEqual(half, widest, EdgeEps, "the zone reaches the bars, as the rule does");
        }

        [Test]
        public void EveryNeighbour_HasHisOwnHead()
        {
            var heads = new string[PrisonMap.Rooms - 1];
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                string name = PrisonShapes.Neighbours[room - 1];
                Transform figure = host.transform.Find("Neighbour" + room + "/Figure");
                Assert.IsNotNull(figure, "room " + room);
                heads[room - 1] = figure.Find("Head").GetComponent<SpriteRenderer>().sprite.name;
                Assert.AreEqual("inmate_" + name + "_head", heads[room - 1]);
                Assert.AreEqual("inmate_" + name + "_neck", figure.Find("Neck").GetComponent<SpriteRenderer>().sprite.name);
                Assert.AreEqual("inmate_" + name + "_nearHand", figure.Find("NearHand").GetComponent<SpriteRenderer>().sprite.name);
                Assert.AreEqual("inmate_" + name + "_farHand", figure.Find("FarHand").GetComponent<SpriteRenderer>().sprite.name);
            }
            CollectionAssert.AllItemsAreUnique(heads);
        }

        SpriteRenderer FigurePiece(int room, string name)
        {
            Transform found = host.transform.Find("Neighbour" + room + "/Figure/" + name);
            return found == null ? null : found.GetComponent<SpriteRenderer>();
        }

        // How many pieces of the bent arms are drawn.
        int BentPieces(int room)
        {
            int count = 0;
            for (MoodPiece piece = MoodPiece.LeftUpperLine; piece <= MoodPiece.RightHand; piece++)
            {
                SpriteRenderer drawn = FigurePiece(room, "Mood" + piece);
                if (drawn != null && drawn.enabled && drawn.sprite != null) count++;
            }
            return count;
        }

        void AssertPlain(int room, string name)
        {
            Assert.AreEqual("inmate_" + name + "_head", FigurePiece(room, "Head").sprite.name);
            foreach (string part in new[] { "NearArm", "FarArm", "NearHand", "FarHand" }) Assert.IsTrue(FigurePiece(room, part).enabled, part);
            Assert.AreEqual(0, BentPieces(room));
        }

        [Test]
        public void TrustTwo_KeepsTheHeadAndTheArms()
        {
            view.ShowTrust(1, MoodPlay.Plain);
            view.Refresh(sim, Tick);

            AssertPlain(1, "nico");
            Assert.IsNull(FigurePiece(1, "MoodEyes"), "a plain man costs no more than before");
        }

        [Test]
        public void AnAngryOne_ShowsTheBareHeadAndTenArmPieces()
        {
            view.ShowTrust(1, 0);
            view.Refresh(sim, Tick);

            Assert.AreEqual("inmate_nico_bare", FigurePiece(1, "Head").sprite.name);
            foreach (string part in new[] { "NearArm", "FarArm", "NearHand", "FarHand" }) Assert.IsFalse(FigurePiece(1, part).enabled, part);
            Assert.AreEqual(10, BentPieces(1));
            Assert.AreEqual("mood_eyesWhite", FigurePiece(1, "MoodEyes").sprite.name);
            Assert.AreEqual("inmate_nico_nearHand", FigurePiece(1, "MoodRightHand").sprite.name, "both hands are in front of him, so neither is in the shade");
            Assert.AreEqual("mood_frown", FigurePiece(1, "MoodMouth").sprite.name);
            Assert.Greater(FigurePiece(1, "MoodEyes").sortingOrder, FigurePiece(1, "Head").sortingOrder, "the face lies on the head");
            Assert.Greater(FigurePiece(1, "MoodLeftUpperLine").sortingOrder, FigurePiece(1, "MoodMouth").sortingOrder, "a raised arm goes over the face");
            AssertPlain(2, "tom");
        }

        [Test]
        public void AMood_IsKeptThroughARebuild_AndEndsWithTheTrust()
        {
            view.ShowTrust(1, 0);
            view.Bind(sim);
            Assert.AreEqual(10, BentPieces(1), "home was built again");

            view.ShowTrust(1, MoodPlay.Plain);
            view.Refresh(sim, Tick);
            AssertPlain(1, "nico");
            Assert.IsFalse(FigurePiece(1, "MoodEyes").enabled);
        }

        [Test]
        public void TheFigures_StandWhereTheSimPutsThem()
        {
            view.Refresh(sim, Tick);
            Assert.AreEqual(sim.PlayerPosition.X, host.transform.Find("Player").localPosition.x, Eps);
            Assert.AreEqual(sim.PlayerPosition.Y, host.transform.Find("Player").localPosition.y, Eps);
            Assert.AreEqual(sim.Guard.Pose.Position.X, host.transform.Find("Guard").localPosition.x, Eps);
            Assert.AreEqual(sim.Guard.Pose.Position.Y, host.transform.Find("Guard").localPosition.y, Eps);
        }

        // Being sent home is a jump, and a jump must not be drawn as a sprint.
        [Test]
        public void APlayerSentHome_IsNotDrawnRunningThere()
        {
            int ticks = 0;
            PrisonWalker.WalkTo(sim, new Vec2(sim.Map.CorridorX, sim.Map.Door(0).Y), ref ticks);
            for (int i = 0; i < MostStandTicks && sim.State == PrisonState.Walking; i++) sim.Tick(Vec2.Zero, StandTick);
            Assert.AreEqual(PrisonState.Seen, sim.State, "the guard should see someone standing in the corridor");

            view.Refresh(sim, Tick);

            Assert.AreNotEqual(FigureClip.Run, view.PlayerClip);
            Assert.AreEqual(BadgeKind.None, view.GuardBadge);
            Assert.AreEqual(sim.PlayerPosition.X, host.transform.Find("Player").localPosition.x, Eps);
        }

        [Test]
        public void ARefresh_DoesNotAllocate()
        {
            WaitForALetter();
            for (int room = 1; room < PrisonMap.Rooms; room++) view.ShowTrust(room, room % (MostTrust + 1));
            for (int i = 0; i < Frames; i++)
            {
                sim.Tick(Vec2.Zero, Tick);
                view.Refresh(sim, Tick);
            }

            long allocations = Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++)
                {
                    sim.Tick(Vec2.Zero, Tick);
                    view.Refresh(sim, Tick);
                }
            });

            Assert.AreEqual(0L, allocations);
        }

        // The sim and its picture together, until something holds.
        void Play(System.Func<bool> until, float most)
        {
            for (float t = 0f; t < most && !until(); t += Tick)
            {
                sim.Tick(Vec2.Zero, Tick);
                view.Refresh(sim, Tick);
            }
            Assert.IsTrue(until(), "not within " + most + " seconds");
        }

        void Play(float seconds)
        {
            float left = seconds;
            Play(() => (left -= Tick) < 0f, seconds + 1f);
        }

        float NeighbourX(int room) => host.transform.Find("Neighbour" + room).localPosition.x;

        [Test]
        public void TheSnitch_WalksToHisBars_ThenSpeaks_ThenGoesBack()
        {
            const int slick = 3;
            Rebind("1|trust=slick:0");
            Play(() => sim.SnitchRoom == slick, 10f);
            Assert.AreEqual(-1, view.SpeakingRoom, "he has to walk there first");

            Play(() => view.SpeakingRoom == slick, 2f);
            Assert.AreEqual(PrisonPlan.X(PrisonPlan.BarsStandX(slick)), NeighbourX(slick), Eps);
            Assert.AreEqual(10, BentPieces(slick), "he talks with his arms");
            Bounds hand = FigurePiece(slick, "MoodLeftHand").bounds;
            Assert.AreEqual(PrisonPlan.X(PrisonPlan.BarsX(slick)), hand.center.x, PrisonPlan.Cells(PrisonPlan.BarsWidth / 2f), "his hand is on the bars");

            Play(() => sim.SnitchRoom == -1, 40f);
            Play(2f);
            Assert.AreEqual(-1, view.SpeakingRoom);
            Assert.AreEqual(PrisonPlan.X(PrisonPlan.FeetX(slick)), NeighbourX(slick), Eps);
        }

        [Test]
        public void TheFriendsNoise_ShowsAtHisBars_OnlyWhileHeMakesIt()
        {
            const int ed = 9;
            Rebind("1|trust=ed:3");
            Assert.IsFalse(view.NoiseShown);
            Assert.IsTrue(sim.Cover());
            Play(2f);
            Assert.IsTrue(view.NoiseShown);
            Assert.AreEqual(-1, view.SpeakingRoom, "he bangs and says nothing");
            Assert.AreEqual(PrisonPlan.X(PrisonPlan.BarsStandX(ed)), NeighbourX(ed), Eps);
            float bars = PrisonPlan.X(PrisonPlan.BarsX(ed));
            for (int i = 0; i < 3; i++) Assert.Less(host.transform.Find("Noise" + i).localPosition.x, bars, "the noise goes out into the corridor");

            Play(() => sim.CoverRoom == -1, 60f);
            Assert.IsFalse(view.NoiseShown);
        }

        [Test]
        public void ThePlaceAtTheBars_IsTheSameInBothRows()
        {
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                float toBars = Mathf.Abs(PrisonPlan.BarsX(room) - PrisonPlan.BarsStandX(room));
                Assert.AreEqual(60f, toBars, Eps, "room " + room);
                Assert.Less(toBars, Mathf.Abs(PrisonPlan.BarsX(room) - PrisonPlan.FeetX(room)), "nearer than he stands, room " + room);
            }
        }

        [Test]
        public void ARefresh_WithASnitchAndACover_DoesNotAllocate()
        {
            Rebind("1|trust=slick:0,ed:3");
            // As the home does: the pieces of a mood are made when it first shows, and both of these men have one from the start.
            view.ShowTrust(3, 0);
            view.ShowTrust(9, 4);
            Play(() => view.SpeakingRoom > 0, 12f);
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++)
                {
                    sim.Tick(Vec2.Zero, Tick);
                    view.Refresh(sim, Tick);
                }
            }), "while he tells");

            Assert.IsTrue(sim.Cover());
            Assert.AreEqual(0L, Allocations.During(() =>
            {
                for (int i = 0; i < Frames; i++)
                {
                    sim.Tick(Vec2.Zero, Tick);
                    view.Refresh(sim, Tick);
                }
            }), "while the friend goes and bangs");
            Assert.IsTrue(view.NoiseShown);
        }

        [Test]
        public void WithTheGhorma_ThePlayerPlaysInHisCell()
        {
            Assert.IsTrue(Catalogue.TryGet(Catalogue.Ghorma, out ItemDef item));
            view.Wear(Look.Default.With(item));
            for (int i = 0; i < Frames; i++) view.Refresh(sim, Tick);

            Assert.IsTrue(host.transform.Find("Player/Figure/Chain" + (int)ChainPiece.Palm).GetComponent<SpriteRenderer>().enabled);
            Assert.IsFalse(host.transform.Find("Player/Figure/FarArm").GetComponent<SpriteRenderer>().enabled, "the bent arm stands in for it");
        }

        [Test]
        public void ForPrison_LeavesTheLevelsFiguresAlone()
        {
            ViewConfig level = new ViewConfig();
            string before = JsonUtility.ToJson(level);

            ViewConfig prison = level.ForPrison();

            Assert.AreEqual(before, JsonUtility.ToJson(level), "the level's own config is never touched");
            Assert.AreEqual(level.prison.figureHeight, prison.anim.figureHeight, Eps);
            Assert.AreEqual(level.prison.blobWidth, prison.anim.blobWidth, Eps);
            Assert.AreEqual(level.anim.badgeDiameter * level.prison.figureHeight / level.anim.figureHeight, prison.anim.badgeDiameter, Eps);
            Assert.AreNotEqual(level.anim.figureHeight, prison.anim.figureHeight, "the prison's figures are drawn larger");
            Assert.AreEqual(level.anim.breathUnits, prison.anim.breathUnits, Eps, "everything else is the level's");
        }

        [Test]
        public void TheEnvelope_ShowsOnlyWhenTold_AndLiesOnHisBed()
        {
            Assert.IsFalse(view.GiftShown, "hidden until told");

            view.ShowGift(true);
            Assert.IsTrue(view.GiftShown);

            Vector3 at = host.transform.Find("Gift").position;
            Bounds bed = host.transform.Find("Bed0").GetComponent<SpriteRenderer>().bounds;
            Assert.That(at.x, Is.InRange(bed.min.x, bed.max.x), "across the bed");
            Assert.That(at.y, Is.InRange(bed.min.y, bed.max.y), "along the bed");

            view.ShowGift(false);
            Assert.IsFalse(view.GiftShown);
        }

        const string Rich = "1|money=cash:500";
        const string HeldThing = Rich + "|help=who:nico,what:radio,where:level01,pay:40,found:1";
        static readonly string[] Levels = { "level01" };

        void Rebind(string saved)
        {
            var save = new PlayerSave(new MemoryWardrobeStore { Text = saved }, TestEconomy.Def());
            sim = new PrisonSim(config.prison, config.stealth, Seed, new OfferMaker(save, Levels, Seed));
            view.Bind(sim);
        }

        string BubbleOf(int room) => host.transform.Find("Letter" + room).GetComponent<SpriteRenderer>().sprite.name;

        [Test]
        public void ALoanBubble_ShowsTheBill_AndTheOthersTheEnvelope()
        {
            Rebind(Rich);
            Assert.IsTrue(sim.Letters.Ask(3, LetterKind.Loan));
            Assert.IsTrue(sim.Letters.Ask(4, LetterKind.Help));
            Assert.IsTrue(sim.Letters.Ask(5, LetterKind.Job));

            view.Refresh(sim, Tick);

            Assert.AreEqual("sign_bubble", BubbleOf(3));
            Assert.AreEqual("sign_bill", view.BubbleIcon(3).name);
            Assert.AreEqual("sign_letter", BubbleOf(4));
            Assert.AreEqual("sign_letter", BubbleOf(5));
            Assert.IsNull(view.BubbleIcon(4));
            Assert.IsNull(view.BubbleIcon(5));
            Assert.IsNull(view.BubbleIcon(6), "nobody asks there");
        }

        [Test]
        public void ABubbleOfProtection_ShowsTheAlert()
        {
            Rebind(Rich + "|trust=told:524287,nico:0");
            Assert.IsTrue(sim.Letters.Ask(5, LetterKind.Protection));

            view.Refresh(sim, Tick);

            Assert.AreEqual("sign_bubble", BubbleOf(5));
            Assert.AreEqual("sign_alert", view.BubbleIcon(5).name);
            Assert.GreaterOrEqual(IconWidth(5), IconWidth(3) * 0.6f, "a small round sign must read from as far as the bill");
        }

        // How wide the picture in a bubble is drawn; every room's bill would be as wide as this one.
        float IconWidth(int room)
        {
            var icon = host.transform.Find("BubbleIcon" + room).GetComponent<SpriteRenderer>();
            if (icon.sprite != null) return icon.bounds.size.x;
            icon.sprite = Load<PrisonArtSet>(FigureArtBuilder.PrisonSetPath).sign_bill;
            return icon.bounds.size.x;
        }

        [Test]
        public void TheBill_IsNotMirrored_InEitherRow()
        {
            Rebind(Rich);
            Assert.IsTrue(sim.Letters.Ask(1, LetterKind.Loan));
            Assert.IsTrue(sim.Letters.Ask(2, LetterKind.Loan, false));

            view.Refresh(sim, Tick);

            Assert.Greater(host.transform.Find("BubbleIcon1").lossyScale.x, 0f, "right row");
            Assert.Greater(host.transform.Find("BubbleIcon2").lossyScale.x, 0f, "left row");
            Assert.Less(host.transform.Find("Letter1").lossyScale.x * host.transform.Find("Letter2").lossyScale.x, 0f, "the bubbles themselves face opposite ways");
        }

        [Test]
        public void WithTheThing_HisBubbleShowsIt()
        {
            Rebind(HeldThing);
            view.ShowThing("radio");

            view.Refresh(sim, Tick);

            Assert.IsFalse(sim.Letters.Open(1), "nobody asked; the thing alone raises the bubble");
            Assert.AreEqual("sign_bubble", BubbleOf(1));
            Assert.AreEqual("thing_radio", view.BubbleIcon(1).name);
            Assert.IsTrue(view.LetterShown(1));

            view.ShowThing(null);
            view.Refresh(sim, Tick);
            Assert.IsNull(view.BubbleIcon(1), "no picture is shown for a thing nobody named");
        }

        [Test]
        public void ABubbleThatChangesKind_ChangesItsPicture()
        {
            Rebind(Rich);
            Assert.IsTrue(sim.Letters.Ask(3, LetterKind.Job));
            view.Refresh(sim, Tick);
            Assert.AreEqual("sign_letter", BubbleOf(3));
            Assert.IsNull(view.BubbleIcon(3));

            Assert.IsTrue(sim.Letters.Ask(3, LetterKind.Loan));
            view.Refresh(sim, Tick);
            Assert.AreEqual("sign_bubble", BubbleOf(3));
            Assert.AreEqual("sign_bill", view.BubbleIcon(3).name);

            Assert.IsTrue(sim.Letters.Ask(3, LetterKind.Job));
            view.Refresh(sim, Tick);
            Assert.AreEqual("sign_letter", BubbleOf(3));
            Assert.IsNull(view.BubbleIcon(3));
        }
    }
}
