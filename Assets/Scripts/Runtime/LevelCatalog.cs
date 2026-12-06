using System.Collections.Generic;
using Prismbloom.Core;
using UnityEngine;

namespace Prismbloom
{
    /// <summary>Static metadata about the bundled campaign.</summary>
    public static class LevelCatalog
    {
        public const int LevelCount = 10;

        public static List<LevelData> LoadAll()
        {
            var levels = new List<LevelData>();
            for (var i = 0; i < LevelCount; i++)
            {
                var asset = Resources.Load<TextAsset>("Levels/level_" + (i + 1).ToString("00"));
                if (asset != null) levels.Add(LevelJson.Parse(asset.text, i + 1));
            }
            return levels;
        }
    }
}
