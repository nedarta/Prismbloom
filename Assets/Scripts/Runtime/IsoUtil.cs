using Prismbloom.Core;
using UnityEngine;

namespace Prismbloom
{
    /// <summary>2:1 isometric projection helpers. One cell is one unit wide and half a unit tall.</summary>
    public static class IsoUtil
    {
        public static Vector3 ToWorld(GridPos p)
        {
            return new Vector3(p.X - p.Y, (p.X + p.Y) * 0.5f, 0f);
        }

        public static Vector3 ToWorld(int x, int y)
        {
            return new Vector3(x - y, (x + y) * 0.5f, 0f);
        }

        public static GridPos ToCell(Vector3 local)
        {
            var u = local.x;
            var v = local.y * 2f;
            return new GridPos(Mathf.RoundToInt((u + v) * 0.5f), Mathf.RoundToInt((v - u) * 0.5f));
        }

        public static Vector3 Snap(Vector3 p, float pixelsPerUnit = 16f)
        {
            return new Vector3(Mathf.Round(p.x * pixelsPerUnit) / pixelsPerUnit,
                Mathf.Round(p.y * pixelsPerUnit) / pixelsPerUnit, p.z);
        }

        public static float BoardWidth(LevelData level) => level.Width + level.Height;

        public static float BoardHeight(LevelData level) => (level.Width + level.Height - 2) * 0.5f + 1f;

        public static Vector3 BoardCenter(LevelData level)
        {
            return new Vector3((level.Width - level.Height) * 0.5f,
                (level.Width + level.Height - 2) * 0.25f, 0f);
        }
    }
}
