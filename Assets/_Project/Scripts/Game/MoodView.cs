using UnityEngine;

namespace Hidden.Game
{
    // A feeling on a figure in the world: made the first time he shows one, since a calm man needs none of it.
    public sealed class MoodView
    {
        readonly Transform parent;
        readonly Material material;
        readonly MoodRig rig = new MoodRig();
        SpriteRenderer[] pieces;
        Transform[] transforms;
        MoodSprites shown;
        MouthKind shownMouth;

        public MoodView(Transform parent, Material material)
        {
            this.parent = parent;
            this.material = material;
        }

        // Moves the body too, so it comes before the body is placed.
        public void Show(MoodSprites sprites, in MoodPose pose, PartPlacement[] body, Color tint)
        {
            rig.Solve(pose, body, true, sprites.browUp);
            if (pieces == null) Make();
            bool changed = shown != sprites;
            shown = sprites;
            if (changed || shownMouth != rig.Mouth)
            {
                shownMouth = rig.Mouth;
                for (int i = 0; i < pieces.Length; i++) pieces[i].sprite = sprites.Of((MoodPiece)i, rig);
            }
            for (int i = 0; i < pieces.Length; i++)
            {
                var piece = (MoodPiece)i;
                bool drawn = rig.Draws(piece, pose);
                pieces[i].enabled = drawn;
                if (!drawn) continue;
                PartPlacement p = rig.Places[i];
                transforms[i].localPosition = new Vector3(p.X, p.Y, 0f);
                transforms[i].localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
                transforms[i].localScale = new Vector3(p.ScaleX, p.ScaleY, 1f);
                pieces[i].color = sprites.ColorOf(piece, rig) * tint;
            }
        }

        public void Hide()
        {
            if (shown == null) return;
            shown = null;
            foreach (SpriteRenderer piece in pieces) piece.enabled = false;
        }

        void Make()
        {
            pieces = new SpriteRenderer[MoodRig.PieceCount];
            transforms = new Transform[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = ViewUtil.Quad(parent, "Mood" + (MoodPiece)i, null, material, Color.white, Vector2.zero, Vector2.one, rig.Orders[i]);
                transforms[i] = pieces[i].transform;
            }
        }
    }
}
