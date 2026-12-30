using System;
using UnityEngine;

namespace Hidden.Game
{
    // The faces and the bent arms every neighbour shares; the white ones take each man's own colour.
    [Serializable]
    public class MoodArt
    {
        public Sprite eyes;
        public Sprite eyesWhite;
        public Sprite brow;
        public Sprite smile;
        public Sprite grin;
        public Sprite frown;
        public Sprite flat;
        public Sprite open;
        public Sprite armLine;
        public Sprite armNear;
        public Sprite armFar;
    }

    // The player's frightened face in one skin tone, bare and through the ninja's mask.
    [Serializable]
    public class ScaredArt
    {
        public string id;
        public Sprite head;
        public Sprite hood;
    }

    // One man's feelings ready to draw: a sprite and a colour per MoodPiece, and the head without a face to lay them on.
    public sealed class MoodSprites
    {
        readonly Sprite[] pieces = new Sprite[MoodRig.PieceCount];
        readonly Sprite[] mouths = new Sprite[(int)MouthKind.Open + 1];
        readonly Color mouth;
        readonly Color brow;

        public readonly Sprite head;
        public readonly float browUp;

        public MoodSprites(InmateArt inmate, MoodArt art)
        {
            head = inmate.bare;
            browUp = inmate.browUp;
            mouth = inmate.mouth;
            brow = inmate.brow;
            pieces[(int)MoodPiece.Eyes] = inmate.whites ? art.eyesWhite : art.eyes;
            pieces[(int)MoodPiece.LeftBrow] = pieces[(int)MoodPiece.RightBrow] = art.brow;
            pieces[(int)MoodPiece.LeftUpperLine] = pieces[(int)MoodPiece.LeftLowerLine] = art.armLine;
            pieces[(int)MoodPiece.RightUpperLine] = pieces[(int)MoodPiece.RightLowerLine] = art.armLine;
            pieces[(int)MoodPiece.LeftUpper] = pieces[(int)MoodPiece.LeftLower] = art.armNear;
            pieces[(int)MoodPiece.RightUpper] = pieces[(int)MoodPiece.RightLower] = art.armFar;
            // Bent arms are held in front of him, so neither hand is in the shade.
            pieces[(int)MoodPiece.LeftHand] = pieces[(int)MoodPiece.RightHand] = inmate.nearHand;
            mouths[(int)MouthKind.Smile] = art.smile;
            mouths[(int)MouthKind.Grin] = art.grin;
            mouths[(int)MouthKind.Flat] = art.flat;
            mouths[(int)MouthKind.Frown] = art.frown;
            mouths[(int)MouthKind.Open] = art.open;
        }

        public Sprite Of(MoodPiece piece, MoodRig rig) => piece == MoodPiece.Mouth ? mouths[(int)rig.Mouth] : pieces[(int)piece];

        // An open mouth is drawn in its own colours.
        public Color ColorOf(MoodPiece piece, MoodRig rig)
        {
            if (piece == MoodPiece.LeftBrow || piece == MoodPiece.RightBrow) return new Color(brow.r, brow.g, brow.b, rig.BrowAlpha);
            return piece == MoodPiece.Mouth && rig.Mouth != MouthKind.Open && rig.Mouth != MouthKind.Grin ? mouth : Color.white;
        }
    }
}
