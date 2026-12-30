using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Hidden.Core;
using Hidden.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;
using Pose = Hidden.Core.Pose;

namespace Hidden.Editor
{
    // Renders the Game scene to PNGs without play mode, for a visual check; the log marker is what tools/bootstrap.sh trusts.
    public static class FrameCapture
    {
        public const string OkMarker = "[Hidden] FRAMES OK";
        public const string EnvArtifacts = "HIDDEN_ARTIFACTS";

        const int Width = 1080;
        const int Height = 1920;
        const int TallHeight = 2400;
        const int WideWidth = 1536;
        const int WideHeight = 2048;
        const int BacksHeight = 1620;
        const int DepthBits = 24;
        const ulong Seed = 7;
        const float Tick = 1f / 60f;
        const int WarmUpTicks = 30;
        const int SettleTicks = 20;
        const int HideSettleTicks = 40;
        const int WalkToShadowTicks = 2000;
        const int MaxForceTicks = 400;
        const int MaxAimTicks = 1000;
        const int TracerTicks = 2;
        const int FallTicks = 23;
        const int ShockTicks = 2;
        const int StunTicks = 36;
        const int MaxStunTicks = 400;
        const int BleedTicks = 51;
        const int MaxPanelTicks = 600;
        const int SequenceEvery = 3;
        const int SequenceTailTicks = 24;
        const int BottleSequenceTicks = 240;
        const int MaxSequenceTicks = 1200;
        const string SequenceFolder = "sequence";
        const int UiSortingOrder = 10000;
        const int GenerationSamples = 200;
        const float ThumbRowFraction = 0.25f;
        const float ThumbColumnFraction = 0.3f;
        const float DragPush = 0.6f;
        const int FacingTicks = 30;
        const int MaxFacingSeeds = 12;
        const float FacingMinMoved = 0.3f;
        const int ZoomPixels = 720;
        const float ZoomHalfHeight = 0.9f;
        const float ZoomRise = 0.5f;
        const string ZoomSuffix = "-zoom";
        static readonly float[] StandInDistances = { 1.5f, 1f, 2f, 2.5f, 0.8f };
        static readonly float[] StandInSides = { 1f, -1f };
        static readonly float[] BackAway = { 0f, 1f };
        static readonly Vec2 DragDirection = new Vec2(0.6f, 0.8f);

        // The look of the worn pictures and the dressed sheet: his tone, clothes, cap and every extra.
        static readonly string[] DressedIds =
        {
            "skin_tone_4", "outfit_guard", "cap_red", "extra_gold_chain", "extra_gold_bracelet", "extra_prayer_beads", "extra_gold_earring", "extra_sunglasses",
        };

        static readonly string[] NinjaIds =
        {
            "skin_tone_5", "outfit_ninja", "extra_gold_chain", "extra_gold_bracelet", "extra_prayer_beads", "extra_gold_earring", "extra_sunglasses",
        };

        const int HomeWaitTicks = 2400;
        const int MinHomeLetters = 3;
        const int LastLevel = 3;
        const int GiftDay = 2;
        const float GiftWalkPush = 0.5f;
        const string GiftSave = "1|money=cash:95|gift=day:1,next:2";
        const string HomeLevelId = "level01";
        // His gift for today is taken, so no envelope lies on his bed.
        const string AsksMoney = "1|money=cash:95|gift=day:1,next:2";
        const int GiftTakenDay = 1;
        const string FoundRadio = AsksMoney + "|help=who:nico,what:radio,where:" + HomeLevelId + ",pay:40,found:1";
        const string LoanToPay = AsksMoney + "|loan=who:tom,lent:50,back:55,left:0,pays:1";
        const string LoanToLie = AsksMoney + "|loan=who:slick,lent:50,back:75,left:0,pays:0";
        const int NicoRoom = 1;
        const int TomRoom = 2;
        const int SlickRoom = 3;
        const int DocRoom = 4;
        const int MostAskTries = 400;
        const int ThingStandOff = 2;
        const int MostHomeTicks = 6000;
        const int MostFirstSeeds = 200;
        const int SortedForPicture = 7;
        const float SettleSeconds = 5f;
        const int CookedForPicture = 6;
        const int WashedForPicture = 3;
        const int MoppedForPicture = 5;
        const int StampedForPicture = 5;
        const int ShelvedForPicture = 4;
        const int WateredForPicture = 3;
        const string GhormaSave = "1|owned=" + Catalogue.Ghorma + ",skin_tone_3,cap_red|worn=" + Catalogue.Ghorma + "|money=cash:95|gift=day:1,next:2";
        static readonly float[] GhormaMoments = { 1.05f, 3.4f, 6.3f, 8.2f };
        const int GhormaEvery = 4;
        // Long enough for the whole trick from the wait to the next start.
        const int GhormaTicks = 600;
        const string MixedTrust = AsksMoney + "|trust=told:524287,done:16,nico:0,tom:1,slick:2,doc:3,sam:4,red:5,rookie:0,chef:3,ed:4";
        const string AngryPoor = "1|money=cash:5|gift=day:1,next:2|trust=told:524287,nico:0";
        const string AngryNico = AsksMoney + "|trust=told:524287,nico:0";
        const string UntoldTrust = AsksMoney + "|trust=done:6,nico:3,rookie:2,doc:2,red:1,sam:3,chef:0,ed:3";
        const string CarriesRadio = FoundRadio + "|trust=told:524287,nico:3";
        const string FriendlyNico = AsksMoney + "|trust=told:524287,nico:5";
        const string AngrySlick = AsksMoney + "|trust=told:524287,slick:0";
        const string UntoldSnitch = AsksMoney + "|trust=told:129,nico:0";
        const string FriendlyEd = AsksMoney + "|trust=told:524287,ed:4";
        const string UntoldCover = AsksMoney + "|trust=told:129,ed:4";
        const string UntoldHearts = AsksMoney + "|trust=told:133,doc:5";
        const string UntoldCheaper = AsksMoney + "|trust=told:141,slick:5";
        const string BestFriends = AsksMoney + "|trust=told:524287,doc:5,slick:5";
        const string AllTold = AsksMoney + "|trust=told:524287";
        const string UntoldRivals = AsksMoney + "|trust=told:524255,nico:2,slick:3";
        const string UntoldGossip = AsksMoney + "|trust=told:524223,tom:4,ed:1";
        const string KitCheaper = "1|money=cash:350|trust=told:524287,slick:5";
        const string LevelsCheaper = "1|money=cash:95|levels=level01,level02,level03|gift=day:1,next:2|trust=told:524287,slick:5";
        const int StandTicks = 60;
        const int FourthLevel = 3;
        const int EdRoom = 9;
        const float AtTheDoor = 0.1f;
        const int BangTicks = 90;
        // Until Sam, whose turn to wave is his own, is in the middle of one.
        const int WaveTicks = 258;
        const float ShoveSeconds = 1.15f;
        const float FlightSeconds = 1.4f;
        const float LandedSeconds = 2.4f;
        const float TakenSeconds = 0.5f;
        const float PeaceSeconds = 1.6f;
        const int PopTicks = 40;
        const float TalkSeconds = 1f;
        const int SamRoom = 5;
        const string UntoldEscape = AsksMoney + "|trust=told:262143,nico:5";
        const string FriendlyEdFully = AsksMoney + "|trust=told:524287,ed:5";
        const float ShortWaySeconds = 14f;
        const int StopTicks = 45;
        const int StopEvery = 10;
        const string UntoldStealing = AsksMoney + "|trust=told:522239,nico:5";
        const int TalkTicks = 60;
        const int StoryTicks = 120;
        const int WaySequenceTicks = 480;
        const float WayArrived = 0.02f;
        const int PauseTicks = 30;
        const int MoodSequenceTicks = 360;
        const int MostTogetherTicks = 4000;
        const float QuietSeconds = 1000f;
        const string MoneySave = "1|money=cash:95";
        // The day of the ad pictures, and a save whose five ads of that day are all watched.
        const int AdDay = 5;
        const string AdsDoneSave = "1|money=cash:95|ads=day:5,watched:5";
        const string KitSave = "1|money=cash:350,bottle:2,shock:1,take:bottle.shock";
        const int CaptureMoney = 3000;
        const int MaxCatchUpTicks = 1500;
        const int StealTicks = 25;
        const int StealSequenceTicks = 90;
        const int CaptureUnseen = 30;
        const int CaptureHearts = 20;
        const int CaptureFast = 15;
        const float CaptureFastSeconds = 30f;
        const int CaptureEnvelope = 25;
        const int CaptureStolen = 35;
        const int PoseTicks = 8;
        const int ItemSequenceTicks = 150;
        const float SmokeThrowShare = 0.5f;
        const int CaptureFinger = 1;
        static readonly Vec2 CaptureDrag = new Vec2(210f, 300f);

        static readonly string[] CookIds = { "outfit_cook", "cap_paper", "extra_scarf", "extra_plaster", "extra_watch" };
        static readonly string[] GreenIds = { "outfit_green", "cap_straw", "extra_gold_chain", "extra_scarf", "extra_watch", "extra_prayer_beads" };
        static readonly string[] AdItemIds =
            { "outfit_cook", "outfit_green", "cap_paper", "cap_headband", "cap_straw", "extra_scarf", "extra_plaster", "extra_watch" };
        const int FirstAdItemPicture = 145;

        // What the shop pictures have been bought, so the fifth shows the Take off button and the On tags.
        const string BoughtSave = "1|owned=skin_tone_3,outfit_gold,cap_gold,extra_sunglasses|worn=skin_tone_3,outfit_gold,cap_gold,extra_sunglasses";

        [MenuItem("Hidden/Capture Frames")]
        public static void CICapture() => Run(Capture);

        // Only the pictures of how the prisoners feel about the player and of making peace with one.
        public static void CICaptureRelations() => Run(CaptureRelations);

