using System.Collections.Generic;

namespace Prismbloom.Core
{
    /// <summary>
    /// Pure beam simulation. No engine types; safe to unit test outside Unity.
    ///
    /// Rules
    ///  - Emitters are fixed and fire one beam in their facing direction.
    ///  - Mirrors reflect; orientation parity selects "/" or "\".
    ///  - Prisms split the beam into the two perpendicular directions. Channels are
    ///    divided between the outputs (lowest channel one way, the rest the other);
    ///    a single-channel beam is duplicated into both outputs.
    ///  - Filters keep only the channels they share with the beam; an empty result dies.
    ///  - Buds accumulate every colour that reaches them (additive OR) and are lit when
    ///    the accumulated colour exactly matches the required colour.
    ///  - Blocks and emitters stop a beam. Buds do not.
    /// </summary>
    public static class BeamSolver
    {
        private const int MaxStepsPerEmitter = 100000;

        private readonly struct BeamState
        {
            public readonly GridPos Pos;
            public readonly Direction Dir;
            public readonly BeamColor Color;

            public BeamState(GridPos pos, Direction dir, BeamColor color)
            {
                Pos = pos;
                Dir = dir;
                Color = color;
            }

            public bool Equals(BeamState other) => Pos == other.Pos && Dir == other.Dir && Color == other.Color;
            public override bool Equals(object obj) => obj is BeamState other && Equals(other);
            public override int GetHashCode() => ((Pos.GetHashCode() * 31) ^ (int)Dir) * 31 ^ (int)Color;
        }

        public static SolverResult Solve(LevelData level)
        {
            var segments = new List<BeamSegment>();
            var received = new Dictionary<GridPos, BeamColor>();
            var stepCount = 0;
            var truncated = false;

            foreach (var bud in level.Buds) received[bud.Pos] = BeamColor.None;

            foreach (var emitter in level.Emitters)
            {
                var startDir = (Direction)(emitter.Orientation & 3);
                var queue = new Queue<BeamState>();
                var visited = new HashSet<BeamState>();
                queue.Enqueue(new BeamState(emitter.Pos, startDir, emitter.Color));

                var steps = 0;
                while (queue.Count > 0)
                {
                    if (++steps > MaxStepsPerEmitter)
                    {
                        truncated = true;
                        break;
                    }

                    var state = queue.Dequeue();
                    if (!visited.Add(state)) continue;

                    var next = state.Pos + Directions.Offset(state.Dir);
                    if (!level.InBounds(next)) continue;

                    // The beam is drawn into the blocking cell; the block sprite covers it.
                    segments.Add(new BeamSegment(state.Pos, next, state.Color));
                    stepCount++;

                    var tile = level.TileAt(next);
                    if (tile == null || tile.Type == TileType.Empty)
                    {
                        queue.Enqueue(new BeamState(next, state.Dir, state.Color));
                        continue;
                    }

                    switch (tile.Type)
                    {
                        case TileType.Block:
                        case TileType.Emitter:
                            break;

                        case TileType.Bud:
                            received[next] = received[next] | state.Color;
                            queue.Enqueue(new BeamState(next, state.Dir, state.Color));
                            break;

                        case TileType.Mirror:
                        {
                            var dir = Reflect(tile.Orientation, state.Dir);
                            queue.Enqueue(new BeamState(next, dir, state.Color));
                            break;
                        }

                        case TileType.Prism:
                        {
                            BeamColor leftColor, rightColor;
                            SplitPrismColors(state.Color, tile.Orientation, out leftColor, out rightColor);
                            queue.Enqueue(new BeamState(next, Directions.RotateCcw(state.Dir), leftColor));
                            queue.Enqueue(new BeamState(next, Directions.RotateCw(state.Dir), rightColor));
                            break;
                        }

                        case TileType.Filter:
                        {
                            var filtered = BeamColors.Filter(state.Color, tile.Color);
                            if (filtered != BeamColor.None)
                                queue.Enqueue(new BeamState(next, state.Dir, filtered));
                            break;
                        }
                    }
                }
            }

            var buds = new List<BudStatus>();
            foreach (var bud in level.Buds)
                buds.Add(new BudStatus(bud.Pos, bud.Color, received[bud.Pos]));

            return new SolverResult(segments, buds, stepCount, truncated);
        }

        public static Direction Reflect(int orientation, Direction incoming)
        {
            var slash = (orientation & 1) == 0;
            if (slash)
            {
                switch (incoming)
                {
                    case Direction.Up: return Direction.Right;
                    case Direction.Right: return Direction.Up;
                    case Direction.Down: return Direction.Left;
                    default: return Direction.Down;
                }
            }

            switch (incoming)
            {
                case Direction.Up: return Direction.Left;
                case Direction.Left: return Direction.Up;
                case Direction.Down: return Direction.Right;
                default: return Direction.Down;
            }
        }

        public static void SplitPrismColors(BeamColor incoming, int orientation, out BeamColor left, out BeamColor right)
        {
            if (BeamColors.ChannelCount(incoming) <= 1)
            {
                left = incoming;
                right = incoming;
                return;
            }

            var first = BeamColors.FirstChannel(incoming);
            var rest = BeamColors.RemainingChannels(incoming);
            // Odd orientation swaps which side receives the low channel.
            if ((orientation & 1) == 0)
            {
                left = first;
                right = rest;
            }
            else
            {
                left = rest;
                right = first;
            }
        }
    }
}
