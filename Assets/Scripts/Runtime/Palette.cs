using Prismbloom.Core;
using UnityEngine;

namespace Prismbloom
{
    /// <summary>Central colour vocabulary shared by code-drawn and generated art.</summary>
    public static class Palette
    {
        public static readonly Color Ink = Hex("#160C26");
        public static readonly Color Deep = Hex("#26154A");
        public static readonly Color Purple = Hex("#422676");
        public static readonly Color Lilac = Hex("#7042A6");
        public static readonly Color Pink = Hex("#FF4FD8");
        public static readonly Color Cyan = Hex("#4FF0FF");
        public static readonly Color Gold = Hex("#FFD166");
        public static readonly Color Mint = Hex("#7DFFB2");
        public static readonly Color Rose = Hex("#FF5D7A");
        public static readonly Color Blue = Hex("#6D8BFF");
        public static readonly Color Cream = Hex("#FFF6E8");
        public static readonly Color SkyTop = Hex("#120A24");
        public static readonly Color SkyBottom = Hex("#54236A");

        public static Color Hex(string hex)
        {
            Color c;
            if (ColorUtility.TryParseHtmlString(hex, out c)) return c;
            return Color.magenta;
        }

        /// <summary>Display colour for a beam channel mask.</summary>
        public static Color Beam(BeamColor color)
        {
            switch (color)
            {
                case BeamColor.Red: return Rose;
                case BeamColor.Green: return Mint;
                case BeamColor.Blue: return Blue;
                case BeamColor.Yellow: return Gold;
                case BeamColor.Cyan: return Cyan;
                case BeamColor.Magenta: return Pink;
                case BeamColor.White: return Cream;
                default: return new Color(1f, 1f, 1f, 0.2f);
            }
        }

        public static Color Dim(Color c, float amount)
        {
            return new Color(c.r * amount, c.g * amount, c.b * amount, c.a);
        }

        public static Color Alpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
