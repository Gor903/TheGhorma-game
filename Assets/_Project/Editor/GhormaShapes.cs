using System;
using System.Collections.Generic;
using System.Linq;
using Hidden.Core;
using Hidden.Game;

namespace Hidden.Editor
{
    // The Ghorma and what only its owner needs: the bent sleeve, the fingers and the face that watches them. A sheet of its own, since the others are full.
    public static partial class PrisonerShapes
    {
        const float SleeveLight = 0.6f;
        static readonly Rgba GhormaDark = H("#1b1e27");
        // Lighter than the walls and the floor, or the dark nodes would be lost on them.
        static readonly Rgba GhormaRim = H("#6d7487");
        static readonly Rgba GhormaCord = H("#565d70");
        static readonly Rgba GhormaMark = H("#c9a86a");
        static readonly Rgba Nail = H("#ffe9d6");

        public static IReadOnlyList<PartArt> Playing()
        {
            var parts = new List<PartArt>();
            foreach (Tone t in Tones)
            {
                parts.AddRange(Faces(t));
                parts.AddRange(Hand(t.Id, t.Skin, t.Shade));
            }
            parts.AddRange(Hand(Ninja.Id, Ninja.NearLeg, Ninja.FarLeg));
            foreach (Cloth c in new[] { Classic, Stripes, Guard, Ninja, Golden, Cook, Green }) parts.AddRange(Sleeves(c));
            parts.AddRange(Ghorma());
            return parts;
        }

        static IEnumerable<PartArt> Faces(Tone t)
        {
            string id = t.Id + "_";
            // Eyes on the hand and half a smile, for playing with The Ghorma.
            yield return new PartArt(id + "headPlay", Ears(t).Concat(new[] { E(0, -9, 10, 10, t.Skin), E(0, -9, 10.3f, 10.3f, t.Hair, -12) })
                .Concat(EyeAt(t, -2.85f, -6.45f)).Concat(EyeAt(t, 4.35f, -6.45f)).Concat(new[]
                {
                    new ShapePath(-1.8f, -3.75f).To(0.4f, -3.05f).To(2.2f, -3.65f).To(2.2f, -2.75f).To(0.4f, -2.15f).To(-1.8f, -2.85f).Fill(t.Mouth),
                }));
            Shape hood = E(0, -9, 10.8f, 11, Ninja.Body);
            yield return new PartArt(id + "hoodPlay", new[] { hood, R(0, -20, 10.8f, 2, 0, Ninja.Shade).Inside(hood), R(-8.6f, -10.4f, 8.6f, -3.8f, 3, t.Skin) }
                .Concat(EyeAt(t, -2.85f, -6.45f)).Concat(EyeAt(t, 4.35f, -6.45f)).Concat(new[] { R(-10.6f, -14.4f, 10.6f, -11.4f, 0, Red) }));
        }

        static Shape[] Ears(Tone t) => new[] { E(-10, -7, 2.2f, 2.2f, t.Ear), E(10, -7, 2.2f, 2.2f, t.Ear) };

        static IEnumerable<PartArt> Sleeves(Cloth c)
        {
            string id = c.Id + "_";
            // The bent arm: each half is a capsule from joint to joint.
            yield return new PartArt(id + "sleeveUpper", UpperSleeve(c));
            yield return new PartArt(id + "sleeveLower", new[] { R(-3.3f, -3.3f, 3.3f, ChainRig.LowerLength + 3.3f, 3.3f, Rgba.Mix(c.FarArm, c.Shade, SleeveLight)) });
        }

        static IEnumerable<Shape> UpperSleeve(Cloth c)
        {
            Shape sleeve = R(-3.5f, -3.5f, 3.5f, ChainRig.UpperLength + 3.5f, 3.5f, c.FarArm);
            yield return sleeve;
            if (c != Stripes) yield break;
            foreach (float y in new[] { 1f, 8f }) yield return R(-3.5f, y, 3.5f, y + 3, 0, Stripe).Inside(sleeve);
        }

        // The hand that plays, seen from the fingertips: the outline keeps the fingers apart.
        static IEnumerable<PartArt> Hand(string id, Rgba skin, Rgba shade)
        {
            const float edge = 1.175f, inner = 0.925f;
            Rgba line = Rgba.Mix(shade, Rgba.Hex("#000000"), 0.12f);
            yield return new PartArt(id + "_palm", new[] { R(-4.6f, -3.4f, 4.6f, 1.6f, 2.3f, shade) });
            yield return new PartArt(id + "_thumb", new[] { R(-edge, -edge, edge, 2.8f + edge, edge, line), R(-inner, -inner, inner, 2.8f + inner, inner, skin) });
            const float tip = ChainRig.FingerLength;
            yield return new PartArt(id + "_finger", new[]
            {
                R(-edge, -edge, edge, tip + edge, edge, line), R(-inner, -inner, inner, tip + inner, inner, skin),
                R(-0.62f, tip, 0.62f, tip + 0.55f, 0.27f, Rgba.Mix(skin, Nail, 0.5f)),
            });
        }

