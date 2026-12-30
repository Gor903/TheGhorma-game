using System;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The prison home drawn in the world with the level's own figures and zones; it reads the sim and never changes it.
    public sealed class PrisonView : MonoBehaviour
    {
        const float FaceDown = -90f;
        const float FaceRight = 0f;
        const float FaceLeft = 180f;
        const float MovedEpsilon = 1e-4f;
        // A move this far in one frame is a jump, such as being sent home, and is not drawn as a run.
        const float JumpCells = 1f;
        const int NoiseLines = 3;
        const int Nobody = -1;

        [SerializeField] HiddenConfig config;
        [SerializeField] FigureArtSet art;
        [SerializeField] PrisonArtSet prisonArt;
        [SerializeField] Sprite square;
        [SerializeField] Sprite disc;
        [SerializeField] Material spriteMaterial;
        [SerializeField] Material coneMaterial;

        // What a person needs between frames: the sim gives positions, and speed and turning are read off their change.
        sealed class Person
        {
            public FigureView View;
            public FigureAnimator Animator;
            public BadgeState Badge;
            public Vec2 Last;
            public float LastFacing;
            // Seconds he has stood at his bars, telling or banging.
            public float AtBarsFor;
        }

        ViewConfig view;
        PrisonViewConfig look;
        Person player;
        Person guard;
        Person[] neighbours;
        SpriteRenderer[] letters;
        SpriteRenderer[] icons;
        SpriteRenderer gift;
        readonly SpriteRenderer[] noise = new SpriteRenderer[NoiseLines];
        SightView sight;
        DressedArt dressed;
        Color neighbourRing;
        // How much each prisoner trusts him, by room.
        readonly int[] trusts = NobodyMinds();
        float moodSeconds;
        // The drawing of what a prisoner is waiting for, shown in his bubble; null when the player carries nothing.
        Sprite thing;

        // Read-only windows for the tests that check the sim's state reaches the picture.
        public bool LetterShown(int room) => letters[room] != null && letters[room].enabled;

        public bool GiftShown => gift != null && gift.enabled;

        // The picture in a room's bubble, or null while there is none.
        public Sprite BubbleIcon(int room) => icons[room] != null && icons[room].enabled ? icons[room].sprite : null;

        // The angry prisoner who is at his bars telling the guard, or -1.
        public int SpeakingRoom { get; private set; } = Nobody;

        public bool NoiseShown => noise[0] != null && noise[0].enabled;

        public FigureClip PlayerClip => player.Animator.Clip;

        public BadgeKind GuardBadge => guard.Badge.Kind;

        // Stays on through a rebuild and shows on the player already standing there.
        public void Wear(Look look)
        {
            dressed = art.prisoner.Dress(look);
            player?.View.Dress(dressed);
        }

        public void ShowGift(bool shown)
        {
            if (gift != null) gift.enabled = shown;
        }

        // Kept through a rebuild, and shown from the next refresh on.
        public void ShowTrust(int room, int trust) => trusts[room] = trust;

        public void ShowThing(string id) => thing = id == null ? null : prisonArt.Thing(id);

        public void Bind(PrisonSim sim)
        {
            ViewUtil.DiscardChildren(transform);
            view = config.view.ForPrison();
            look = view.prison;
            neighbourRing = WithAlpha(view.player, look.ownRingAlpha);
            DrawBlock();
            for (int room = 0; room < PrisonMap.Rooms; room++) DrawCell(room);
            DrawNeighbours();
            DrawLetters();

            var zones = new GameObject("Sight").transform;
            zones.SetParent(transform, false);
            // The guard knows the corridor as one column; stretched, it is the corridor as drawn, so the zone ends where he stops seeing.
            zones.localScale = new Vector3(sim.Map.Widening, 1f, 1f);
            zones.localPosition = new Vector3(sim.Map.CorridorX * (1f - sim.Map.Widening), 0f, 0f);
            sight = SightView.Create(zones, "Guard", 0, sim.Map.Sight, config.stealth.officer.View(), null, view, coneMaterial);

            if (dressed == null) dressed = art.prisoner.Dress(Look.Default);
            guard = NewPerson("Guard", DressedArt.Plain(prisonArt.officer), true, look.ringDiameter, sim.Guard.Pose.Position, sim.Guard.Pose.Facing);
            player = NewPerson("Player", dressed, false, look.ringDiameter, sim.PlayerPosition, FaceDown);
            Refresh(sim, 0f);
        }

        // A box of the concept's pixels, flat colour.
        void Flat(string name, float x, float y, float w, float h, Color color, int order) =>
            ViewUtil.Quad(transform, name, square, spriteMaterial, color, Centre(x + w / 2f, y + h / 2f), new Vector2(PrisonPlan.Cells(w), PrisonPlan.Cells(h)), order);

        // A drawing whose pivot is at a point of the concept's pixels; the furniture is drawn at half their size.
        SpriteRenderer Art(string name, Sprite sprite, float x, float y, int order, float side = 1f)
        {
            float unit = PrisonPlan.Cells(PrisonPlan.FurniturePixels);
            return ViewUtil.Quad(transform, name, sprite, spriteMaterial, Color.white, Centre(x, y), new Vector2(unit * side, unit), order);
        }

        static Vector2 Centre(float x, float y) => new Vector2(PrisonPlan.X(x), PrisonPlan.Y(y));

        void DrawBlock()
        {
            Flat("Wall", 0f, PrisonPlan.BlockY, PrisonPlan.BlockWidth, PrisonPlan.BlockHeight, view.wall, SortOrder.Floor);
            Flat("Corridor", PrisonPlan.BarsX(0) + PrisonPlan.BarsWidth / 2f, PrisonPlan.BlockY, PrisonPlan.BarsX(1) - PrisonPlan.BarsX(0) - PrisonPlan.BarsWidth,
                PrisonPlan.BlockHeight, look.corridor, SortOrder.Shadow);
            // The bars of the first row start one wall's thickness higher.
            float above = PrisonPlan.CellY(0) - PrisonPlan.BlockY;
            for (int side = 0; side < 2; side++)
                Flat("BarsTop" + side, PrisonPlan.BarsX(side) - PrisonPlan.BarsWidth / 2f, PrisonPlan.BlockY, PrisonPlan.BarsWidth, above, look.bars, SortOrder.WallFront);
        }

        void DrawCell(int room)
        {
            float x = PrisonPlan.CellX(room);
            float y = PrisonPlan.CellY(room);
            Flat("Floor" + room, x, y, PrisonPlan.CellWidth, PrisonPlan.CellHeight, room == 0 ? look.ownCell : view.floor, SortOrder.Shadow);
            Flat("Front" + room, x, y, PrisonPlan.CellWidth, PrisonPlan.FrontHeight, view.wallFront, SortOrder.WallFront);
            Flat("Doorway" + room, PrisonPlan.BarsX(room) - PrisonPlan.BarsWidth / 2f, PrisonPlan.DoorwayY(room), PrisonPlan.BarsWidth,
                PrisonPlan.DoorwayHeight, view.floor, SortOrder.Shadow);
            Art("Bars" + room, prisonArt.cell_bars, PrisonPlan.BarsX(room), y, SortOrder.WallTop);
            Art("Bed" + room, room == 0 ? prisonArt.cell_ownBed : prisonArt.cell_bed, PrisonPlan.BedX(room), y, SortOrder.WallFront);
            if (room == 0) Art("Locker", prisonArt.cell_locker, PrisonPlan.PropX(0), y, SortOrder.WallFront);
            else Art("Prop" + room, prisonArt.inmates[room - 1].prop, PrisonPlan.PropX(room), PrisonPlan.PropY(room), SortOrder.WallFront);
        }

        void DrawNeighbours()
        {
            neighbours = new Person[PrisonMap.Rooms];
            DressedArt plain = art.prisoner.Dress(Look.Default);
            for (int room = 1; room < neighbours.Length; room++)
            {
                InmateArt inmate = prisonArt.inmates[room - 1];
                DressedArt own = inmate.Dress(plain, prisonArt.mood);

                var feet = new Vec2(PrisonPlan.X(PrisonPlan.FeetX(room)), PrisonPlan.Y(PrisonPlan.FeetY(room)));
                Person person = NewPerson("Neighbour" + room, own, false, look.ringDiameter, feet, FaceDown);
                person.View.Place(feet, PrisonPlan.MapHeight);
                person.Animator.Tick(FigureClip.Idle, FaceDown, 0f, 0f, room * look.breathStaggerSeconds);
                neighbours[room] = person;
            }
        }

        void DrawLetters()
        {
            letters = new SpriteRenderer[PrisonMap.Rooms];
            icons = new SpriteRenderer[PrisonMap.Rooms];
            for (int room = 1; room < letters.Length; room++)
            {
                // The art's tail points right, to a prisoner on that side; the other row flips it.
                letters[room] = Art("Letter" + room, prisonArt.sign_letter, PrisonPlan.LetterX(room), PrisonPlan.LetterY(room), SortOrder.Letter,
                    PrisonPlan.OnTheLeft(room) ? 1f : -1f);
                letters[room].enabled = false;
                // Never flipped, so the dollar reads in both rows.
                float iconSide = PrisonPlan.Cells(PrisonPlan.BubbleIconPixels);
                icons[room] = ViewUtil.Quad(transform, "BubbleIcon" + room, null, spriteMaterial, Color.white,
                    Centre(PrisonPlan.LetterX(room), PrisonPlan.LetterY(room) - PrisonPlan.BubbleIconUp), new Vector2(iconSide, iconSide), SortOrder.LetterIcon);
                icons[room].enabled = false;
            }

            float side = PrisonPlan.Cells(PrisonPlan.GiftPixels);
            gift = ViewUtil.Quad(transform, "Gift", prisonArt.sign_gift, spriteMaterial, Color.white, Centre(PrisonPlan.GiftX, PrisonPlan.GiftY), new Vector2(side, side), SortOrder.Envelope);
            gift.enabled = false;
            for (int i = 0; i < noise.Length; i++)
            {
                noise[i] = ViewUtil.Quad(transform, "Noise" + i, square, spriteMaterial, look.lamp, Vector2.zero, new Vector2(look.noiseLength, look.noiseThickness), SortOrder.Shot);
                noise[i].enabled = false;
            }
        }

        Person NewPerson(string name, DressedArt character, bool torch, float ringDiameter, Vec2 at, float facing)
        {
            var person = new Person
            {
                View = FigureView.Create(transform, name, art, character, torch, disc, spriteMaterial, view, ringDiameter),
                Animator = new FigureAnimator(view.anim, torch),
                Badge = new BadgeState(view.anim),
                Last = at,
                LastFacing = facing,
            };
            person.Animator.Reset(FacingPicker.Nearest(facing));
            return person;
        }

        // dt is the frame's clamped time; the sim has already moved.
        public void Refresh(PrisonSim sim, float dt)
        {
            for (int room = 1; room < letters.Length; room++) ShowBubble(room, sim);
            moodSeconds += dt;
            SpeakingRoom = Nobody;
            int banging = Nobody;
            for (int room = 1; room < neighbours.Length; room++)
            {
                bool acts = RefreshNeighbour(room, sim, dt);
                if (acts && room == sim.SnitchRoom) SpeakingRoom = room;
                if (acts && room == sim.CoverRoom) banging = room;
            }
            ShowNoise(banging);
            RefreshPlayer(sim, dt);
            RefreshGuard(sim.Guard, dt);
            sight.Draw(sim.Guard.Pose, false, view);
        }

        // He walks to his bars to tell the guard or to make a noise, and back when it is over; true while he stands there and does it.
        bool RefreshNeighbour(int room, PrisonSim sim, float dt)
        {
            Person n = neighbours[room];
            bool tells = room == sim.SnitchRoom;
            bool called = tells || room == sim.CoverRoom;
            float goal = PrisonPlan.X(called ? PrisonPlan.BarsStandX(room) : PrisonPlan.FeetX(room));
            float x = Mathf.MoveTowards(n.Last.X, goal, look.toBarsSpeed * dt);
            float moved = Mathf.Abs(x - n.Last.X);
            bool walks = moved > MovedEpsilon;
            float facing = !walks ? FaceDown : x > n.Last.X ? FaceRight : FaceLeft;
            if (walks)
            {
                n.Last = new Vec2(x, n.Last.Y);
                n.View.Place(n.Last, PrisonPlan.MapHeight);
            }
            bool acts = called && !walks && Mathf.Abs(x - goal) <= MovedEpsilon;
            n.AtBarsFor = acts ? n.AtBarsFor + dt : 0f;
            n.Animator.Tick(walks ? FigureClip.Walk : FigureClip.Idle, facing, moved, 0f, dt);
            n.Badge.Tick(BadgeKind.None, dt);

            int trust = trusts[room];
            if (acts)
            {
                MoodPose pose = tells ? MoodPlay.Tells(n.AtBarsFor) : MoodPlay.Bangs(n.AtBarsFor);
                n.View.Feel(PrisonPlan.OnTheLeft(room) ? pose : MoodPlay.Mirrored(pose));
            }
            else if (MoodPlay.Shown(trust)) n.View.Feel(MoodPlay.Of(trust, moodSeconds + room * look.moodStaggerSeconds, look));
            else n.View.Calm();
            n.View.Apply(n.Animator, n.Badge, facing, neighbourRing, Color.white);
            return acts;
        }

        // Lines that fly from the bars into the corridor and fade, beat after beat; -1 for no noise.
        void ShowNoise(int room)
        {
            bool shown = room != Nobody;
            float side = shown && PrisonPlan.OnTheLeft(room) ? 1f : -1f;
            float u = shown ? neighbours[room].AtBarsFor * look.noisePerSecond % 1f : 0f;
            float away = look.noiseStart + look.noiseReach * u + look.noiseLength / 2f;
            for (int i = 0; i < noise.Length; i++)
            {
                SpriteRenderer line = noise[i];
                line.enabled = shown;
                if (!shown) continue;
                float degrees = (i - (noise.Length - 1) / 2f) * look.noiseSpreadDegrees;
                float radians = degrees * Mathf.Deg2Rad;
                Transform t = line.transform;
                t.localPosition = new Vector3(PrisonPlan.X(PrisonPlan.BarsX(room)) + side * Mathf.Cos(radians) * away,
                    PrisonPlan.Y(PrisonPlan.FeetY(room)) + look.noiseHeight + Mathf.Sin(radians) * away, 0f);
                t.localRotation = Quaternion.Euler(0f, 0f, side * degrees);
                line.color = WithAlpha(look.lamp, 1f - u);
            }
        }

        // A bubble is the envelope for a small job or a request, the empty bubble with a picture over it for a loan, a warning or the thing he has with him.
        void ShowBubble(int room, PrisonSim sim)
        {
            bool waits = room == sim.ThingRoom;
            LetterKind kind = sim.Letters.Offer(room).Kind;
            bool warns = !waits && kind == LetterKind.Protection;
            bool plain = !waits && !warns && kind != LetterKind.Loan;
            bool shown = waits || sim.Letters.Open(room);
            SpriteRenderer bubble = letters[room];
            bubble.enabled = shown;
            Sprite wanted = plain ? prisonArt.sign_letter : prisonArt.sign_bubble;
            if (bubble.sprite != wanted) bubble.sprite = wanted;
            SpriteRenderer icon = icons[room];
            icon.enabled = shown && !plain;
            Sprite picture = waits ? thing : warns ? prisonArt.sign_alert : prisonArt.sign_bill;
            if (icon.sprite == picture) return;
            icon.sprite = picture;
            float side = PrisonPlan.Cells(PrisonPlan.BubbleIconPixels) * (warns ? PrisonPlan.BubbleAlertScale : 1f);
            icon.transform.localScale = new Vector3(side, side, 1f);
        }

        void RefreshPlayer(PrisonSim sim, float dt)
        {
            Person p = player;
            Vec2 at = sim.PlayerPosition;
            float distance = Vec2.Distance(at, p.Last);
            if (distance > JumpCells)
            {
                p.Last = at;
                p.LastFacing = FaceDown;
                distance = 0f;
            }
            float facing = distance > MovedEpsilon ? (at - p.Last).AngleDegrees : p.LastFacing;
            float speed = dt > 0f ? distance / dt : 0f;

            FigureClip clip = ClipPicker.Player(Outcome.Playing, Weapon.Gun, sim.Stance, false, speed, view.anim);
            p.Animator.HasChain = p.View.HasChain;
            p.Animator.Tick(clip, facing, distance, 0f, dt);
            p.Badge.Tick(BadgeKind.None, dt);
            p.Last = at;
            p.LastFacing = facing;

            p.View.Place(at, PrisonPlan.MapHeight);
            p.View.Apply(p.Animator, p.Badge, facing, WithAlpha(view.button, look.ownRingAlpha), Color.white);
        }

        void RefreshGuard(Officer officer, float dt)
        {
            Person p = guard;
            Vec2 at = officer.Pose.Position;
            float facing = officer.Pose.Facing;
            float distance = Vec2.Distance(at, p.Last);
            if (distance > JumpCells)
            {
                p.Last = at;
                p.LastFacing = facing;
                distance = 0f;
            }
            float speed = dt > 0f ? distance / dt : 0f;
            float turnSpeed = dt > 0f ? Math.Abs(Angles.Delta(p.LastFacing, facing)) / dt : 0f;

            FigureClip clip = ClipPicker.Officer(Outcome.Playing, officer.State, false, false, speed, turnSpeed, 0f, view.anim);
            p.Animator.Tick(clip, facing, distance, Angles.Delta(p.LastFacing, facing), dt);
            p.Badge.Tick(ActorLayer.BadgeOf(officer.State), dt);
            p.Last = at;
            p.LastFacing = facing;

            Color state = ActorLayer.OfficerColor(officer.State, view);
            p.View.Place(at, PrisonPlan.MapHeight);
            p.View.Apply(p.Animator, p.Badge, facing, WithAlpha(state, view.ringAlpha), state);
        }

        static int[] NobodyMinds()
        {
            var plain = new int[PrisonMap.Rooms];
            for (int room = 0; room < plain.Length; room++) plain[room] = MoodPlay.Plain;
            return plain;
        }

        static Color WithAlpha(Color c, float alpha) => new Color(c.r, c.g, c.b, alpha);
    }
}
