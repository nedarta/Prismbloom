using UnityEngine;

namespace Prismbloom
{
    /// <summary>PlayerPrefs-backed progress: stars per level, which unlocks the next level.</summary>
    public static class SaveData
    {
        private const string StarsPrefix = "Prismbloom.stars.";

        public static int Stars(int levelId)
        {
            return PlayerPrefs.GetInt(StarsPrefix + levelId, 0);
        }

        public static void SetStars(int levelId, int stars)
        {
            var best = Mathf.Max(Stars(levelId), stars);
            PlayerPrefs.SetInt(StarsPrefix + levelId, best);
            PlayerPrefs.Save();
        }

        public static bool IsUnlocked(int levelId)
        {
            return levelId <= 1 || Stars(levelId - 1) > 0;
        }

        public static int TotalStars(int levelCount)
        {
            var total = 0;
            for (var i = 1; i <= levelCount; i++) total += Stars(i);
            return total;
        }

        public static void ResetAll()
        {
            for (var i = 1; i <= 32; i++) PlayerPrefs.DeleteKey(StarsPrefix + i);
            PlayerPrefs.Save();
        }
    }
}
