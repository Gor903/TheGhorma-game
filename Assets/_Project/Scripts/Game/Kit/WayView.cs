using System.Collections.Generic;
using Hidden.Core;
using UnityEngine;

namespace Hidden.Game
{
    // The way out a friend showed: a print on every cell of it, left and right in turn, and both feet together where to wait.
    public static class WayView
    {
        // Shares of the print's length and width; sole and heel touch, because with a gap an upright print reads as an exclamation mark.
        const float SoleLength = 0.6f;
        const float HeelLength = 0.4f;
        const float HeelWidth = 0.85f;

        // Returns how many prints there are; the last cell is the exit and has none.
        public static int Draw(Transform parent, Sprite disc, Material material, KitViewConfig look, IReadOnlyList<Cell> route)
        {
            int prints = 0;
            float side = 1f;
            int next;
            for (int i = 0; i < route.Count; i = next)
            {
                next = i + 1;
                while (next < route.Count && route[next] == route[i]) next++;
                if (next == route.Count) break;
                Vec2 ahead = route[next].Center - route[i].Center;
                Print(parent, disc, material, look, prints++, route[i].Center, ahead, side);
                if (next > i + 1) Print(parent, disc, material, look, prints++, route[i].Center, ahead, -side);
                else side = -side;
            }
            return prints;
        }

        static void Print(Transform parent, Sprite disc, Material material, KitViewConfig look, int number, Vec2 middle, Vec2 ahead, float side)
        {
            var foot = new GameObject("Way" + number).transform;
            foot.SetParent(parent, false);
            float aside = side * look.wayAside / ahead.Length;
            foot.localPosition = new Vector3(middle.X - ahead.Y * aside, middle.Y + ahead.X * aside, 0f);
            foot.localRotation = Quaternion.Euler(0f, 0f, ahead.AngleDegrees);
            Part(foot, "Sole", disc, material, look, (1f - SoleLength) / 2f, SoleLength, 1f);
            Part(foot, "Heel", disc, material, look, (HeelLength - 1f) / 2f, HeelLength, HeelWidth);
        }

        static void Part(Transform foot, string name, Sprite disc, Material material, KitViewConfig look, float ahead, float length, float width) =>
            ViewUtil.Quad(foot, name, disc, material, look.way, new Vector2(ahead * look.wayLength, 0f), new Vector2(length * look.wayLength, width * look.wayWidth), SortOrder.Way);
    }
}
