using System;
using Hidden.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Hidden.Game
{
    // What lies over the prison: names, the balance, the four buttons and the popup for being seen; the middle takes no touch, so the stick works there.
    public sealed class HomeScreen : MonoBehaviour
    {
        // Bill widths and gaps are the concept's pixels.
        const float BalanceBillWidth = 82f;
        const float BillGap = 14f;
        const float BillUnits = 38f;
        // The rank star's art is 28 units across, its points reaching 14 from the middle.
        const float BadgeStarUnits = 28f;
        const int Buttons = HomeLayout.Buttons;
        // Where the two stand in the popup's picture, in art units from the middle.
        const float GuardX = 20f;
        const float PlayerX = 26f;
        const float AlertX = 4f;
        const float AlertY = -46f;
        // How many times faster than its whole life a pop appears and goes.
        const float PopFadesIn = 8f;
        const float PopFadesOut = 3f;
        // The note shows its marks lit this far, as the example of a prisoner who trusts the player.
        const int NoteMarksLit = 3;
        const string NoteSeparator = "\n\n";
        const int Nobody = -1;
        // How many of the layout's pixels one unit of the speech's tail is; it is drawn pointing up, so it is turned over.
        const float TailUnit = 2f;
        const float TailTurn = 180f;
        const float ShieldTurn = -45f;

        static readonly string[] NoteKeys =
            { Strings.Key.TrustNoteMarks, Strings.Key.TrustNoteUp, Strings.Key.TrustNoteDown, Strings.Key.TrustNoteAngry, Strings.Key.TrustNotePay };

        static readonly string[] RankKeys = { Strings.Key.RankNew, Strings.Key.RankHelper, Strings.Key.RankRespected, Strings.Key.RankLegend };

        [SerializeField] HiddenConfig config;
        [SerializeField] ShopArtSet art;
        [SerializeField] PrisonArtSet prisonArt;
        [SerializeField] Sprite square;
        [SerializeField] Font font;

        sealed class Tag
        {
            public Image Face;
            public Text Label;
        }

        static readonly FigurePicture.ArmTurns PlayerArms = new FigurePicture.ArmTurns(HomeLayout.PopupPlayerNearTurn, HomeLayout.PopupPlayerFarTurn);

        ViewConfig view;
        HomeLayout layout;
        RectTransform content;
        Vector2 laidOut;
        Look look = Look.Default;
        Vector2 youShown = new Vector2(float.NaN, float.NaN);
        Vec2 youAt;
        float youWidth;
        readonly Tag[] tags = new Tag[PrisonMap.Rooms];
        readonly TrustMarks[] marks = new TrustMarks[PrisonMap.Rooms];
        readonly Image[] gifts = new Image[PrisonMap.Rooms];
        readonly Text[] pops = new Text[PrisonMap.Rooms];
        readonly Outline[] popEdges = new Outline[PrisonMap.Rooms];
        // Seconds into each pop's life; negative when it is not showing.
        readonly float[] popAge = new float[PrisonMap.Rooms];
        RectTransform shield;
        // The light edge and the green face, each a flat top and a square on its corner.
        readonly Image[] shieldTops = new Image[2];
        readonly Image[] shieldTips = new Image[2];
        Tag speech;
        Image speechTail;
        Image coverFace, talkFace;
        Text coverLabel, talkLabel;
        // The friend the button names, or -1 while it is hidden.
        int coverRoom = Nobody;
        // Whom the player can talk to, or -1 while that button is hidden.
        int talkRoom = Nobody;
        // Made once, since the friend can change from one frame to the next.
        readonly string[] coverWords = new string[PrisonMap.Rooms];
        readonly string[] talkWords = new string[PrisonMap.Rooms];
        Image badgeStar;
        Text badgeName, badgePay;
        Tag you;
        readonly Button[] buttons = new Button[Buttons];
        readonly Text[] labels = new Text[Buttons];
        readonly Image[] icons = new Image[Buttons];
        Text escapeLevel;
        Image header, balanceBill, band;
        Text title, balance, hint;
        RectTransform seen, cover, panel;
        Image alert;
        Text seenTitle, seenText, okLabel;
        FigurePicture guardPicture, playerPicture;
        RectTransform note, noteCover, notePanel;
        Text noteTitle, noteWords, noteOkLabel;
        TrustMarks noteMarks;
        // A note of a few lines without marks, in the smaller panel.
        bool noteShort;
        // The frame the note opened in, so the Escape that closed what was over it does not close it too.
        int noteFrame = -1;

        public event Action EscapeRequested;
        public event Action JobsRequested;
        public event Action KitRequested;
        public event Action ShopRequested;
        public event Action CoverRequested;
        public event Action TalkRequested;
        public event Action SeenRead;

        public event Action NoteRead;

        public bool IsOpen => gameObject.activeSelf;
        public bool SeenOpen => seen.gameObject.activeSelf;
        public bool NoteOpen => note != null && note.gameObject.activeSelf;
        public Button EscapeButton => buttons[0];
        public Button JobsButton => buttons[1];
        public Button KitButton => buttons[2];
        public Button ShopButton => buttons[3];
        public Button OkButton { get; private set; }
        public Transform SeenCover => cover;
        public Transform NoteCover => noteCover;
        public Button NoteOkButton { get; private set; }
        public TrustMarks NoteMarks => noteMarks;
        public string NoteTitleText => noteTitle.text;
        public string NoteText => noteWords.text;
        // Who is telling the guard, or -1.
        public int SpeechRoom { get; private set; } = Nobody;
        public bool CoverShown => coverRoom != Nobody;
        public string CoverText => coverLabel.text;
        public Button CoverButton { get; private set; }
        public bool ShieldShown => shield.gameObject.activeSelf;
        public bool TalkShown => talkRoom != Nobody;
        public string TalkText => talkLabel.text;
        public Button TalkButton { get; private set; }
        // A button stands in the row over the four, so a finger there is not for the stick.
        public bool HelperShown => CoverShown || TalkShown;
        public string TitleText => title.text;
        public string BalanceText => balance.text;
        public string HintText => hint.text;
        public string EscapeLevelText => escapeLevel.text;
        public string SeenTitleText => seenTitle.text;
        public string SeenText => seenText.text;
        public string YouText => you.Label.text;
        public string BadgeText => badgeName.text;
        public string BadgePayText => badgePay.text;
        public Color BadgeStarColor => badgeStar.color;
        public Vector2 YouPosition => you.Face.rectTransform.anchoredPosition;

        public string TagText(int room) => tags[room].Label.text;

        // Null for the player's own cell, which has none.
        public TrustMarks Marks(int room) => marks[room];

        public bool PopShown(int room) => popAge[room] >= 0f;

        public string PopText(int room) => pops[room].text;

        public Color PopColor(int room) => pops[room].color;

        public Vector2 PopPosition(int room) => pops[room].rectTransform.anchoredPosition;

        public void Bind()
        {
            view = config.view;
            ViewUtil.DiscardChildren(transform);
            laidOut = Vector2.zero;
            layout = null;
            for (int room = 0; room < popAge.Length; room++) popAge[room] = -1f;
            youShown = new Vector2(float.NaN, float.NaN);
            Build();
        }

        public void Wear(Look next)
        {
            look = next;
            if (playerPicture != null) playerPicture.Show(art.prisoner.Dress(look), Facing4.Front, null, PlayerArms);
        }

        // Made for a change of what he has promised, never per frame, since it makes a string.
        public void ShowHint(string words) => hint.text = words;

        public void ShowMoney(int amount)
        {
            if (balance == null) return;
            balance.text = MoneyText.Of(amount);
            PlaceBalanceBill();
        }

        public void Show()
        {
            gameObject.SetActive(true);
            Relayout();
        }

        public void Hide() => gameObject.SetActive(false);

        // Whose request was lost, whose thing he carried and whose trust fell, or -1 for each; made for the popup opening, never per frame, since it makes a string.
        public void ShowSeen(int lost, int carriedFor = -1, int letDown = -1)
        {
            string words = lost > 0 ? Strings.Get(Strings.Key.SeenLost, Roster.Name(lost))
                : carriedFor > 0 ? Strings.Get(Strings.Key.SeenCarrying, Roster.Name(carriedFor))
                : Strings.Get(Strings.Key.SeenNothing);
            if (letDown > 0) words += " " + Strings.Get(Strings.Key.SeenLetDown, Roster.Name(letDown));
            seenText.text = words;
            seen.gameObject.SetActive(true);
        }

        // A present beside his marks while he gives the player what he is good at.
        public void ShowSkill(int room, bool gives)
        {
            if (gifts[room] != null) gifts[room].enabled = gives;
        }

        public bool SkillShown(int room) => gifts[room] != null && gifts[room].enabled;

        public void ShowTrust(int room, int trust)
        {
            if (marks[room] == null) return;
            marks[room].Show(trust);
        }

        // A +1 or -1 floats up from his feet; a new one starts over.
        public void Pop(int room, int change)
        {
            if (room < 1 || change == 0) return;
            Text pop = pops[room];
            pop.text = Strings.Get(change > 0 ? Strings.Key.TrustUp : Strings.Key.TrustDown);
            pop.color = change > 0 ? view.prison.trustUp : view.prison.trustDown;
            pop.gameObject.SetActive(true);
            popAge[room] = 0f;
            PlacePop(room);
        }

        // Time for the pops; the controller gives none while a popup or a screen is over them.
        public void StepPops(float dt)
        {
            for (int room = 1; room < pops.Length; room++)
            {
                if (popAge[room] < 0f) continue;
                popAge[room] += dt;
                if (popAge[room] >= view.prison.popSeconds)
                {
                    popAge[room] = -1f;
                    pops[room].gameObject.SetActive(false);
                    continue;
                }
                PlacePop(room);
            }
        }

        // The rank's star and name, and what the prisoners pay more for it; a rank past the last is the last.
        public void ShowRank(int rank, int percent)
        {
            rank = Mathf.Clamp(rank, 0, RankKeys.Length - 1);
            badgeStar.color = view.prison.rankStars[Mathf.Min(rank, view.prison.rankStars.Length - 1)];
            badgeName.text = Strings.Get(RankKeys[rank]);
            badgePay.text = percent > 0 ? Strings.Get(Strings.Key.RankPays, percent) : Strings.Get(Strings.Key.RankNormal);
            badgePay.color = percent > 0 ? view.prison.trustUp : view.shop.muted;
        }

        // The sign of a day on which nobody tells the guard.
        public void ShowShield(bool shown) => shield.gameObject.SetActive(shown);

        public void HideSeen() => seen.gameObject.SetActive(false);

        // The bubble over a prisoner at his bars, or -1 for none.
        public void ShowSpeech(int room)
        {
            if (room == SpeechRoom) return;
            SpeechRoom = room;
            speech.Face.gameObject.SetActive(room != Nobody);
            PlaceSpeech();
        }

        // The button that asks this friend for help, or -1 while nobody can.
        public void ShowCover(int room)
        {
            if (room == coverRoom) return;
            coverRoom = room;
            CoverButton.gameObject.SetActive(CoverShown);
            if (CoverShown) coverLabel.text = coverWords[room];
            PlaceHelpers();
        }

        // The button that talks to the friend beside the player, or -1 while there is nothing to talk about.
        public void ShowTalk(int room)
        {
            if (room == talkRoom) return;
            talkRoom = room;
            TalkButton.gameObject.SetActive(TalkShown);
            if (TalkShown) talkLabel.text = talkWords[room];
            PlaceHelpers();
        }

        // What trust is; it opens over the prison until the player reads it.
        public void ShowNote() => OpenNote(false, Strings.Get(Strings.Key.TrustNoteTitle), Array.ConvertAll(NoteKeys, key => Strings.Get(key)));

        // Something else he reads once; it makes strings, so never per frame.
        public void ShowNote(string heading, params string[] paragraphs) => OpenNote(true, heading, paragraphs);

        void OpenNote(bool shortOne, string heading, string[] paragraphs)
        {
            noteShort = shortOne;
            noteTitle.text = heading;
            noteWords.text = string.Join(NoteSeparator, paragraphs);
            noteMarks.Root.gameObject.SetActive(!shortOne);
            if (layout != null) PlaceNote();
            noteFrame = Time.frameCount;
            note.gameObject.SetActive(true);
        }

        public void HideNote() => note.gameObject.SetActive(false);

        // Only moves the tag; its size is measured when the screen is laid out.
        public void MoveYou(Vec2 feet)
        {
            youAt = feet;
            if (layout == null) return;
            Box box = layout.You(feet.X, feet.Y, youWidth);
            var at = new Vector2(box.X, -box.Y);
            if (at == youShown) return;
            youShown = at;
            you.Face.rectTransform.anchoredPosition = at;
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (SeenOpen) Read();
                else if (NoteOpen && Time.frameCount != noteFrame) ReadNote();
            }
            if (content.rect.size != laidOut) Relayout();
        }

        void Read()
        {
            HideSeen();
            SeenRead?.Invoke();
        }

        void ReadNote()
        {
            if (!NoteOpen) return;
            HideNote();
            NoteRead?.Invoke();
        }

        void Build()
        {
            content = ShopUi.Stretched(transform, "SafeArea");
            content.gameObject.AddComponent<SafeAreaFitter>();

            // Only the band under the prison is solid, so a thumb in the middle reaches the stick.
            band = ShopUi.Picture(content, "Band", square, view.background);
            header = ShopUi.Picture(content, "Header", square, view.topBar);
            title = ShopUi.Words(content, "Title", font, view.text, TextAnchor.MiddleLeft, Strings.Get(Strings.Key.Prison));
            ShopUi.ShrinkToFit(title);
            balance = ShopUi.Words(content, "Balance", font, view.kit.money, TextAnchor.MiddleRight);
            balanceBill = ShopUi.Picture(content, "BalanceBill", art.ui_bill, Color.white);

            for (int room = 0; room < tags.Length; room++)
                tags[room] = NewTag("Tag" + room, room == 0 ? view.button : view.prison.tag, room == 0 ? view.buttonText : view.text,
                    Strings.Get(room == 0 ? Strings.Key.PrisonYourCell : Roster.NameKeys[room]));
            BuildShield();
            you = NewTag("You", view.button, view.buttonText, Strings.Get(Strings.Key.PrisonYou));
            for (int room = 1; room < marks.Length; room++)
            {
                marks[room] = new TrustMarks(content, "Marks" + room, prisonArt.sign_mark, square, view, view.prison.tag);
                gifts[room] = ShopUi.Picture(content, "Gift" + room, prisonArt.sign_present, Color.white);
                gifts[room].enabled = false;
            }

            speech = NewTag("Speech", view.text, view.background, Strings.Get(Strings.Key.SnitchSays));
            speechTail = ShopUi.Picture(speech.Face.transform, "Tail", prisonArt.sign_pointer, Color.white);
            speechTail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, TailTurn);
            speech.Face.gameObject.SetActive(false);
            SpeechRoom = Nobody;

            badgeStar = ShopUi.Picture(content, "BadgeStar", prisonArt.sign_star, view.prison.rankStars[0]);
            badgeName = ShopUi.Words(content, "BadgeName", font, view.text, TextAnchor.MiddleLeft);
            ShopUi.ShrinkToFit(badgeName);
            badgePay = ShopUi.Words(content, "BadgePay", font, view.shop.muted, TextAnchor.MiddleLeft);
            ShopUi.ShrinkToFit(badgePay);
            ShowRank(0, 0);

            hint = ShopUi.Words(content, "Hint", font, view.shop.muted, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.PrisonHint));
            ShopUi.ShrinkToFit(hint);

            buttons[0] = NewButton(0, view.button, view.buttonText, Strings.Get(Strings.Key.Escape), () => EscapeRequested?.Invoke(), null);
            escapeLevel = ShopUi.Words(buttons[0].transform, "EscapeLevel", font, view.buttonText, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.ChooseALevel));
            ShopUi.ShrinkToFit(escapeLevel);
            labels[0].name = "EscapeLabel";
            buttons[1] = NewButton(1, view.wallFront, view.text, Strings.Get(Strings.Key.Jobs), () => JobsRequested?.Invoke(), prisonArt.Job(JobCatalogue.Laundry));
            buttons[2] = NewButton(2, view.wallFront, view.text, Strings.Get(Strings.Key.EscapeKit), () => KitRequested?.Invoke(), art.kit_bottle);
            buttons[3] = NewButton(3, view.wallFront, view.text, Strings.Get(Strings.Key.Shop), () => ShopRequested?.Invoke(), prisonArt.clothes_prisoners);
            for (int i = 1; i < Buttons; i++) labels[i].name = "ButtonLabel" + i;

            for (int room = 1; room < coverWords.Length; room++)
            {
                coverWords[room] = Strings.Get(Strings.Key.CoverAsk, Roster.Name(room));
                talkWords[room] = Strings.Get(Strings.Key.TalkTo, Roster.Name(room));
            }
            CoverButton = BuildHelper("CoverButton", view.prison.trustUp, () => CoverRequested?.Invoke(), out coverFace, out coverLabel);
            TalkButton = BuildHelper("TalkButton", view.text, () => TalkRequested?.Invoke(), out talkFace, out talkLabel);
            coverRoom = talkRoom = Nobody;

            // Above the prison and the marks, under the popup.
            for (int room = 1; room < pops.Length; room++)
            {
                pops[room] = ShopUi.Words(content, "Pop" + room, font, view.prison.trustUp, TextAnchor.MiddleCenter);
                pops[room].fontStyle = FontStyle.Bold;
                popEdges[room] = pops[room].gameObject.AddComponent<Outline>();
                popEdges[room].effectColor = view.prison.popEdge;
                pops[room].gameObject.SetActive(false);
            }

            BuildSeen();
            BuildNote();
        }

        // Under the player's own tag, which passes over it on the way out.
        void BuildShield()
        {
            shield = ShopUi.Node(content, "Shield");
            for (int i = 0; i < shieldTops.Length; i++)
            {
                Color color = i == 0 ? view.text : view.button;
                shieldTops[i] = ShopUi.Picture(shield, "Top" + i, square, color);
                shieldTips[i] = ShopUi.Picture(shield, "Tip" + i, square, color);
                shieldTips[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, ShieldTurn);
            }
            shield.gameObject.SetActive(false);
        }

        // One of the two buttons between the hint and the four; hidden until there is somebody to name.
        Button BuildHelper(string name, Color words, UnityEngine.Events.UnityAction pressed, out Image face, out Text label)
        {
            Image tap = ShopUi.Picture(content, name, square, Color.clear);
            Button button = ShopUi.Press(tap, pressed);
            face = ShopUi.Picture(tap.transform, "Face", square, view.wallFront);
            label = ShopUi.Words(face.transform, "Label", font, words, TextAnchor.MiddleCenter);
            ShopUi.Stretch(label.rectTransform);
            ShopUi.ShrinkToFit(label);
            tap.gameObject.SetActive(false);
            return button;
        }

        Tag NewTag(string name, Color face, Color text, string words)
        {
            var tag = new Tag { Face = ShopUi.Picture(content, name, square, face) };
            tag.Label = ShopUi.Words(tag.Face.transform, "Label", font, text, TextAnchor.MiddleCenter, words);
            ShopUi.Stretch(tag.Label.rectTransform);
            ShopUi.ShrinkToFit(tag.Label);
            return tag;
        }

        Button NewButton(int index, Color face, Color textColor, string words, UnityEngine.Events.UnityAction pressed, Sprite icon)
        {
            Image image = ShopUi.Picture(content, "Button" + index, square, face);
            Button button = ShopUi.Press(image, pressed);
            labels[index] = ShopUi.Words(image.transform, "Label", font, textColor, TextAnchor.MiddleCenter, words);
            ShopUi.ShrinkToFit(labels[index]);
            if (icon != null) icons[index] = ShopUi.Picture(image.transform, "Icon", icon, Color.white);
            return button;
        }

        void BuildSeen()
        {
            // Last, so it covers every button; the cover takes every touch the popup does not use.
            seen = ShopUi.Stretched(content, "Seen");
            cover = NewCover(seen);
            panel = ShopUi.Picture(seen, "Popup", square, view.wallFront).rectTransform;
            guardPicture = new FigurePicture(panel, "Guard", view.anim);
            playerPicture = new FigurePicture(panel, "Player", view.anim);
            guardPicture.Show(DressedArt.Plain(prisonArt.officer), Facing4.Front, null,
                new FigurePicture.ArmTurns(HomeLayout.PopupGuardNearTurn, HomeLayout.PopupGuardFarTurn));
            playerPicture.Show(art.prisoner.Dress(look), Facing4.Front, null, PlayerArms);
            alert = ShopUi.Picture(panel, "Alert", prisonArt.sign_alert, Color.white);
            seenTitle = NewTitle(panel, "SeenTitle", Strings.Key.SeenTitle);
            seenText = ShopUi.Words(panel, "SeenText", font, view.shop.muted, TextAnchor.UpperCenter);
            ShopUi.ShrinkToFit(seenText);
            OkButton = NewOk(panel, Read, out okLabel);
            seen.gameObject.SetActive(false);
        }

        // After the popup, so it covers that too; it is over the popup's place, never under it.
        void BuildNote()
        {
            note = ShopUi.Stretched(content, "Note");
            noteCover = NewCover(note);
            notePanel = ShopUi.Picture(note, "Panel", square, view.wallFront).rectTransform;
            noteMarks = new TrustMarks(notePanel, "NoteMarks", prisonArt.sign_mark, square, view, view.wallFront);
            noteMarks.Show(NoteMarksLit);
            noteTitle = NewTitle(notePanel, "NoteTitle", Strings.Key.TrustNoteTitle);
            noteWords = ShopUi.Words(notePanel, "NoteText", font, view.shop.muted, TextAnchor.MiddleCenter);
            ShopUi.ShrinkToFit(noteWords);
            NoteOkButton = NewOk(notePanel, ReadNote, out noteOkLabel);
            note.gameObject.SetActive(false);
        }

        RectTransform NewCover(Transform parent)
        {
            Image dim = ShopUi.Picture(parent, "Cover", square, new Color(view.prison.dim.r, view.prison.dim.g, view.prison.dim.b, view.prison.dimAlpha));
            dim.raycastTarget = true;
            return dim.rectTransform;
        }

        Text NewTitle(Transform parent, string name, string key)
        {
            Text words = ShopUi.Words(parent, name, font, view.text, TextAnchor.MiddleCenter, Strings.Get(key));
            ShopUi.ShrinkToFit(words);
            return words;
        }

        Button NewOk(Transform parent, UnityEngine.Events.UnityAction pressed, out Text label)
        {
            Image ok = ShopUi.Picture(parent, "Ok", square, view.button);
            Button button = ShopUi.Press(ok, pressed);
            label = ShopUi.Words(ok.transform, "Label", font, view.buttonText, TextAnchor.MiddleCenter, Strings.Get(Strings.Key.Ok));
            ShopUi.Stretch(label.rectTransform);
            ShopUi.ShrinkToFit(label);
            return button;
        }

        // Public for the frame capture, which has no frames in which a new screen size would be noticed.
        public void Relayout()
        {
            laidOut = content.rect.size;
            layout = new HomeLayout(laidOut.x, laidOut.y);
            float unit = layout.Unit;
            Vector2 screen = ((RectTransform)transform).rect.size;

            // The header's colour goes on above the safe area, up behind a cutout.
            ShopUi.Place(header.rectTransform, new Box(0f, -screen.y, layout.Header.W, screen.y + layout.Header.H));
            Box block = layout.Block;
            ShopUi.Place(band.rectTransform, new Box(-screen.x, block.Bottom, laidOut.x + 2f * screen.x, laidOut.y - block.Bottom + screen.y));
            ShopUi.Place(title, layout.Title, HomeLayout.TitleFont * unit);
            ShopUi.Place(balance, layout.Balance, HomeLayout.BalanceFont * unit);
            ShopUi.Place(hint, layout.Hint, HomeLayout.HintFont * unit);

            for (int room = 0; room < tags.Length; room++) PlaceTag(tags[room], layout.Tag(room, TextWidth(tags[room])));
            youWidth = TextWidth(you);
            ShopUi.Place(you.Face.rectTransform, layout.You(youAt.X, youAt.Y, youWidth));
            youShown = new Vector2(float.NaN, float.NaN);
            MoveYou(youAt);

            ShopUi.Place(shield, layout.Shield);
            for (int i = 0; i < shieldTops.Length; i++)
            {
                ShopUi.Place(shieldTops[i].rectTransform, layout.ShieldTop(i > 0));
                ShopUi.Place(shieldTips[i].rectTransform, layout.ShieldTip(i > 0));
            }
            PlaceBadge();
            for (int room = 1; room < marks.Length; room++) PlaceMarks(room);
            // Only here, since a new edge draws the words anew, while moving and fading them does not.
            float edge = HomeLayout.PopEdge / 2f * HomeLayout.PopFont * unit;
            for (int room = 1; room < pops.Length; room++)
            {
                popEdges[room].effectDistance = new Vector2(edge, -edge);
                PlacePop(room);
            }

            PlaceSpeech();
            for (int i = 0; i < Buttons; i++) PlaceButton(i);
            PlaceHelpers();
            PlaceSeen();
            PlaceNote();
            PlaceBalanceBill();
        }

        void PlaceBadge()
        {
            float unit = layout.Unit;
            Box star = layout.BadgeStar;
            Rect parent = content.rect;
            ShopUi.Fit(badgeStar, star.W / BadgeStarUnits, star.X + star.W / 2f - parent.width / 2f, parent.height / 2f - (star.Y + star.H / 2f));
            ShopUi.Place(badgeName, layout.BadgeName, HomeLayout.BadgeNameFont * unit);
            ShopUi.Place(badgePay, layout.BadgePay, HomeLayout.BadgePayFont * unit);
        }

        void PlaceMarks(int room)
        {
            Box row = layout.Marks(room, TextWidth(tags[room]));
            marks[room].Place(row.X, row.Y + row.H / 2f, HomeLayout.MarkWidth * layout.Unit, row.H, HomeLayout.MarkPitch * layout.Unit, layout.Unit);
            Box gift = layout.Gift(room, TextWidth(tags[room]));
            Rect parent = content.rect;
            ShopUi.Fit(gifts[room], gift.W / HomeLayout.GiftArtUnits, gift.X + gift.W / 2f - parent.width / 2f, parent.height / 2f - (gift.Y + gift.H / 2f));
        }

        // Moves a showing pop to where its age puts it; a hidden one only keeps its size and font.
        void PlacePop(int room)
        {
            if (layout == null) return;
            float age = Mathf.Max(0f, popAge[room]);
            float u = age / view.prison.popSeconds;
            ShopUi.Place(pops[room], layout.Pop(room, u), HomeLayout.PopFont * layout.Unit);
            pops[room].canvasRenderer.SetAlpha(Mathf.Clamp01(Mathf.Min((1f - u) * PopFadesOut, u * PopFadesIn)));
        }

        float TextWidth(Tag tag)
        {
            tag.Label.fontSize = tag.Label.resizeTextMaxSize = Mathf.RoundToInt(HomeLayout.TagFont * layout.Unit);
            tag.Label.resizeTextMinSize = tag.Label.fontSize / 2;
            return tag.Label.preferredWidth;
        }

        void PlaceTag(Tag tag, Box box)
        {
            ShopUi.Place(tag.Face.rectTransform, box);
            tag.Label.fontSize = tag.Label.resizeTextMaxSize = Mathf.RoundToInt(HomeLayout.TagFont * layout.Unit);
            tag.Label.resizeTextMinSize = tag.Label.fontSize / 2;
        }

        void PlaceSpeech()
        {
            if (layout == null || SpeechRoom == Nobody) return;
            Box box = layout.Speech(SpeechRoom, TextWidth(speech));
            PlaceTag(speech, box);
            ShopUi.Fit(speechTail, TailUnit * layout.Unit, layout.SpeechTailX(SpeechRoom) - box.X - box.W / 2f, -box.H / 2f);
        }

        // Each takes the whole row alone and half of it beside the other.
        void PlaceHelpers()
        {
            if (layout == null) return;
            bool both = CoverShown && TalkShown;
            PlaceHelper(CoverButton, coverFace, coverLabel, both ? layout.CoverTapHalf : layout.CoverTap, both ? layout.CoverFaceHalf : layout.CoverFace);
            PlaceHelper(TalkButton, talkFace, talkLabel, both ? layout.TalkTapHalf : layout.CoverTap, both ? layout.TalkFaceHalf : layout.CoverFace);
        }

        void PlaceHelper(Button button, Image face, Text label, Box tap, Box drawn)
        {
            ShopUi.Place((RectTransform)button.transform, tap);
            ShopUi.Place(face.rectTransform, new Box(drawn.X - tap.X, drawn.Y - tap.Y, drawn.W, drawn.H));
            label.fontSize = label.resizeTextMaxSize = Mathf.RoundToInt(HomeLayout.CoverFont * layout.Unit);
            label.resizeTextMinSize = label.fontSize / 2;
        }

        void PlaceButton(int i)
        {
            float unit = layout.Unit;
            Box box = layout.Button(i);
            ShopUi.Place((RectTransform)buttons[i].transform, box);
            Text label = labels[i];
            if (i == 0)
            {
                ShopUi.Place(label, layout.EscapeLabel, HomeLayout.EscapeFont * unit);
                ShopUi.Place(escapeLevel, layout.EscapeLevel, HomeLayout.LevelFont * unit);
                return;
            }
            ShopUi.Place(label, layout.ButtonLabel, HomeLayout.ButtonFont * unit);
            Box icon = layout.ButtonIcon;
            ShopUi.Fit(icons[i], unit * HomeLayout.IconPixels / HomeLayout.IconArtUnits, 0f, box.H / 2f - icon.Y - icon.H / 2f);
        }

        void PlaceSeen()
        {
            float unit = layout.Unit;
            PlaceCover(cover);
            Box popup = layout.Popup;
            ShopUi.Place(panel, popup);
            ShopUi.Place(seenTitle, layout.PopupTitle, HomeLayout.PopupTitleFont * unit);
            ShopUi.Place(seenText, layout.PopupText, HomeLayout.PopupTextFont * unit);
            PlaceOk(OkButton, okLabel, layout.PopupOk);

            float art = HomeLayout.PopupArtUnit * unit;
            PlaceFigure(guardPicture, layout.PopupArt(-GuardX, HomeLayout.PopupFeetY), art);
            PlaceFigure(playerPicture, layout.PopupArt(PlayerX, HomeLayout.PopupFeetY), art);
            Box sign = layout.PopupArt(AlertX, AlertY);
            ShopUi.Fit(alert, art, sign.X - popup.W / 2f, popup.H / 2f - sign.Y);
        }

        void PlaceNote()
        {
            float unit = layout.Unit;
            PlaceCover(noteCover);
            ShopUi.Place(notePanel, noteShort ? layout.ShortNote : layout.Note);
            ShopUi.Place(noteTitle, noteShort ? layout.ShortNoteTitle : layout.NoteTitle, HomeLayout.PopupTitleFont * unit);
            ShopUi.Place(noteWords, noteShort ? layout.ShortNoteText : layout.NoteText, HomeLayout.PopupTextFont * unit);
            PlaceOk(NoteOkButton, noteOkLabel, noteShort ? layout.ShortNoteOk : layout.NoteOk);
            Box row = layout.NoteMarks;
            noteMarks.Place(row.X, row.Y + row.H / 2f, HomeLayout.MarkWidth * HomeLayout.NoteMarkScale * unit, row.H, HomeLayout.MarkPitch * HomeLayout.NoteMarkScale * unit, unit);
        }

        void PlaceCover(RectTransform dim)
        {
            Vector2 screen = ((RectTransform)transform).rect.size;
            ShopUi.Place(dim, new Box(-screen.x, -screen.y, laidOut.x + 2f * screen.x, laidOut.y + 2f * screen.y));
        }

        void PlaceOk(Button ok, Text label, Box box)
        {
            ShopUi.Place((RectTransform)ok.transform, box);
            label.fontSize = label.resizeTextMaxSize = Mathf.RoundToInt(HomeLayout.PopupOkFont * layout.Unit);
            label.resizeTextMinSize = label.fontSize / 2;
        }

        static void PlaceFigure(FigurePicture figure, Box feet, float unit)
        {
            figure.Root.anchorMin = figure.Root.anchorMax = figure.Root.pivot = new Vector2(0f, 1f);
            figure.Root.anchoredPosition = new Vector2(feet.X, -feet.Y);
            figure.Resize(unit);
        }

        void PlaceBalanceBill()
        {
            if (layout == null) return;
            float unit = layout.Unit;
            Box box = layout.Balance;
            Rect parent = ((RectTransform)balanceBill.transform.parent).rect;
            float x = box.Right - balance.preferredWidth - (BillGap + BalanceBillWidth / 2f) * unit;
            ShopUi.Fit(balanceBill, BalanceBillWidth / BillUnits * unit, x - parent.width / 2f, parent.height / 2f - (box.Y + box.H / 2f));
        }
    }
}
