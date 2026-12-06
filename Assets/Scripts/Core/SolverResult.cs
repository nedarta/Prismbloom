using System.Collections.Generic;
using System.Linq;

namespace Prismbloom.Core
{
    public sealed class SolverResult
    {
        public IReadOnlyList<BeamSegment> Segments { get; private set; }
        public IReadOnlyList<BudStatus> Buds { get; private set; }
        public int StepCount { get; private set; }
        public bool Truncated { get; private set; }

        public SolverResult(List<BeamSegment> segments, List<BudStatus> buds, int stepCount, bool truncated)
        {
            Segments = segments;
            Buds = buds;
            StepCount = stepCount;
            Truncated = truncated;
        }

        public bool AllBudsLit => Buds.All(b => b.Lit);

        public int LitBudCount => Buds.Count(b => b.Lit);

        public BudStatus? BudAt(GridPos pos)
        {
            foreach (var b in Buds)
                if (b.Pos == pos) return b;
            return null;
        }
    }
}
