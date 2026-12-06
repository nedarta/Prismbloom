namespace Prismbloom.Core
{
    /// <summary>A placed piece. Orientation is a quarter-turn index (0..3).</summary>
    public sealed class Tile
    {
        public GridPos Pos;
        public TileType Type;
        public int Orientation;
        public BeamColor Color;

        public Tile(GridPos pos, TileType type, int orientation = 0, BeamColor color = BeamColor.None)
        {
            Pos = pos;
            Type = type;
            Orientation = ((orientation % 4) + 4) % 4;
            Color = color;
        }

        public bool IsRotatable => Type == TileType.Mirror || Type == TileType.Prism;

        public Tile Clone() => new Tile(Pos, Type, Orientation, Color);

        public override string ToString() => Type + " " + Pos + " o" + Orientation + " " + BeamColors.ShortName(Color);
    }
}
