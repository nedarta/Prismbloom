using System.Collections.Generic;

namespace Prismbloom.Core
{
    /// <summary>Pure board state: dimensions plus placed tiles. No engine types.</summary>
    public sealed class LevelData
    {
        private readonly List<Tile> _tiles = new List<Tile>();
        private readonly Dictionary<GridPos, Tile> _byPos = new Dictionary<GridPos, Tile>();

        public string Name;
        public int Width;
        public int Height;
        public int ParMoves;
        public int Id;

        public LevelData(string name, int width, int height, int parMoves = 0, int id = 0)
        {
            Name = name;
            Width = width;
            Height = height;
            ParMoves = parMoves;
            Id = id;
        }

        public IReadOnlyList<Tile> Tiles => _tiles;

        public bool InBounds(GridPos p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

        public Tile TileAt(GridPos p)
        {
            Tile t;
            return _byPos.TryGetValue(p, out t) ? t : null;
        }

        public bool Add(Tile tile)
        {
            if (tile == null || !InBounds(tile.Pos) || _byPos.ContainsKey(tile.Pos)) return false;
            _tiles.Add(tile);
            _byPos.Add(tile.Pos, tile);
            return true;
        }

        public IEnumerable<Tile> OfType(TileType type)
        {
            foreach (var t in _tiles)
                if (t.Type == type) yield return t;
        }

        public IEnumerable<Tile> Emitters => OfType(TileType.Emitter);
        public IEnumerable<Tile> Buds => OfType(TileType.Bud);

        public LevelData Clone()
        {
            var copy = new LevelData(Name, Width, Height, ParMoves, Id);
            foreach (var t in _tiles) copy.Add(t.Clone());
            return copy;
        }

        public void RotateTile(GridPos pos)
        {
            var t = TileAt(pos);
            if (t != null && t.IsRotatable) t.Orientation = (t.Orientation + 1) & 3;
        }

        public override string ToString() => Name + " " + Width + "x" + Height + " (" + _tiles.Count + " tiles)";
    }
}
