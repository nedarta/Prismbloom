using System.Collections.Generic;

namespace Prismbloom.Core
{
    public sealed class SearchResult
    {
        public bool Solved;
        public int Moves;
        public int TapMask;
        public LevelData FinalLevel;
        public int StatesExplored;
    }

    /// <summary>
    /// Breadth-first search over mirror/prism tap combinations. Two taps on the same
    /// piece are functionally identical to zero taps, so a state is one bit per piece
    /// and the shortest path is simply the number of set bits. Used by tests and the
    /// level-authoring tool; not used by the game at runtime.
    /// </summary>
    public static class LevelSearch
    {
        public static SearchResult Solve(LevelData level, int maxStates = 200000)
        {
            var rotatable = new List<Tile>();
            foreach (var t in level.Tiles)
                if (t.IsRotatable) rotatable.Add(t);

            var n = rotatable.Count;
            var bases = new int[n];
            for (var i = 0; i < n; i++) bases[i] = rotatable[i].Orientation;

            var result = new SearchResult { FinalLevel = level.Clone() };
            var seen = new HashSet<int>();
            var queue = new Queue<int>();
            seen.Add(0);
            queue.Enqueue(0);

            while (queue.Count > 0 && seen.Count <= maxStates)
            {
                var mask = queue.Dequeue();
                result.StatesExplored++;
                var candidate = level.Clone();
                for (var i = 0; i < n; i++)
                {
                    var tile = candidate.TileAt(rotatable[i].Pos);
                    tile.Orientation = (bases[i] + ((mask >> i) & 1)) & 3;
                }

                var solve = BeamSolver.Solve(candidate);
                if (solve.AllBudsLit)
                {
                    result.Solved = true;
                    result.Moves = PopCount(mask);
                    result.TapMask = mask;
                    result.FinalLevel = candidate;
                    return result;
                }

                for (var i = 0; i < n; i++)
                {
                    if (((mask >> i) & 1) != 0) continue;
                    var next = mask | (1 << i);
                    if (seen.Add(next)) queue.Enqueue(next);
                }
            }

            return result;
        }

        public static int PopCount(int v)
        {
            var count = 0;
            while (v != 0)
            {
                v &= v - 1;
                count++;
            }
            return count;
        }
    }
}