        static void Run(Action capture)
        {
            try
            {
                capture();
                Debug.Log(OkMarker);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static string OutputDirectory()
        {
            string root = Environment.GetEnvironmentVariable(EnvArtifacts);
            if (string.IsNullOrEmpty(root))
                root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop/games/game-artifacts/TheGhorma");
            return Path.Combine(root, "screenshots");
        }

        static void Capture()
        {
            Measure();
            string directory = StartGame(out GameController controller, out Canvas canvas, out Camera camera);

            CaptureHomeStart(directory, controller, canvas, camera);

            controller.StartAttempt(Seed);
            Walk(controller, Width, Height);
            Save(directory, "01-calm", Width, Height, canvas, camera);

            controller.StartAttempt(Seed);
            Provoke(controller, OfficerState.Suspicious);
            Save(directory, "02-suspicious", Width, Height, canvas, camera);

            Provoke(controller, OfficerState.Alert);
            Save(directory, "03-alert", Width, Height, canvas, camera);

            controller.StartAttempt(Seed);
            controller.Hud.Show(Outcome.Caught);
            Save(directory, "04-caught", Width, Height, canvas, camera);

            controller.Hud.Hide();
            controller.Escaped.Show(FiveRewards());
            Save(directory, "05-escaped", Width, Height, canvas, camera, null, null, controller.Escaped);
            controller.Escaped.Hide();

            SetScreen(controller, canvas, Width, TallHeight);
            controller.StartAttempt(Seed);
            Walk(controller, Width, TallHeight);
            Save(directory, "06-calm-9x20", Width, TallHeight, canvas, camera);

            SetScreen(controller, canvas, Width, Height);
            controller.StartAttempt(Seed);
            Hide(controller);
            Save(directory, "07-hidden", Width, Height, canvas, camera);

            controller.StartAttempt(Seed, 1);
            Shoot(controller);
            Save(directory, "08-aiming", Width, Height, canvas, camera);
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            for (int i = 0; i < TracerTicks; i++) controller.Advance(Vec2.Zero, Tick);
            Save(directory, "09-shot", Width, Height, canvas, camera);
            for (int i = 0; i < FallTicks; i++) controller.Advance(Vec2.Zero, Tick);
            Save(directory, "13-down", Width, Height, canvas, camera);

            CaptureLives(directory, controller, canvas, camera);
            CaptureShop(directory, controller, canvas, camera);
            CaptureAds(directory, controller, canvas, camera);
            CaptureWorn(directory, controller, canvas, camera);
            CaptureKit(directory, controller, canvas, camera);
            CaptureItems(directory, controller, canvas, camera);
            CaptureLoot(directory, controller, canvas, camera);
            CaptureEnds(directory, controller, canvas, camera);
            CaptureHome(directory, controller, canvas, camera);
            CaptureGhorma(directory, controller, canvas, camera);
            // Last, because the sheets switch the game and its canvas off.
            CaptureSheets(directory, controller, canvas, camera);
        }

        // The scene opened and the game started for a camera instead of a screen; returns where the pictures go.
        static string StartGame(out GameController controller, out Canvas canvas, out Camera camera)
        {
            string directory = OutputDirectory();
            Directory.CreateDirectory(directory);

            EditorSceneManager.OpenScene(SceneBuilder.ScenePath, OpenSceneMode.Single);
            controller = Object.FindAnyObjectByType<GameController>();
            canvas = Object.FindAnyObjectByType<Canvas>();
            camera = Camera.main;

            // An overlay canvas is not part of a camera's picture, so the capture draws it through the camera instead.
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + 1f;
            canvas.sortingOrder = UiSortingOrder;
            canvas.GetComponent<CanvasScaler>().enabled = false;

            SetScreen(controller, canvas, Width, Height);
            controller.Boot();
            controller.Save.TellOfTrust();
            return directory;
        }

        // The prison as it first shows on a new phone: his own cell, no request yet and the guard on his way.
        static void CaptureHomeStart(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = controller.Home;
            SetScreen(controller, canvas, Width, TallHeight);
            controller.GoHome();
            Ticks(controller, WarmUpTicks, home: true);
            Save(directory, "home-start", Width, TallHeight, canvas, camera, home: home);
            SetScreen(controller, canvas, Width, Height);
            controller.LayHome();
            Save(directory, "home-start-9x16", Width, Height, canvas, camera, home: home);
        }

        // The lost and the won end screens in both shapes; they changed with the way back to the prison.
        static void CaptureEnds(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            foreach (int height in new[] { TallHeight, Height })
            {
                string suffix = height == Height ? "-9x16" : "";
                SetScreen(controller, canvas, Width, height);
                controller.StartAttempt(Seed);
                controller.Hud.Show(Outcome.Caught);
                Save(directory, (height == Height ? "59" : "58") + "-caught" + suffix, Width, height, canvas, camera);
                controller.Hud.Hide();
                controller.Escaped.Show(FiveRewards());
                Save(directory, (height == Height ? "61" : "60") + "-escaped" + suffix, Width, height, canvas, camera, null, null, controller.Escaped);
                controller.Escaped.Hide();
            }
        }

        // The prison forty seconds in, the guard seeing him, the jobs and the laundry, and the two walks as sequences.
        static void CaptureHome(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = controller.Home;
            SetScreen(controller, canvas, Width, TallHeight);
            controller.GoHome();
            Ticks(controller, HomeWaitTicks, home: true);
            if (home.Sim.Letters.Count < MinHomeLetters) throw new InvalidOperationException("Only " + home.Sim.Letters.Count + " requests after forty seconds.");
            Walk(controller, PrisonScript.ToCorridor(home.Sim), "the corridor");
            Pair(directory, "50-home", "51-home-9x16", controller, canvas, camera, home);

            for (int i = 0; i < MostHomeTicks && home.Sim.State == PrisonState.Walking; i++) controller.HomeAdvance(Vec2.Zero, Tick);
            if (home.Sim.State != PrisonState.Seen) throw new InvalidOperationException("The guard never saw him.");
            Pair(directory, "52-seen", "53-seen-9x16", controller, canvas, camera, home);
            home.Screen.OkButton.onClick.Invoke();

            home.Screen.JobsButton.onClick.Invoke();
            Pair(directory, "54-jobs", "55-jobs-9x16", controller, canvas, camera, home);

            CaptureJob(directory, "56-laundry", "57-laundry-9x16", JobCatalogue.Laundry, SortedForPicture, controller, canvas, camera);
            CaptureJob(directory, "109-mail-room", "110-mail-room-9x16", JobCatalogue.MailRoom, SortedForPicture, controller, canvas, camera);
            CaptureJob(directory, "111-cooking", "112-cooking-9x16", JobCatalogue.Cooking, CookedForPicture, controller, canvas, camera);
            CaptureJob(directory, "113-dishes", "114-dishes-9x16", JobCatalogue.Dishes, WashedForPicture, controller, canvas, camera);
            CaptureJob(directory, "115-cleaning", "116-cleaning-9x16", JobCatalogue.Cleaning, MoppedForPicture, controller, canvas, camera);
            CaptureJob(directory, "119-workshop", "120-workshop-9x16", JobCatalogue.Workshop, StampedForPicture, controller, canvas, camera);
            CaptureJob(directory, "121-library", "122-library-9x16", JobCatalogue.Library, ShelvedForPicture, controller, canvas, camera);
            CaptureJob(directory, "123-garden", "124-garden-9x16", JobCatalogue.Garden, WateredForPicture, controller, canvas, camera);
            home.Jobs.WorkButton(JobCatalogue.Dishes).onClick.Invoke();
            home.Job.Step(home.Task.ClockSeconds);
            Pair(directory, "117-time-ran-out", "118-time-ran-out-9x16", controller, canvas, camera, home);
            home.Job.BackButton.onClick.Invoke();
            home.Jobs.WorkButton(JobCatalogue.Garden).onClick.Invoke();
            home.Job.Step(home.Task.ClockSeconds);
            Pair(directory, "125-plant-dried", "126-plant-dried-9x16", controller, canvas, camera, home);
            home.Job.BackButton.onClick.Invoke();
            home.Jobs.BackButton.onClick.Invoke();

            CaptureHomeSequences(directory, controller, canvas, camera);
            CaptureGift(directory, controller, canvas, camera);
        }

        // So much is done, and the next thing is in his fingers over where it belongs.
        static void HoldTheNext(JobScreen screen, int done)
        {
            // Only once, since a plant would dry while a second picture settles.
            if (screen.Running.Count < done)
            {
                JobHands.PlayTo(screen, done);
                screen.Step(SettleSeconds);
            }
            Vector2[] move = JobHands.Move(screen);
            screen.Grab(move[0]);
            for (int i = 1; i < move.Length; i++) screen.Drag(move[i]);
        }

        // One job opened from the list, in the tall and in the short shape, and given up again; a relayout puts the held thing back, so it is taken up after it.
        static void CaptureJob(string directory, string tall, string shortOne, string job, int done, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = controller.Home;
            home.Jobs.WorkButton(job).onClick.Invoke();
            foreach (int height in new[] { TallHeight, Height })
            {
                SetScreen(controller, canvas, Width, height);
                Save(directory, height == TallHeight ? tall : shortOne, Width, height, canvas, camera, home: home, afterLayout: () => HoldTheNext(home.Job, done));
            }
            home.Job.BackButton.onClick.Invoke();
        }

        static void CaptureHomeSequences(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            string sequence = Path.Combine(directory, SequenceFolder);
            HomeController home = controller.Home;
            SetScreen(controller, canvas, Width, Height);
            controller.GoHome();
            if (!ScriptedWalk.AskFirst(controller, MostFirstSeeds, Tick)) throw new InvalidOperationException("No seed lets the prisoner across the corridor ask first.");
            PrisonScript walk = PrisonScript.ToPrisoner(home.Sim, 1);
            CaptureSequence(sequence, "10-home-letter", controller, canvas, camera, () => walk.Done || home.Laundry.IsOpen,
                () => controller.HomeAdvance(walk.Next(home.Sim), Tick), home);
            if (!home.Laundry.IsOpen) throw new InvalidOperationException("The walk to the prisoner did not open his job.");

            var thumb = new JobThumb(home.Laundry);
            CaptureSequence(sequence, "11-laundry", controller, canvas, camera, () => home.Sort.Done, () => thumb.Step(Tick), home);
            home.Laundry.OkButton.onClick.Invoke();
        }

        // A day the capture moves by hand.
        sealed class CaptureDay : IDaySource
        {
            public int? Today { get; set; }
        }

        // His own save on the third gift: waiting, with no internet, and taken; home is bound back to the game's save afterwards.
        static void CaptureGift(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = controller.Home;
            var days = new CaptureDay { Today = GiftDay };
            var save = new PlayerSave(new MemoryWardrobeStore { Text = GiftSave }, controller.Save.Economy, days);
            SetScreen(controller, canvas, Width, TallHeight);
            home.Bind(save, days, Seed, controller.ListFor(save));
            home.Open();
            for (int i = 0; i < MostHomeTicks && !home.Gift.IsOpen; i++) controller.HomeAdvance(new Vec2(-GiftWalkPush, 0f), Tick);
            if (!home.Gift.IsOpen) throw new InvalidOperationException("The walk to the bed did not open the gift.");
            Pair(directory, "62-gift", "63-gift-9x16", controller, canvas, camera, home);

            days.Today = null;
            home.Gift.Follow();
            Pair(directory, "64-gift-no-internet", "65-gift-no-internet-9x16", controller, canvas, camera, home);

            days.Today = GiftDay;
            home.Gift.Follow();
            home.Gift.TakeButton.onClick.Invoke();
            Pair(directory, "66-gift-taken", "67-gift-taken-9x16", controller, canvas, camera, home);

            home.Gift.Close();
            home.Bind(controller.Save, new UnknownDay(), Seed, controller.ListFor(controller.Save));
            CaptureHelpAndLoan(directory, controller, canvas, camera);
            CaptureLevels(directory, controller, canvas, camera);
        }

        // The bubbles, the three prisoner screens and the thing in a level; on saves of their own, except where a level needs the game's.
        static void CaptureHelpAndLoan(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = BindHome(controller, canvas, FoundRadio, out _);
            Ask(home, TomRoom, LetterKind.Loan);
            Ask(home, SlickRoom, LetterKind.Loan);
            Ask(home, DocRoom, LetterKind.Job);
            Ticks(controller, SettleTicks, home: true);
            Pair(directory, "70-home-asks", "71-home-asks-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, AsksMoney, out _);
            Ask(home, NicoRoom, LetterKind.Help);
            WalkUp(controller, home, NicoRoom, () => home.Help.IsOpen, "his request");
            Pair(directory, "72-help", "73-help-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, AsksMoney, out _);
            Ask(home, SlickRoom, LetterKind.Loan, false);
            home.Loan.Open(SlickRoom, home.Sim.Letters.Offer(SlickRoom));
            Pair(directory, "74-lend", "75-lend-9x16", controller, canvas, camera, home);

            // His bubble outlives the money, so the screen can open on a wallet that is too thin.
            home = BindHome(controller, canvas, AsksMoney, out PlayerSave wallet);
            Ask(home, TomRoom, LetterKind.Loan);
            SpendDownTo(wallet, controller.Save.Economy.loan.Smallest);
            home.Loan.Open(TomRoom, home.Sim.Letters.Offer(TomRoom));
            Pair(directory, "76-lend-short", "77-lend-short-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, LoanToPay, out _);
            controller.HomeAdvance(Vec2.Zero, Tick);
            if (!home.Outcome.IsOpen) throw new InvalidOperationException("The paid loan did not show.");
            Pair(directory, "78-paid", "79-paid-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, LoanToLie, out _);
            controller.HomeAdvance(Vec2.Zero, Tick);
            if (!home.Outcome.IsOpen) throw new InvalidOperationException("The lied loan did not show.");
            Pair(directory, "80-lied", "81-lied-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, FoundRadio, out _);
            WalkUp(controller, home, NicoRoom, () => home.Outcome.IsOpen, "the thanks");
            Pair(directory, "82-thanks", "83-thanks-9x16", controller, canvas, camera, home);

            foreach (ThingDef thing in ThingCatalogue.All) CaptureThing(directory, controller, canvas, camera, thing.Id);

            SetScreen(controller, canvas, Width, TallHeight);
            controller.Escaped.Show(FiveRewards(), Strings.Get(Strings.Key.EscapedThing, ThingCatalogue.Name(ThingCatalogue.All[0].Id), Roster.Name(NicoRoom)));
            Save(directory, "85-escaped-thing", Width, TallHeight, canvas, camera, null, null, controller.Escaped);
            SetScreen(controller, canvas, Width, Height);
            Save(directory, "86-escaped-thing-9x16", Width, Height, canvas, camera, null, null, controller.Escaped);
            controller.Escaped.Hide();

            controller.Home.Bind(controller.Save, new UnknownDay(), Seed, controller.ListFor(controller.Save));
        }

        // Trust on the prison, the ways an angry prisoner's door opens again or throws the player out, and what being seen costs.
        static void CaptureRelations()
        {
            string directory = StartGame(out GameController controller, out Canvas canvas, out Camera camera);
            controller.GoHome();
            HomeController home = BindHome(controller, canvas, MixedTrust, out _);
            Ticks(controller, SettleTicks, home: true);
            Pair(directory, "170-home-trust", "171-home-trust-9x16", controller, canvas, camera, home);
            Ticks(controller, WaveTicks - SettleTicks, home: true);
            Pair(directory, "172-home-wave", "173-home-wave-9x16", controller, canvas, camera, home);

            home = AtAngryNico(controller, canvas, MixedTrust);
            Pair(directory, "174-peace-angry", "175-peace-angry-9x16", controller, canvas, camera, home);
            home.Peace.BackButton.onClick.Invoke();
            home.Peace.Step(ShoveSeconds);
            Pair(directory, "178-throw-shove", "179-throw-shove-9x16", controller, canvas, camera, home);
            home.Peace.Step(FlightSeconds - ShoveSeconds);
            Pair(directory, "192-throw-flight", "193-throw-flight-9x16", controller, canvas, camera, home);
            home.Peace.Step(LandedSeconds - FlightSeconds);
            Pair(directory, "180-throw-landed", "181-throw-landed-9x16", controller, canvas, camera, home);

            // The clothes that cover the skin, with everything worn that could come loose in the air.
            Look worn = home.Look;
            home = AtAngryNico(controller, canvas, AngryNico);
            home.Wear(Dressed(NinjaIds));
            home.Peace.BackButton.onClick.Invoke();
            home.Peace.Step(FlightSeconds);
            Pair(directory, "198-throw-ninja", "199-throw-ninja-9x16", controller, canvas, camera, home);
            home.Wear(worn);

            home = AtAngryNico(controller, canvas, AngryPoor);
            Pair(directory, "176-peace-poor", "177-peace-poor-9x16", controller, canvas, camera, home);

            home = AtAngryNico(controller, canvas, AngryNico);
            home.Peace.GiftButton.onClick.Invoke();
            home.Peace.Step(TakenSeconds);
            Pair(directory, "194-peace-gift", "195-peace-gift-9x16", controller, canvas, camera, home);
            home.Peace.Step(PeaceSeconds - TakenSeconds);
            Pair(directory, "182-peace-made", "183-peace-made-9x16", controller, canvas, camera, home);
            home.Peace.Step(GivePlay.End);
            Ticks(controller, PopTicks, home: true);
            Pair(directory, "196-home-pop-up", "197-home-pop-up-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, MixedTrust, out _);
            Ask(home, DocRoom, LetterKind.Job);
            BeSeen(controller, home);
            Pair(directory, "184-seen-minus-one", "185-seen-minus-one-9x16", controller, canvas, camera, home);
            home.Screen.OkButton.onClick.Invoke();
            Ticks(controller, PopTicks, home: true);
            Pair(directory, "186-home-pop", "187-home-pop-9x16", controller, canvas, camera, home);

            home = AtAngryNico(controller, canvas, AngryNico);
            home.Peace.WorkButton.onClick.Invoke();
            foreach (int height in new[] { TallHeight, Height })
            {
                SetScreen(controller, canvas, Width, height);
                Save(directory, height == TallHeight ? "188-free-job" : "189-free-job-9x16", Width, height, canvas, camera, home: home,
                    afterLayout: () => HoldTheNext(home.Job, MoppedForPicture));
            }

            home = BindHome(controller, canvas, FriendlyNico, out _);
            Ask(home, NicoRoom, LetterKind.Help);
            WalkUp(controller, home, NicoRoom, () => home.Help.IsOpen, "his request");
            Pair(directory, "190-help-happy", "191-help-happy-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, UntoldTrust, out _);
            Ticks(controller, 1, home: true);
            if (!home.Screen.NoteOpen) throw new InvalidOperationException("The note about trust did not open.");
            Pair(directory, "200-trust-note", "201-trust-note-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, CarriesRadio, out _);
            BeSeen(controller, home);
            Pair(directory, "202-seen-carrying", "203-seen-carrying-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, AngryNico, out _);
            home.Screen.JobsButton.onClick.Invoke();
            Pair(directory, "204-jobs-no-trust", "205-jobs-no-trust-9x16", controller, canvas, camera, home);

            CaptureFriends(directory, controller, canvas, camera);
            CaptureBonds(directory, controller, canvas, camera);
            CaptureTogether(directory, controller, canvas, camera);
            CaptureRelationSequences(directory, controller, canvas, camera);
            CaptureBacks(directory);
        }

        // Last, because it switches the game and its canvas off.
        static void CaptureBacks(string directory)
        {
            StartGame(out GameController controller, out Canvas canvas, out Camera camera);
            controller.gameObject.SetActive(false);
            canvas.gameObject.SetActive(false);
            AnimationSheet.BuildBacks(AssetDatabase.LoadAssetAtPath<FigureArtSet>(FigureArtBuilder.SetPath), AssetDatabase.LoadAssetAtPath<PrisonArtSet>(FigureArtBuilder.PrisonSetPath),
                AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath).view, AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderArt.DiscPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderArt.SquarePath), AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.SpriteMaterialPath), camera);
            Save(directory, "284-backs", Width, BacksHeight, canvas, camera);
        }

        // The angry one who tells the guard, the friend who draws him away, and the note that explains each.
        static void CaptureFriends(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = BindHome(controller, canvas, AngrySlick, out _);
            RunUntil(controller, () => Vec2.Distance(home.Sim.Guard.Pose.Position, home.Sim.Map.Front(0)) < AtTheDoor && home.Screen.SpeechRoom == SlickRoom, "Slick telling the guard at the player's door");
            Pair(directory, "206-snitch", "207-snitch-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, UntoldSnitch, out _);
            RunUntil(controller, () => home.Screen.NoteOpen, "the note about the snitch");
            Pair(directory, "208-snitch-note", "209-snitch-note-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, FriendlyEd, out _);
            Ticks(controller, SettleTicks, home: true);
            if (!home.Screen.CoverShown) throw new InvalidOperationException("The button for Ed's help did not show.");
            Pair(directory, "210-cover-button", "211-cover-button-9x16", controller, canvas, camera, home);
            home.Screen.CoverButton.onClick.Invoke();
            Ticks(controller, BangTicks, home: true);
            if (home.Sim.CoverRoom != EdRoom || !home.View.NoiseShown) throw new InvalidOperationException("Ed makes no noise.");
            Pair(directory, "212-cover-noise", "213-cover-noise-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, UntoldCover, out _);
            Ticks(controller, 1, home: true);
            if (!home.Screen.NoteOpen) throw new InvalidOperationException("The note about a friend's help did not open.");
            Pair(directory, "214-cover-note", "215-cover-note-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, UntoldHearts, out _);
            Ticks(controller, 1, home: true);
            if (!home.Screen.NoteOpen) throw new InvalidOperationException("The note about Doc's heart did not open.");
            Pair(directory, "216-hearts-note", "217-hearts-note-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, UntoldCheaper, out _);
            Ticks(controller, 1, home: true);
            if (!home.Screen.NoteOpen) throw new InvalidOperationException("The note about Slick's prices did not open.");
            Pair(directory, "218-cheaper-note", "219-cheaper-note-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, BestFriends, out _);
            Ticks(controller, SettleTicks, home: true);
            if (!home.Screen.SkillShown(DocRoom) || !home.Screen.SkillShown(SlickRoom)) throw new InvalidOperationException("The gift signs did not show.");
            Pair(directory, "220-home-gifts", "221-home-gifts-9x16", controller, canvas, camera, home);

            var kitModel = new KitModel(new PlayerSave(new MemoryWardrobeStore { Text = KitCheaper }, controller.Save.Economy));
            KitScreen kit = controller.KitScreen;
            kit.Bind(kitModel);
            kit.Open();
            SetScreen(controller, canvas, Width, TallHeight);
            Save(directory, "222-kit-cheaper", Width, TallHeight, canvas, camera, null, kit);
            SetScreen(controller, canvas, Width, Height);
            Save(directory, "223-kit-cheaper-9x16", Width, Height, canvas, camera, null, kit);
            kit.Close();
            kit.Bind(controller.KitModel);

            home = BindHome(controller, canvas, LevelsCheaper, out _);
            home.OpenLevels();
            if (!home.Levels.IsOpen) throw new InvalidOperationException("The level list did not open for the cheaper prices.");
            Pair(directory, "224-levels-cheaper", "225-levels-cheaper-9x16", controller, canvas, camera, home);

            // A long balance beside the longer row of hearts; this game's own save is only the capture's.
            controller.Save.Earn("capture", controller.Save.Economy.maxMoney);
            controller.Choose(FourthLevel);
            foreach (int height in new[] { TallHeight, Height })
            {
                SetScreen(controller, canvas, Width, height);
                controller.StartAttempt(Seed, new StealthConfig().lives.count + 1);
                Ticks(controller, SettleTicks);
                Save(directory, height == TallHeight ? "226-level-four-hearts" : "227-level-four-hearts-9x16", Width, height, canvas, camera);
            }
            controller.Choose(0);
            // The level's camera is still on; the home must be fitted again before the sequences.
            controller.GoHome();
        }

        // Who minds and who hears of it, the friend's bigger honesty, and the talk with him.
        static void CaptureBonds(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = AfterAJob(controller, canvas, UntoldRivals, NicoRoom);
            Ticks(controller, PopTicks, home: true);
            if (!home.Screen.PopShown(NicoRoom) || !home.Screen.PopShown(SlickRoom)) throw new InvalidOperationException("Nico and Slick show no change.");
            Pair(directory, "230-rivals-pop", "231-rivals-pop-9x16", controller, canvas, camera, home);
            RunUntil(controller, () => home.Screen.NoteOpen, "the note about enemies");
            Pair(directory, "232-rivals-note", "233-rivals-note-9x16", controller, canvas, camera, home);

            home = AfterAJob(controller, canvas, UntoldGossip, TomRoom);
            RunUntil(controller, () => home.Screen.NoteOpen, "the note about friends who talk");
            Pair(directory, "234-gossip-note", "235-gossip-note-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, AllTold + ",nico:4", out _);
            Ask(home, NicoRoom, LetterKind.Loan);
            WalkUp(controller, home, NicoRoom, () => home.Loan.IsOpen, "his loan");
            if (!home.Loan.HonestShown) throw new InvalidOperationException("Nico does not say that he lies less.");
            Pair(directory, "236-loan-honest", "237-loan-honest-9x16", controller, canvas, camera, home);

            home = BesideNico(controller, canvas, AllTold + ",nico:4");
            if (home.Screen.CoverShown) throw new InvalidOperationException("Somebody offers help beside the talk.");
            Pair(directory, "238-talk-button", "239-talk-button-9x16", controller, canvas, camera, home);

            home = BesideNico(controller, canvas, AllTold + ",nico:4,ed:4");
            RunUntil(controller, () => home.Screen.CoverShown && home.Screen.TalkShown, "both buttons");
            Pair(directory, "240-talk-and-cover", "241-talk-and-cover-9x16", controller, canvas, camera, home);

            PlayerSave save = TalkToNico(controller, canvas);
            Pair(directory, "242-talk-open", "243-talk-open-9x16", controller, canvas, camera, home);
            home.Friend.FavorButton.onClick.Invoke();
            if (!save.Ties.Owes(NicoRoom)) throw new InvalidOperationException("Nico gave nothing.");
            Pair(directory, "244-favor-given", "245-favor-given-9x16", controller, canvas, camera, home);

            save = TalkToNico(controller, canvas);
            home.Friend.StoryButton.onClick.Invoke();
            if (save.Ties.Ways == 0) throw new InvalidOperationException("Nico told no story.");
            Pair(directory, "246-story", "247-story-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, AllTold + ",nico:4|ties=owe_nico:1", out _);
            Ticks(controller, SettleTicks, home: true);
            Pair(directory, "248-owed-hint", "249-owed-hint-9x16", controller, canvas, camera, home);

            CaptureProtection(directory, controller, canvas, camera);

            home = BindHome(controller, canvas, UntoldStealing, out _);
            RunUntil(controller, () => home.Screen.NoteOpen, "the note about stealing");
            Pair(directory, "258-skill-note", "259-skill-note-9x16", controller, canvas, camera, home);

            ShowAWay(controller);
            foreach (int height in new[] { TallHeight, Height })
            {
                SetScreen(controller, canvas, Width, height);
                controller.StartAttempt(Seed);
                Ticks(controller, SettleTicks);
                Save(directory, height == TallHeight ? "260-safe-way" : "261-safe-way-9x16", Width, height, canvas, camera);
            }
            // The level's camera is still on; the home must be fitted again.
            controller.GoHome();
        }

        // How the prison offers it: his talk with all three buttons, the rules under the longest name, and the note.
        static void CaptureOffer(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = BesideNico(controller, canvas, FriendlyNico);
            home.Screen.TalkButton.onClick.Invoke();
            FriendScreen talk = home.Friend;
            if (!talk.TogetherButton.gameObject.activeSelf || !talk.FavorButton.gameObject.activeSelf || !talk.StoryButton.gameObject.activeSelf)
                throw new InvalidOperationException("Nico does not offer all three.");
            Pair(directory, "262-together-talk", "263-together-talk-9x16", controller, canvas, camera, home);

            // His cell is no short walk, so his screen is opened by hand.
            home = BindHome(controller, canvas, FriendlyEdFully, out _);
            home.Friend.OpenTalk(EdRoom);
            home.Friend.Step(TalkSeconds);
            home.Friend.TogetherButton.onClick.Invoke();
            if (home.Friend.RulesText.Length == 0) throw new InvalidOperationException("Ed explains nothing.");
            Pair(directory, "264-together-rules", "265-together-rules-9x16", controller, canvas, camera, home);

            home = BindHome(controller, canvas, UntoldEscape, out _);
            RunUntil(controller, () => home.Screen.NoteOpen, "the note about escaping together");
            Pair(directory, "266-together-note", "267-together-note-9x16", controller, canvas, camera, home);
        }

        // The level for two: the start, the button's two faces, the open door and both ends. The game's own save is only a memory here.
        static void CaptureTogether(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            CaptureOffer(directory, controller, canvas, camera);
            ComeAlong(controller, EdRoom);
            LevelPair(directory, "268-together-start", "269-together-start-9x16", controller, canvas, camera, () => Ticks(controller, SettleTicks));

            foreach (KitItem item in new[] { KitItem.Bottle, KitItem.Jammer })
            {
                controller.Save.Buy(item);
                controller.Save.Take(item);
            }
            LevelPair(directory, "270-together-items", "271-together-items-9x16", controller, canvas, camera, () => Ticks(controller, SettleTicks));
            foreach (KitItem item in new[] { KitItem.Bottle, KitItem.Jammer }) controller.Save.Leave(item);

            LevelPair(directory, "272-together-waits", "273-together-waits-9x16", controller, canvas, camera, () =>
            {
                Quiet(controller);
                WalkOn(controller, new Cell(10, 3));
                controller.CallFriend();
                WalkOn(controller, new Cell(6, 3));
                if (!controller.Sim.Friend.Hidden) throw new InvalidOperationException("Ed does not wait in the shadow.");
            });
            LevelPair(directory, "274-together-missing", "275-together-missing-9x16", controller, canvas, camera, () =>
            {
                Quiet(controller);
                controller.CallFriend();
                WalkOn(controller, controller.Level.Map.Exits[0]);
                Ticks(controller, 1);
                if (!controller.Sim.FriendMissing) throw new InvalidOperationException("Ed is not missed.");
            });
            LevelPair(directory, "276-together-caught", "277-together-caught-9x16", controller, canvas, camera, () =>
            {
                controller.StartAttempt(Seed, 1);
                Quiet(controller, except: 0);
                WalkOn(controller, new Cell(10, 3));
                controller.CallFriend();
                WalkOn(controller, new Cell(1, 1));
                controller.Sim.Officers[0].RaiseAlert(controller.Sim.Friend.Position);
                for (int i = 0; i < MostTogetherTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
                if (controller.Sim.Outcome != Outcome.Caught || !controller.Sim.FriendHit) throw new InvalidOperationException("Ed was not caught.");
            });

            controller.Save.Befriend(SamRoom, TrustRecord.Most);
            LevelPair(directory, "278-together-door-open", "279-together-door-open-9x16", controller, canvas, camera, () =>
            {
                Quiet(controller);
                WalkOn(controller, new Cell(3, 11));
            });
            LevelPair(directory, "280-together-escaped", "281-together-escaped-9x16", controller, canvas, camera, () =>
            {
                Quiet(controller);
                WalkOn(controller, controller.Level.Map.Exits[0]);
                for (int i = 0; i < MaxPanelTicks && !controller.Escaped.IsOpen; i++) controller.Advance(Vec2.Zero, Tick);
                if (!controller.Escaped.FriendShown) throw new InvalidOperationException("Nobody stands beside him.");
                var rows = new List<RewardLine>(FiveRewards().Lines);
                rows.Add(new RewardLine(RewardKind.Together, controller.Save.Economy.relations.together.pay));
                controller.Escaped.Show(new LevelReward(rows));
            });

            // The one who looks most like the player.
            ComeAlong(controller, NicoRoom);
            LevelPair(directory, "282-together-nico", "283-together-nico-9x16", controller, canvas, camera, () =>
            {
                Quiet(controller);
                WalkOn(controller, new Cell(6, 1));
            });

            CaptureFromBehind(directory, "285-together-sam-back", SamRoom, Width, TallHeight, controller, canvas, camera);
            CaptureFromBehind(directory, "286-together-doc-back", DocRoom, Width, TallHeight, controller, canvas, camera);
            // As wide as a tablet, where the board leaves no room for the button.
            CaptureFromBehind(directory, "287-together-wide", DocRoom, WideWidth, WideHeight, controller, canvas, camera);
            controller.GoHome();
        }

        // Up a long straight part of the board, so both show their backs.
        static void CaptureFromBehind(string directory, string name, int room, int width, int height, GameController controller, Canvas canvas, Camera camera)
        {
            ComeAlong(controller, room);
            SetScreen(controller, canvas, width, height);
            controller.StartAttempt(Seed);
            Quiet(controller);
            WalkOn(controller, new Cell(6, 9));
            Sprite head = Object.FindAnyObjectByType<ActorLayer>().transform.Find("Friend/Figure/Head").GetComponent<SpriteRenderer>().sprite;
            if (!head.name.EndsWith("_back", StringComparison.Ordinal)) throw new InvalidOperationException(Roster.Name(room) + " shows " + head.name + ".");
            Save(directory, name, width, height, canvas, camera);
        }

        static void ComeAlong(GameController controller, int room)
        {
            controller.Save.ForgetRelations();
            controller.Save.Befriend(room, TrustRecord.Most);
            controller.PlayTogether(room);
            if (controller.Friend != room) throw new InvalidOperationException(Roster.Name(room) + " did not come along.");
        }

        // Each shape gets its own try, since the buttons are laid out for the screen it starts on.
        static void LevelPair(string directory, string tall, string shortOne, GameController controller, Canvas canvas, Camera camera, Action play)
        {
            foreach (int height in new[] { TallHeight, Height })
            {
                SetScreen(controller, canvas, Width, height);
                controller.StartAttempt(Seed);
                play();
                Save(directory, height == TallHeight ? tall : shortOne, Width, height, canvas, camera, escaped: controller.Escaped);
            }
        }

        // Nobody watches while the two are put where the picture needs them.
        static void Quiet(GameController controller, int except = -1)
        {
            for (int i = 0; i < controller.Sim.Officers.Count; i++)
                if (i != except) controller.Sim.Officers[i].Freeze(QuietSeconds, Vec2.Zero);
            controller.Sim.Jam(new JammerDef { seconds = QuietSeconds });
        }

        static void WalkOn(GameController controller, Cell cell)
        {
            if (!ScriptedWalk.WalkTo(controller, cell, MostTogetherTicks, Tick)) throw new InvalidOperationException("The two never came to " + cell + ".");
        }

        // Sam's bubble, his three answers and what paying brings; his cell is no short walk, so his screen is opened by hand.
        static void CaptureProtection(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = BindHome(controller, canvas, AngryNico, out PlayerSave save);
            Ask(home, SamRoom, LetterKind.Protection);
            Ticks(controller, SettleTicks, home: true);
            Pair(directory, "250-protection-bubble", "251-protection-bubble-9x16", controller, canvas, camera, home);
            home.Friend.OpenProtection(SamRoom);
            Pair(directory, "252-protection-ask", "253-protection-ask-9x16", controller, canvas, camera, home);
            if (!save.PayProtection()) throw new InvalidOperationException("Sam was not paid.");
            home.Friend.ShowProtected();
            Pair(directory, "254-protection-yes", "255-protection-yes-9x16", controller, canvas, camera, home);
            home.Friend.Hide();
            home.Sim.Letters.Remove(SamRoom);
            home.ShowChange();
            // The game does this whenever its own save changes; this save is only the capture's.
            home.ShowMoney(save.Money);
            Ticks(controller, SettleTicks, home: true);
            if (!home.Screen.ShieldShown) throw new InvalidOperationException("The shield did not show.");
            Pair(directory, "256-shield", "257-shield-9x16", controller, canvas, camera, home);
        }

        // Ed's story on the game's own save, which in a capture is only a memory.
        static void ShowAWay(GameController controller)
        {
            controller.Save.Befriend(EdRoom, controller.Save.Economy.relations.storyTrust);
            controller.Save.HearStory(EdRoom);
            if (controller.Save.Ties.Ways == 0) throw new InvalidOperationException("Ed showed no way.");
            controller.Choose(0);
        }

        static HomeController AfterAJob(GameController controller, Canvas canvas, string saved, int room)
        {
            HomeController home = BindHome(controller, canvas, saved, out PlayerSave save);
            save.FinishJob(JobCatalogue.Laundry, room);
            home.ShowChange();
            return home;
        }

        static HomeController BesideNico(GameController controller, Canvas canvas, string saved)
        {
            HomeController home = BindHome(controller, canvas, saved, out _);
            WalkUp(controller, home, NicoRoom, () => home.Screen.TalkShown, "the button to talk");
            return home;
        }

        // Past the moment in which presses do nothing.
        static PlayerSave TalkToNico(GameController controller, Canvas canvas)
        {
            HomeController home = BindHome(controller, canvas, AllTold + ",nico:4", out PlayerSave save);
            WalkUp(controller, home, NicoRoom, () => home.Screen.TalkShown, "the button to talk");
            home.Screen.TalkButton.onClick.Invoke();
            if (!home.Friend.IsOpen) throw new InvalidOperationException("The talk with Nico did not open.");
            home.Friend.Step(TalkSeconds);
            return save;
        }

        static void RunUntil(GameController controller, Func<bool> reached, string what)
        {
            for (int i = 0; i < MostHomeTicks && !reached(); i++) controller.HomeAdvance(Vec2.Zero, Tick);
            if (!reached()) throw new InvalidOperationException("The prison never came to " + what + ".");
        }

        // Walks into the corridor and waits for the guard.
        static void BeSeen(GameController controller, HomeController home)
        {
            Walk(controller, PrisonScript.ToCorridor(home.Sim), "the corridor");
            for (int i = 0; i < MostHomeTicks && home.Sim.State == PrisonState.Walking; i++) controller.HomeAdvance(Vec2.Zero, Tick);
            if (home.Sim.State != PrisonState.Seen) throw new InvalidOperationException("The guard never saw him.");
        }

        static HomeController AtAngryNico(GameController controller, Canvas canvas, string saved)
        {
            HomeController home = BindHome(controller, canvas, saved, out _);
            WalkUp(controller, home, NicoRoom, () => home.Peace.IsOpen, "his angry face");
            return home;
        }

        // The throw, the gift and a few seconds of the prison, each from a pause before it to the home after it.
        static void CaptureRelationSequences(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            string sequence = Path.Combine(directory, SequenceFolder);
            Directory.CreateDirectory(sequence);
            CapturePeaceSequence(sequence, "22-throw", controller, canvas, camera, peace => peace.BackButton);
            CapturePeaceSequence(sequence, "23-peace", controller, canvas, camera, peace => peace.GiftButton);

            CaptureGuardCall(sequence, "25-snitch", controller, canvas, camera, AngrySlick, 0, null);
            CaptureGuardCall(sequence, "26-cover", controller, canvas, camera, FriendlyEd, EdRoom, at => at.Screen.CoverButton);

            CaptureTalk(sequence, controller, canvas, camera);
            CaptureWay(sequence, controller, canvas, camera);

            HomeController home = BindHome(controller, canvas, MixedTrust, out _);
            int ticks = 0;
            CaptureSequence(sequence, "24-home-moods", controller, canvas, camera, () => ticks >= MoodSequenceTicks, () =>
            {
                ticks++;
                controller.HomeAdvance(Vec2.Zero, Tick);
            }, home);

            // Last, because it starts the game anew.
            CaptureEscape(sequence, controller);
        }

        // The walk to Nico, the talk, his story and the way back out of it.
        static void CaptureTalk(string sequence, GameController controller, Canvas canvas, Camera camera)
        {
            HomeController home = BindHome(controller, canvas, AllTold + ",nico:4", out _);
            SetScreen(controller, canvas, Width, Height);
            controller.LayHome();
            PrisonScript walk = PrisonScript.ToPrisoner(home.Sim, NicoRoom);
            int beside = 0;
            CaptureSequence(sequence, "27-talk", controller, canvas, camera, () => beside > PauseTicks && !home.Friend.IsOpen, () =>
            {
                if (home.Screen.TalkShown || home.Friend.IsOpen) beside++;
                if (beside == PauseTicks) home.Screen.TalkButton.onClick.Invoke();
                if (beside == PauseTicks + TalkTicks) home.Friend.StoryButton.onClick.Invoke();
                if (beside == PauseTicks + TalkTicks + StoryTicks) home.Friend.BackButton.onClick.Invoke();
                if (home.Friend.IsOpen) home.Friend.Step(Tick);
                controller.HomeAdvance(walk.Next(home.Sim), Tick);
            }, home);
        }

        // The first seconds of the way, walked at the pace it was made for.
        static void CaptureWay(string sequence, GameController controller, Canvas canvas, Camera camera)
        {
            ShowAWay(controller);
            SetScreen(controller, canvas, Width, Height);
            controller.StartAttempt(Seed);
            IReadOnlyList<Cell> route = controller.Level.Solution.Route;
            MoveConfig move = new StealthConfig().move;
            float push = (move.walkFrom + move.runFrom) / 2f;
            int ticks = 0;
            CaptureSequence(sequence, "28-safe-way", controller, canvas, camera, () => ticks >= WaySequenceTicks || controller.Sim.Outcome != Outcome.Playing, () =>
            {
                float at = ++ticks * Tick * move.walkSpeed;
                int from = Math.Min((int)at, route.Count - 1);
                Vec2 goal = Vec2.Lerp(route[from].Center, route[Math.Min(from + 1, route.Count - 1)].Center, at - (int)at);
                Vec2 way = goal - controller.Sim.PlayerPosition;
                controller.Advance(way.Length < WayArrived ? Vec2.Zero : way * (push / way.Length), Tick);
            });
            if (controller.Sim.Outcome != Outcome.Playing && controller.Sim.Outcome != Outcome.Won) throw new InvalidOperationException("The way out did not hold.");
            controller.GoHome();
        }

        // Both on the promised way of the first short level, with one stop in a shadow when that still gets them out unnoticed.
        static void CaptureEscape(string sequence, GameController controller)
        {
            ComeAlong(controller, NicoRoom);
            ulong seed = 1;
            controller.StartAttempt(seed);
            while (controller.UsedFallbackSeed || controller.Level.Solution.Seconds > ShortWaySeconds)
            {
                if (++seed > MostFirstSeeds) throw new InvalidOperationException("No level for two is that short.");
                controller.StartAttempt(seed);
            }
            int stop = FindStop(controller, seed);
            Debug.Log("[Hidden] the escape for two: seed " + seed + ", " + controller.Level.Solution.Seconds + " s, " + (stop < 0 ? "no stop" : "a stop at tick " + stop));

            // The tries above took the level's rewards, so the pictures are of a new game.
            StartGame(out GameController game, out Canvas canvas, out Camera camera);
            ComeAlong(game, NicoRoom);
            game.StartAttempt(seed);
            int ticks = 0;
            // The button shows from the first tick on.
            StepTogether(game, ticks++, stop);
            CaptureSequence(sequence, "29-together", game, canvas, camera, () => game.Escaped.IsOpen, () => StepTogether(game, ticks++, stop));
            if (game.Sim.Outcome != Outcome.Won) throw new InvalidOperationException("The way out for two did not hold.");
        }

        // The first moment in a shadow at which he can be told to wait and be called again without harm, or -1.
        static int FindStop(GameController controller, ulong seed)
        {
            var shaded = new List<int>();
            controller.StartAttempt(seed);
            for (int tick = 0; tick < MaxSequenceTicks && controller.Sim.Outcome == Outcome.Playing; tick++)
            {
                if (tick % StopEvery == 0 && controller.Level.Map.IsShadow(Cell.Of(controller.Sim.Friend.Position))) shaded.Add(tick);
                StepTogether(controller, tick, -1);
            }
            foreach (int stop in shaded)
            {
                controller.StartAttempt(seed);
                bool noticed = false;
                for (int tick = 0; tick < MaxSequenceTicks && controller.Sim.Outcome == Outcome.Playing; tick++)
                {
                    StepTogether(controller, tick, stop);
                    noticed |= controller.Sim.Noticed;
                }
                if (controller.Sim.Outcome == Outcome.Won && !noticed) return stop;
            }
            return -1;
        }

        static void StepTogether(GameController controller, int tick, int stop)
        {
            if (stop >= 0 && (tick == stop || tick == stop + StopTicks)) controller.CallFriend();
            controller.Advance(ScriptedWalk.Toward(controller.Sim, controller.Level.Solution.Route, new StealthConfig().move, Tick), Tick);
        }

        // From a pause until the guard has stood a second at the door of the room he was called to; a button, if any, is pressed at the pause.
        static void CaptureGuardCall(string sequence, string prefix, GameController controller, Canvas canvas, Camera camera, string saved, int door, Func<HomeController, Button> pressed)
        {
            HomeController home = BindHome(controller, canvas, saved, out _);
            SetScreen(controller, canvas, Width, Height);
            controller.LayHome();
            int ticks = 0;
            int standing = 0;
            CaptureSequence(sequence, prefix, controller, canvas, camera, () => standing >= StandTicks, () =>
            {
                if (pressed != null && ++ticks == PauseTicks) pressed(home).onClick.Invoke();
                controller.HomeAdvance(Vec2.Zero, Tick);
                standing = Vec2.Distance(home.Sim.Guard.Pose.Position, home.Sim.Map.Front(door)) < AtTheDoor ? standing + 1 : 0;
            }, home);
        }

        static void CapturePeaceSequence(string sequence, string prefix, GameController controller, Canvas canvas, Camera camera, Func<PeaceScreen, Button> pressed)
        {
            HomeController home = AtAngryNico(controller, canvas, AngryNico);
            SetScreen(controller, canvas, Width, Height);
            controller.LayHome();
            int ticks = 0;
            CaptureSequence(sequence, prefix, controller, canvas, camera, () => !home.Peace.IsOpen, () =>
            {
                if (++ticks == PauseTicks) pressed(home.Peace).onClick.Invoke();
                if (home.Peace.IsOpen) home.Peace.Step(Tick);
                controller.HomeAdvance(Vec2.Zero, Tick);
            }, home);
        }

        // The list as a new player, with a thing hidden, lacking an item, too poor for it and with everything; then every level at its start with its hint.
        static void CaptureLevels(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            CaptureList(directory, "87-levels-new", controller, canvas, camera, "1|money=cash:0|gift=day:1,next:2");
            CaptureList(directory, "89-levels-thing", controller, canvas, camera,
                "1|money=cash:95,bottle:2|levels=level01.unseen.hearts.fast,level02.hearts,level03|gift=day:1,next:2|help=who:nico,what:radio,where:level03,pay:40,found:0");
            CaptureList(directory, "91-levels-poor", controller, canvas, camera, "1|money=cash:20|levels=level01,level02,level03|gift=day:1,next:2");
            CaptureList(directory, "93-levels-ready", controller, canvas, camera, "1|money=cash:95,bottle:1,jammer:1|levels=level01,level02,level03|gift=day:1,next:2");
            controller.Home.Bind(controller.Save, new UnknownDay(), Seed, controller.ListFor(controller.Save));

            NeedDef[] needs = LevelBuilder.All()[LastLevel].needs;
            controller.Save.Earn("capture", controller.Save.MissingPrice(needs));
            controller.Save.BuyMissing(needs);
            for (int i = 0; i <= LastLevel; i++)
            {
                foreach (int height in new[] { TallHeight, Height })
                {
                    SetScreen(controller, canvas, Width, height);
                    controller.Choose(i);
                    controller.StartAttempt(Seed);
                    Ticks(controller, SettleTicks);
                    Save(directory, 95 + 2 * i + (height == Height ? 1 : 0) + "-level-" + (i + 1) + (height == Height ? "-9x16" : ""), Width, height, canvas, camera);
                }
            }
            controller.Choose(0);
        }

        static void CaptureList(string directory, string name, GameController controller, Canvas canvas, Camera camera, string saved)
        {
            HomeController home = BindHome(controller, canvas, saved, out _);
            home.OpenLevels();
            if (!home.Levels.IsOpen) throw new InvalidOperationException("The level list did not open for " + name + ".");
            int number = int.Parse(name.Substring(0, 2), System.Globalization.CultureInfo.InvariantCulture);
            Pair(directory, name, number + 1 + name.Substring(2) + "-9x16", controller, canvas, camera, home);
        }

        // Home on a save of its own; the game's save is left as it was.
        static HomeController BindHome(GameController controller, Canvas canvas, string saved, out PlayerSave save)
        {
            var days = new CaptureDay { Today = GiftTakenDay };
            save = new PlayerSave(new MemoryWardrobeStore { Text = saved }, controller.Save.Economy, days);
            SetScreen(controller, canvas, Width, TallHeight);
            HomeController home = controller.Home;
            home.Bind(save, days, Seed, controller.ListFor(save));
            home.Open();
            return home;
        }

        static void Ask(HomeController home, int room, LetterKind kind, bool pays = true)
        {
            if (!home.Sim.Letters.Ask(room, kind, pays)) throw new InvalidOperationException("Room " + room + " cannot ask for " + kind + ".");
        }

        // Asks again until the prisoner wants that very thing.
        static Offer AskForThing(HomeController home, int room, string thing)
        {
            for (int i = 0; i < MostAskTries; i++)
            {
                Ask(home, room, LetterKind.Help);
                Offer offer = home.Sim.Letters.Offer(room);
                if (offer.Thing == thing) return offer;
            }
            throw new InvalidOperationException("Nobody asked for the " + thing + ".");
        }

        static void WalkUp(GameController controller, HomeController home, int room, Func<bool> opened, string what)
        {
            PrisonScript walk = PrisonScript.ToPrisoner(home.Sim, room);
            for (int i = 0; i < MostHomeTicks && !opened(); i++) controller.HomeAdvance(walk.Next(home.Sim), Tick);
            if (!opened()) throw new InvalidOperationException("The walk to the prisoner did not open " + what + ".");
        }

        // Buys what the kit sells until the wallet is below the amount.
        static void SpendDownTo(PlayerSave save, int below)
        {
            foreach (KitItemDef def in KitCatalogue.All)
                while (save.Money >= below && save.Buy(def.Item)) { }
            if (save.Money >= below) throw new InvalidOperationException("The wallet could not be emptied below " + below + ".");
        }

        // The level that hides his thing, with the player two cells from it and the hint on screen; on the game's own save.
        static void CaptureThing(string directory, GameController controller, Canvas canvas, Camera camera, string id)
        {
            controller.Home.Bind(controller.Save, new UnknownDay(), Seed, controller.ListFor(controller.Save));
            controller.Home.Open();
            Offer offer = AskForThing(controller.Home, NicoRoom, id);
            if (!controller.Save.TakeRequest(NicoRoom, offer)) throw new InvalidOperationException("The request was not taken.");
            SetScreen(controller, canvas, Width, Height);
            controller.StartAttempt(Seed);
            if (!controller.Level.Thing.HasValue) throw new InvalidOperationException("The level has no place for the " + id + ".");
            Cell thing = controller.Level.Thing.Value;
            var path = new List<Cell>();
            if (!GridPath.Find(controller.Level.Map, controller.Level.Map.Start, thing, path, new GridPath.Scratch(controller.Level.Map)))
                throw new InvalidOperationException("The " + id + " cannot be reached.");
            Cell near = path[Math.Max(0, path.Count - 1 - ThingStandOff)];
            if (!ScriptedWalk.WalkTo(controller, near, MaxCatchUpTicks, Tick)) throw new InvalidOperationException("The walk to the " + id + " did not arrive.");
            controller.KitHud.Teach(Strings.Get(Strings.Key.HintThing, Roster.Name(NicoRoom), ThingCatalogue.Name(id)));
            Ticks(controller, SettleTicks);
            Save(directory, "84-thing-" + id, Width, Height, canvas, camera);

            // Ends the request, so the next thing can be asked for.
            controller.Save.Win(HomeLevelId, 0, new string[0], true);
            controller.Save.GiveThing();
        }

        // Runs the script until it is done, as the capture's own thumb.
        static void Walk(GameController controller, PrisonScript script, string where)
        {
            PrisonSim sim = controller.Home.Sim;
            for (int i = 0; i < MostHomeTicks && !script.Done; i++) controller.HomeAdvance(script.Next(sim), Tick);
            if (!script.Done || sim.State != PrisonState.Walking) throw new InvalidOperationException("The walk to " + where + " did not end on its feet.");
            Ticks(controller, SettleTicks, home: true);
        }

        // The same screen in the tall and in the short shape, the second picture named for it.
        static void Pair(string directory, string tall, string shortOne, GameController controller, Canvas canvas, Camera camera, HomeController home)
        {
            SetScreen(controller, canvas, Width, TallHeight);
            controller.LayHome();
            Save(directory, tall, Width, TallHeight, canvas, camera, home: home);
            SetScreen(controller, canvas, Width, Height);
            controller.LayHome();
            Save(directory, shortOne, Width, Height, canvas, camera, home: home);
        }

        static Look Dressed(params string[] ids)
        {
            Look look = Look.Default;
            foreach (string id in ids)
            {
                if (!Catalogue.TryGet(id, out ItemDef item)) throw new InvalidOperationException("The catalogue has no " + id + ".");
                look = look.With(item);
            }
            return look;
        }

        // The shop opened on a fresh model that saves nowhere, then the picks of the concept.
        static ShopModel OpenShop(GameController controller, string saved, IPurchaseService purchases = null, ShopTab tab = null, IAdService ads = null, IDaySource days = null)
        {
            var model = new ShopModel(new PlayerSave(new MemoryWardrobeStore { Text = saved }, controller.Save.Economy, days), purchases ?? new EditorPurchaseService(), null, ads);
            controller.Shop.Bind(model);
            controller.Shop.Open(tab);
            return model;
        }

        static void CaptureShop(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            ShopScreen shop = controller.Shop;

            ShopModel model = OpenShop(controller, null);
            model.Tap("skin_tone_4");
            Save(directory, "20-shop-skin", Width, TallHeight, canvas, camera, shop);

            model = OpenShop(controller, null);
            model.SelectTab(ItemSlot.Outfit);
            model.Tap("outfit_ninja");
            Save(directory, "21-shop-clothes", Width, TallHeight, canvas, camera, shop);

            model = OpenShop(controller, null);
            model.Tap("skin_tone_5");
            model.Tap("outfit_guard");
            model.Tap("cap_red");
            Save(directory, "22-shop-caps", Width, TallHeight, canvas, camera, shop);

            model = OpenShop(controller, null);
            model.Tap("skin_tone_2");
            model.Tap("extra_gold_chain");
            Save(directory, "23-shop-extras", Width, TallHeight, canvas, camera, shop);

            // The chain is bought through the fake store, so the message and the button are the real ones.
            model = OpenShop(controller, BoughtSave);
            model.SelectTab(ItemSlot.Extra);
            model.Tap("extra_gold_chain");
            model.Press();
            Save(directory, "24-shop-bought", Width, TallHeight, canvas, camera, shop);
            Save(directory, "25-shop-9x16", Width, Height, canvas, camera, shop);

            // The money tab with the medium pack chosen, then bought through the fake store, then in a build without a store.
            model = OpenShop(controller, MoneySave, null, ShopTab.Money);
            model.TapPack("money_medium");
            Save(directory, "103-shop-money", Width, TallHeight, canvas, camera, shop);
            Save(directory, "104-shop-money-9x16", Width, Height, canvas, camera, shop);
            model.Press();
            Save(directory, "105-shop-money-bought", Width, TallHeight, canvas, camera, shop);
            Save(directory, "106-shop-money-bought-9x16", Width, Height, canvas, camera, shop);
            OpenShop(controller, MoneySave, new NullPurchaseService(), ShopTab.Money);
            Save(directory, "107-shop-money-no-store", Width, TallHeight, canvas, camera, shop);
            Save(directory, "108-shop-money-no-store-9x16", Width, Height, canvas, camera, shop);

            shop.Close();
        }

        // The Ghorma tried on in the shop at four moments of the trick, in the level under other clothes, and the whole trick in the shop and in his cell as sequences.
        static void CaptureGhorma(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            string sequence = Path.Combine(directory, SequenceFolder);
            Directory.CreateDirectory(sequence);
            ShopScreen shop = controller.Shop;
            ShopModel model = OpenShop(controller, null, null, null, new EditorAdService(), new CaptureDay { Today = AdDay });
            model.SelectTab(ItemSlot.Extra);
            model.Tap(Catalogue.Ghorma);
            float at = 0f;
            for (int i = 0; i < GhormaMoments.Length; i++)
            {
                shop.Tick(GhormaMoments[i] - at);
                at = GhormaMoments[i];
                Save(directory, "160-ghorma-shop-" + (i + 1), Width, TallHeight, canvas, camera, shop);
            }
            Save(directory, "161-ghorma-shop-9x16", Width, Height, canvas, camera, shop);

            model = OpenShop(controller, null, null, null, new EditorAdService(), new CaptureDay { Today = AdDay });
            model.SelectTab(ItemSlot.Extra);
            model.Tap(Catalogue.Ghorma);
            for (int tick = 0; tick < GhormaTicks; tick++)
            {
                if (tick % GhormaEvery == 0) Save(sequence, "20-ghorma-shop-" + (tick / GhormaEvery).ToString("D3"), Width / 2, TallHeight / 2, canvas, camera, shop);
                shop.Tick(Tick);
            }
            shop.Close();

            model = OpenShop(controller, GhormaSave, null, null, new EditorAdService(), new CaptureDay { Today = AdDay });
            model.SelectTab(ItemSlot.Extra);
            shop.Tick(GhormaMoments[0]);
            Save(directory, "165-ghorma-shop-worn", Width, TallHeight, canvas, camera, shop);
            shop.Close();

            var actors = Object.FindAnyObjectByType<ActorLayer>();
            actors.Wear(Dressed("skin_tone_3", "outfit_ninja", "extra_watch", Catalogue.Ghorma));
            SetScreen(controller, canvas, Width, Height);
            controller.StartAttempt(Seed);
            Ticks(controller, WarmUpTicks * 2);
            SaveWithZoom(directory, "162-ghorma-level", actors, canvas, camera);
            FaceByWalking(controller, new Vec2(1f, 0f));
            SaveWithZoom(directory, "163-ghorma-walking", actors, canvas, camera);
            actors.Wear(Look.Default);

            HomeController home = BindHome(controller, canvas, GhormaSave, out PlayerSave save);
            home.Wear(save.Wardrobe.Worn);
            SetScreen(controller, canvas, Width, Height);
            // Puts the level just played to sleep and points the camera at the prison.
            controller.GoHome();
            for (int tick = 0; tick < GhormaTicks; tick++)
            {
                if (tick % GhormaEvery == 0) Save(sequence, "21-ghorma-home-" + (tick / GhormaEvery).ToString("D3"), Width, Height, canvas, camera, home: home);
                controller.HomeAdvance(Vec2.Zero, Tick);
            }
            Save(directory, "164-ghorma-home", Width, Height, canvas, camera, home: home);
            home.Wear(Look.Default);
        }

        // The ad card in four states, then the ad items of each tab and one worn after its ad; tall first, 9:16 second.
        static void CaptureAds(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            ShopScreen shop = controller.Shop;
            var days = new CaptureDay { Today = AdDay };
            var finishes = new EditorAdService();
            var none = new EditorAdService(() => AdAnswer.NoneLoaded);

            ShopModel model = OpenShop(controller, MoneySave, null, ShopTab.Money, finishes, days);
            ShopPair(directory, "127-shop-ad-money", "128-shop-ad-money-9x16", shop, canvas, camera);
            model.Press();
            ShopPair(directory, "129-shop-ad-paid", "130-shop-ad-paid-9x16", shop, canvas, camera);

            OpenShop(controller, AdsDoneSave, null, ShopTab.Money, finishes, days);
            ShopPair(directory, "131-shop-ad-tomorrow", "132-shop-ad-tomorrow-9x16", shop, canvas, camera);

            model = OpenShop(controller, null, null, null, none, days);
            model.SelectTab(ItemSlot.Cap);
            model.Tap("cap_paper");
            ShopPair(directory, "133-shop-ad-none", "134-shop-ad-none-9x16", shop, canvas, camera);

            model = OpenShop(controller, null, null, null, finishes, days);
            model.SelectTab(ItemSlot.Outfit);
            model.Tap("outfit_cook");
            ShopPair(directory, "135-shop-ad-clothes", "136-shop-ad-clothes-9x16", shop, canvas, camera);

            model.SelectTab(ItemSlot.Cap);
            model.Tap("cap_straw");
            ShopPair(directory, "137-shop-ad-caps", "138-shop-ad-caps-9x16", shop, canvas, camera);

            model.SelectTab(ItemSlot.Extra);
            model.Tap("extra_scarf");
            ShopPair(directory, "139-shop-ad-extras", "140-shop-ad-extras-9x16", shop, canvas, camera);

            model.Press();
            ShopPair(directory, "141-shop-ad-yours", "142-shop-ad-yours-9x16", shop, canvas, camera);

            shop.Close();
        }

        static void ShopPair(string directory, string tall, string shortOne, ShopScreen shop, Canvas canvas, Camera camera)
        {
            Save(directory, tall, Width, TallHeight, canvas, camera, shop);
            Save(directory, shortOne, Width, Height, canvas, camera, shop);
        }

        // The kit screen, then the aim, the crash and a frozen guard in a level; the items are bought from the capture's own save.
        static void CaptureKit(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            KitScreen screen = controller.KitScreen;
            var model = new KitModel(new PlayerSave(new MemoryWardrobeStore { Text = KitSave }, controller.Save.Economy));
            screen.Bind(model);
            screen.Open();
            Save(directory, "35-kit", Width, TallHeight, canvas, camera, null, screen);
            model.Tap(KitItem.Smoke);
            Save(directory, "36-kit-9x16", Width, Height, canvas, camera, null, screen);
            screen.Close();

            controller.Save.Earn("capture", CaptureMoney);
            controller.Save.Buy(KitItem.Bottle);
            controller.Save.Buy(KitItem.Shock);
            SetScreen(controller, canvas, Width, TallHeight);
            controller.StartAttempt(Seed);
            Walk(controller, Width, TallHeight);
            Vector2 at = controller.KitHud.ButtonCentre(0);
            var button = new Vec2(at.x, at.y);
            controller.Pad.Press(CaptureFinger, button);
            controller.Pad.Drag(CaptureFinger, button + CaptureDrag);
            controller.Advance(Vec2.Zero, Tick);
            Save(directory, "37-aim", Width, TallHeight, canvas, camera);

            Vec2 aim = controller.Pad.Aim;
            controller.Pad.Cancel();
            controller.Throw(0, aim);
            Flight flight = controller.Sim.Flights[0];
            for (int i = 0; i < MaxForceTicks && flight.Landings == 0; i++) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, SettleTicks);
            Save(directory, "38-crash", Width, TallHeight, canvas, camera);

            controller.StartAttempt(Seed);
            if (!ScriptedWalk.MeetOfficer(controller, 1, MaxAimTicks, Tick)) throw new InvalidOperationException("The officer never came within reach.");
            controller.Tap(1);
            Ticks(controller, ShockTicks);
            Save(directory, "39-electroshock", Width, TallHeight, canvas, camera);
            Ticks(controller, StunTicks * 2);
            Save(directory, "40-frozen", Width, TallHeight, canvas, camera);
            if (!controller.Sim.Officers[0].Stopped) throw new InvalidOperationException("The electroshock froze nobody.");

            string sequence = Path.Combine(directory, SequenceFolder);
            SetScreen(controller, canvas, Width, Height);
            controller.StartAttempt(Seed);
            Walk(controller, Width, Height);
            controller.Throw(0, aim);
            int ticks = 0;
            CaptureSequence(sequence, "03-bottle", controller, canvas, camera, () => ++ticks > BottleSequenceTicks);
            // Both, so the electroshock is in the second place again.
            controller.Save.Buy(KitItem.Bottle);
            controller.Save.Buy(KitItem.Shock);
            controller.StartAttempt(Seed);
            if (!ScriptedWalk.MeetOfficer(controller, 1, MaxAimTicks, Tick)) throw new InvalidOperationException("The officer never came within reach.");
            controller.Tap(1);
            CaptureSequence(sequence, "04-electroshock", controller, canvas, camera, () => !controller.Sim.Officers[0].Stopped);
        }

        // The knife, the gun, the smoke and the jammer: a picture and a sequence of each.
        static void CaptureItems(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            string sequence = Path.Combine(directory, SequenceFolder);
            var tapped = new (KitItem Item, string Picture, string Sequence)[] { (KitItem.Knife, "41-knife", "05-knife"), (KitItem.Gun, "42-gun", "06-gun") };
            foreach (var (item, picture, prefix) in tapped)
            {
                StartWith(controller, item);
                if (!ScriptedWalk.CatchUp(controller, 0, MaxCatchUpTicks, Tick)) throw new InvalidOperationException("The guard was not reached with the " + item + ".");
                controller.Tap(0);
                Ticks(controller, item == KitItem.Gun ? TracerTicks : PoseTicks);
                Save(directory, picture, Width, Height, canvas, camera);
                if (!controller.Sim.Officers[0].Stopped) throw new InvalidOperationException("The " + item + " stopped nobody.");

                StartWith(controller, item);
                ScriptedWalk.CatchUp(controller, 0, MaxCatchUpTicks, Tick);
                controller.Tap(0);
                int tick = 0;
                CaptureSequence(sequence, prefix, controller, canvas, camera, () => ++tick > ItemSequenceTicks);
            }
            Ticks(controller, StunTicks);
            Save(directory, "43-guard-down", Width, Height, canvas, camera);

            StartWith(controller, KitItem.Smoke);
            AimQuietly(controller);
            ThrowBetween(controller);
            Flight can = controller.Sim.Flights[0];
            for (int i = 0; i < MaxForceTicks && can.Landings == 0; i++) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, SettleTicks);
            Save(directory, "44-smoke", Width, Height, canvas, camera);
            StartWith(controller, KitItem.Smoke);
            AimQuietly(controller);
            ThrowBetween(controller);
            int smoked = 0;
            CaptureSequence(sequence, "07-smoke", controller, canvas, camera, () => ++smoked > ItemSequenceTicks);

            StartWith(controller, KitItem.Jammer);
            Walk(controller, Width, Height);
            controller.Tap(0);
            Ticks(controller, PoseTicks);
            Save(directory, "45-jammer", Width, Height, canvas, camera);
            if (!controller.Sim.Jammed) throw new InvalidOperationException("The jammer switched nothing off.");
            int jammed = 0;
            CaptureSequence(sequence, "08-jammer", controller, canvas, camera, () => ++jammed > ItemSequenceTicks);
        }

        // A guard robbed in a level, then the end screen with every reward, and with none.
        static void CaptureLoot(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            SetScreen(controller, canvas, Width, Height);
            controller.StartAttempt(Seed);
            if (!ScriptedWalk.Rob(controller, MaxCatchUpTicks, Tick)) throw new InvalidOperationException("Nobody was robbed on the way to the guard.");
            Ticks(controller, StealTicks);
            Save(directory, "46-steal", Width, Height, canvas, camera);

            controller.StartAttempt(Seed);
            ScriptedWalk.Rob(controller, MaxCatchUpTicks, Tick);
            int ticks = 0;
            CaptureSequence(Path.Combine(directory, SequenceFolder), "09-steal", controller, canvas, camera, () => ++ticks > StealSequenceTicks);

            EscapedScreen escaped = controller.Escaped;
            SetScreen(controller, canvas, Width, TallHeight);
            escaped.Show(FiveRewards());
            Save(directory, "47-rewards", Width, TallHeight, canvas, camera, null, null, escaped);
            SetScreen(controller, canvas, Width, Height);
            Save(directory, "48-rewards-9x16", Width, Height, canvas, camera, null, null, escaped);
            escaped.Show(new LevelReward(new RewardLine[0]));
            Save(directory, "49-rewards-none", Width, Height, canvas, camera, null, null, escaped);
            escaped.Hide();
        }

        // The concept's win: all five rows.
        static LevelReward FiveRewards() => new LevelReward(new[]
        {
            new RewardLine(RewardKind.Unseen, CaptureUnseen), new RewardLine(RewardKind.Hearts, CaptureHearts, 3f), new RewardLine(RewardKind.Fast, CaptureFast, CaptureFastSeconds),
            new RewardLine(RewardKind.Envelope, CaptureEnvelope), new RewardLine(RewardKind.Stolen, CaptureStolen, 1f),
        });

        // One item alone in the pockets, so it is always in slot 0.
        static void StartWith(GameController controller, KitItem item)
        {
            foreach (KitItemDef def in KitCatalogue.All) controller.Save.Leave(def.Item);
            controller.Save.Buy(item);
            controller.Save.Take(item);
            controller.StartAttempt(Seed);
        }

        static void ThrowBetween(GameController controller)
        {
            Vec2 toGuard = controller.Sim.Officers[0].Pose.Position - controller.Sim.PlayerPosition;
            controller.Throw(0, toGuard * (SmokeThrowShare / controller.Save.Economy.smoke.throwCells));
        }

        // He wears everything, walking to each of the four views, then shocked, lying down and behind the panel.
        static void CaptureWorn(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            var actors = Object.FindAnyObjectByType<ActorLayer>();
            actors.Wear(Dressed(DressedIds));
            SetScreen(controller, canvas, Width, Height);

            string[] names = { "26-worn-front", "27-worn-left", "28-worn-right", "29-worn-back" };
            Vec2[] headings = { new Vec2(0f, -1f), new Vec2(-1f, 0f), new Vec2(1f, 0f), new Vec2(0f, 1f) };
            for (int i = 0; i < names.Length; i++)
            {
                FaceByWalking(controller, headings[i]);
                SaveWithZoom(directory, names[i], actors, canvas, camera);
            }

            controller.StartAttempt(Seed);
            Shoot(controller);
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, ShockTicks);
            SaveWithZoom(directory, "30-worn-shock", actors, canvas, camera);

            controller.StartAttempt(Seed, 1);
            Shoot(controller);
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, TracerTicks + FallTicks);
            SaveWithZoom(directory, "31-worn-down", actors, canvas, camera);

            for (int i = 0; i < MaxPanelTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            if (!controller.Hud.CaughtPanel.activeSelf) throw new InvalidOperationException("The shot panel never showed.");
            Save(directory, "34-panel-shop", Width, Height, canvas, camera);

            actors.Wear(Look.Default);
        }

        // Pushes the stick along one heading until he has really moved, since only a walk turns him to a side; at a wall he first backs away, then the next seed.
        static void FaceByWalking(GameController controller, Vec2 heading)
        {
            MoveConfig move = new StealthConfig().move;
            float push = (move.walkFrom + move.runFrom) / 2f;
            for (ulong seed = Seed; seed < Seed + MaxFacingSeeds; seed++)
            {
                foreach (float backAway in BackAway)
                {
                    controller.StartAttempt(seed);
                    for (int i = 0; i < FacingTicks && backAway != 0f; i++) controller.Advance(heading * (-push), Tick);
                    Vec2 start = controller.Sim.PlayerPosition;
                    for (int i = 0; i < FacingTicks; i++) controller.Advance(heading * push, Tick);
                    if (controller.Sim.Outcome == Outcome.Playing && Vec2.Distance(start, controller.Sim.PlayerPosition) >= FacingMinMoved) return;
                }
            }
            throw new InvalidOperationException("No seed lets him walk toward " + heading + ".");
        }

        static void SaveWithZoom(string directory, string name, ActorLayer actors, Canvas canvas, Camera camera)
        {
            Save(directory, name, Width, Height, canvas, camera);

            // The camera moves in close, so the crop has the picture's own pixels and is not a resize.
            Vector3 feet = actors.transform.Find("Player").position;
            Vector3 position = camera.transform.position;
            float size = camera.orthographicSize;
            camera.transform.position = new Vector3(feet.x, feet.y + ZoomRise, position.z);
            camera.orthographicSize = ZoomHalfHeight;
            canvas.gameObject.SetActive(false);
            try
            {
                Save(directory, name + ZoomSuffix, ZoomPixels, ZoomPixels, canvas, camera);
            }
            finally
            {
                canvas.gameObject.SetActive(true);
                camera.transform.position = position;
                camera.orthographicSize = size;
            }
        }

        // Two lives lost to the taser's shock and the last one to the gun, frame by frame and as a sequence for the preview GIF.
        static void CaptureLives(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            controller.StartAttempt(Seed);
            Shoot(controller);
            Save(directory, "14-taser-aiming", Width, Height, canvas, camera);
            StealthSim shocked = controller.Sim;
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, ShockTicks);
            Save(directory, "15-shock", Width, Height, canvas, camera);
            Ticks(controller, StunTicks);
            Save(directory, "16-stun", Width, Height, canvas, camera);
            for (int i = 0; i < MaxStunTicks && controller.Sim == shocked; i++) controller.Advance(Vec2.Zero, Tick);
            if (controller.Sim == shocked) throw new InvalidOperationException("The stun never ended.");
            controller.Advance(Vec2.Zero, Tick);
            Save(directory, "17-life-lost", Width, Height, canvas, camera);

            controller.StartAttempt(Seed, 1);
            Shoot(controller);
            while (controller.Sim.Outcome == Outcome.Playing) controller.Advance(Vec2.Zero, Tick);
            Ticks(controller, BleedTicks);
            Save(directory, "18-bleeding", Width, Height, canvas, camera);
            for (int i = 0; i < MaxPanelTicks && !controller.Hud.CaughtPanel.activeSelf; i++) controller.Advance(Vec2.Zero, Tick);
            if (!controller.Hud.CaughtPanel.activeSelf) throw new InvalidOperationException("The shot panel never showed.");
            Save(directory, "19-shot-panel", Width, Height, canvas, camera);

            string sequence = Path.Combine(directory, SequenceFolder);
            if (Directory.Exists(sequence))
                foreach (string old in Directory.GetFiles(sequence, "*.png")) File.Delete(old);
            Directory.CreateDirectory(sequence);

            controller.StartAttempt(Seed);
            AimQuietly(controller);
            StealthSim lifeOne = controller.Sim;
            CaptureSequence(sequence, "01-shock", controller, canvas, camera, () => controller.Sim != lifeOne);

            controller.StartAttempt(Seed, 1);
            AimQuietly(controller);
            CaptureSequence(sequence, "02-last-shot", controller, canvas, camera, () => controller.Hud.CaughtPanel.activeSelf);
        }

        // Saves every few ticks until the end condition holds, and for a short while after it.
        static void CaptureSequence(string directory, string prefix, GameController controller, Canvas canvas, Camera camera, Func<bool> ended,
            Action step = null, HomeController home = null)
        {
            if (step == null) step = () => controller.Advance(Vec2.Zero, Tick);
            int endedAt = -1;
            int saved = 0;
            for (int tick = 0; tick < MaxSequenceTicks; tick++)
            {
                if (tick % SequenceEvery == 0) Save(directory, prefix + "-" + (saved++).ToString("D3"), Width, Height, canvas, camera, escaped: controller.Escaped, home: home);
                if (endedAt < 0 && ended()) endedAt = tick;
                if (endedAt >= 0 && tick - endedAt >= SequenceTailTicks) return;
                step();
            }
            throw new InvalidOperationException("The sequence " + prefix + " never ended.");
        }

        static void Ticks(GameController controller, int count, bool home = false)
        {
            for (int i = 0; i < count; i++)
            {
                if (home) controller.HomeAdvance(Vec2.Zero, Tick);
                else controller.Advance(Vec2.Zero, Tick);
            }
        }

        // Like Shoot, but stops the moment the gun is up, so the sequence catches the whole aim.
        static void AimQuietly(GameController controller)
        {
            Officer officer = controller.Sim.Officers[0];
            officer.RaiseAlert(controller.Sim.PlayerPosition);
            for (int i = 0; i < MaxAimTicks && !officer.Aiming; i++) controller.Advance(Vec2.Zero, Tick);
            if (!officer.Aiming) throw new InvalidOperationException("The officer never aimed.");
        }

        // Sends the officer to a player who stands still, and stops once the gun is up.
        static void Shoot(GameController controller)
        {
            Officer officer = controller.Sim.Officers[0];
            officer.RaiseAlert(controller.Sim.PlayerPosition);
            for (int i = 0; i < MaxAimTicks && !officer.Aiming; i++) controller.Advance(Vec2.Zero, Tick);
            for (int i = 0; i < SettleTicks; i++) controller.Advance(Vec2.Zero, Tick);
            if (!officer.Aiming) throw new InvalidOperationException("The officer never aimed.");
        }

        // A few ticks with the thumb down so the stick shows and the player has left the start cell.
        static void Walk(GameController controller, int width, int height)
        {
            FloatingStick stick = controller.Stick.Stick;
            var screen = new Vec2(width, height);
            var origin = new Vec2(width * ThumbColumnFraction, height * ThumbRowFraction);
            if (stick.Active) stick.Release();
            if (!stick.Press(origin, screen)) throw new InvalidOperationException("The capture thumb is outside the thumb zone.");
            float radius = width * new StealthConfig().stick.radiusScreenWidth;
            stick.Drag(origin + DragDirection * (radius * DragPush));
            for (int i = 0; i < WarmUpTicks; i++) controller.Advance(stick.Value, Tick);
        }

        // Ticks the officer against a stand-in player kept beside his cone for a "?" and inside it for a "!", until the officer's own rules reach the wanted state.
        static void Provoke(GameController controller, OfficerState wanted)
        {
            StealthSim sim = controller.Sim;
            Officer officer = sim.Officers[0];
            ViewField field = FirstPatrolView(controller.Level);
            float beside = wanted == OfficerState.Suspicious ? (field.Focus.HalfAngle + field.Peripheral.HalfAngle) / 2f : 0f;

            for (int i = 0; i < MaxForceTicks && officer.State != wanted; i++)
                officer.Tick(FindStandIn(controller.Level.Map, officer.Pose, field, beside, sim.PlayerPosition), 1f, Tick);
            if (officer.State != wanted) throw new InvalidOperationException("The officer never reached " + wanted + ".");
            // Normal ticks, so badges and poses have had time to grow to the size a player sees.
            for (int i = 0; i < SettleTicks; i++) controller.Advance(controller.Stick.Stick.Value, Tick);
        }

        // Walks into the nearest shadow and stands still there, which is the only way to be hidden.
        static void Hide(GameController controller)
        {
            GridMap map = controller.Level.Map;
            if (!ScriptedWalk.TryNearestShadow(map, Cell.Of(controller.Sim.PlayerPosition), out Cell shadow))
                throw new InvalidOperationException("The level has no reachable shadow.");
            if (!ScriptedWalk.WalkTo(controller, shadow, WalkToShadowTicks, Tick))
                throw new InvalidOperationException("The scripted walk did not reach the shadow at " + shadow + ".");
            for (int i = 0; i < HideSettleTicks; i++) controller.Advance(Vec2.Zero, Tick);
            if (!controller.Sim.Hidden) throw new InvalidOperationException("The player stands in shadow but is not hidden.");
        }

        // The sheets are drawn on their own, with the game and its canvas switched off.
        static void CaptureSheets(string directory, GameController controller, Canvas canvas, Camera camera)
        {
            var config = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath);
            var art = AssetDatabase.LoadAssetAtPath<FigureArtSet>(FigureArtBuilder.SetPath);
            var disc = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderArt.DiscPath);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderArt.SquarePath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(SceneBuilder.SpriteMaterialPath);
            controller.gameObject.SetActive(false);
            canvas.gameObject.SetActive(false);

            var names = new List<string> { "10-sheet-prisoner", "11-sheet-officer", "12-sheet-camera", "32-sheet-dressed", "33-sheet-ninja", "143-sheet-ad-cook", "144-sheet-ad-green" };
            var who = new List<AnimationSheet.Who> { AnimationSheet.Who.Prisoner, AnimationSheet.Who.Officer, AnimationSheet.Who.Camera };
            var looks = new List<Look> { Look.Default, Look.Default, Look.Default, Dressed(DressedIds), Dressed(NinjaIds), Dressed(CookIds), Dressed(GreenIds) };
            while (who.Count < names.Count) who.Add(AnimationSheet.Who.Prisoner);
            // One sheet for each item that comes with an ad, worn alone, so all four views of it can be checked.
            for (int i = 0; i < AdItemIds.Length; i++)
            {
                names.Add(FirstAdItemPicture + i + "-worn-" + AdItemIds[i]);
                who.Add(AnimationSheet.Who.Prisoner);
                looks.Add(Dressed(AdItemIds[i]));
            }
            for (int i = 0; i < names.Count; i++)
            {
                GameObject sheet = AnimationSheet.Build(who[i], art, config.view, disc, square, material, camera, looks[i]);
                try
                {
                    Save(directory, names[i], AnimationSheet.WidthPixels, AnimationSheet.HeightPixels(who[i]), canvas, camera);
                }
                finally
                {
                    Object.DestroyImmediate(sheet);
                }
            }
        }

        static ViewField FirstPatrolView(GeneratedLevel level)
        {
            foreach (EnemySpec enemy in level.Enemies)
                if (enemy.Kind == EnemyKind.Patrol) return enemy.View;
            throw new InvalidOperationException("The level has no officer.");
        }

        static Vec2 FindStandIn(GridMap map, Pose pose, ViewField field, float beside, Vec2 fallback)
        {
            foreach (float distance in StandInDistances)
            {
                foreach (float side in StandInSides)
                {
                    Vec2 point = pose.Position + Vec2.FromDegrees(pose.Facing + side * beside) * distance;
                    if (Vision.Exposure(map, pose, field, point, 1f) > 0f) return point;
                }
            }
            return fallback;
        }

        // Mirrors the scaler's match-both-axes rule at the reference size, since the scaler cannot run here.
        static void SetScale(Canvas canvas, int width, int height) =>
            canvas.scaleFactor = Mathf.Pow(2f, 0.5f * (Mathf.Log(width / 1080f, 2f) + Mathf.Log(height / 1920f, 2f)));

        // The item buttons are laid out in the frame before the picture, so the scale has to be right by then.
        static void SetScreen(GameController controller, Canvas canvas, int width, int height)
        {
            SetScale(canvas, width, height);
            controller.UseFixedScreen(width, height);
        }

        static void Save(string directory, string name, int width, int height, Canvas canvas, Camera camera, ShopScreen shop = null, KitScreen kit = null, EscapedScreen escaped = null,
            HomeController home = null, Action afterLayout = null)
        {
            SetScale(canvas, width, height);

            var target = new RenderTexture(width, height, DepthBits, RenderTextureFormat.ARGB32);
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                // Edit mode has no player loop, which is what normally applies each sorting group's order.
                SortingGroup.UpdateAllSortingGroups();
                // The first pass lets the canvas size itself to the target; the second is the one kept.
                Canvas.ForceUpdateCanvases();
                camera.Render();
                // The shop lays itself out in Update, which edit mode never runs.
                if (shop != null && shop.IsOpen) shop.Relayout();
                if (kit != null && kit.IsOpen) kit.Relayout();
                if (escaped != null && escaped.IsOpen) escaped.Relayout();
                if (home != null && home.IsOpen) home.Relayout();
                canvas.GetComponent<Hud>().Relayout();
                afterLayout?.Invoke();
                Canvas.ForceUpdateCanvases();
                camera.Render();

                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                picture.Apply();
                string path = Path.Combine(directory, name + ".png");
                File.WriteAllBytes(path, picture.EncodeToPNG());
                Debug.Log("[Hidden] frame " + name + " " + width + "x" + height + " -> " + path);
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(picture);
            }
        }

        // Generation time on this machine's editor runtime, which is not the phone's; the phone figure needs a device run.
        static void Measure()
        {
            var config = AssetDatabase.LoadAssetAtPath<HiddenConfig>(ConfigBuilder.ConfigPath);
            var generator = new LevelGenerator(LevelBuilder.Level01(), config.stealth);
            var seeds = new Rng(1);
            double total = 0;
            double worst = 0;
            int failures = 0;
            int attempts = 0;
            generator.TryGenerate(Seed, out _);
            for (int i = 0; i < GenerationSamples; i++)
            {
                long started = Stopwatch.GetTimestamp();
                bool ok = generator.TryGenerate(seeds.NextULong(), out GeneratedLevel level);
                double ms = (Stopwatch.GetTimestamp() - started) * 1000.0 / Stopwatch.Frequency;
                total += ms;
                worst = Math.Max(worst, ms);
                if (ok) attempts += level.Attempts;
                else failures++;
            }
            Debug.Log("[Hidden] generation over " + GenerationSamples + " random seeds: mean " + (total / GenerationSamples).ToString("F2") +
                      " ms, worst " + worst.ToString("F2") + " ms, mean attempts " + ((double)attempts / (GenerationSamples - failures)).ToString("F2") +
                      ", failures " + failures);
        }
    }
}
