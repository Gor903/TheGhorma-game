using UnityEngine;
using UnityEngine.UI;

namespace Hidden.Game
{
    // The prisoner standing still, drawn on the canvas with the same rig as in the level; the root is the floor between his feet.
    public sealed class FigurePicture
    {
        // Upright, with the arms straight down.
        public static readonly FigurePose Pose = new FigurePose(armSpread: 0f);

        const int PictureCount = FigureRig.PartCount + WearRig.LayerCount;

        // The pieces, then the watch on that wrist.
        const int ChainImageCount = ChainRig.PieceCount + 1;

        readonly AnimConfig anim;
        // The body parts, then the worn layers; the lens slot stays empty, since only an officer has a torch.
        readonly Image[] images = new Image[PictureCount];
        readonly int[] orders = new int[PictureCount];
        readonly PartPlacement[] body = new PartPlacement[FigureRig.PartCount];
        // One fewer than the slots, for the lens.
        readonly Transform[] places = new Transform[PictureCount - 1];
        DressedArt dressed;
        Facing4 facing;
        FigurePose shown = Pose;
        ArmTurns? turns;
        float unit = 1f;
        // The hand with The Ghorma, over everything else; made when first played with.
        readonly ChainRig chain = new ChainRig();
        readonly int[] sortedChain = new int[ChainImageCount];
        readonly Transform[] chainPlaces = new Transform[ChainImageCount];
        RectTransform chainRoot;
        Image[] chainImages;
        float playSeconds = -1f;
        // The face and the bent arms, over everything else as well; made when first felt.
        readonly MoodRig mood = new MoodRig();
        RectTransform moodRoot;
        Image[] moodImages;
        MoodPose? felt;

        // How far each arm swings out sideways, in degrees; positive is toward the screen's right, so a hand held out to the left is negative.
        public readonly struct ArmTurns
        {
            public readonly float Near;
            public readonly float Far;

            public ArmTurns(float near, float far)
            {
                Near = near;
                Far = far;
            }
        }

        public RectTransform Root { get; }

        public FigurePicture(Transform parent, string name, AnimConfig anim)
        {
            this.anim = anim;
            Root = ShopUi.Node(parent, name);
            Root.sizeDelta = Vector2.zero;
            for (int i = 0; i < PictureCount; i++)
            {
                if (i == (int)FigurePart.Lens) continue;
                string part = i < FigureRig.PartCount ? ((FigurePart)i).ToString() : ((WearLayer)(i - FigureRig.PartCount)).ToString();
                images[i] = ShopUi.Picture(Root, part, null, Color.white);
            }
        }

        public void Show(DressedArt dressed, Facing4 facing, FigurePose? pose = null, ArmTurns? armTurns = null)
        {
            this.dressed = dressed;
            this.facing = facing;
            turns = armTurns;
            shown = pose ?? Pose;
            Draw();
        }

        // He plays with it whenever he wears it and is seen from the front in his plain pose.
        public bool Plays => playSeconds >= 0f && dressed?.chain != null && facing == Facing4.Front && !turns.HasValue && !felt.HasValue;

        // Moves the trick to a moment; negative leaves the chain hanging from his hand.
        public void Play(float seconds)
        {
            playSeconds = seconds;
            if (dressed?.chain != null) Draw();
        }

        // Null is his plain face and arms. A man without moods of his own only moves his body and aims his straight arms.
        public void Feel(MoodPose? pose)
        {
            felt = pose;
            if (dressed != null) Draw();
        }

        // Canvas units per art unit.
        public void Resize(float unit)
        {
            this.unit = unit;
            if (dressed != null) Draw();
        }

