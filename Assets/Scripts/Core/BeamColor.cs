using System;

namespace Prismbloom.Core
{
    /// <summary>
    /// Additive light colour stored as an R/G/B channel mask.
    /// Mixing two beams is a bitwise OR; a filter passes only the channels it shares.
    /// </summary>
    [Flags]
    public enum BeamColor
    {
        None = 0,
        Red = 1,
        Green = 2,
        Blue = 4,
        Yellow = Red | Green,
        Cyan = Green | Blue,
        Magenta = Red | Blue,
        White = Red | Green | Blue
    }

    public static class BeamColors
    {
        private static readonly BeamColor[] Channels =
        {
            BeamColor.Red, BeamColor.Green, BeamColor.Blue
        };

        public static BeamColor Combine(BeamColor a, BeamColor b) => a | b;
        public static BeamColor Filter(BeamColor beam, BeamColor filter) => beam & filter;

        public static int ChannelCount(BeamColor color)
        {
            var n = 0;
            if ((color & BeamColor.Red) != 0) n++;
            if ((color & BeamColor.Green) != 0) n++;
            if ((color & BeamColor.Blue) != 0) n++;
            return n;
        }

        /// <summary>Lowest set channel, or None.</summary>
        public static BeamColor FirstChannel(BeamColor color)
        {
            foreach (var c in Channels)
                if ((color & c) != 0) return c;
            return BeamColor.None;
        }

        /// <summary>All channels except the lowest set one, or None.</summary>
        public static BeamColor RemainingChannels(BeamColor color) => color & ~FirstChannel(color);

        public static string ShortName(BeamColor color)
        {
            switch (color)
            {
                case BeamColor.None: return "-";
                case BeamColor.Red: return "R";
                case BeamColor.Green: return "G";
                case BeamColor.Blue: return "B";
                case BeamColor.Yellow: return "Y";
                case BeamColor.Cyan: return "C";
                case BeamColor.Magenta: return "M";
                case BeamColor.White: return "W";
                default: return "?";
            }
        }

        public static bool TryParse(string text, out BeamColor color)
        {
            color = BeamColor.None;
            if (string.IsNullOrEmpty(text)) return false;
            switch (text.Trim().ToUpperInvariant())
            {
                case "NONE": case "-": color = BeamColor.None; return true;
                case "R": case "RED": color = BeamColor.Red; return true;
                case "G": case "GREEN": color = BeamColor.Green; return true;
                case "B": case "BLUE": color = BeamColor.Blue; return true;
                case "Y": case "YELLOW": color = BeamColor.Yellow; return true;
                case "C": case "CYAN": color = BeamColor.Cyan; return true;
                case "M": case "MAGENTA": color = BeamColor.Magenta; return true;
                case "W": case "WHITE": color = BeamColor.White; return true;
                default: return false;
            }
        }
    }
}
