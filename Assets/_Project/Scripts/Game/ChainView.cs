using UnityEngine;

namespace Hidden.Game
{
    // The Ghorma in his hand in the world: made the first time it is played with, since most prisoners have none.
    public sealed class ChainView
    {
        readonly Transform parent;
        readonly Material material;
        readonly ChainRig rig = new ChainRig();
        SpriteRenderer[] pieces;
        Transform[] transforms;
        ChainSprites shown;

        public ChainView(Transform parent, Material material)
        {
            this.parent = parent;
            this.material = material;
        }

        public PartPlacement Wrist => rig.Wrist;

        public bool Visible => shown != null;

        // Moves the head in the body too, so it comes before the body is placed.
        public void Show(ChainSprites sprites, float seconds, float raise, PartPlacement[] body, Color tint)
        {
            rig.Solve(seconds, raise, body);
            if (pieces == null) Make();
            if (shown != sprites)
            {
                shown = sprites;
                for (int i = 0; i < pieces.Length; i++)
                {
                    pieces[i].sprite = sprites.pieces[i];
                    pieces[i].enabled = true;
                }
            }
            for (int i = 0; i < pieces.Length; i++)
            {
                PartPlacement p = rig.Places[i];
                transforms[i].localPosition = new Vector3(p.X, p.Y, 0f);
                transforms[i].localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
                transforms[i].localScale = new Vector3(p.ScaleX, p.ScaleY, 1f);
                pieces[i].sortingOrder = rig.Orders[i];
                pieces[i].color = tint;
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
            pieces = new SpriteRenderer[ChainRig.PieceCount];
            transforms = new Transform[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = ViewUtil.Quad(parent, "Chain" + i, null, material, Color.white, Vector2.zero, Vector2.one, 0);
                transforms[i] = pieces[i].transform;
            }
        }
    }
}
