using System;

namespace Prismbloom.Core
{
    public enum Direction
    {
        Up = 0,
        Right = 1,
        Down = 2,
        Left = 3
    }

    public static class Directions
    {
        public static GridPos Offset(Direction d)
        {
            switch (d)
            {
                case Direction.Up: return new GridPos(0, 1);
                case Direction.Right: return new GridPos(1, 0);
                case Direction.Down: return new GridPos(0, -1);
                default: return new GridPos(-1, 0);
            }
        }

        public static Direction RotateCw(Direction d) => (Direction)(((int)d + 1) & 3);
        public static Direction RotateCcw(Direction d) => (Direction)(((int)d + 3) & 3);
        public static Direction Opposite(Direction d) => (Direction)(((int)d + 2) & 3);

        public static bool TryParse(string text, out Direction d)
        {
            d = Direction.Up;
            if (string.IsNullOrEmpty(text)) return false;
            switch (text.Trim().ToLowerInvariant())
            {
                case "up": case "n": case "north": d = Direction.Up; return true;
                case "right": case "e": case "east": d = Direction.Right; return true;
                case "down": case "s": case "south": d = Direction.Down; return true;
                case "left": case "w": case "west": d = Direction.Left; return true;
                default: return false;
            }
        }

        public static string ToShortString(Direction d)
        {
            switch (d)
            {
                case Direction.Up: return "U";
                case Direction.Right: return "R";
                case Direction.Down: return "D";
                default: return "L";
            }
        }
    }
}
