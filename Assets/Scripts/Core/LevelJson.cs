using System;
using System.Collections.Generic;

namespace Prismbloom.Core
{
    /// <summary>Reads a level from the JSON schema stored in Resources/Levels.</summary>
    public static class LevelJson
    {
        public static LevelData Parse(string json, int id = 0)
        {
            var root = MiniJson.AsObject(MiniJson.Parse(json));
            var name = MiniJson.GetString(root, "name", "Untitled");
            var width = MiniJson.GetInt(root, "width", 0);
            var height = MiniJson.GetInt(root, "height", 0);
            var par = MiniJson.GetInt(root, "parMoves", 0);
            if (width <= 0 || height <= 0 || width > 16 || height > 16)
                throw new FormatException("Level '" + name + "' has invalid size " + width + "x" + height);

            var level = new LevelData(name, width, height, par, id);
            object tilesObj;
            if (!root.TryGetValue("tiles", out tilesObj) || tilesObj == null)
                return level;

            foreach (var item in MiniJson.AsArray(tilesObj))
            {
                var t = MiniJson.AsObject(item);
                var x = MiniJson.GetInt(t, "x");
                var y = MiniJson.GetInt(t, "y");
                var typeText = MiniJson.GetString(t, "type", "Empty");
                var type = ParseType(typeText);
                var orientation = MiniJson.GetInt(t, "orientation", 0);
                var colorText = MiniJson.GetString(t, "color", null);
                var color = BeamColor.None;
                if (!string.IsNullOrEmpty(colorText) && !BeamColors.TryParse(colorText, out color))
                    throw new FormatException("Unknown color '" + colorText + "' in " + name);

                Direction dir;
                if (MiniJson.GetString(t, "dir", null) != null)
                {
                    if (!Directions.TryParse(MiniJson.GetString(t, "dir"), out dir))
                        throw new FormatException("Unknown direction in " + name);
                    orientation = (int)dir;
                }

                if ((type == TileType.Emitter || type == TileType.Bud || type == TileType.Filter) && color == BeamColor.None)
                    throw new FormatException(type + " at " + x + "," + y + " in " + name + " needs a color");

                var tile = new Tile(new GridPos(x, y), type, orientation, color);
                if (!level.Add(tile))
                    throw new FormatException("Tile out of bounds or duplicated at " + x + "," + y + " in " + name);
            }

            return level;
        }

        public static TileType ParseType(string text)
        {
            if (string.IsNullOrEmpty(text)) return TileType.Empty;
            switch (text.Trim().ToLowerInvariant())
            {
                case "empty": return TileType.Empty;
                case "emitter": return TileType.Emitter;
                case "mirror": return TileType.Mirror;
                case "prism": return TileType.Prism;
                case "block": return TileType.Block;
                case "bud": return TileType.Bud;
                case "filter": return TileType.Filter;
                default: throw new FormatException("Unknown tile type '" + text + "'");
            }
        }
    }
}
