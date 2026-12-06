using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Prismbloom.Core;

namespace Prismbloom.LevelCheck
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            var dir = args.Length > 0 ? args[0] : Path.Combine("Assets", "Resources", "Levels");
            if (!Directory.Exists(dir))
            {
                Console.Error.WriteLine("Levels directory not found: " + dir);
                return 2;
            }

            var files = Directory.GetFiles(dir, "level_*.json").OrderBy(f => f).ToArray();
            var failures = 0;
            for (var i = 0; i < files.Length; i++)
            {
                LevelData level;
                try
                {
                    level = LevelJson.Parse(File.ReadAllText(files[i]), i + 1);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(Path.GetFileName(files[i]) + ": PARSE ERROR " + ex.Message);
                    failures++;
                    continue;
                }

                Console.WriteLine("=== " + Path.GetFileName(files[i]) + " - " + level.Name + " (" + level.Width + "x" + level.Height + ") ===");
                Console.WriteLine("initial:");
                PrintBoard(level);

                var initial = BeamSolver.Solve(level);
                Console.WriteLine("initial lit buds: " + initial.LitBudCount + "/" + initial.Buds.Count);

                var search = LevelSearch.Solve(level);
                if (!search.Solved)
                {
                    Console.WriteLine("NOT SOLVABLE (explored " + search.StatesExplored + " states)");
                    failures++;
                    continue;
                }

                Console.WriteLine("solvable in " + search.Moves + " moves (par " + level.ParMoves + ", explored " + search.StatesExplored + " states)");
                var tapped = new List<string>();
                var rotatable = level.Tiles.Where(t => t.IsRotatable).ToList();
                for (var bit = 0; bit < rotatable.Count; bit++)
                {
                    if (((search.TapMask >> bit) & 1) == 0) continue;
                    var final = search.FinalLevel.TileAt(rotatable[bit].Pos);
                    tapped.Add(rotatable[bit].Type + " " + rotatable[bit].Pos + " -> orientation " + final.Orientation);
                }
                foreach (var t in tapped) Console.WriteLine("  tap " + t);
                Console.WriteLine("solved board:");
                PrintBoard(search.FinalLevel);

                if (level.ParMoves != search.Moves)
                {
                    Console.WriteLine("  note: par " + level.ParMoves + " differs from optimal " + search.Moves);
                }
                if (search.Moves == 0)
                {
                    Console.WriteLine("  WARNING: level is already solved before any move");
                    failures++;
                }
                Console.WriteLine();
            }

            Console.WriteLine(failures == 0 ? "ALL LEVELS OK (" + files.Length + ")" : failures + " PROBLEM(S)");
            return failures == 0 ? 0 : 1;
        }

        private static void PrintBoard(LevelData level)
        {
            for (var y = level.Height - 1; y >= 0; y--)
            {
                var row = "";
                for (var x = 0; x < level.Width; x++)
                {
                    var t = level.TileAt(new GridPos(x, y));
                    row += Symbol(t) + " ";
                }
                Console.WriteLine("  " + row);
            }
        }

        private static string Symbol(Tile t)
        {
            if (t == null) return ".";
            switch (t.Type)
            {
                case TileType.Emitter:
                    var arrow = t.Orientation == 0 ? "^" : t.Orientation == 1 ? ">" : t.Orientation == 2 ? "v" : "<";
                    return arrow + BeamColors.ShortName(t.Color);
                case TileType.Mirror: return (t.Orientation & 1) == 0 ? "/" : "\\";
                case TileType.Prism: return "P" + (t.Orientation & 1);
                case TileType.Block: return "##";
                case TileType.Bud: return "*" + BeamColors.ShortName(t.Color);
                case TileType.Filter: return "f" + BeamColors.ShortName(t.Color);
                default: return "..";
            }
        }
    }
}