        void Draw()
        {
            FigureRig.Solve(shown, facing, anim, body);
            if (turns.HasValue)
            {
                body[(int)FigurePart.NearArm].Rotation = turns.Value.Near;
                body[(int)FigurePart.FarArm].Rotation = turns.Value.Far;
            }
            bool feels = felt.HasValue && facing == Facing4.Front;
            bool face = feels && dressed.mood != null;
            bool bent = face && felt.Value.Arms;
            if (feels) mood.Solve(felt.Value, body, face, face ? dressed.mood.browUp : 0f);
            bool plays = Plays;
            if (plays) chain.Solve(playSeconds, playSeconds / anim.chainRaiseSeconds, body);
            FigurePart[] ranks = FigureRig.DrawOrder(facing);
            HeadKind head = FigureRig.HeadSprite(facing, shown.HeadTurn, out _);
            for (int rank = 0; rank < ranks.Length; rank++)
            {
                int part = (int)ranks[rank];
                orders[part] = rank * WearRig.OrdersPerPart;
                if (images[part] == null) continue;
                Sprite sprite = dressed.body.Part(ranks[rank], facing, head);
                if (plays && ranks[rank] == FigurePart.Head) sprite = dressed.chain.head;
                if (plays && ranks[rank] == FigurePart.FarArm) sprite = null;
                if (face && ranks[rank] == FigurePart.Head) sprite = dressed.mood.head;
                if (bent && MoodRig.Replaces(ranks[rank])) sprite = null;
                Put(images[part], sprite, body[part]);
            }
            for (int i = 0; i < WearRig.LayerCount; i++)
            {
                var layer = (WearLayer)i;
                int index = FigureRig.PartCount + i;
                // The bent arm has a picture of its own for a watch.
                bool seen = WearRig.TryView(layer, facing, shown.HeadTurn, out HeadKind view) && !(plays && WearRig.PartOf(layer, facing) == FigurePart.FarArm)
                    && !(bent && MoodRig.Replaces(WearRig.PartOf(layer, facing)));
                orders[index] = orders[(int)WearRig.PartOf(layer, facing)] + WearRig.OrderOffset(layer);
                Put(images[index], seen ? dressed.layers[i].In(view) : null, WearRig.Place(layer, facing, view, body));
            }
            Sort();
            DrawChain(plays);
            DrawMood(face);
        }

        void DrawMood(bool face)
        {
            if (moodRoot != null) moodRoot.gameObject.SetActive(face);
            if (!face) return;
            if (moodRoot == null)
            {
                moodRoot = ShopUi.Node(Root, "Mood");
                moodRoot.sizeDelta = Vector2.zero;
                moodImages = new Image[MoodRig.PieceCount];
                // The pieces are listed in the order they are painted.
                for (int i = 0; i < moodImages.Length; i++) moodImages[i] = ShopUi.Picture(moodRoot, ((MoodPiece)i).ToString(), null, Color.white);
            }
            MoodPose pose = felt.Value;
            for (int i = 0; i < moodImages.Length; i++)
            {
                var piece = (MoodPiece)i;
                Put(moodImages[i], mood.Draws(piece, pose) ? dressed.mood.Of(piece, mood) : null, mood.Places[i]);
                moodImages[i].color = dressed.mood.ColorOf(piece, mood);
            }
        }

        void DrawChain(bool plays)
        {
            if (chainRoot != null) chainRoot.gameObject.SetActive(plays);
            if (!plays) return;
            if (chainRoot == null)
            {
                chainRoot = ShopUi.Node(Root, "Chain");
                chainRoot.sizeDelta = Vector2.zero;
                chainImages = new Image[ChainImageCount];
                for (int i = 0; i < chainImages.Length; i++) chainImages[i] = ShopUi.Picture(chainRoot, "Piece" + i, null, Color.white);
            }
            bool moved = false;
            for (int i = 0; i < chainImages.Length; i++)
            {
                bool watch = i == ChainRig.PieceCount;
                Put(chainImages[i], watch ? dressed.layers[(int)WearLayer.LeftWrist].Front : dressed.chain.pieces[i], watch ? chain.Wrist : chain.Places[i]);
                int order = watch ? ChainRig.WristOrder : chain.Orders[i];
                moved |= sortedChain[i] != order;
                sortedChain[i] = order;
            }
            // Only when a node has gone over the fingers, since moving children makes the canvas rebuild.
            if (!moved) return;
            for (int i = 0; i < chainImages.Length; i++)
            {
                int place = 0;
                for (int j = 0; j < chainImages.Length; j++)
                    if (sortedChain[j] < sortedChain[i]) place++;
                chainPlaces[place] = chainImages[i].transform;
            }
            for (int i = 0; i < chainPlaces.Length; i++) chainPlaces[i].SetSiblingIndex(i);
        }

        void Put(Image image, Sprite sprite, PartPlacement p)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;
            ShopUi.Fit(image, unit, p.X * unit, p.Y * unit);
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
            image.rectTransform.localScale = new Vector3(p.ScaleX, p.ScaleY, 1f);
        }

        // A canvas draws its children in order, so the rig's sorting numbers become places in the list.
        void Sort()
        {
            for (int i = 0; i < PictureCount; i++)
            {
                if (images[i] == null) continue;
                int place = 0;
                for (int j = 0; j < PictureCount; j++)
                    if (images[j] != null && (orders[j] < orders[i] || orders[j] == orders[i] && j < i)) place++;
                places[place] = images[i].transform;
            }
            for (int i = 0; i < places.Length; i++) places[i].SetSiblingIndex(i);
        }
    }
}