        static IEnumerable<PartArt> Ghorma()
        {
            for (int i = 0; i < ChainPlay.PatternCount; i++) yield return new PartArt("ghorma_node" + i, GhormaNode(i, 0f, 0f));
            yield return new PartArt("ghorma_link", new[] { R(-0.375f, 0, 0.375f, ChainPlay.NodeStep, 0, GhormaCord) });
            yield return new PartArt("icon_ghorma", GhormaIcon());
            // Held in the middle, it hangs from a resting hand in two strands.
            yield return new PartArt(Catalogue.Ghorma + "_any", GhormaStrand(-1.7f, 1.5f, 5, 0).Concat(GhormaStrand(1.7f, 1.5f, ChainPlay.NodeCount - 5, 5)));
        }

        // The whole chain laid out in one open wave, so the card shows it is a line and not a ring.
        static IEnumerable<Shape> GhormaIcon()
        {
            const float left = -11.6f, height = 4.6f, length = 23.2f, turns = 1.25f;
            const float gap = ChainPlay.NodeStep * 1.12f, cut = 0.01f;
            float Y(float x) => -height * (float)Math.Sin(2 * Math.PI * turns * (x - left) / length);
            var nodes = new List<(float X, float Y, float Degrees)>();
            float along = 0f;
            for (float x = left; nodes.Count < ChainPlay.NodeCount; x += cut)
            {
                float rise = Y(x + cut) - Y(x);
                if (along >= nodes.Count * gap) nodes.Add((x, Y(x), (float)(Math.Atan2(rise, cut) * 180 / Math.PI)));
                along += (float)Math.Sqrt(cut * cut + rise * rise);
            }
            float middle = (nodes[0].X + nodes[nodes.Count - 1].X) / 2f;
            for (int i = 1; i < nodes.Count; i++)
                yield return ShapePath.Line(nodes[i - 1].X - middle, nodes[i - 1].Y, nodes[i].X - middle, nodes[i].Y, 0.75f, GhormaCord);
            for (int i = 0; i < nodes.Count; i++)
                foreach (Shape s in GhormaNode(i, nodes[i].X - middle, nodes[i].Y, nodes[i].Degrees + 90f)) yield return s;
        }

        static IEnumerable<Shape> GhormaStrand(float x, float y, int count, int firstPattern)
        {
            yield return R(x - 0.375f, y, x + 0.375f, y + (count - 1) * ChainPlay.NodeStep, 0, GhormaCord);
            for (int i = 0; i < count; i++)
                foreach (Shape s in GhormaNode(firstPattern + i, x, y + i * ChainPlay.NodeStep)) yield return s;
        }

        // A dark tile with one of three gold signs: a diamond, a cross or arrows. Degrees turn it clockwise.
        static IEnumerable<Shape> GhormaNode(int index, float x, float y, float degrees = 0f)
        {
            float cos = (float)Math.Cos(degrees * Math.PI / 180);
            float sin = (float)Math.Sin(degrees * Math.PI / 180);
            float X(float dx, float dy) => x + dx * cos - dy * sin;
            float Y(float dx, float dy) => y + dx * sin + dy * cos;
            // Cut corners look round at this size, and unlike round ones they can be turned.
            Shape Tile(float w, float h, float c, Rgba color) => new ShapePath(X(-w + c, -h), Y(-w + c, -h)).To(X(w - c, -h), Y(w - c, -h))
                .To(X(w, -h + c), Y(w, -h + c)).To(X(w, h - c), Y(w, h - c)).To(X(w - c, h), Y(w - c, h)).To(X(-w + c, h), Y(-w + c, h))
                .To(X(-w, h - c), Y(-w, h - c)).To(X(-w, -h + c), Y(-w, -h + c)).Fill(color);
            Shape Stroke(float x0, float y0, float x1, float y1) => ShapePath.Line(X(x0, y0), Y(x0, y0), X(x1, y1), Y(x1, y1), 0.3f, GhormaMark);
            Shape Dot(float dx, float r) => E(X(dx, 0f), Y(dx, 0f), r, r, GhormaMark);

            yield return Tile(1.62f, 1.27f, 0.42f, GhormaRim);
            yield return Tile(1.4f, 1.05f, 0.32f, GhormaDark);
            switch (index % ChainPlay.PatternCount)
            {
                case 0:
                    yield return Stroke(-0.95f, 0, 0, -0.7f);
                    yield return Stroke(0, -0.7f, 0.95f, 0);
                    yield return Stroke(0.95f, 0, 0, 0.7f);
                    yield return Stroke(0, 0.7f, -0.95f, 0);
                    yield return Dot(0, 0.2f);
                    break;
                case 1:
                    yield return Stroke(-0.9f, -0.55f, 0.9f, 0.55f);
                    yield return Stroke(-0.9f, 0.55f, 0.9f, -0.55f);
                    yield return Dot(-0.85f, 0.18f);
                    yield return Dot(0.85f, 0.18f);
                    break;
                default:
                    foreach (float top in new[] { -0.57f, 0.05f })
                    {
                        yield return Stroke(-0.9f, top, 0, top + 0.6f);
                        yield return Stroke(0, top + 0.6f, 0.9f, top);
                    }
                    break;
            }
        }
    }
}
