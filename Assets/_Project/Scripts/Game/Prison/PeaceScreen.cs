using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // A prisoner who trusts the player no more: a gift or a job for nothing opens his door again, and leaving means being thrown out.
    public sealed class PeaceScreen : TalkScreen
    {
        enum Scene { Waiting, Giving, Throwing }

        Image window, prop, hallWall, hallSkirting, hallFloor, bars, doorway, lamp, spot, footShadow, present, giftFace, giftBill, workFace;
        BeamGraphic light;
        readonly Image[] barLights = new Image[PeaceLayout.BarCount];
        readonly Image[] streaks = new Image[PeaceLayout.StreakCount];
        readonly Image[] dust = new Image[2];
        readonly Image[] stars = new Image[ThrowPlay.StarCount];
        Text note, giftLabel, giftPrice, workLabel;
        FigurePicture you;
        Look look = Look.Default;
        // The player as he is, and with the face of a man who is grabbed; and which of them is drawn.
        DressedArt calm, frightened, drawn;
        Scene scene;
        float clock;
        bool answered;

        public event Action GiftPressed;
        public event Action WorkPressed;
        // Fire once, when what they tell of has been played to its end.
        public event Action PeaceMade;
        public event Action ThrownOut;

        // The gift is given and saved, so closing the screen early must not throw him out.
        public bool Paid { get; private set; }
        public bool Throwing => scene == Scene.Throwing;
        public Button GiftButton { get; private set; }
        public Button WorkButton { get; private set; }
        public string GiftText => giftLabel.text + " " + giftPrice.text;
        public string WorkText => workLabel.text;
        public string NoteText => note.text;
        public Color GiftColor => giftFace.color;
        public bool PresentShown => present.enabled;
        public Vector2 PlayerPosition => you.Root.anchoredPosition;

        PeaceLayout Own => (PeaceLayout)layout;

        protected override TalkLayout NewLayout(float width, float height) => new PeaceLayout(width, height);

        protected override FigurePicture.ArmTurns Arms => default;

        protected override bool CanLeave => scene == Scene.Waiting && !Paid;

        protected override bool Steams => scene != Scene.Giving && base.Steams;

        public void Open(int prisoner) => Begin(prisoner, Scene.Waiting);

        // He gave up the job for nothing, so there is nothing left to choose.
        public void OpenThrown(int prisoner) => Begin(prisoner, Scene.Throwing);

        // Called once the gift is paid for and saved.
        public void Give()
        {
            if (scene != Scene.Waiting || Paid) return;
            Paid = true;
            ShowBalance();
            Say(Strings.Get(Strings.Key.PeaceForMe));
            Play(Scene.Giving);
        }

        // Before Bind it only stores the look, which the figure then wears.
        public void Wear(Look worn)
        {
            look = worn;
            if (you == null) return;
            Dress();
            if (IsOpen) Draw();
        }

        // Leaving him angry is what gets the player thrown.
        protected override void Go() => Play(Scene.Throwing);

        void Begin(int prisoner, Scene first)
        {
            Paid = answered = false;
            clock = 0f;
            scene = first;
            prop.sprite = prisonArt.inmates[prisoner - 1].prop;
            Say(Strings.Get(Strings.Key.PeaceGetOut));
            ShowWays();
            OpenFor(prisoner);
        }

        void Play(Scene next)
        {
            scene = next;
            clock = 0f;
            ShowWays();
            Draw();
        }

        public override void Step(float dt)
        {
            base.Step(dt);
            if (scene == Scene.Waiting) return;
            bool giving = scene == Scene.Giving;
            float end = giving ? GivePlay.End : ThrowPlay.End;
            clock = Mathf.Min(end, clock + dt);
            if (giving && !answered && clock >= GivePlay.AnswerAt)
            {
                answered = true;
                Say(Strings.Get(Strings.Key.PeaceComeIn));
                Marks.Show(save.Trust.Of(room));
            }
            Draw();
            if (clock < end) return;
            scene = Scene.Waiting;
            if (giving) PeaceMade?.Invoke();
            else ThrownOut?.Invoke();
        }

        // The base asks for his trust's own mood, but here the scene decides how he looks.
        protected override MoodPose? Mood(int level) => scene == Scene.Giving ? GivePlay.Him(clock) : ThrowPlay.Him(scene == Scene.Throwing ? clock : 0f);

        protected override void BuildStage()
        {
            window = ShopUi.Picture(content, "Window", art.stage_window, Color.white);
            prop = ShopUi.Picture(content, "Prop", null, Color.white);
            hallWall = ShopUi.Picture(content, "HallWall", square, view.prison.hallWall);
            hallSkirting = ShopUi.Picture(content, "HallSkirting", square, view.prison.hallSkirting);
            hallFloor = ShopUi.Picture(content, "HallFloor", square, view.prison.hallFloor);
            lamp = ShopUi.Picture(content, "Lamp", square, view.prison.lamp);
            light = ShopUi.Node(content, "Light").gameObject.AddComponent<BeamGraphic>();
            light.color = view.shop.beam;
            light.raycastTarget = false;
            light.TopShare = PeaceLayout.LightTopShare;
            bars = ShopUi.Picture(content, "Bars", square, view.prison.bars);
            doorway = ShopUi.Picture(content, "Doorway", square, view.prison.doorway);
            for (int i = 0; i < barLights.Length; i++) barLights[i] = ShopUi.Picture(content, "Bar" + i, square, view.prison.barLight);
            // On the floor before anyone stands there, so neither light lies on the other's shoes.
            Color own = view.button;
            own.a = view.shop.spot.a;
            spot = ShopUi.Picture(content, "PlayerSpot", art.ui_disc, own);
            footShadow = ShopUi.Picture(content, "PlayerShadow", art.ui_disc, view.shop.footShadow);
        }

        protected override void BuildOwn()
        {
            for (int i = 0; i < streaks.Length; i++) streaks[i] = ShopUi.Picture(content, "Streak" + i, square, view.prison.streak);
            for (int i = 0; i < dust.Length; i++) dust[i] = ShopUi.Picture(content, "Dust" + i, art.ui_disc, view.prison.dust);
            you = new FigurePicture(content, "Player", view.anim);
            Dress();
            for (int i = 0; i < stars.Length; i++) stars[i] = ShopUi.Picture(content, "Star" + i, prisonArt.sign_star, view.prison.dizzyStar);
            present = ShopUi.Picture(content, "Present", prisonArt.sign_present, Color.white);

            note = Words(content, "Note", view.shop.muted, TextAnchor.UpperCenter, Strings.Get(Strings.Key.PeaceNote));
            giftFace = ShopUi.Picture(content, "Gift", square, view.button);
            GiftButton = ShopUi.Press(giftFace, PressGift);
            giftLabel = Words(giftFace.transform, "GiftLabel", view.buttonText, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.PeaceGift));
            giftBill = ShopUi.Picture(giftFace.transform, "GiftBill", art.ui_bill, Color.white);
            giftPrice = Words(giftFace.transform, "GiftPrice", view.buttonText, TextAnchor.MiddleCenter, MoneyText.Of(save.Economy.relations.peacePrice));
            workFace = ShopUi.Picture(content, "Work", square, view.wall);
            WorkButton = ShopUi.Press(workFace, PressWork);
            workLabel = Words(workFace.transform, "WorkLabel", view.text, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.PeaceWork));
        }

        void PressGift()
        {
            if (scene == Scene.Waiting && save.CanMakePeace(room)) GiftPressed?.Invoke();
        }

        void PressWork()
        {
            if (scene == Scene.Waiting && !Paid) WorkPressed?.Invoke();
        }

        // The note and the buttons are only there while there is something to choose.
        void ShowWays()
        {
            bool choosing = scene == Scene.Waiting;
            note.gameObject.SetActive(choosing);
            giftFace.gameObject.SetActive(choosing);
            workFace.gameObject.SetActive(choosing);
        }

        // Both pictures are made here and not when he is grabbed, so the throw makes nothing.
        void Dress()
        {
            calm = art.prisoner.Dress(look);
            bool hood = false;
            foreach (OutfitArt outfit in art.prisoner.outfits)
                if (outfit.id == look.Outfit.Id) hood = outfit.coversSkin;
            frightened = calm;
            foreach (ScaredArt scared in prisonArt.scared)
                if (scared.id == look.Skin.Id) frightened = new DressedArt(calm.body.WithHead(hood ? scared.hood : scared.head), calm.layers);
            Show(calm);
        }

        void Show(DressedArt next)
        {
            drawn = next;
            you.Show(next, Facing4.Front);
        }

        protected override void PlaceOwn()
        {
            PeaceLayout own = Own;
            float unit = layout.Unit;
            PlaceAt(window, own.Window, TalkLayout.WindowUnit * unit);
            PlaceAt(prop, own.Prop, PeaceLayout.PropUnit * unit);
            ShopUi.Place(hallWall.rectTransform, own.HallWall);
            ShopUi.Place(hallSkirting.rectTransform, own.HallSkirting);
            ShopUi.Place(hallFloor.rectTransform, own.HallFloor);
            ShopUi.Place(lamp.rectTransform, own.Lamp);
            ShopUi.Place(light.rectTransform, own.Light);
            ShopUi.Place(bars.rectTransform, own.Bars);
            ShopUi.Place(doorway.rectTransform, own.Doorway);
            for (int i = 0; i < barLights.Length; i++) ShopUi.Place(barLights[i].rectTransform, own.Bar(i));
            you.Root.anchorMin = you.Root.anchorMax = you.Root.pivot = new Vector2(0f, 1f);
            you.Resize(layout.FigureUnit);

            ShopUi.Place(note, own.Note, PeaceLayout.NoteFont * unit);
            PlaceGift();
            ShopUi.Place(workFace.rectTransform, own.Work);
            ShopUi.Place(workLabel, new Box(0f, 0f, own.Work.W, own.Work.H), TalkLayout.ButtonFont * unit);
            Draw();
        }

        // The words, the bill and the price stand in one row, centred together; grey when he cannot pay.
        void PlaceGift()
        {
            float unit = layout.Unit;
            bool able = save.CanMakePeace(room);
            giftFace.color = able ? view.button : view.wall;
            GiftButton.interactable = able;
            giftLabel.color = giftPrice.color = able ? view.buttonText : view.shop.muted;
            giftBill.color = able ? Color.white : Faded(Color.white);

            Box face = Own.Gift;
            float font = TalkLayout.ButtonFont * unit;
            var whole = new Box(0f, 0f, face.W, face.H);
            ShopUi.Place(giftFace.rectTransform, face);
            ShopUi.Place(giftLabel, whole, font);
            ShopUi.Place(giftPrice, whole, font);
            float gap = PeaceLayout.GiftGap * unit;
            float bill = BillWidth(PeaceLayout.GiftBillHeight);
            float labelWidth = Measured(giftLabel);
            float priceWidth = Measured(giftPrice);
            float x = (face.W - labelWidth - gap - bill - gap - priceWidth) / 2f;
            ShopUi.Place(giftLabel, new Box(x, 0f, labelWidth, face.H), font);
            x += labelWidth + gap;
            PlaceBill(giftBill, PeaceLayout.GiftBillHeight, x + bill / 2f, face.H / 2f);
            x += bill + gap;
            ShopUi.Place(giftPrice, new Box(x, 0f, priceWidth, face.H), font);
        }

        // Puts everything where the scene has it at this moment, so a new screen size changes nothing about the time.
        void Draw()
        {
            bool throwing = scene == Scene.Throwing;
            bool giving = scene == Scene.Giving;
            PeaceLayout own = Own;
            float himX = throwing ? ThrowPlay.HimX(clock) : PeaceLayout.HimX;
            float youX = throwing ? ThrowPlay.YouX(clock) : PeaceLayout.YouX;
            Stand(own.FeetAt(himX), own.SpotAt(himX), own.ShadowAt(himX));
            Feel(Mood(0));

            DressedArt wanted = throwing && ThrowPlay.Scared(clock) ? frightened : calm;
            if (wanted != drawn) Show(wanted);
            Box feet = own.FeetAt(youX);
            you.Root.anchoredPosition = new Vector2(feet.X, -feet.Y);
            ShopUi.Place(spot.rectTransform, own.SpotAt(youX));
            ShopUi.Place(footShadow.rectTransform, own.ShadowAt(youX));
            you.Feel(throwing ? ThrowPlay.You(clock) : giving ? GivePlay.You(clock) : (MoodPose?)null);

            DrawPresent(giving, own.FeetAt(himX), feet);
            for (int i = 0; i < stars.Length; i++) DrawStar(i, throwing, feet);
            DrawAir(throwing, youX);
        }

        // In the player's hand, then on its way, then in his.
        void DrawPresent(bool shown, Box his, Box yours)
        {
            present.enabled = shown;
            if (!shown) return;
            MoodPose him = GivePlay.Him(clock);
            MoodPose me = GivePlay.You(clock);
            float unit = layout.FigureUnit;
            float passed = GivePlay.Passed(clock);
            float x = Mathf.Lerp(yours.X + me.LeftX * unit, his.X + him.RightX * unit, passed);
            float up = Mathf.Lerp(me.LeftY, him.RightY, passed) + FigureRig.SoleHeight + PeaceLayout.PresentUp;
            PlaceAt(present, new Box(x, his.Y - up * unit, 0f, 0f), PeaceLayout.PresentShare * unit);
        }

        void DrawStar(int i, bool throwing, Box feet)
        {
            float x = 0f, y = 0f;
            stars[i].enabled = throwing && ThrowPlay.Star(i, clock, out x, out y);
            if (stars[i].enabled) PlaceAt(stars[i], new Box(feet.X + x * layout.FigureUnit, feet.Y - y * layout.FigureUnit, 0f, 0f), PeaceLayout.StarUnit * layout.Unit);
        }

        // The lines of the flight and the dust of the landing.
        void DrawAir(bool throwing, float x)
        {
            float flying = throwing ? ThrowPlay.Streaks(clock) : 0f;
            for (int i = 0; i < streaks.Length; i++) DrawFading(streaks[i], view.prison.streak, flying, Own.Streak(i, x));
            float left = throwing ? ThrowPlay.Dust(clock) : 0f;
            for (int i = 0; i < dust.Length; i++) DrawFading(dust[i], view.prison.dust, left, Own.Dust(i == 0 ? -1f : 1f, x, left));
        }

        static void DrawFading(Image image, Color full, float share, Box box)
        {
            image.enabled = share > 0f;
            if (share <= 0f) return;
            full.a *= share;
            image.color = full;
            ShopUi.Place(image.rectTransform, box);
        }
    }
}
