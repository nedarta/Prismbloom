using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Prismbloom.Core;

namespace Prismbloom.Tests
{
    [TestFixture]
    public class BeamSolverTests
    {
        private static LevelData Make(int w, int h, int par = 0)
        {
            return new LevelData("test", w, h, par);
        }

        private static void Add(LevelData level, TileType type, int x, int y, int orientation = 0, BeamColor color = BeamColor.None)
        {
            Assert.IsTrue(level.Add(new Tile(new GridPos(x, y), type, orientation, color)),
                "Could not place " + type + " at " + x + "," + y);
        }

        [Test]
        public void StraightBeamLightsBud()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.Red);
            Add(level, TileType.Bud, 4, 2, 0, BeamColor.Red);

            var result = BeamSolver.Solve(level);

            Assert.IsTrue(result.AllBudsLit);
            Assert.AreEqual(1, result.LitBudCount);
        }

        [Test]
        public void WrongColorDoesNotLightBud()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.Green);
            Add(level, TileType.Bud, 4, 2, 0, BeamColor.Red);

            var result = BeamSolver.Solve(level);

            Assert.IsFalse(result.AllBudsLit);
            Assert.AreEqual(BeamColor.Green, result.Buds[0].Received);
        }

        [Test]
        public void SlashMirrorReflectsUpToRight()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 0, (int)Direction.Up, BeamColor.Red);
            Add(level, TileType.Mirror, 0, 2, 0);
            Add(level, TileType.Bud, 2, 2, 0, BeamColor.Red);

            Assert.IsTrue(BeamSolver.Solve(level).AllBudsLit);
        }

        [Test]
        public void BackslashMirrorReflectsUpToLeft()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 2, 0, (int)Direction.Up, BeamColor.Red);
            Add(level, TileType.Mirror, 2, 2, 1);
            Add(level, TileType.Bud, 0, 2, 0, BeamColor.Red);

            Assert.IsTrue(BeamSolver.Solve(level).AllBudsLit);
        }

        [Test]
        public void TwoMirrorsBounceBeam()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 0, (int)Direction.Up, BeamColor.Red);
            Add(level, TileType.Mirror, 0, 2, 0); // slash: up -> right
            Add(level, TileType.Mirror, 2, 2, 1); // backslash: right -> down
            Add(level, TileType.Bud, 2, 0, 0, BeamColor.Red);

            Assert.IsTrue(BeamSolver.Solve(level).AllBudsLit);
        }

        [Test]
        public void RotatingMirrorChangesPath()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 0, (int)Direction.Up, BeamColor.Red);
            var mirror = new Tile(new GridPos(0, 2), TileType.Mirror, 0);
            Add(level, TileType.Bud, 2, 2, 0, BeamColor.Red);
            level.Add(mirror);

            Assert.IsTrue(BeamSolver.Solve(level).AllBudsLit);
            level.RotateTile(mirror.Pos);
            Assert.IsFalse(BeamSolver.Solve(level).AllBudsLit);
        }

        [Test]
        public void BlockStopsBeam()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.Red);
            Add(level, TileType.Block, 2, 2);
            Add(level, TileType.Bud, 4, 2, 0, BeamColor.Red);

            var result = BeamSolver.Solve(level);
            Assert.IsFalse(result.AllBudsLit);
            Assert.AreEqual(BeamColor.None, result.Buds[0].Received);
        }

        [Test]
        public void BeamStopsAtBoardEdge()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 3, 2, (int)Direction.Right, BeamColor.Red);

            var result = BeamSolver.Solve(level);
            Assert.AreEqual(1, result.Segments.Count);
            Assert.AreEqual(new GridPos(3, 2), result.Segments[0].From);
            Assert.AreEqual(new GridPos(4, 2), result.Segments[0].To);
        }

        [Test]
        public void FilterRemovesChannels()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.White);
            Add(level, TileType.Filter, 2, 2, 0, BeamColor.Red);
            Add(level, TileType.Bud, 4, 2, 0, BeamColor.Red);

            Assert.IsTrue(BeamSolver.Solve(level).AllBudsLit);
        }

        [Test]
        public void FilterBlocksWhenNoOverlap()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.Green);
            Add(level, TileType.Filter, 2, 2, 0, BeamColor.Red);
            Add(level, TileType.Bud, 4, 2, 0, BeamColor.Green);

            var result = BeamSolver.Solve(level);
            Assert.IsFalse(result.AllBudsLit);
            Assert.AreEqual(BeamColor.None, result.Buds[0].Received);
        }

        [Test]
        public void PrismSplitsWhiteIntoTwoPerpendicularBeams()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.White);
            Add(level, TileType.Prism, 2, 2, 0);
            Add(level, TileType.Bud, 2, 4, 0, BeamColor.Red);
            Add(level, TileType.Bud, 2, 0, 0, BeamColor.Cyan);

            var result = BeamSolver.Solve(level);
            Assert.IsTrue(result.AllBudsLit, "Expected R up and C down, got " + result.Buds[0] + " / " + result.Buds[1]);
        }

        [Test]
        public void PrismDuplicatesSingleChannel()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.Red);
            Add(level, TileType.Prism, 2, 2, 0);
            Add(level, TileType.Bud, 2, 4, 0, BeamColor.Red);
            Add(level, TileType.Bud, 2, 0, 0, BeamColor.Red);

            Assert.IsTrue(BeamSolver.Solve(level).AllBudsLit);
        }

        [Test]
        public void PrismOrientationSwapsOutputs()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.White);
            Add(level, TileType.Prism, 2, 2, 1);
            Add(level, TileType.Bud, 2, 4, 0, BeamColor.Cyan);
            Add(level, TileType.Bud, 2, 0, 0, BeamColor.Red);

            Assert.IsTrue(BeamSolver.Solve(level).AllBudsLit);
        }

        [Test]
        public void BudAdditiveMixLightsYellow()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.Red);
            Add(level, TileType.Emitter, 2, 0, (int)Direction.Up, BeamColor.Green);
            Add(level, TileType.Bud, 2, 2, 0, BeamColor.Yellow);

            var result = BeamSolver.Solve(level);
            Assert.IsTrue(result.AllBudsLit);
            Assert.AreEqual(BeamColor.Yellow, result.Buds[0].Received);
        }

        [Test]
        public void MirrorLoopTerminates()
        {
            var level = Make(4, 4);
            Add(level, TileType.Emitter, 1, 0, (int)Direction.Up, BeamColor.Red);
            Add(level, TileType.Prism, 1, 1, 0);
            Add(level, TileType.Mirror, 3, 1, 1); // right -> down
            Add(level, TileType.Mirror, 3, 3, 0); // down -> left
            Add(level, TileType.Mirror, 1, 3, 1); // left -> up, back into the prism

            var result = BeamSolver.Solve(level);
            Assert.IsFalse(result.Truncated);
            Assert.Less(result.Segments.Count, 50);
        }

        [Test]
        public void MultipleEmittersLightMultipleBuds()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 0, (int)Direction.Right, BeamColor.Red);
            Add(level, TileType.Bud, 3, 0, 0, BeamColor.Red);
            Add(level, TileType.Emitter, 0, 4, (int)Direction.Right, BeamColor.Green);
            Add(level, TileType.Bud, 3, 4, 0, BeamColor.Green);

            var result = BeamSolver.Solve(level);
            Assert.AreEqual(2, result.LitBudCount);
            Assert.IsTrue(result.AllBudsLit);
        }

        [Test]
        public void BudRequiresExactColor()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.Red);
            Add(level, TileType.Emitter, 2, 0, (int)Direction.Up, BeamColor.Green);
            Add(level, TileType.Bud, 2, 2, 0, BeamColor.Red);

            var result = BeamSolver.Solve(level);
            Assert.AreEqual(BeamColor.Yellow, result.Buds[0].Received);
            Assert.IsFalse(result.AllBudsLit);
        }

        [Test]
        public void BeamPassesThroughBud()
        {
            var level = Make(6, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.Red);
            Add(level, TileType.Bud, 2, 2, 0, BeamColor.Red);
            Add(level, TileType.Bud, 5, 2, 0, BeamColor.Red);

            var result = BeamSolver.Solve(level);
            Assert.AreEqual(2, result.LitBudCount);
        }

        [Test]
        public void NoBudsCountsAsComplete()
        {
            var level = Make(3, 3);
            Add(level, TileType.Emitter, 0, 0, (int)Direction.Right, BeamColor.Red);

            Assert.IsTrue(BeamSolver.Solve(level).AllBudsLit);
        }

        [Test]
        public void PrismPartitionsChannelsInOrder()
        {
            BeamColor left, right;
            BeamSolver.SplitPrismColors(BeamColor.White, 0, out left, out right);
            Assert.AreEqual(BeamColor.Red, left);
            Assert.AreEqual(BeamColor.Cyan, right);

            BeamSolver.SplitPrismColors(BeamColor.Yellow, 0, out left, out right);
            Assert.AreEqual(BeamColor.Red, left);
            Assert.AreEqual(BeamColor.Green, right);

            BeamSolver.SplitPrismColors(BeamColor.Magenta, 0, out left, out right);
            Assert.AreEqual(BeamColor.Red, left);
            Assert.AreEqual(BeamColor.Blue, right);
        }

        [Test]
        public void SolverIsDeterministic()
        {
            var level = Make(5, 5);
            Add(level, TileType.Emitter, 0, 2, (int)Direction.Right, BeamColor.White);
            Add(level, TileType.Prism, 2, 2, 0);
            Add(level, TileType.Mirror, 2, 4, 0);
            Add(level, TileType.Bud, 0, 4, 0, BeamColor.Red);

            var a = BeamSolver.Solve(level);
            var b = BeamSolver.Solve(level);
            Assert.AreEqual(a.Segments.Count, b.Segments.Count);
            Assert.AreEqual(a.Buds[0].Received, b.Buds[0].Received);
        }

        [Test]
        public void LevelJsonParsesTiles()
        {
            const string json = @"{
              ""name"": ""Json Test"", ""width"": 5, ""height"": 4, ""parMoves"": 2,
              ""tiles"": [
                { ""x"": 0, ""y"": 1, ""type"": ""Emitter"", ""dir"": ""Right"", ""color"": ""R"" },
                { ""x"": 2, ""y"": 1, ""type"": ""Mirror"", ""orientation"": 1 },
                { ""x"": 4, ""y"": 1, ""type"": ""Bud"", ""color"": ""R"" }
              ]
            }";

            var level = LevelJson.Parse(json);
            Assert.AreEqual("Json Test", level.Name);
            Assert.AreEqual(5, level.Width);
            Assert.AreEqual(4, level.Height);
            Assert.AreEqual(2, level.ParMoves);
            Assert.AreEqual(3, level.Tiles.Count);
            Assert.AreEqual(TileType.Emitter, level.TileAt(new GridPos(0, 1)).Type);
            Assert.AreEqual(BeamColor.Red, level.TileAt(new GridPos(4, 1)).Color);
        }

        [Test]
        public void MiniJsonHandlesEscapesAndNumbers()
        {
            var parsed = MiniJson.AsObject(MiniJson.Parse("{\"text\":\"line\\nA\\u0042\",\"n\":-12.5,\"ok\":true,\"none\":null}"));
            Assert.AreEqual("line\nAB", parsed["text"]);
            Assert.AreEqual(-12.5, parsed["n"]);
            Assert.AreEqual(true, parsed["ok"]);
            Assert.IsNull(parsed["none"]);
        }

        [Test]
        public void SearchFindsSingleMirrorFlip()
        {
            var level = Make(3, 3, 1);
            Add(level, TileType.Emitter, 0, 1, (int)Direction.Right, BeamColor.Red);
            Add(level, TileType.Mirror, 1, 1, 1); // wrong orientation: right -> down
            Add(level, TileType.Bud, 1, 2, 0, BeamColor.Red);

            var result = LevelSearch.Solve(level);
            Assert.IsTrue(result.Solved);
            Assert.AreEqual(1, result.Moves);
            Assert.IsTrue(BeamSolver.Solve(result.FinalLevel).AllBudsLit);
        }

        [Test]
        public void AllBundledLevelsAreSolvable()
        {
            var dir = FindLevelsDirectory();
            var files = Directory.GetFiles(dir, "level_*.json").OrderBy(f => f).ToArray();
            Assert.AreEqual(10, files.Length, "Expected 10 bundled levels");

            for (var i = 0; i < files.Length; i++)
            {
                var level = LevelJson.Parse(File.ReadAllText(files[i]), i + 1);
                var result = LevelSearch.Solve(level);
                Assert.IsTrue(result.Solved, "Level " + (i + 1) + " '" + level.Name + "' is not solvable");
                Assert.Greater(level.Buds.Count(), 0, "Level " + (i + 1) + " has no buds");
                Assert.Greater(level.ParMoves, 0, "Level " + (i + 1) + " has no par");
                Assert.LessOrEqual(result.Moves, level.ParMoves,
                    "Level " + (i + 1) + " needs " + result.Moves + " moves but par is " + level.ParMoves);
            }
        }

        private static string FindLevelsDirectory()
        {
            var dir = Directory.GetCurrentDirectory();
            while (!string.IsNullOrEmpty(dir))
            {
                var candidate = Path.Combine(dir, "Assets", "Resources", "Levels");
                if (Directory.Exists(candidate)) return candidate;
                dir = Path.GetDirectoryName(dir);
            }
            Assert.Fail("Could not locate Assets/Resources/Levels from " + Directory.GetCurrentDirectory());
            return null;
        }
    }
}
