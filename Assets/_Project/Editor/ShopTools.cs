using System;
using Hidden.Core;
using Hidden.Game;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hidden.Editor
{
    // Lets the shop, the letters and the loans be tried again from the start in the editor; a player's own save is under another key and is not touched.
    public static class ShopTools
    {
        const string EditorSource = "editor";
        const int EditorMoney = 1000;

        // Every pref the menu forgets; apart so a test can read it without wiping the editor's own.
        public static readonly string[] ResetKeys =
            { ShopServices.EditorSaveKey, EditorDays.Key, EditorStore.Key, EditorStore.AnswerKey, EditorAds.AnswerKey };

        [MenuItem("Hidden/Reset Purchases and Money")]
        public static void ResetPurchases()
        {
            foreach (string key in ResetKeys) PlayerPrefs.DeleteKey(key);
            EditorDays.Offline = false;
            PlayerPrefs.Save();
            Debug.Log("[Hidden] the editor's purchases, money and items are gone; play mode shows it from the next start");
        }

        // While the game runs it still holds the old wardrobe and would write it back.
        [MenuItem("Hidden/Reset Purchases and Money", true)]
        static bool CanReset() => !EditorApplication.isPlaying;

        [MenuItem("Hidden/Next Day")]
        public static void NextDay() => Debug.Log("[Hidden] the editor's day is now " + EditorDays.Next() + (EditorDays.Offline ? ", but No Internet is on and hides it" : ""));

        // Shows what a phone without internet shows, also while the game runs.
        [MenuItem("Hidden/No Internet")]
        public static void ToggleOffline() => EditorDays.Offline = !EditorDays.Offline;

        [MenuItem("Hidden/No Internet", true)]
        static bool MarkOffline()
        {
            Menu.SetChecked("Hidden/No Internet", EditorDays.Offline);
            return true;
        }

        const string AnswerMenu = "Hidden/Next Purchase/";

        // What the fake store does with the next purchase, kept until changed.
        [MenuItem(AnswerMenu + "Goes Through")]
        static void GoesThrough() => EditorStore.Answer = StoreAnswer.Pays;

        [MenuItem(AnswerMenu + "Is Cancelled")]
        static void IsCancelled() => EditorStore.Answer = StoreAnswer.Cancels;

        [MenuItem(AnswerMenu + "Fails")]
        static void Fails() => EditorStore.Answer = StoreAnswer.Fails;

        [MenuItem(AnswerMenu + "Game Closes Before Paying")]
        static void ClosesBeforePaying() => EditorStore.Answer = StoreAnswer.ClosesBeforePaying;

        [MenuItem(AnswerMenu + "Game Closes After Paying")]
        static void ClosesBeforeFinishing() => EditorStore.Answer = StoreAnswer.ClosesBeforeFinishing;

        [MenuItem(AnswerMenu + "Needs Approval")]
        static void NeedsApproval() => EditorStore.Answer = StoreAnswer.Waits;

        [MenuItem(AnswerMenu + "Goes Through", true)]
        static bool MarkGoesThrough() => MarkAnswer("Goes Through", StoreAnswer.Pays);

        [MenuItem(AnswerMenu + "Is Cancelled", true)]
        static bool MarkIsCancelled() => MarkAnswer("Is Cancelled", StoreAnswer.Cancels);

        [MenuItem(AnswerMenu + "Fails", true)]
        static bool MarkFails() => MarkAnswer("Fails", StoreAnswer.Fails);

        [MenuItem(AnswerMenu + "Game Closes Before Paying", true)]
        static bool MarkClosesBeforePaying() => MarkAnswer("Game Closes Before Paying", StoreAnswer.ClosesBeforePaying);

        [MenuItem(AnswerMenu + "Game Closes After Paying", true)]
        static bool MarkClosesBeforeFinishing() => MarkAnswer("Game Closes After Paying", StoreAnswer.ClosesBeforeFinishing);

        [MenuItem(AnswerMenu + "Needs Approval", true)]
        static bool MarkNeedsApproval() => MarkAnswer("Needs Approval", StoreAnswer.Waits);

        static bool MarkAnswer(string name, StoreAnswer answer)
        {
            Menu.SetChecked(AnswerMenu + name, EditorStore.Answer == answer);
            return true;
        }

        const string AdMenu = "Hidden/Next Ad/";

        // What the fake ad does the next time one is watched, kept until changed.
        [MenuItem(AdMenu + "Is Watched to the End")]
        static void AdFinishes() => SetAd(AdAnswer.Finishes);

        [MenuItem(AdMenu + "Is Closed Early")]
        static void AdClosesEarly() => SetAd(AdAnswer.ClosesEarly);

        [MenuItem(AdMenu + "None Available")]
        static void AdNoneLoaded() => SetAd(AdAnswer.NoneLoaded);

        [MenuItem(AdMenu + "Is Watched to the End", true)]
        static bool MarkAdFinishes() => MarkAd("Is Watched to the End", AdAnswer.Finishes);

        [MenuItem(AdMenu + "Is Closed Early", true)]
        static bool MarkAdClosesEarly() => MarkAd("Is Closed Early", AdAnswer.ClosesEarly);

        [MenuItem(AdMenu + "None Available", true)]
        static bool MarkAdNoneLoaded() => MarkAd("None Available", AdAnswer.NoneLoaded);

        // The running game is told, because a change in what is loaded is news to its shop.
        static void SetAd(AdAnswer answer)
        {
            EditorAds.Answer = answer;
            if (EditorApplication.isPlaying) (Object.FindAnyObjectByType<GameController>()?.Ads as EditorAdService)?.AnswerChanged();
        }

        static bool MarkAd(string name, AdAnswer answer)
        {
            Menu.SetChecked(AdMenu + name, EditorAds.Answer == answer);
            return true;
        }

        // What a parent or the bank does later; with the game shut the next start delivers.
        [MenuItem("Hidden/Approve Waiting Purchases")]
        public static void ApproveWaiting() => Store().Approve();

        [MenuItem("Hidden/Decline Waiting Purchases")]
        public static void DeclineWaiting() => Store().Decline();

        // The running game's own store, which holds the waiting purchases in memory; else one on the saved memory.
        static EditorPurchaseService Store()
        {
            var running = EditorApplication.isPlaying ? Object.FindAnyObjectByType<GameController>()?.Purchases as EditorPurchaseService : null;
            return running ?? new EditorPurchaseService(true, new PrefsWardrobeStore(EditorStore.Key));
        }

        // This assembly is built for the editor only, so no phone build has a way to make money.
        [MenuItem("Hidden/Add 1000 Game Money")]
        public static void AddMoney()
        {
            // The running game holds the save, and would write over a second copy.
            PlayerSave save = EditorApplication.isPlaying ? Object.FindAnyObjectByType<GameController>()?.Save : LoadSave();
            if (save == null || !save.Earn(EditorSource, EditorMoney)) Debug.LogWarning("[Hidden] no money was added");
            else Debug.Log("[Hidden] game money is now " + MoneyText.Of(save.Money));
        }

        // Marks every level but the last as won without paying anything; a running game shows it the next time the list opens.
        [MenuItem("Hidden/Open All Levels")]
        public static void OpenAllLevels()
        {
            PlayerSave save = EditorApplication.isPlaying ? Object.FindAnyObjectByType<GameController>()?.Save : LoadSave();
            if (save == null)
            {
                Debug.LogWarning("[Hidden] no level was opened");
                return;
            }
            // The last one stays unwon, so its first win can be tried too.
            string[] ids = Array.ConvertAll(LevelBuilder.All(), level => level.id);
            Array.Resize(ref ids, ids.Length - 1);
            save.MarkWon(ids);
            Debug.Log("[Hidden] every level is open");
        }

        [MenuItem("Hidden/Letters/Small Job")]
        public static void AskForAJob() => Raise(LetterKind.Job, true, "for a small job");

        [MenuItem("Hidden/Letters/Help")]
        public static void AskForHelp() => Raise(LetterKind.Help, true, "for help");

        [MenuItem("Hidden/Letters/Loan, He Will Pay")]
        public static void AskForALoanThatIsPaid() => Raise(LetterKind.Loan, true, "to borrow, and he will pay");

        [MenuItem("Hidden/Letters/Loan, He Will Lie")]
        public static void AskForALoanThatIsLied() => Raise(LetterKind.Loan, false, "to borrow, and he will lie");

        [MenuItem("Hidden/Letters/Small Job", true)]
        [MenuItem("Hidden/Letters/Help", true)]
        [MenuItem("Hidden/Letters/Loan, He Will Pay", true)]
        [MenuItem("Hidden/Letters/Loan, He Will Lie", true)]
        static bool CanAsk() => AtHome() != null;

        // The fast tests have no play mode, so they put their own game here.
        public static GameController TestGame;

        const string RelationsMenu = "Hidden/Relations/";
        const int Nico = 1;
        const int Sam = 5;
        const int Ed = 9;

        // The quick way to try being thrown out and making peace; he lives across the corridor from the player.
        [MenuItem(RelationsMenu + "Make Nico Angry")]
        public static void MakeNicoAngry()
        {
            GameController game = AtHome();
            Anger(game.Save, Nico);
            game.Home.ShowChange();
            Debug.Log("[Hidden] " + Roster.Name(Nico) + " is angry now");
        }

        static void Anger(PlayerSave save, int room)
        {
            while (!save.Trust.Angry(room)) save.Disappoint(room);
        }

        // Trust enough that Ed makes his noise when asked.
        [MenuItem(RelationsMenu + "Make Ed a Friend")]
        public static void MakeEdAFriend()
        {
            GameController game = AtHome();
            Befriend(game, "ed", game.Save.Economy.relations.cover.trust);
        }

        // Trust enough that Doc gives a heart and Slick a lower price.
        [MenuItem(RelationsMenu + "Make Doc and Slick Best Friends")]
        public static void MakeDocAndSlickBestFriends()
        {
            GameController game = AtHome();
            int trust = game.Save.Economy.relations.skillTrust;
            Befriend(game, "doc", trust);
            Befriend(game, "slick", trust);
        }

        // Trust enough for the noise, the favors, the stories and the ways out.
        [MenuItem(RelationsMenu + "Everybody Trusts You (4)")]
        public static void EverybodyTrustsYou() => BefriendAll(4);

        // Trust enough for everything the prisoners are good at.
        [MenuItem(RelationsMenu + "Everybody Is a Best Friend (5)")]
        public static void EverybodyIsABestFriend() => BefriendAll(TrustRecord.Most);

        // Somebody has to be angry, or there is nobody to protect the player from.
        [MenuItem(RelationsMenu + "Big Sam Asks")]
        public static void BigSamAsks()
        {
            GameController game = AtHome();
            PlayerSave save = game.Save;
            int sam = save.ProtectorRoom;
            save.Befriend(sam, 1);
            if (!SomebodyIsAngry(save)) Anger(save, Nico);
            Letters letters = game.Home.Sim.Letters;
            bool asks = letters.Ask(sam, LetterKind.Protection);
            // Only so many may ask at once, so another one gives way.
            for (int room = 1; !asks && save.NeedsProtection && room < PrisonMap.Rooms; room++)
            {
                if (room == sam || !letters.Open(room)) continue;
                letters.Remove(room);
                asks = letters.Ask(sam, LetterKind.Protection);
                break;
            }
            game.Home.ShowChange();
            if (asks) Debug.Log("[Hidden] " + Roster.Name(sam) + " offers to keep the others quiet; go to his cell");
            else Debug.LogWarning("[Hidden] " + Roster.Name(sam) + " cannot ask now: he heard a no since the last win or keeps them quiet already");
        }

        static bool SomebodyIsAngry(PlayerSave save)
        {
            for (int room = 1; room < PrisonMap.Rooms; room++)
                if (save.Trust.Angry(room)) return true;
            return false;
        }

        [MenuItem(RelationsMenu + "A Favor and a Story From Nico")]
        public static void AFavorAndAStory()
        {
            GameController game = AtHome();
            game.Save.Befriend(Nico, Math.Max(game.Save.Economy.relations.favor.trust, game.Save.Economy.relations.storyTrust));
            game.Home.ShowChange();
            if (game.Save.HasSomething(Nico)) Debug.Log("[Hidden] go to " + Roster.Name(Nico) + "'s cell and talk to him");
            else Debug.LogWarning("[Hidden] " + Roster.Name(Nico) + " told his story already and has nothing to give now");
        }

        // Ed's story, heard without the walk to his cell.
        [MenuItem(RelationsMenu + "A Way Out in the Next Level")]
        public static void AWayOut()
        {
            GameController game = AtHome();
            game.Save.Befriend(Ed, game.Save.Economy.relations.storyTrust);
            bool told = game.Save.HearStory(Ed);
            game.Home.ShowChange();
            if (told) Debug.Log("[Hidden] the next level shows a way out until it is won");
            else Debug.LogWarning("[Hidden] " + Roster.Name(Ed) + " told his story already; ways out left: " + game.Save.Ties.Ways);
        }

        // The level for two at once, without the talk and the rules.
        [MenuItem(RelationsMenu + "Escape Together")]
        public static void EscapeTogether() => EscapeWithNico(AtHome());

        [MenuItem(RelationsMenu + "Escape Together, Door Open")]
        public static void EscapeTogetherDoorOpen()
        {
            GameController game = AtHome();
            game.Save.Befriend(Sam, game.Save.Economy.relations.skillTrust);
            EscapeWithNico(game);
        }

        static void EscapeWithNico(GameController game)
        {
            game.Save.Befriend(Nico, game.Save.Economy.relations.together.trust);
            game.PlayTogether(Nico);
            Debug.Log("[Hidden] " + Roster.Name(Nico) + " comes along, and the heavy door is " + (game.Save.OpensDoors ? "open" : "shut"));
        }

        [MenuItem(RelationsMenu + "Start Relations Over")]
        public static void StartRelationsOver()
        {
            GameController game = AtHome();
            game.Save.ForgetRelations();
            game.Home.ShowChange();
            Debug.Log("[Hidden] everybody knows the player as little as on the first day");
        }

        [MenuItem(RelationsMenu + "Make Nico Angry", true)]
        [MenuItem(RelationsMenu + "Make Ed a Friend", true)]
        [MenuItem(RelationsMenu + "Make Doc and Slick Best Friends", true)]
        [MenuItem(RelationsMenu + "Everybody Trusts You (4)", true)]
        [MenuItem(RelationsMenu + "Everybody Is a Best Friend (5)", true)]
        [MenuItem(RelationsMenu + "Big Sam Asks", true)]
        [MenuItem(RelationsMenu + "A Favor and a Story From Nico", true)]
        [MenuItem(RelationsMenu + "A Way Out in the Next Level", true)]
        [MenuItem(RelationsMenu + "Escape Together", true)]
        [MenuItem(RelationsMenu + "Escape Together, Door Open", true)]
        [MenuItem(RelationsMenu + "Start Relations Over", true)]
        static bool CanChangeRelations() => AtHome() != null;

        static void BefriendAll(int trust)
        {
            GameController game = AtHome();
            for (int room = 1; room < PrisonMap.Rooms; room++) game.Save.Befriend(room, trust);
            game.Home.ShowChange();
            Debug.Log("[Hidden] everybody trusts the player " + trust + " or more now");
        }

        static void Befriend(GameController game, string id, int trust)
        {
            if (!Roster.TryRoom(id, out int room)) throw new InvalidOperationException("No prisoner is called '" + id + "'.");
            game.Save.Befriend(room, trust);
            game.Home.ShowChange();
            Debug.Log("[Hidden] " + Roster.Name(room) + " trusts the player " + game.Save.Trust.Of(room) + " now");
        }

        // Counts the loan down by one finished job, which also pays that job.
        [MenuItem("Hidden/Finish the Loan's Wait")]
        public static void FinishTheLoansWait()
        {
            PlayerSave save = Object.FindAnyObjectByType<GameController>().Save;
            int before = save.Money;
            while (save.Loan.Active && !save.Loan.Due) save.FinishJob(JobCatalogue.Laundry);
            Debug.Log("[Hidden] the loan is due; the laundry jobs done for it paid " + (save.Money - before));
        }

        [MenuItem("Hidden/Finish the Loan's Wait", true)]
        static bool CanFinishTheWait()
        {
            GameController game = AtHome();
            return game != null && game.Save.Loan.Active && !game.Save.Loan.Due;
        }

        // Counts as a win of that level, which also pays what a win pays for the loan; he is taken home with the thing.
        [MenuItem("Hidden/Find the Thing")]
        public static void FindTheThing()
        {
            var game = Object.FindAnyObjectByType<GameController>();
            game.Save.Win(game.Save.Help.Level, 0, new string[0], true);
            game.GoHome();
            Debug.Log("[Hidden] the " + ThingCatalogue.Name(game.Save.Help.Thing) + " is found, and " + game.Save.Help.Level + " counts as won");
        }

        [MenuItem("Hidden/Find the Thing", true)]
        static bool CanFindTheThing()
        {
            GameController game = AtHome();
            return game != null && game.Save.Help.Active && !game.Save.Help.Found;
        }

        // The game while it runs with the prison open, or null.
        static GameController AtHome()
        {
            if (!EditorApplication.isPlaying && TestGame == null) return null;
            GameController game = TestGame != null ? TestGame : Object.FindAnyObjectByType<GameController>();
            return game != null && game.Home != null && game.Home.IsOpen ? game : null;
        }

        // The first prisoner who can ask for it, among those not asking already; the others keep their bubbles.
        static void Raise(LetterKind kind, bool pays, string what)
        {
            PrisonSim sim = AtHome().Home.Sim;
            for (int room = 1; room < PrisonMap.Rooms; room++)
            {
                if (sim.Letters.Open(room) || !sim.Letters.Ask(room, kind, pays)) continue;
                Debug.Log("[Hidden] " + Roster.Name(room) + " now asks " + what);
                return;
            }
            Debug.LogWarning("[Hidden] nobody can ask " + what + " now");
        }

        static PlayerSave LoadSave()
        {
            var file = AssetDatabase.LoadAssetAtPath<TextAsset>(SceneBuilder.EconomyPath);
            return new PlayerSave(new PrefsWardrobeStore(ShopServices.EditorSaveKey), JsonUtility.FromJson<EconomyDef>(file.text));
        }
    }
}
